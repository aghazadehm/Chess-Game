using Chess.Application.Commands.CreateGame;
using Chess.Application.Commands.MakeMove;
using Chess.Application.Commands.OfferDraw;
using Chess.Application.Commands.ResignGame;
using Chess.Application.Queries.GetGameState;
using Chess.Application.Queries.GetValidMoves;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;
using Microsoft.AspNetCore.SignalR;
using MediatR;

namespace Chess.Infrastructure.SignalR;

/// <summary>
/// SignalR Hub for real-time chess game communication between players.
/// </summary>
public class GameHub : Hub
{
    private readonly IMediator _mediator;

    public GameHub(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Create a new game and join it.
    /// </summary>
    public async Task CreateGame(string playerName = "Player")
    {
        var command = new CreateGameCommand
        {
            WhitePlayerName = playerName,
            BlackPlayerName = "Waiting..."
        };

        var result = await _mediator.Send(command);
        await Groups.AddToGroupAsync(Context.ConnectionId, result.GameId.ToString());
        await Clients.Caller.SendAsync("GameCreated", result);

        // Also send initial game state so the creator sees the board immediately.
        var state = await _mediator.Send(new GetGameStateQuery { GameId = result.GameId });
        if (state is not null)
            await Clients.Caller.SendAsync("GameStateUpdated", state);
    }

    /// <summary>
    /// Join an existing game.
    /// </summary>
    public async Task JoinGame(Guid gameId, string playerName = "Player")
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, gameId.ToString());

        var state = await _mediator.Send(new GetGameStateQuery { GameId = gameId });
        if (state is not null)
        {
            // Notify the entire group so both players see the board.
            await Clients.Group(gameId.ToString()).SendAsync("PlayerJoined", new { GameId = gameId, PlayerName = playerName });
            await Clients.Group(gameId.ToString()).SendAsync("GameStateUpdated", state);
        }
    }

    /// <summary>
    /// Make a move in the game.
    /// </summary>
    public async Task MakeMove(Guid gameId, string from, string to, PieceType? promotionPiece = null)
    {
        var fromPos = Position.FromAlgebraic(from);
        var toPos = Position.FromAlgebraic(to);

        var command = new MakeMoveCommand
        {
            GameId = gameId,
            From = fromPos,
            To = toPos,
            PromotionPiece = promotionPiece
        };

        var result = await _mediator.Send(command);

        if (result.Success)
        {
            var state = await _mediator.Send(new GetGameStateQuery { GameId = gameId });
            await Clients.Group(gameId.ToString()).SendAsync("MoveMade", result);
            if (state is not null)
                await Clients.Group(gameId.ToString()).SendAsync("GameStateUpdated", state);
        }
        else
        {
            await Clients.Caller.SendAsync("MoveRejected", result);
        }
    }

    /// <summary>
    /// Get valid moves for a piece at the given position.
    /// The from-square is echoed back so callers can correlate the response
    /// with their request when several requests are in flight concurrently.
    /// </summary>
    public async Task GetValidMoves(Guid gameId, string from, string? requestId = null)
    {
        var fromPos = Position.FromAlgebraic(from);
        var result = await _mediator.Send(new GetValidMovesQuery { GameId = gameId, From = fromPos });
        await Clients.Caller.SendAsync("ValidMovesReceived", new
        {
            From = from,
            result.ValidMoves,
            RequestId = requestId
        });
    }

    /// <summary>
    /// Resign the game.
    /// </summary>
    public async Task ResignGame(Guid gameId, Color resigningColor)
    {
        var command = new ResignGameCommand
        {
            GameId = gameId,
            ResigningColor = resigningColor
        };

        var result = await _mediator.Send(command);
        await Clients.Group(gameId.ToString()).SendAsync("GameResigned", result);
    }

    /// <summary>
    /// Offer, accept, or decline a draw.
    /// </summary>
    public async Task OfferDraw(Guid gameId, Color color, DrawAction action = DrawAction.Offer)
    {
        var command = new OfferDrawCommand { GameId = gameId, Color = color, Action = action };
        var result = await _mediator.Send(command);

        await Clients.Group(gameId.ToString()).SendAsync("DrawOffered", result);

        // On a successful draw, broadcast the final game state so both
        // clients reflect the ended game.
        if (result.Success && action == DrawAction.Accept)
        {
            var state = await _mediator.Send(new GetGameStateQuery { GameId = gameId });
            if (state is not null)
                await Clients.Group(gameId.ToString()).SendAsync("GameStateUpdated", state);
        }
    }

    /// <summary>
    /// Request current game state.
    /// </summary>
    public async Task RequestGameState(Guid gameId)
    {
        var state = await _mediator.Send(new GetGameStateQuery { GameId = gameId });
        if (state is not null)
            await Clients.Caller.SendAsync("GameStateUpdated", state);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await base.OnDisconnectedAsync(exception);
    }
}
