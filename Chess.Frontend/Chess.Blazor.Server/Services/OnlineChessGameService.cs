using Chess.Blazor.Server.Models;
using Chess.Domain.Enums;
using Microsoft.AspNetCore.SignalR.Client;

namespace Chess.Blazor.Server.Services;

/// <summary>
/// Online chess game service — connects to the backend SignalR hub.
/// Used for network play (two players on different machines in a LAN).
/// </summary>
public class OnlineChessGameService : IAsyncDisposable
{
    private HubConnection? _hubConnection;
    private string _backendUrl = "http://localhost:5000";

    public event Action? OnGameChanged;
    public event Action? OnConnectionChanged;
    public event Action<string>? OnError;

    public Guid? GameId { get; private set; }
    public Color? PlayerColor { get; private set; }
    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;
    public GameStateDto? CurrentState { get; private set; }

    public async Task ConnectAsync(string backendUrl)
    {
        _backendUrl = backendUrl.TrimEnd('/');

        _hubConnection?.DisposeAsync();
        _hubConnection = new HubConnectionBuilder()
            .WithUrl($"{_backendUrl}/gamehub")
            .WithAutomaticReconnect()
            .Build();

        // Register event handlers
        _hubConnection.On<GameStateDto>("GameStateUpdated", state =>
        {
            CurrentState = state;
            OnGameChanged?.Invoke();
        });

        _hubConnection.On<CreateGameResult>("GameCreated", result =>
        {
            GameId = result.GameId;
            PlayerColor = Color.White;
            OnGameChanged?.Invoke();
        });

        _hubConnection.On<object>("PlayerJoined", _ =>
        {
            OnGameChanged?.Invoke();
        });

        _hubConnection.On<MakeMoveResult>("MoveMade", _ =>
        {
            // GameStateUpdated will provide full state
        });

        _hubConnection.On<MakeMoveResult>("MoveRejected", result =>
        {
            OnError?.Invoke(result.ErrorMessage ?? "Move rejected.");
        });

        _hubConnection.On<GetValidMovesResult>("ValidMovesReceived", _ =>
        {
            OnGameChanged?.Invoke();
        });

        _hubConnection.On<ResignGameResult>("GameResigned", _ =>
        {
            OnGameChanged?.Invoke();
        });

        _hubConnection.On<OfferDrawResult>("DrawOffered", _ =>
        {
            OnGameChanged?.Invoke();
        });

        _hubConnection.Reconnecting += _ =>
        {
            OnConnectionChanged?.Invoke();
            return Task.CompletedTask;
        };

        _hubConnection.Reconnected += _ =>
        {
            OnConnectionChanged?.Invoke();
            return Task.CompletedTask;
        };

        _hubConnection.Closed += _ =>
        {
            OnConnectionChanged?.Invoke();
            return Task.CompletedTask;
        };

        try
        {
            await _hubConnection.StartAsync();
            OnConnectionChanged?.Invoke();
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Connection failed: {ex.Message}");
        }
    }

    public async Task CreateGameAsync(string playerName = "Player")
    {
        if (_hubConnection is null) return;
        await _hubConnection.InvokeAsync("CreateGame", playerName);
    }

    public async Task JoinGameAsync(Guid gameId, string playerName = "Player")
    {
        if (_hubConnection is null) return;
        GameId = gameId;
        PlayerColor = Color.Black;
        await _hubConnection.InvokeAsync("JoinGame", gameId, playerName);
    }

    public async Task MakeMoveAsync(string from, string to, PieceType? promotionPiece = null)
    {
        if (_hubConnection is null || GameId is null) return;
        await _hubConnection.InvokeAsync("MakeMove", GameId, from, to, promotionPiece);
    }

    public async Task<List<string>> GetValidMovesAsync(string from)
    {
        if (_hubConnection is null || GameId is null)
            return [];

        // Use a unique correlation id per request so concurrent requests for
        // valid moves (e.g. clicking different pieces quickly) don't mix up
        // each other's responses.
        var requestId = Guid.NewGuid().ToString("N");
        var tcs = new TaskCompletionSource<GetValidMovesResult>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        IDisposable? subscription = null;
        subscription = _hubConnection.On<GetValidMovesResult>("ValidMovesReceived", result =>
        {
            // The hub echoes the from-square it computed moves for; we match on
            // that so only the matching request resolves.
            // (Falls back to resolving any pending request if From is missing.)
            if (result.From == from || result.From is null)
                tcs.TrySetResult(result);
        });

        try
        {
            await _hubConnection.InvokeAsync("GetValidMoves", GameId, from, requestId);
            var result = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            return result.ValidMoves;
        }
        catch
        {
            return [];
        }
        finally
        {
            subscription?.Dispose();
        }
    }

    public async Task ResignAsync(Color color)
    {
        if (_hubConnection is null || GameId is null) return;
        await _hubConnection.InvokeAsync("ResignGame", GameId, color);
    }

    public async Task OfferDrawAsync()
    {
        if (_hubConnection is null || GameId is null || PlayerColor is null) return;
        // DrawAction enum: 0=Offer, 1=Accept, 2=Decline
        await _hubConnection.InvokeAsync("OfferDraw", GameId, PlayerColor.Value, 0);
    }

    /// <summary>
    /// Clear local state so a new game can be created or joined.
    /// </summary>
    public void LeaveGame()
    {
        GameId = null;
        PlayerColor = null;
        CurrentState = null;
        OnGameChanged?.Invoke();
    }

    public BoardViewModel GetBoardView()
    {
        var view = new BoardViewModel();
        if (CurrentState is null) return view;

        foreach (var sq in CurrentState.Board.Squares)
        {
            view.Squares.Add(new SquareViewModel
            {
                File = sq.File,
                Rank = sq.Rank,
                Algebraic = sq.Algebraic,
                Piece = sq.Piece is null ? null : new PieceViewModel
                {
                    Type = sq.Piece.Type,
                    Color = sq.Piece.Color
                }
            });
        }

        return view;
    }

    public async ValueTask DisposeAsync()
    {
        if (_hubConnection is not null)
            await _hubConnection.DisposeAsync();
    }
}

// DTOs mirroring backend DTOs
public class GameStateDto
{
    public Guid GameId { get; set; }
    public GameStatus Status { get; set; }
    public Color CurrentTurn { get; set; }
    public int FullMoveNumber { get; set; }
    public string? ResultDescription { get; set; }
    public BoardDto Board { get; set; } = null!;
    public List<MoveDto> MoveHistory { get; set; } = [];
}

public class BoardDto
{
    public List<SquareDto> Squares { get; set; } = [];
}

public class SquareDto
{
    public int File { get; set; }
    public int Rank { get; set; }
    public string Algebraic { get; set; } = null!;
    public PieceDto? Piece { get; set; }
}

public class PieceDto
{
    public PieceType Type { get; set; }
    public Color Color { get; set; }
}

public class MoveDto
{
    public string From { get; set; } = null!;
    public string To { get; set; } = null!;
    public MoveType MoveType { get; set; }
    public PieceType? PromotionPiece { get; set; }
}

public class CreateGameResult
{
    public Guid GameId { get; set; }
    public string WhitePlayerName { get; set; } = null!;
    public string BlackPlayerName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public class MakeMoveResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public GameStatus GameStatus { get; set; }
    public bool IsCheck { get; set; }
    public string? ResultDescription { get; set; }
}

public class GetValidMovesResult
{
    /// <summary>Algebraic square the moves were computed for (used to match requests).</summary>
    public string? From { get; set; }
    public List<string> ValidMoves { get; set; } = [];
}

public class ResignGameResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ResultDescription { get; set; }
}

public class OfferDrawResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ResultDescription { get; set; }
}
