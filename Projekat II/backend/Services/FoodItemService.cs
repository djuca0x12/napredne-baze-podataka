using backend.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace backend.Services;

public class FoodItemService
{
    private readonly IMongoCollection<FoodItem> _foodItems;

    public FoodItemService(IMongoDatabase database)
    {
        _foodItems = database.GetCollection<FoodItem>("FoodItems");
        EnsureIndexes();
    }

    private void EnsureIndexes()
    {
        // Definisu jedinstvenost po imenu.
        var indexKeys = Builders<FoodItem>.IndexKeys.Ascending(f => f.Name);
        var options = new CreateIndexOptions { Unique = true };
        _foodItems.Indexes.CreateOne(new CreateIndexModel<FoodItem>(indexKeys, options));
    }

    // Vracanje zvih proizvoda.
    public async Task<List<FoodItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _foodItems
            .Find(_ => true) // bez konkretnog filtera, da bi smo mogli
                             // da koristimo Sort
            .SortBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }

    // Vracanje svih aktivnih proizvoda.
    public async Task<List<FoodItem>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _foodItems
            .Find(f => f.IsActive)
            .SortBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }


    // Vracanje proizvoda po id-u.
    public async Task<FoodItem?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Neispravan format ID-ja stavke.", nameof(id));

        return await _foodItems
            .Find(f => f.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Vracanje proizvoda po imenu.
    public async Task<FoodItem?> GetByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Naziv stavke je obavezan.", nameof(name));

        var normalized = NormalizeName(name);

        return await _foodItems
            .Find(f => f.Name == normalized)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Kreiranje proizvoda.
    public async Task<FoodItem> CreateAsync(FoodItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        item.Id = null; // Da bi baza kreirala id.

        // Sredjivanje imena i opisa proizvoda
        // (uklanjanje suvisnih zankova sa pocetka ili kraja)
        item.Name = NormalizeName(item.Name);
        item.Description = item.Description?.Trim() ?? string.Empty;
        item.MealTypes = NormalizeMealTypes(item.MealTypes);

        // Validacije pre upisa.
        ValidateFoodItem(item);

        // Proveravamo da li proizvod mozda vec postoji.
        var existing = await GetByNameAsync(item.Name, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException($"Stavka '{item.Name}' vec postoji.");

        try // radi sigurnosti.
        {
            await _foodItems.InsertOneAsync(item, cancellationToken: cancellationToken);
            return item;
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            throw new InvalidOperationException($"Stavka '{item.Name}' vec postoji.", ex);
        }
    }

    // Azuriranje podataka proizvoda.
    public async Task<FoodItem> UpdateAsync(string id, FoodItem updated, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(updated);

        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Neispravan format ID-ja stavke.", nameof(id));

        // Da li proizvod koji azuriramo postoji
        var existing = await _foodItems
            .Find(f => f.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
            throw new KeyNotFoundException($"Stavka sa ID-jem '{id}' nije pronadjena.");

        var normalizedName = NormalizeName(updated.Name);
        var normalizedDescription = updated.Description?.Trim() ?? string.Empty;
        var normalizedMealTypes = NormalizeMealTypes(updated.MealTypes);

        // Privremeni pogled za validaciju bez mutiranja ulaznog objekta
        // (sa normalized podacima)
        var candidate = new FoodItem
        {
            Name = normalizedName,
            Description = normalizedDescription,
            Category = updated.Category,
            PurchasePrice = updated.PurchasePrice,
            SellingPrice = updated.SellingPrice,
            PurchaseDate = updated.PurchaseDate,
            ExpirationDate = updated.ExpirationDate,
            StockStatus = updated.StockStatus,
            MealTypes = normalizedMealTypes,
            IsActive = updated.IsActive
        };

        ValidateFoodItem(candidate);

        // Proveravamo da li ce posle promene proizvod biti jedinstven
        var duplicate = await _foodItems
            .Find(f => f.Id != id && f.Name == normalizedName)
            .FirstOrDefaultAsync(cancellationToken);

        if (duplicate is not null)
            throw new InvalidOperationException($"Stavka '{normalizedName}' vec postoji.");

        var update = Builders<FoodItem>.Update
            .Set(f => f.Name, normalizedName)
            .Set(f => f.Description, normalizedDescription)
            .Set(f => f.Category, updated.Category)
            .Set(f => f.PurchasePrice, updated.PurchasePrice)
            .Set(f => f.SellingPrice, updated.SellingPrice)
            .Set(f => f.PurchaseDate, updated.PurchaseDate)
            .Set(f => f.ExpirationDate, updated.ExpirationDate)
            .Set(f => f.StockStatus, updated.StockStatus)
            .Set(f => f.MealTypes, normalizedMealTypes)
            .Set(f => f.IsActive, updated.IsActive);

        var options = new FindOneAndUpdateOptions<FoodItem>
        {
            ReturnDocument = ReturnDocument.After
        };

        try
        {
            var result = await _foodItems.FindOneAndUpdateAsync(
                f => f.Id == id,
                update,
                options,
                cancellationToken);

            return result ?? throw new KeyNotFoundException($"Stavka sa ID-jem '{id}' nije pronadjena.");
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            throw new InvalidOperationException($"Stavka '{normalizedName}' vec postoji.", ex);
        }
    }

    // Brisanje prozivoda.
    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Neispravan format ID-ja stavke.", nameof(id));

        var result = await _foodItems.DeleteOneAsync(f => f.Id == id, cancellationToken);
        if (result.DeletedCount == 0)
            throw new KeyNotFoundException($"Stavka sa ID-jem '{id}' nije pronadjena.");
    }

    // Ukljucivanje/Iskljucivanje statusa aktivnosti proizvoda.
    public async Task<FoodItem> SetActiveAsync(string id, bool isActive, CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Neispravan format ID-ja stavke.", nameof(id));

        var update = Builders<FoodItem>.Update.Set(f => f.IsActive, isActive);
        var options = new FindOneAndUpdateOptions<FoodItem> { ReturnDocument = ReturnDocument.After };

        var updated = await _foodItems.FindOneAndUpdateAsync(
            f => f.Id == id,
            update,
            options,
            cancellationToken);

        return updated ?? throw new KeyNotFoundException($"Stavka sa ID-jem '{id}' nije pronadjena.");
    }

    // Promena statusa zaliha.
    // Koristimo prilikom narucivanje novih proizvoda,
    // kao i prilikom kupovine/narucivanje od stran gostiju.
    public async Task<FoodItem> SetStockStatusAsync(
        string id,
        StockStatus status,
        CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Neispravan format ID-ja stavke.", nameof(id));

        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status), status, "Nepostojeci status zaliha.");

        var update = Builders<FoodItem>.Update.Set(f => f.StockStatus, status);
        var options = new FindOneAndUpdateOptions<FoodItem> { ReturnDocument = ReturnDocument.After };

        var updated = await _foodItems.FindOneAndUpdateAsync(
            f => f.Id == id,
            update,
            options,
            cancellationToken);

        return updated ?? throw new KeyNotFoundException($"Stavka sa ID-jem '{id}' nije pronadjena.");
    }

    // Jedinstvena koja pokriva pretrazivanje po razlicitim aspektima.
    // Tu spadaju: Pregled ponuda po kategorijama,
    //             Pregled po tipu obroka,
    //             Sortiranje po ceni,
    //             Sortiranje po datuma isteka,
    //             Pretraga po nazivu.
    public async Task<List<FoodItem>> QueryAsync(
        FoodCategory? category = null,
        MealType? mealType = null,
        bool? isActive = null,
        string? sortBy = null,      // "price", "sellingPrice", "expirationDate", "name"
        bool descending = false,
        CancellationToken cancellationToken = default)
    {

        // Dinamicko kreiranje upita:
        var builder = Builders<FoodItem>.Filter;
        // Dinamicko kreiranje filtera.
        var filters = new List<FilterDefinition<FoodItem>>();

        // Dodajemo u filter svaki parametar ako je prosledjen.
        // tako da mozemo da imamo filter koji pokriva sve kombinacije
        // parametara kao i jedinstvene parametre.
        if (category.HasValue)
            filters.Add(builder.Eq(f => f.Category, category.Value));

        if (mealType.HasValue)
            filters.Add(builder.AnyEq(f => f.MealTypes, mealType.Value));

        // Da li radimo sa aktivnim ili neaktivnim proizvodim.
        if (isActive.HasValue)
            filters.Add(builder.Eq(f => f.IsActive, isActive.Value));

        // Dodajemo filter na upit, ukoliko neki filter postoji.
        var filter = filters.Count > 0 ? builder.And(filters) : builder.Empty;

        // Definise razlicite kombinacije sortiranja podataka.
        // Po odredjenom parametru, i da li je u rastucem ili opadajucem
        // redosledu.
        SortDefinition<FoodItem> sort = (sortBy?.ToLowerInvariant(), descending) switch
        {
            ("price", false) => Builders<FoodItem>.Sort.Ascending(f => f.PurchasePrice),
            ("price", true) => Builders<FoodItem>.Sort.Descending(f => f.PurchasePrice),
            ("sellingprice", false) => Builders<FoodItem>.Sort.Ascending(f => f.SellingPrice),
            ("sellingprice", true) => Builders<FoodItem>.Sort.Descending(f => f.SellingPrice),
            ("expirationdate", false) => Builders<FoodItem>.Sort.Ascending(f => f.ExpirationDate),
            ("expirationdate", true) => Builders<FoodItem>.Sort.Descending(f => f.ExpirationDate),
            ("name", true) => Builders<FoodItem>.Sort.Descending(f => f.Name),
            _ => Builders<FoodItem>.Sort.Ascending(f => f.Name)
        };

        // Pristup bazi sa svim prethodno definisanim stvarima.
        return await _foodItems
            .Find(filter)
            .Sort(sort)
            .ToListAsync(cancellationToken);
    }

    // Pomocne metode:
    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Naziv stavke je obavezan.", nameof(name));

        return name.Trim();
    }

    // Vraca praznu listu tipova obroka ili listu sa
    // jedinstvenim vrednostima.
    private static List<MealType> NormalizeMealTypes(List<MealType>? mealTypes)
    {
        if (mealTypes is null || mealTypes.Count == 0)
            return new List<MealType>();

        return mealTypes.Distinct().ToList();
    }

    // Validacije prilikom upisa ili azuriranja.
    private static void ValidateFoodItem(FoodItem item)
    {
        if (!Enum.IsDefined(item.Category))
            throw new ArgumentOutOfRangeException(nameof(item.Category), item.Category, "Nepostojeca kategorija.");

        if (!Enum.IsDefined(item.StockStatus))
            throw new ArgumentOutOfRangeException(nameof(item.StockStatus), item.StockStatus, "Nepostojeci status zaliha.");

        if (item.MealTypes.Any(m => !Enum.IsDefined(m)))
            throw new ArgumentOutOfRangeException(nameof(item.MealTypes), "Nepostojeci tip obroka.");

        if (item.PurchasePrice <= 0m)
            throw new ArgumentOutOfRangeException(
                nameof(item.PurchasePrice),
                item.PurchasePrice,
                "Nabavna cena mora biti veca od 0.");

        if (item.SellingPrice.HasValue && item.SellingPrice.Value < 0m)
            throw new ArgumentOutOfRangeException(
                nameof(item.SellingPrice),
                item.SellingPrice.Value,
                "Prodajna cena ne moze biti negativna.");

        if (item.ExpirationDate < item.PurchaseDate)
            throw new ArgumentException(
                "Datum isteka roka (ExpirationDate) ne moze biti pre datuma nabavke (PurchaseDate).",
                nameof(item.ExpirationDate));
    }
}