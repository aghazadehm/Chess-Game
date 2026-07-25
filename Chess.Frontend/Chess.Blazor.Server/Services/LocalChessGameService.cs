using Chess.Blazor.Server.Models;
using Chess.Domain.Aggregates.BoardAggregate;
using Chess.Domain.Enums;
using Chess.Domain.Rules;
using Chess.Domain.Services;
using Chess.Domain.ValueObjects;

namespace Chess.Blazor.Server.Services;

/// <summary>
/// Local chess game service — runs entirely in the Blazor Server process.
/// Used for offline play (two players on the same machine).
/// </summary>
public class LocalChessGameService
{
    private Game? _game;
    private readonly IGameRulesService _gameRulesService;
    private readonly IMoveValidationService _moveValidationService;

    // Pieces captured during the current game, keyed by the color that lost them.
    // Reset whenever a new game starts.
    private readonly List<(Color LostBy, PieceType Type)> _captures = new();

    public event Action? OnGameChanged;

    public LocalChessGameService()
    {
        _moveValidationService = new MoveValidationService();
        var checkDetection = new CheckDetectionService(_moveValidationService);
        _gameRulesService = new GameRulesService(_moveValidationService, checkDetection);
    }

    public Game? Game => _game;

    /// <summary>
    /// True when a game is in progress and moves can be made (incl. check).
    /// </summary>
    public bool IsGameActive => _game is not null &&
        _game.Status is GameStatus.InProgress or GameStatus.Check;

    /// <summary>
    /// True when a game exists (started or finished).
    /// </summary>
    public bool HasGame => _game is not null;

    /// <summary>
    /// True when the game has finished (checkmate/stalemate/draw/resigned).
    /// </summary>
    public bool IsGameEnded => _game is not null &&
        _game.Status is GameStatus.Checkmate or GameStatus.Stalemate
            or GameStatus.Draw or GameStatus.Resigned;

    public void StartNewGame()
    {
        _game = Game.Create();
        _captures.Clear();
        OnGameChanged?.Invoke();
    }

    public BoardViewModel GetBoardView()
    {
        var view = new BoardViewModel();

        if (_game is null)
        {
            foreach (var pos in Position.All)
            {
                view.Squares.Add(new SquareViewModel
                {
                    File = pos.File,
                    Rank = pos.Rank,
                    Algebraic = pos.ToAlgebraic()
                });
            }
            return view;
        }

        foreach (var pos in Position.All)
        {
            var piece = _game.Board.GetPiece(pos);
            view.Squares.Add(new SquareViewModel
            {
                File = pos.File,
                Rank = pos.Rank,
                Algebraic = pos.ToAlgebraic(),
                Piece = piece is null ? null : new PieceViewModel
                {
                    Type = piece.Type,
                    Color = piece.Color
                }
            });
        }

        // Highlight king if in check
        if (_game.Board.IsInCheck(_game.CurrentTurn))
        {
            var kingPos = _game.Board.FindPiece(_game.CurrentTurn, PieceType.King);
            if (kingPos is not null)
                view.GetSquare(kingPos.File, kingPos.Rank).IsCheck = true;
        }

        return view;
    }

    public List<string> GetValidMoves(string algebraic)
    {
        if (_game is null) return [];

        var pos = Position.FromAlgebraic(algebraic);
        return _moveValidationService.GetLegalMoves(_game, pos)
            .Select(p => p.ToAlgebraic())
            .ToList();
    }

    public (bool Success, string? Error) MakeMove(string from, string to, PieceType? promotionPiece = null)
    {
        if (_game is null) return (false, "No active game.");

        var fromPos = Position.FromAlgebraic(from);
        var toPos = Position.FromAlgebraic(to);

        // Detect a capture BEFORE executing the move so we can record the
        // captured piece. Covers normal captures, en passant (the captured
        // pawn sits behind the target square), and pawn promotion captures.
        PieceType? capturedType = null;
        Color? capturedColor = null;

        var mover = _game.Board.GetPiece(fromPos);
        if (mover is not null)
        {
            var targetPiece = _game.Board.GetPiece(toPos);
            if (targetPiece is not null && targetPiece.Color != mover.Color)
            {
                capturedType = targetPiece.Type;
                capturedColor = targetPiece.Color;
            }
            else if (mover.Type == PieceType.Pawn && _game.Board.EnPassantTarget == toPos)
            {
                // En passant: captured pawn is on the mover's rank, target's file.
                var capturedPawnPos = new Position(toPos.File, fromPos.Rank);
                var epPiece = _game.Board.GetPiece(capturedPawnPos);
                if (epPiece is not null && epPiece.Color != mover.Color)
                {
                    capturedType = epPiece.Type;
                    capturedColor = epPiece.Color;
                }
            }
        }

        var result = _gameRulesService.MakeMove(_game, fromPos, toPos, promotionPiece);

        if (result.Success)
        {
            // Record the capture (if any) for the side panel.
            if (capturedType is not null && capturedColor is not null)
                _captures.Add((capturedColor.Value, capturedType.Value));

            // Set result description based on game end
            if (result.NewGameStatus == GameStatus.Checkmate)
            {
                // After turn switched, the player who just moved is the winner
                var winner = _game.CurrentTurn == Color.White ? Color.Black : Color.White;
                _game.ResultDescription = $"{(winner == Color.White ? "White" : "Black")} wins by checkmate.";
            }
            else if (result.NewGameStatus == GameStatus.Stalemate)
            {
                _game.ResultDescription = "Draw by stalemate.";
            }
            else if (result.NewGameStatus == GameStatus.Draw)
            {
                _game.ResultDescription = _gameRulesService.GetDrawReason(_game);
            }

            OnGameChanged?.Invoke();
            return (true, null);
        }

        return (false, result.ErrorMessage);
    }

    public GameInfoViewModel GetGameInfo()
    {
        var info = new GameInfoViewModel();

        if (_game is null) return info;

        info.Status = _game.Status;
        info.CurrentTurn = _game.CurrentTurn;
        info.MoveNumber = _game.FullMoveNumber;
        info.ResultDescription = _game.ResultDescription;

        // Build move history
        for (int i = 0; i < _game.MoveHistory.Count; i += 2)
        {
            var entry = new MoveHistoryEntry
            {
                MoveNumber = (i / 2) + 1,
                WhiteMove = FormatMove(_game.MoveHistory[i])
            };
            if (i + 1 < _game.MoveHistory.Count)
                entry.BlackMove = FormatMove(_game.MoveHistory[i + 1]);
            info.MoveHistory.Add(entry);
        }

        // Populate captured pieces. CapturedWhitePieces = white pieces that were
        // captured (captured by black); CapturedBlackPieces = black pieces lost.
        info.CapturedWhitePieces = _captures
            .Where(c => c.LostBy == Color.White)
            .Select(c => PieceSymbol(c.Type, Color.White))
            .ToList();
        info.CapturedBlackPieces = _captures
            .Where(c => c.LostBy == Color.Black)
            .Select(c => PieceSymbol(c.Type, Color.Black))
            .ToList();

        return info;
    }

    public void Resign(Color color)
    {
        _game?.Resign(color);
        OnGameChanged?.Invoke();
    }

    public void OfferDraw()
    {
        _game?.AgreeToDraw();
        OnGameChanged?.Invoke();
    }

    private static string FormatMove(Move move)
    {
        return $"{move.From.ToAlgebraic()}-{move.To.ToAlgebraic()}";
    }

    private static string PieceSymbol(PieceType type, Color color)
    {
        return (type, color) switch
        {
            (PieceType.Pawn, Color.White) => "♙",
            (PieceType.Rook, Color.White) => "♖",
            (PieceType.Knight, Color.White) => "♘",
            (PieceType.Bishop, Color.White) => "♗",
            (PieceType.Queen, Color.White) => "♕",
            (PieceType.King, Color.White) => "♔",
            (PieceType.Pawn, Color.Black) => "♟",
            (PieceType.Rook, Color.Black) => "♜",
            (PieceType.Knight, Color.Black) => "♞",
            (PieceType.Bishop, Color.Black) => "♝",
            (PieceType.Queen, Color.Black) => "♛",
            (PieceType.King, Color.Black) => "♚",
            _ => "?"
        };
    }
}
