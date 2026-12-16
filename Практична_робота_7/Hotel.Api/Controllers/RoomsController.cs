using Hotel.Api.Auth;
using Hotel.Api.Dtos;
using Hotel.Api.Errors;
using Hotel.Api.Extensions;
using Hotel.DAL.Data;
using Hotel.DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Api.Controllers;

[ApiController]
[Route("api/rooms")]
[Authorize(Policy = Policies.AdminOnly)]
public class RoomsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RoomsController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/rooms?roomTypeId=2&minCapacity=2&sortBy=pricePerNight&desc=false&page=1&pageSize=5
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<RoomListItemDto>>> GetAll(
        [FromQuery] RoomQuery query,
        CancellationToken ct)
    {
        IQueryable<Room> rooms = _db.Rooms;

        if (query.RoomTypeId is not null)
        {
            rooms = rooms.Where(r => r.RoomTypeId == query.RoomTypeId);
        }

        if (query.MinCapacity is not null)
        {
            rooms = rooms.Where(r => r.Capacity >= query.MinCapacity);
        }

        rooms = (query.SortBy, query.Desc) switch
        {
            ("pricePerNight", false) => rooms.OrderBy(r => r.PricePerNight).ThenBy(r => r.Id),
            ("pricePerNight", true) => rooms.OrderByDescending(r => r.PricePerNight).ThenBy(r => r.Id),
            ("floor", true) => rooms.OrderByDescending(r => r.Floor).ThenByDescending(r => r.Number).ThenBy(r => r.Id),
            (_, true) => rooms.OrderByDescending(r => r.Floor).ThenByDescending(r => r.Number).ThenBy(r => r.Id),
            _ => rooms.OrderBy(r => r.Floor).ThenBy(r => r.Number).ThenBy(r => r.Id),
        };

        return await rooms
            .Select(r => new RoomListItemDto(
                r.Id,
                r.Number,
                r.RoomType.Name,
                r.Floor,
                r.PricePerNight,
                r.Capacity))
            .ToPagedResultAsync(query, ct);
    }

    // GET /api/rooms/5
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var room = await _db.Rooms
            .Where(r => r.Id == id)
            .Select(r => new RoomDetailsDto(
                r.Id,
                r.RoomTypeId,
                r.RoomType.Name,
                r.Number,
                r.Floor,
                r.PricePerNight,
                r.Capacity))
            .FirstOrDefaultAsync(ct);

        return room ?? throw new NotFoundException("Номер", id);
    }

    // GET /api/rooms/by-number/204
    [HttpGet("by-number/{number}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoomDetailsDto>> GetByNumber(string number, CancellationToken ct)
    {
        var room = await _db.Rooms
            .Where(r => r.Number == number)
            .Select(r => new RoomDetailsDto(
                r.Id,
                r.RoomTypeId,
                r.RoomType.Name,
                r.Number,
                r.Floor,
                r.PricePerNight,
                r.Capacity))
            .FirstOrDefaultAsync(ct);

        return room ?? throw new NotFoundException("Номер", number);
    }

    // POST /api/rooms
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoomDto>> Create(SaveRoomDto dto, CancellationToken ct)
    {
        if (!await _db.RoomTypes.AnyAsync(rt => rt.Id == dto.RoomTypeId, ct))
        {
            throw new NotFoundException("Тип номера", dto.RoomTypeId);
        }

        if (await _db.Rooms.AnyAsync(r => r.Number == dto.Number, ct))
        {
            throw new ConflictException($"Номер кімнати '{dto.Number}' уже існує");
        }

        var room = new Room
        {
            RoomTypeId = dto.RoomTypeId,
            Number = dto.Number,
            Floor = dto.Floor,
            PricePerNight = dto.PricePerNight,
            Capacity = dto.Capacity
        };

        _db.Rooms.Add(room);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room.ToDto());
    }

    // PUT /api/rooms/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, SaveRoomDto dto, CancellationToken ct)
    {
        var room = await _db.Rooms.FindAsync([id], ct)
            ?? throw new NotFoundException("Номер", id);

        if (!await _db.RoomTypes.AnyAsync(rt => rt.Id == dto.RoomTypeId, ct))
        {
            throw new NotFoundException("Тип номера", dto.RoomTypeId);
        }

        if (await _db.Rooms.AnyAsync(r => r.Number == dto.Number && r.Id != id, ct))
        {
            throw new ConflictException($"Номер кімнати '{dto.Number}' уже зайнятий іншим номером");
        }

        room.RoomTypeId = dto.RoomTypeId;
        room.Number = dto.Number;
        room.Floor = dto.Floor;
        room.PricePerNight = dto.PricePerNight;
        room.Capacity = dto.Capacity;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/rooms/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var room = await _db.Rooms.FindAsync([id], ct)
            ?? throw new NotFoundException("Номер", id);

        _db.Rooms.Remove(room);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}
