using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts.Dtos;

namespace PollService.Api.Controllers;

[ApiController]
[Route("polls")]
public class PollsController(PollDbContext db) : ControllerBase
{
    // POST /polls - create a new poll
    [HttpPost]
    public async Task<IActionResult> Create(CreatePollRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            return BadRequest("Question is required.");

        if (request.Options is null || request.Options.Count < 2 || request.Options.Count > 6)
            return BadRequest("A poll needs between 2 and 6 options.");

        var poll = new Poll
        {
            Id = Guid.NewGuid(),
            Code = ShortCodeGenerator.Generate(),
            Question = request.Question.Trim(),
            Options = request.Options.Select(o => o.Trim()).ToArray(),
            IsClosed = false,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = request.ExpiresAt
        };

        db.Polls.Add(poll);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { code = poll.Code }, ToResponse(poll));
    }

    // GET /polls/{code} - fetch a poll (used by the voting page and results page)
    [HttpGet("{code}")]
    public async Task<IActionResult> Get(string code)
    {
        var poll = await db.Polls.FirstOrDefaultAsync(p => p.Code == code);
        return poll is null ? NotFound() : Ok(ToResponse(poll));
    }

    // GET /polls/{code}/status - lightweight endpoint for OTHER SERVICES to call.
    // This is the service-to-service contract: Vote service calls this before
    // accepting a vote, instead of duplicating poll validation logic.
    [HttpGet("{code}/status")]
    public async Task<IActionResult> GetStatus(string code)
    {
        var poll = await db.Polls.FirstOrDefaultAsync(p => p.Code == code);

        if (poll is null)
            return Ok(new PollStatusResponse(Exists: false, IsOpen: false, OptionCount: 0));

        var isExpired = poll.ExpiresAt is not null && poll.ExpiresAt < DateTime.UtcNow;
        var isOpen = !poll.IsClosed && !isExpired;

        return Ok(new PollStatusResponse(Exists: true, IsOpen: isOpen, OptionCount: poll.Options.Length));
    }

    // POST /polls/{code}/close - creator stops accepting new votes
    [HttpPost("{code}/close")]
    public async Task<IActionResult> Close(string code)
    {
        var poll = await db.Polls.FirstOrDefaultAsync(p => p.Code == code);
        if (poll is null) return NotFound();

        poll.IsClosed = true;
        await db.SaveChangesAsync();

        return Ok(ToResponse(poll));
    }

    private static PollResponse ToResponse(Poll poll) => new(
        poll.Code,
        poll.Question,
        poll.Options.ToList(),
        poll.IsClosed,
        poll.CreatedAt,
        poll.ExpiresAt);
}
