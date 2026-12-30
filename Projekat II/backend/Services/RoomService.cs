using MongoDB.Driver;
using backend.Code;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace backend.Services;

public class RoomService
{
    private readonly IMongoCollection<Room> _rooms;

    public RoomService(IMongoDatabase database)
    {
        _rooms = database.GetCollection<Room>("Rooms");
    }

    // Kreiranje sobe.
    // Potencijalno dodati proveru kapaciteta i sprata.
    public async Task<Room> CreateRoomAsync(Room room, CancellationToken cancellationToken = default)
    {
        // Osiguravamo da MongoDB generise novi ObjectId pri upisu
        room.Id = null;

        // Cena sobe mora biti pozitivan broj.
        if(room.PricePerDay <= 0)
            throw new ArgumentOutOfRangeException(nameof(room.PricePerDay), // za koji atribut je vezana greska
                                                  room.PricePerDay, // prisigla vrednost atributa
                                                  "Cena po danu mora biti veca od 0."); // poruka/objasnjenje greske
        // Trenutni status sobe mora biti definisana enum vrednost.
        if (!Enum.IsDefined(room.Status))
            throw new ArgumentOutOfRangeException(
                nameof(room.Status),
                room.Status,
                "Nepostojeci status sobe.");

        // Kategorija sobe mora biti definisana enum vrednost.
        if (!Enum.IsDefined(room.Category))
            throw new ArgumentOutOfRangeException(
                nameof(room.Category),
                room.Category,
                "Nepostojeca kategorija sobe.");

        // Ne mozemo da imamo 2 sobe sa istim brojem.
        var existingRoom = await _rooms
            .Find(r => r.RoomNumber == room.RoomNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingRoom is not null)
            throw new InvalidOperationException($"Soba sa brojem {room.RoomNumber} vec postoji.");

        await _rooms.InsertOneAsync(room, cancellationToken: cancellationToken);

        return room;
    }

    // Vracanje sobe po broju.
    public async Task<Room?> GetRoomByNumberAsync(int roomNumber, CancellationToken cancellationToken = default)
    {
        // Broj sobe mora da bude pozitivan broj.
        if (roomNumber <= 0)
                    throw new ArgumentOutOfRangeException(nameof(roomNumber),
                                                        roomNumber,
                                                        "Broj sobe mora biti veci od 0.");

        return await _rooms
            .Find(r => r.RoomNumber == roomNumber)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Brisanje sobe po broju.
    public async Task<bool> DeleteRoomByNumberAsync(int roomNumber, CancellationToken cancellationToken = default)
    {
        // Broj sobe mora da bude pozitivan broj.
        if (roomNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(roomNumber),
                                                  roomNumber,
                                                  "Broj sobe mora biti veci od 0.");

        // Proveravamo da li soba postoji
        var existingRoom = await _rooms
            .Find(r => r.RoomNumber == roomNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingRoom is null)
            return false;

        // Zauzeta soba ne moze da se obrise.
        if (existingRoom.Status == RoomStatus.Occupied)
            throw new InvalidOperationException($"Soba sa brojem {roomNumber} je trenutno zauzeta i ne moze biti obrisana.");

        var result = await _rooms.DeleteOneAsync(r => r.Id == existingRoom.Id, cancellationToken: cancellationToken);

        return result.DeletedCount > 0;
    }

    // Azuriranje sobe po broju.
    public async Task<Room> UpdateRoomAsync(int roomNumber, Room updatedRoom, CancellationToken cancellationToken = default)
    {
        if (roomNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(roomNumber),
                                                roomNumber,
                                                "Broj sobe mora biti veci od 0.");

        if (updatedRoom.PricePerDay <= 0)
            throw new ArgumentOutOfRangeException(nameof(updatedRoom.PricePerDay),
                                                updatedRoom.PricePerDay,
                                                "Cena po danu mora biti veca od 0.");

        if (!Enum.IsDefined(updatedRoom.Status))
            throw new ArgumentOutOfRangeException(nameof(updatedRoom.Status),
                                                updatedRoom.Status,
                                                "Nepostojeci status sobe.");

        if (!Enum.IsDefined(updatedRoom.Category))
            throw new ArgumentOutOfRangeException(nameof(updatedRoom.Category),
                                                updatedRoom.Category,
                                                "Nepostojeca kategorija sobe.");

        // Proveravamo da li soba postoji
        var existingRoom = await _rooms
            .Find(r => r.RoomNumber == roomNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingRoom is null)
            throw new KeyNotFoundException($"Soba sa brojem {roomNumber} nije pronadjena.");

        // Ako se menja broj sobe, proveravamo da novi broj vec ne koristi druga soba.
        if (updatedRoom.RoomNumber != roomNumber)
        {
            if (updatedRoom.RoomNumber <= 0)
                throw new ArgumentOutOfRangeException(nameof(updatedRoom.RoomNumber),
                                                    updatedRoom.RoomNumber,
                                                    "Novi broj sobe mora biti veci od 0.");

            var duplicateRoom = await _rooms
                .Find(r => r.RoomNumber == updatedRoom.RoomNumber && r.Id != existingRoom.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (duplicateRoom is not null)
                throw new InvalidOperationException($"Soba sa brojem {updatedRoom.RoomNumber} vec postoji.");
        }

        // Navodimo koji atributi se azuriraju
        var update = Builders<Room>.Update
            .Set(r => r.RoomNumber, updatedRoom.RoomNumber)
            .Set(r => r.Capacity, updatedRoom.Capacity)
            .Set(r => r.Category, updatedRoom.Category)
            .Set(r => r.PricePerDay, updatedRoom.PricePerDay)
            .Set(r => r.Status, updatedRoom.Status)
            .Set(r => r.Floor, updatedRoom.Floor)
            .Set(r => r.Description, updatedRoom.Description)
            .Set(r => r.BedCount, updatedRoom.BedCount)
            .Set(r => r.HasKitchen, updatedRoom.HasKitchen)
            .Set(r => r.HasTerrace, updatedRoom.HasTerrace);

        // Govorimo MongoDB-u da nam vrati novu (azuriranu)
        // verziju dokumenta.
        var options = new FindOneAndUpdateOptions<Room>
        {
            ReturnDocument = ReturnDocument.After
        };

        // Primenjuje update i vraca azurirani zapis.
        // Da ne bi smo dva puta pristupali bazi.
        var updated = await _rooms.FindOneAndUpdateAsync(
            r => r.Id == existingRoom.Id,
            update,
            options,
            cancellationToken);

        return updated ?? throw new KeyNotFoundException($"Soba sa brojem {roomNumber} nije pronadjena.");
    }

    // Citanje svih soba:
    public async Task<List<Room>> GetAllRoomsAsync(CancellationToken cancellationToken = default)
    {
        return await _rooms
            .Find(FilterDefinition<Room>.Empty) // Potreban nam je da bi smo mogli da nadovezemo Find.
                                                // Zbog toga je koristimo sa praznim filterom.
            .Sort(Builders<Room>.Sort.Ascending(r => r.RoomNumber))
            .ToListAsync(cancellationToken);
    }

    // Citanje svih trenutno slobodnih soba:
    public async Task<List<Room>> GetAllAvailableRoomsAsync(CancellationToken cancellationToken = default)
    {
        return await _rooms
            .Find(r => r.Status == RoomStatus.Available)
            .Sort(Builders<Room>.Sort.Ascending(r => r.RoomNumber))
            .ToListAsync(cancellationToken);
    }

    // Agregacija: broj soba po statusu.
    public async Task<RoomStatusCountsDto> GetStatusCountsAsync(CancellationToken cancellationToken = default)
    {
        var grouped = await _rooms
            .Aggregate() // Agregacioni upit koji se direktno izvrasava u bazi,
                        // bez povalcenja celog dokumenta u memoriju.
            .Group(r => r.Status, g => new
            {
                Status = g.Key,
                Count = g.Count()
            })
            .ToListAsync(cancellationToken);

        // Izvrsavamo upit i ucitavamo u memoriju.
        var counts = grouped.ToDictionary(x => x.Status, x => x.Count);

        // Formiranje odgovora.
        return new RoomStatusCountsDto(
            Available: counts.GetValueOrDefault(RoomStatus.Available, 0),
            Reserved: counts.GetValueOrDefault(RoomStatus.Reserved, 0),
            Occupied: counts.GetValueOrDefault(RoomStatus.Occupied, 0)
        );
    }

    // Agregacija: prosecna, minimalna i maksimalna cena po kategoriji.
    public async Task<List<RoomPriceStatsDto>> GetPriceStatsByCategoryAsync(CancellationToken cancellationToken = default)
    {
        var pipeline = new[]
        {
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", "$category" }, // grupisemo sobe po kategoriji
                { "RoomCount", new BsonDocument("$sum", 1) }, // brojac soba po kategoriji
                { "AveragePrice", new BsonDocument("$avg", "$pricePerDay") }, // Prosecna vrednost cene
                { "MinPrice", new BsonDocument("$min", "$pricePerDay") }, // Min vrednost cene
                { "MaxPrice", new BsonDocument("$max", "$pricePerDay") } // Max vrednost cene
            }),
            new BsonDocument("$sort", new BsonDocument("_id", 1)) // Soritranje po kategoriji
        };

        // Izvrsavanje agergacije.
        var rawResults = await _rooms
            .Aggregate<BsonDocument>(pipeline, cancellationToken: cancellationToken)
            .ToListAsync(cancellationToken);

        var stats = new List<RoomPriceStatsDto>(rawResults.Count);

        foreach (var doc in rawResults)
        {
            RoomCategory category = default;
            if (doc.TryGetValue("_id", out var idValue))
            {
                if (idValue.IsInt32) // Ajde vrednost int kastujemo u vrednost enumeracije
                    category = (RoomCategory)idValue.AsInt32;
                // Ako se radi o string-u, pokusavamo da parsujemo 
                // na vrednost enumeracije
                else if (idValue.IsString && Enum.TryParse<RoomCategory>(idValue.AsString, ignoreCase: true, out var parsed))
                    category = parsed;
            }

            // Izvlacimo podatke o broju soba po kategoriji
            int roomCount = doc.GetValue("RoomCount", 0).ToInt32();

            // Pomocna lokalna f-ja koja ce da kastuje
            // razlicite numericke formate u decimal
            decimal ReadPrice(string fieldName)
            {
                if (!doc.TryGetValue(fieldName, out var value) || value.IsBsonNull)
                    return 0m;

                return value.BsonType switch
                {
                    BsonType.Decimal128 => Decimal128.ToDecimal(value.AsDecimal128),
                    BsonType.Double => Convert.ToDecimal(value.AsDouble),
                    BsonType.Int32 => value.AsInt32,
                    BsonType.Int64 => value.AsInt64,
                    _ => 0m
                };
            }

            // Formiranje odovora
            stats.Add(new RoomPriceStatsDto(
                Category: category,
                RoomCount: roomCount,
                AveragePrice: ReadPrice("AveragePrice"),
                MinPrice: ReadPrice("MinPrice"),
                MaxPrice: ReadPrice("MaxPrice")
            ));
        }

        return stats;
    }
}

