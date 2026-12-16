using Hotel.Api.Auth;
using Hotel.Api.Dtos;
using Hotel.Api.Errors;
using Hotel.DAL.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class MeController : ControllerBase
{
    private readonly AppDbContext _db;

    public MeController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/me
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MeDto>> Get(CancellationToken ct)
    {
        var userId = User.GetUserId();
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("Користувач", userId);
        var guest = await _db.Guests.FirstOrDefaultAsync(g => g.UserId == userId, ct);

        return new MeDto(user.Id, user.Email, user.Role.Name, guest?.Id, guest?.FullName);
    }
}
