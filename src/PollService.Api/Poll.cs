namespace PollService.Api;
public class Poll
{
    public Guid Id { get; set; }

    // Short shareable code, e.g. "7fGh2" -> used in the URL /poll/7fGh2
    public string Code { get; set; } = default!;

    public string Question { get; set; } = default!;
    public string[] Options { get; set; } = Array.Empty<string>();
    public bool IsClosed { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
