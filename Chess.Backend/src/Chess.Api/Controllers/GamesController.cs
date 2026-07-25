using Chess.Application.Commands.CreateGame;
using Chess.Application.Commands.MakeMove;
using Chess.Application.Commands.OfferDraw;
using Chess.Application.Commands.ResignGame;
using Chess.Application.DTOs;
using Chess.Application.Queries.GetGameState;
using Chess.Application.Queries.GetValidMoves;
using Chess.Domain.Enums;
using Chess.Domain.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

/// <summary>
/// REST API controller for chess games.
/// Useful for offline mode and integration with clients that prefer HTTP over SignalR.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class GamesController : ControllerBase
{
    private readonly IMediator _mediator;

    public GamesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Create a new game.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CreateGameResult>> CreateGame([FromBody] CreateGameCommand command)
    {
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    /// <summary>
    /// Get the current state of a game.
    /// </summary>
    [HttpGet("{gameId}")]
    public async Task<ActionResult<GameStateDto?>> GetGameState(Guid gameId)
    {
        var state = await _mediator.Send(new GetGameStateQuery { GameId = gameId });
        if (state is null) return NotFound();
        return Ok(state);
    }

    /// <summary>
    /// Make a move in a game.
    /// </summary>
    [HttpPost("{gameId}/moves")]
    public async Task<ActionResult<MakeMoveResult>> MakeMove(Guid gameId, [FromBody] MakeMoveRequest request)
    {
        var command = new MakeMoveCommand
        {
            GameId = gameId,
            From = Position.FromAlgebraic(request.From),
            To = Position.FromAlgebraic(request.To),
            PromotionPiece = request.PromotionPiece
        };

        var result = await _mediator.Send(command);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    /// <summary>
    /// Get valid moves for a piece at the given position.
    /// </summary>
    [HttpGet("{gameId}/valid-moves/{from}")]
    public async Task<ActionResult<GetValidMovesResult>> GetValidMoves(Guid gameId, string from)
    {
        var result = await _mediator.Send(new GetValidMovesQuery
        {
            GameId = gameId,
            From = Position.FromAlgebraic(from)
        });
        return Ok(result);
    }

    /// <summary>
    /// Resign the game.
    /// </summary>
    [HttpPost("{gameId}/resign")]
    public async Task<ActionResult<ResignGameResult>> ResignGame(Guid gameId, [FromBody] ResignRequest request)
    {
        var result = await _mediator.Send(new ResignGameCommand
        {
            GameId = gameId,
            ResigningColor = request.ResigningColor
        });
        return Ok(result);
    }

    /// <summary>
    /// Agree to a draw.
    /// </summary>
    [HttpPost("{gameId}/draw")]
    public async Task<ActionResult<OfferDrawResult>> OfferDraw(Guid gameId)
    {
        var result = await _mediator.Send(new OfferDrawCommand { GameId = gameId });
        return Ok(result);
    }
}

public record MakeMoveRequest(string From, string To, PieceType? PromotionPiece);
public record ResignRequest(Color ResigningColor);
