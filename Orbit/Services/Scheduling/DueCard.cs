namespace Orbit.Services.Scheduling;

/// <summary>The fields of a due card that decide its place in the queue (R13).</summary>
public sealed record DueCard(int Id, int Box, bool IsRelearning, DateOnly NextReviewDate);
