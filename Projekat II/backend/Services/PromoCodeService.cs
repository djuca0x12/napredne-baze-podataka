using MongoDB.Bson;

namespace backend.Services;

public class PromoCodeService
{
    private readonly IMongoCollection<PromoCode> _promoCodes;

    public PromoCodeService(IMongoDatabase database)
    {
        _promoCodes = database.GetCollection<PromoCode>("PromoCodes");
        EnsureIndexes();
    }

    private void EnsureIndexes()
    {
        // Jedinstveni indeks po atributu Code (npr. "SUMMER20") 
        // da se izbegnu duplikati i ubrza pronalazenje
        var indexKeys = Builders<PromoCode>.IndexKeys.Ascending(p => p.Code);
        var options = new CreateIndexOptions
        {
            Unique = true, // jedinstveni promo-kod.
        };

        var model = new CreateIndexModel<PromoCode>(indexKeys, options);
        _promoCodes.Indexes.CreateOne(model);
    }

    // Vracanje svih promo-kodova.
    public async Task<List<PromoCode>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _promoCodes
            .Find(_ => true) // Ne primenjuje nikakv filter, ali nam
                            // Find treba zbog Sort metode.
            .SortByDescending(p => p.ValidFrom)
            .ToListAsync(cancellationToken);
    }

    // Vracanje promo-koda po samom kodu.
    public async Task<PromoCode?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Promo-kod je obavezan.", nameof(code));

        var normalized = code.Trim().ToUpperInvariant();

        return await _promoCodes
            .Find(p => p.Code == normalized)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // Vraca samo aktivne promo-kodove.
    public async Task<List<PromoCode>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _promoCodes
            .Find(p => p.IsActive)
            .SortBy(p => p.ValidUntil)
            .ToListAsync(cancellationToken);
    }

    public async Task<PromoCode> CreateAsync(PromoCode promoCode, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(promoCode); // atribut Code mora biti prosledjen

        promoCode.Id = null; // Da bi baza generisala Id

        if (string.IsNullOrWhiteSpace(promoCode.Code))
            throw new ArgumentException("Promo-kod je obavezan.", nameof(promoCode.Code));

        promoCode.Code = promoCode.Code.Trim().ToUpperInvariant();

        // Validacija promo-koda
        ValidatePromoCode(promoCode);

        if (promoCode.CurrentUsage < 0)
            throw new ArgumentOutOfRangeException(nameof(promoCode.CurrentUsage), "Broj upotreba ne moze biti negativan.");

        // Proveramo da li je promo-kod vec postoji
        var existing = await GetByCodeAsync(promoCode.Code, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException($"Promo-kod '{promoCode.Code}' već postoji.");
        
        // Dodat zbog sigurnosti.
        try
        {
            await _promoCodes.InsertOneAsync(promoCode, cancellationToken: cancellationToken);
            return promoCode;
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            throw new InvalidOperationException($"Promo-kod '{promoCode.Code}' vec postoji.", ex);
        }
    }

    // Pomocna metoda za validaciju prilikom upisa/azuriranja.
    private static void ValidatePromoCode(PromoCode promoCode)
    {
        if (promoCode.DiscountPercentage <= 0m || promoCode.DiscountPercentage > 100m)
            throw new ArgumentOutOfRangeException(
                nameof(promoCode.DiscountPercentage),
                "Popust mora biti veci od 0 i najvise 100%.");

        if (promoCode.ValidUntil < promoCode.ValidFrom)
            throw new ArgumentException(
                "Datum isteka (ValidUntil) ne moze biti pre pocetka vazenja (ValidFrom).",
                nameof(promoCode.ValidUntil));
    }

    // Azuriranje promo-koda.
    public async Task<PromoCode> UpdateAsync(string id, PromoCode updated, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(updated);

        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Neispravan format ID-ja promo-koda.", nameof(id));
        
        // Proveravamo da li promo-kod koji azuriramo postoji.
        var existing = await _promoCodes
            .Find(p => p.Id == id)
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
            throw new KeyNotFoundException($"Promo-kod sa ID-jem '{id}' nije pronadjen.");

        if (string.IsNullOrWhiteSpace(updated.Code))
            throw new ArgumentException("Promo-kod je obavezan.", nameof(updated.Code));

        var normalizedCode = updated.Code.Trim().ToUpperInvariant();

        // Validacije pre azuriranja
        ValidatePromoCode(updated);

        if (updated.CurrentUsage < 0)
            throw new ArgumentOutOfRangeException(
                nameof(updated.CurrentUsage),
                updated.CurrentUsage,
                "Broj upotreba ne može biti negativan.");

        var duplicate = await _promoCodes
            .Find(p => p.Id != id && p.Code == normalizedCode)
            .FirstOrDefaultAsync(cancellationToken);

        if (duplicate is not null)
            throw new InvalidOperationException($"Promo-kod '{normalizedCode}' već postoji.");

        var update = Builders<PromoCode>.Update
            .Set(p => p.Code, normalizedCode)
            .Set(p => p.DiscountPercentage, updated.DiscountPercentage)
            .Set(p => p.ValidFrom, updated.ValidFrom)
            .Set(p => p.ValidUntil, updated.ValidUntil)
            .Set(p => p.CurrentUsage, updated.CurrentUsage)
            .Set(p => p.IsActive, updated.IsActive);

        var options = new FindOneAndUpdateOptions<PromoCode>
        {
            ReturnDocument = ReturnDocument.After,
        };

        // Radimo azuriranje i vracamo azuriranu verziju
        try
        {
            var result = await _promoCodes.FindOneAndUpdateAsync(
                p => p.Id == id,
                update,
                options,
                cancellationToken);

            return result ?? throw new KeyNotFoundException($"Promo-kod sa ID-jem '{id}' nije pronađen.");
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            throw new InvalidOperationException($"Promo-kod '{normalizedCode}' već postoji.", ex);
        }
    }

    // Brisanje promo-koda.
    public async Task DeleteByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var existing = await GetByCodeAsync(code, cancellationToken);
        if (existing is null || string.IsNullOrWhiteSpace(existing.Id))
            throw new KeyNotFoundException($"Promo-kod '{code.Trim().ToUpperInvariant()}' nije pronadjen.");

        var result = await _promoCodes.DeleteOneAsync(p => p.Id == existing.Id, cancellationToken);

        if (result.DeletedCount == 0)
            throw new KeyNotFoundException($"Promo-kod sa ID-jem '{existing.Id}' nije pronađen.");
    }

    // Ukljucivanje/Iskljucivanje promo-koda.
    public async Task<PromoCode> SetActiveAsync(
                        string id,
                        bool isActive,
                        CancellationToken cancellationToken = default)
    {
        if (!ObjectId.TryParse(id, out _))
            throw new ArgumentException("Neispravan format ID-ja promo-koda.", nameof(id));

        // Builders - gradimo upit koji ce da se izvrsi.
        var update = Builders<PromoCode>.Update.Set(p => p.IsActive, isActive);

        var options = new FindOneAndUpdateOptions<PromoCode>
        {
            ReturnDocument = ReturnDocument.After
        };

        var updated = await _promoCodes.FindOneAndUpdateAsync(
            p => p.Id == id,
            update,
            options,
            cancellationToken);

        return updated ?? throw new KeyNotFoundException($"Promo-kod sa ID-jem '{id}' nije pronađen.");
    }

    // Povecanje broja aktivnih korisnika promo-koda.
    public async Task<PromoCode> IncrementUsageAsync(
                        string code,
                        DateTime? referenceTimeUtc = null,
                        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Promo-kod je obavezan.", nameof(code));

        var normalized = code.Trim().ToUpperInvariant();
        var now = referenceTimeUtc ?? DateTime.UtcNow;
        var collation = new Collation("en", strength: CollationStrength.Secondary);

        // Atomski uvecava currentUsage za 1 samo 
        // ako je kod aktivan i trenutno vazeci.
        var filter = Builders<PromoCode>.Filter.And(
            Builders<PromoCode>.Filter.Eq(p => p.Code, normalized),
            Builders<PromoCode>.Filter.Eq(p => p.IsActive, true),
            Builders<PromoCode>.Filter.Lte(p => p.ValidFrom, now),
            Builders<PromoCode>.Filter.Gte(p => p.ValidUntil, now)
        );

        var update = Builders<PromoCode>.Update.Inc(p => p.CurrentUsage, 1);
        var options = new FindOneAndUpdateOptions<PromoCode>
        {
            ReturnDocument = ReturnDocument.After,
            Collation = collation
        };

        var updated = await _promoCodes.FindOneAndUpdateAsync(filter, update, options, cancellationToken);
        if (updated is not null)
            return updated;

        // Ako atomski upit nije prosao, 
        // proveravamo zasto da bi kontroler vratio tacan status.
        var existing = await GetByCodeAsync(normalized, cancellationToken);
        if (existing is null)
            throw new KeyNotFoundException($"Promo-kod '{normalized}' nije pronadjen.");

        if (!existing.IsActive)
            throw new InvalidOperationException("Promo-kod nije aktivan.");

        throw new InvalidOperationException("Promo-kod nije vazeci u izabranom periodu.");
    }
}