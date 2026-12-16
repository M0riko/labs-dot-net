using Hotel.Api.Auth;
using Hotel.Api.Dtos;
using Hotel.Api.Extensions;
using Hotel.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/guests")]
[Authorize(Policy = Policies.StaffOnly)]
public class GuestsController : ControllerBase
{
    private readonly AppDbContext _db;

    public GuestsController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/guests?page=1
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<GuestListItemDto>>> GetAll(
        [FromQuery] PageQuery query,
        CancellationToken ct)
    {
        return await _db.Guests
            .OrderBy(g => g.FullName).ThenBy(g => g.Id)
            .Select(g => new GuestListItemDto(
                g.Id,
                g.FullName,
                g.Phone,
                g.User != null ? g.User.Email : null,
                g.Bookings.Count))
            .ToPagedResultAsync(query, ct);
    }
}
