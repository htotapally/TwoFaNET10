namespace Shared.Models.Register
{
    /// <summary>
    /// Standardized outbound response transfer entity containing registration transaction telemetry data loops.
    /// </summary>
    public record RegisterResultDto(
        bool Success,
        string? Email,
        string[]? Errors,
        string Message);
}
