namespace AxiForge.Infrastructure.Options;

public sealed class SubmissionQueueOptions
{
    public bool Enabled { get; set; } = true;
    public int PollMilliseconds { get; set; } = 1000;
    public int JobTimeoutSeconds { get; set; } = 180;
    public int LeaseSeconds { get; set; } = 240;
    public int MaxAttempts { get; set; } = 3;
}
