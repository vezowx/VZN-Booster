namespace VznBooster.Core.Gaming;

public sealed record GameServiceActionResult(bool Success, string Message, GameServiceState State);
