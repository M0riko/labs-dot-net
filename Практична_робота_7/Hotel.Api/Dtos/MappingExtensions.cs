using Hotel.DAL.Entities;

namespace Hotel.Api.Dtos;

public static class MappingExtensions
{
    public static RoomTypeDto ToDto(this RoomType roomType) =>
        new(roomType.Id, roomType.Name, roomType.Description);

    public static RoomDto ToDto(this Room room) =>
        new(room.Id, room.RoomTypeId, room.Number, room.Floor, room.PricePerNight, room.Capacity);
}
