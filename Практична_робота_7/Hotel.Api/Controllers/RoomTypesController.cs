using Hotel.Api.Auth;
using Hotel.Api.Dtos;
using Hotel.Api.Errors;
using Hotel.DAL.Data;
using Hotel.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/room-types")]
[Authorize(Policy = Policies.AdminOnly)]
public class RoomTypesController : ControllerBase
{
    private readonly AppDbContext _db;

    public RoomTypesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/room-types
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RoomTypeDto>>> GetAll(CancellationToken ct)
    {
        return await _db.RoomTypes
            .OrderBy(rt => rt.Name)
            .Select(rt => rt.ToDto())
            .ToListAsync(ct);
    }

    // GET /api/room-types/5
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomTypeDto>> GetById(int id, CancellationToken ct)
    {
        var roomType = await _db.RoomTypes.FindAsync([id], ct)
            ?? throw new NotFoundException("Тип номера", id);
        return roomType.ToDto();
    }

    // GET /api/room-types/5/rooms
    [HttpGet("{id:int}/rooms")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<RoomDto>>> GetRooms(int id, CancellationToken ct)
    {
        if (!await _db.RoomTypes.AnyAsync(rt => rt.Id == id, ct))
        {
            throw new NotFoundException("Тип номера", id);
        }

        return await _db.Rooms
            .Where(r => r.RoomTypeId == id)
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.Number)
            .Select(r => r.ToDto())
            .ToListAsync(ct);
    }

    // POST /api/room-types
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomTypeDto>> Create(SaveRoomTypeDto dto, CancellationToken ct)
    {
        if (await _db.RoomTypes.AnyAsync(rt => rt.Name == dto.Name, ct))
        {
            throw new ConflictException($"Тип номера '{dto.Name}' уже існує");
        }

        var roomType = new RoomType
        {
            Name = dto.Name,
            Description = dto.Description
        };

        _db.RoomTypes.Add(roomType);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = roomType.Id }, roomType.ToDto());
    }

    // PUT /api/room-types/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveRoomTypeDto dto, CancellationToken ct)
    {
        var roomType = await _db.RoomTypes.FindAsync([id], ct)
            ?? throw new NotFoundException("Тип номера", id);

        if (await _db.RoomTypes.AnyAsync(rt => rt.Name == dto.Name && rt.Id != id, ct))
        {
            throw new ConflictException($"Тип номера '{dto.Name}' уже існує");
        }

        roomType.Name = dto.Name;
        roomType.Description = dto.Description;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/room-types/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var roomType = await _db.RoomTypes.FindAsync([id], ct)
            ?? throw new NotFoundException("Тип номера", id);

        if (await _db.Rooms.AnyAsync(r => r.RoomTypeId == id, ct))
        {
            throw new ConflictException($"Тип номера з id {id} не можна видалити, оскільки до нього прив'язані номери");
        }

        _db.RoomTypes.Remove(roomType);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}
