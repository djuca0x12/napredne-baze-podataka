namespace backend.Code;
public record RoomPriceStatsDto(
    RoomCategory Category,
    int RoomCount,
    decimal AveragePrice,
    decimal MinPrice,
    decimal MaxPrice
);