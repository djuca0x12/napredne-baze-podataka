using MongoDB.Driver;

namespace backend.Services;

public class RoomService
{
    private readonly IMongoCollection<Room> _rooms;

    public RoomService(IMongoDatabase database)
    {
        _rooms = database.GetCollection<Room>("Rooms");
    }

    public async Task<Room> CreateRoomAsync(Room room, CancellationToken cancellationToken = default)
    {
        // Osiguravamo da MongoDB generise novi ObjectId pri upisu
        room.Id = null;

        if (string.IsNullOrWhiteSpace(room.Status))
            room.Status = "available";

        var existingRoom = await _rooms
            .Find(r => r.RoomNumber == room.RoomNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingRoom is not null)
            throw new InvalidOperationException($"Soba sa brojem {room.RoomNumber} vec postoji.");

        await _rooms.InsertOneAsync(room, cancellationToken: cancellationToken);
        return room;
    }

    public async Task<Room?> GetRoomByNumberAsync(int roomNumber, CancellationToken cancellationToken = default)
    {
        return await _rooms
            .Find(r => r.RoomNumber == roomNumber)
            .FirstOrDefaultAsync(cancellationToken);
    }
}

