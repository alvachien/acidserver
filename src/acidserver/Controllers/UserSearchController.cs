using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using IdentityServerAspNetIdentity.Data;

namespace IdentityServerAspNetIdentity.Controllers;

/// <summary>
/// Minimal read-only user directory for sibling apps' user-invitation flows (habit
/// sharing). Protected by the bearer scheme this server issues for the
/// <c>api.knowledgebuilder</c> audience — the learning apps' existing access tokens
/// authorize it directly. Returns at most 10 <c>{ userId, userName }</c> matches for a
/// username substring; <c>userId</c> is the value other APIs see as the <c>sub</c>
/// claim, and <c>userName</c> is the same string this server already publishes as the
/// token's <c>name</c> claim — no email or further PII is ever serialized.
/// </summary>
[ApiController]
[Route("api/users")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class UserSearchController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public UserSearchController(ApplicationDbContext db)
    {
        _db = db;
    }

    /// <summary>Search hit: claim id + display name (= UserName).</summary>
    public sealed record UserSearchHit(string UserId, string UserName);

    // GET: api/users/search?q=<2..50 chars>
    [HttpGet("search")]
    public async Task<ActionResult<List<UserSearchHit>>> Search([FromQuery] string? q, CancellationToken cancellationToken)
    {
        var term = (q ?? string.Empty).Trim();
        if (term.Length is < 2 or > 50)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Bad Request",
                Detail = "q must be between 2 and 50 characters (trimmed).",
                Status = StatusCodes.Status400BadRequest,
            });
        }

        var lower = term.ToLowerInvariant();
        var hits = await _db.Users
            .Where(u => u.UserName != null && u.UserName.ToLower().Contains(lower))
            .OrderBy(u => u.UserName)
            .Take(10)
            .Select(u => new UserSearchHit(u.Id, u.UserName!))
            .ToListAsync(cancellationToken);

        return hits;
    }
}
