namespace backend.Code;

public record RoomStatusCountsDto(
    int Available,
    int Reserved,
    int Occupied
);