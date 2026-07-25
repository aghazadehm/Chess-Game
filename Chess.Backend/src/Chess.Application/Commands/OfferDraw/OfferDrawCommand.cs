using Chess.Domain.Enums;
using MediatR;

namespace Chess.Application.Commands.OfferDraw;

/// <summary>
/// What the player wants to do regarding a draw.
/// </summary>
public enum DrawAction
{
    /// <summary>Propose a draw to the opponent.</summary>
    Offer,
    /// <summary>Accept the opponent's pending draw offer.</summary>
    Accept,
    /// <summary>Decline the opponent's pending draw offer.</summary>
    Decline
}

public record OfferDrawCommand : IRequest<OfferDrawResult>
{
    public Guid GameId { get; init; }
    public Color Color { get; init; }
    public DrawAction Action { get; init; } = DrawAction.Offer;
}

public record OfferDrawResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ResultDescription { get; init; }
    /// <summary>The color that currently has a draw offer pending, if any.</summary>
    public Color? DrawOfferBy { get; init; }
}
