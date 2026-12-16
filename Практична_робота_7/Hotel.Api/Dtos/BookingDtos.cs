using System.ComponentModel.DataAnnotations;
using Hotel.DAL.Entities;

namespace Hotel.Api.Dtos;

public record BookingListItemDto(
    int Id,
    string GuestName,
    DateOnly CheckIn,
    DateOnly CheckOut,
    int Nights,
    int RoomsCount,
    decimal TotalAmount,
    BookingStatus Status);

public record BookingRoomDto(
    int Id,
    int RoomId,
    string RoomNumber,
    string RoomTypeName,
    int GuestsCount,
    decimal PricePerNight);

public record BookingDetailsDto(
    int Id,
    int GuestId,
    string GuestName,
    DateOnly CheckIn,
    DateOnly CheckOut,
    int Nights,
    DateTime CreatedAt,
    BookingStatus Status,
    decimal TotalAmount,
    List<BookingRoomDto> Rooms);

public class BookingQuery : PageQuery
{
    public BookingStatus? Status { get; set; }
    public int? GuestId { get; set; }
    public bool Desc { get; set; } = true;
}

public record CreateBookingDto(
    [Range(1, int.MaxValue)] int? GuestId,
    DateOnly CheckIn,
    DateOnly CheckOut) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckOut <= CheckIn)
        {
            yield return new ValidationResult(
                "Дата виїзду має бути пізніше за дату заїзду",
                [nameof(CheckOut)]);
        }
    }
}

public record AddBookingRoomDto(
    [Range(1, int.MaxValue)] int RoomId,
    [Range(1, 10)] int GuestsCount);

public record UpdateBookingRoomDto(
    [Range(1, 10)] int GuestsCount);
