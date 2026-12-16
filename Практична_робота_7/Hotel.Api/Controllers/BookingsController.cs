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
[Route("api/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;

    public BookingsController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/bookings?status=Booked&guestId=1&page=1
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<BookingListItemDto>>> GetAll(
        [FromQuery] BookingQuery query,
        CancellationToken ct)
    {
        var ownGuestId = await GetOwnGuestIdAsync(ct);
        return await QueryBookingsAsync(query, ownGuestId ?? query.GuestId, ct);
    }

    // GET /api/me/bookings
    [HttpGet("/api/me/bookings")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<BookingListItemDto>>> GetMine(
        [FromQuery] BookingQuery query,
        CancellationToken ct)
    {
        var guestId = await FindCurrentGuestIdAsync(ct);
        if (guestId is null)
        {
            return new PagedResult<BookingListItemDto>([], query.Page, query.PageSize, 0);
        }

        return await QueryBookingsAsync(query, guestId, ct);
    }

    // GET /api/guests/2/bookings
    [HttpGet("/api/guests/{guestId:int}/bookings")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<BookingListItemDto>>> GetByGuest(
        int guestId,
        [FromQuery] BookingQuery query,
        CancellationToken ct)
    {
        if (!await _db.Guests.AnyAsync(g => g.Id == guestId, ct))
        {
            throw new NotFoundException("Гість", guestId);
        }

        return await QueryBookingsAsync(query, guestId, ct);
    }

    // GET /api/bookings/5
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDetailsDto>> GetById(int id, CancellationToken ct)
    {
        var booking = await LoadDetailsAsync(id, ct)
            ?? throw new NotFoundException("Бронювання", id);
        await EnsureOwnerAsync(booking.GuestId, ct);
        return booking;
    }

    // POST /api/bookings
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookingDetailsDto>> Create(CreateBookingDto dto, CancellationToken ct)
    {
        var guestId = await GetOwnGuestIdAsync(ct) ?? dto.GuestId;
        if (guestId is null)
        {
            ModelState.AddModelError(nameof(dto.GuestId), "Вкажіть гостя");
            return ValidationProblem();
        }

        if (!await _db.Guests.AnyAsync(g => g.Id == guestId, ct))
        {
            throw new NotFoundException("Гість", guestId);
        }

        var booking = new Booking
        {
            GuestId = guestId.Value,
            CheckIn = dto.CheckIn,
            CheckOut = dto.CheckOut,
            CreatedAt = DateTime.UtcNow,
            Status = BookingStatus.Booked,
        };

        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, await LoadDetailsAsync(booking.Id, ct));
    }

    // POST /api/bookings/5/rooms
    [HttpPost("{id:int}/rooms")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookingRoomDto>> AddRoom(
        int id,
        AddBookingRoomDto dto,
        CancellationToken ct)
    {
        var booking = await FindBookingAsync(id, ct);
        EnsureRoomsEditable(booking);

        var room = await _db.Rooms
            .Include(r => r.RoomType)
            .FirstOrDefaultAsync(r => r.Id == dto.RoomId, ct)
            ?? throw new NotFoundException("Номер", dto.RoomId);

        if (await _db.BookingRooms.AnyAsync(br => br.BookingId == booking.Id && br.RoomId == room.Id, ct))
        {
            throw new ConflictException($"Номер '{room.Number}' уже додано до бронювання {booking.Id}");
        }

        var line = new BookingRoom
        {
            BookingId = booking.Id,
            RoomId = room.Id,
            GuestsCount = dto.GuestsCount,
            PricePerNight = room.PricePerNight,
        };

        _db.BookingRooms.Add(line);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = booking.Id },
            new BookingRoomDto(line.Id, room.Id, room.Number, room.RoomType.Name, line.GuestsCount, line.PricePerNight));
    }

    // PUT /api/bookings/5/rooms/12
    [HttpPut("{id:int}/rooms/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateRoom(
        int id,
        int lineId,
        UpdateBookingRoomDto dto,
        CancellationToken ct)
    {
        var booking = await FindBookingAsync(id, ct);
        EnsureRoomsEditable(booking);

        var line = await FindRoomLineAsync(booking.Id, lineId, ct);
        line.GuestsCount = dto.GuestsCount;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE /api/bookings/5/rooms/12
    [HttpDelete("{id:int}/rooms/{lineId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoveRoom(int id, int lineId, CancellationToken ct)
    {
        var booking = await FindBookingAsync(id, ct);
        EnsureRoomsEditable(booking);

        var line = await FindRoomLineAsync(booking.Id, lineId, ct);
        _db.BookingRooms.Remove(line);

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // POST /api/bookings/5/check-in — Booked → CheckedIn (Staff+)
    [HttpPost("{id:int}/check-in")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> CheckIn(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, [BookingStatus.Booked], BookingStatus.CheckedIn, ct);

    // POST /api/bookings/5/check-out — CheckedIn → CheckedOut (Staff+)
    [HttpPost("{id:int}/check-out")]
    [Authorize(Policy = Policies.StaffOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> CheckOut(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, [BookingStatus.CheckedIn], BookingStatus.CheckedOut, ct);

    // POST /api/bookings/5/cancel — Booked → Cancelled (owner or Staff+)
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        ChangeStatusAsync(id, [BookingStatus.Booked], BookingStatus.Cancelled, ct);

    // ---- Допоміжні методи ----

    private async Task<PagedResult<BookingListItemDto>> QueryBookingsAsync(
        BookingQuery query,
        int? guestId,
        CancellationToken ct)
    {
        IQueryable<Booking> bookings = _db.Bookings;

        if (query.Status is not null)
        {
            bookings = bookings.Where(b => b.Status == query.Status);
        }

        if (guestId is not null)
        {
            bookings = bookings.Where(b => b.GuestId == guestId);
        }

        bookings = query.Desc
            ? bookings.OrderByDescending(b => b.CheckIn).ThenByDescending(b => b.Id)
            : bookings.OrderBy(b => b.CheckIn).ThenBy(b => b.Id);

        var rawPage = await bookings
            .Select(b => new
            {
                b.Id,
                GuestName = b.Guest.FullName,
                b.CheckIn,
                b.CheckOut,
                RoomsCount = b.Rooms.Count,
                NightlySum = b.Rooms.Sum(r => r.PricePerNight),
                b.Status
            })
            .ToPagedResultAsync(query, ct);

        var items = rawPage.Items.Select(b =>
        {
            int nights = b.CheckOut.DayNumber - b.CheckIn.DayNumber;
            return new BookingListItemDto(
                b.Id,
                b.GuestName,
                b.CheckIn,
                b.CheckOut,
                nights,
                b.RoomsCount,
                b.NightlySum * nights,
                b.Status);
        }).ToList();

        return new PagedResult<BookingListItemDto>(items, rawPage.Page, rawPage.PageSize, rawPage.TotalCount);
    }

    private async Task<int?> FindCurrentGuestIdAsync(CancellationToken ct)
    {
        var userId = User.GetUserId();
        return await _db.Guests
            .Where(g => g.UserId == userId)
            .Select(g => (int?)g.Id)
            .FirstOrDefaultAsync(ct);
    }

    private async Task<int?> GetOwnGuestIdAsync(CancellationToken ct)
    {
        if (User.IsStaff())
        {
            return null;
        }

        return await FindCurrentGuestIdAsync(ct)
            ?? throw new ForbiddenException("Обліковий запис не має профілю гостя");
    }

    private async Task EnsureOwnerAsync(int guestId, CancellationToken ct)
    {
        var ownGuestId = await GetOwnGuestIdAsync(ct);
        if (ownGuestId is not null && ownGuestId != guestId)
        {
            throw new ForbiddenException("Бронювання належить іншому гостю");
        }
    }

    private async Task<BookingDetailsDto?> LoadDetailsAsync(int id, CancellationToken ct)
    {
        var raw = await _db.Bookings
            .Where(b => b.Id == id)
            .Select(b => new
            {
                b.Id,
                b.GuestId,
                GuestName = b.Guest.FullName,
                b.CheckIn,
                b.CheckOut,
                b.CreatedAt,
                b.Status,
                Rooms = b.Rooms
                    .OrderBy(br => br.Id)
                    .Select(br => new BookingRoomDto(
                        br.Id,
                        br.RoomId,
                        br.Room.Number,
                        br.Room.RoomType.Name,
                        br.GuestsCount,
                        br.PricePerNight))
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (raw is null)
        {
            return null;
        }

        int nights = raw.CheckOut.DayNumber - raw.CheckIn.DayNumber;
        decimal totalAmount = raw.Rooms.Sum(r => r.PricePerNight) * nights;

        return new BookingDetailsDto(
            raw.Id,
            raw.GuestId,
            raw.GuestName,
            raw.CheckIn,
            raw.CheckOut,
            nights,
            raw.CreatedAt,
            raw.Status,
            totalAmount,
            raw.Rooms);
    }

    private async Task<Booking> FindBookingAsync(int id, CancellationToken ct)
    {
        var booking = await _db.Bookings.FindAsync([id], ct)
            ?? throw new NotFoundException("Бронювання", id);
        await EnsureOwnerAsync(booking.GuestId, ct);
        return booking;
    }

    private async Task<BookingRoom> FindRoomLineAsync(int bookingId, int lineId, CancellationToken ct)
    {
        return await _db.BookingRooms.FirstOrDefaultAsync(
                br => br.Id == lineId && br.BookingId == bookingId, ct)
            ?? throw new NotFoundException("Позиція бронювання", lineId);
    }

    private static void EnsureRoomsEditable(Booking booking)
    {
        if (booking.Status != BookingStatus.Booked)
        {
            throw new ConflictException(
                $"Номери можна змінювати лише в бронюванні зі статусом Booked, поточний статус — {booking.Status}");
        }
    }

    private async Task<IActionResult> ChangeStatusAsync(
        int id, BookingStatus[] allowedFrom, BookingStatus to, CancellationToken ct)
    {
        var booking = await FindBookingAsync(id, ct);
        if (!allowedFrom.Contains(booking.Status))
        {
            throw new ConflictException($"Перехід {booking.Status} → {to} недопустимий");
        }

        booking.Status = to;
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
