namespace Hotel.Api.Dtos;

public record GuestListItemDto(
    int Id,
    string FullName,
    string Phone,
    string? Email,
    int BookingsCount);
