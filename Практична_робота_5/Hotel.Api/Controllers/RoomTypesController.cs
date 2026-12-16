using Hotel.Api.Dtos;
using Hotel.DAL.Data;
using Hotel.DAL.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/room-types")]
public class RoomTypesController : ControllerBase
{
    private readonly AppDbContext _db;

    public RoomTypesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/room-types
    [HttpGet]
    public async Task<ActionResult<List<RoomTypeDto>>> GetAll(CancellationToken ct)
    {
        return await _db.RoomTypes
            .OrderBy(rt => rt.Name)
            .Select(rt => rt.ToDto())
            .ToListAsync(ct);
    }

    // GET /api/room-types/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomTypeDto>> GetById(int id, CancellationToken ct)
    {
        var roomType = await _db.RoomTypes.FindAsync([id], ct);
        return roomType is null ? NotFound() : roomType.ToDto();
    }

    // GET /api/room-types/5/rooms
    [HttpGet("{id:int}/rooms")]
    public async Task<ActionResult<List<RoomDto>>> GetRooms(int id, CancellationToken ct)
    {
        if (!await _db.RoomTypes.AnyAsync(rt => rt.Id == id, ct))
        {
            return NotFound();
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
    public async Task<ActionResult<RoomTypeDto>> Create(SaveRoomTypeDto dto, CancellationToken ct)
    {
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
    public async Task<IActionResult> Update(int id, SaveRoomTypeDto dto, CancellationToken ct)
    {
        var roomType = await _db.RoomTypes.FindAsync([id], ct);
        if (roomType is null)
        {
            return NotFound();
        }

        roomType.Name = dto.Name;
        roomType.Description = dto.Description;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/room-types/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var roomType = await _db.RoomTypes.FindAsync([id], ct);
        if (roomType is null)
        {
            return NotFound();
        }

        _db.RoomTypes.Remove(roomType);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}
