namespace backend.Services;

public class ServicesService
{
    private readonly IMongoCollection<Models.Service> _services;

    public ServicesService(IMongoDatabase database)
    {
        _services = database.GetCollection<Models.Service>("Services");
    }

    // CREATE
    public async Task<Models.Service> CreateServiceAsync(Models.Service service, CancellationToken cancellationToken = default)
    {
        service.Id = null;

        var existingService = await _services
            .Find(s => s.Type == service.Type)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingService is not null)
            throw new InvalidOperationException(
                $"Servis tipa '{service.Type}' već postoji.");

        await _services.InsertOneAsync(
            service,
            cancellationToken: cancellationToken);

        return service;
    }

    // READ - Get all services
    public async Task<List<Models.Service>> GetAllServicesAsync(CancellationToken cancellationToken = default)
    {
        return await _services
            .Find(_ => true)
            .ToListAsync(cancellationToken);
    }

    // READ - traži po id-ju
    public async Task<Models.Service?> GetServiceByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        return await _services
            .Find(s => s.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    // UPDATE
    public async Task<Models.Service?> UpdateServiceAsync(string id, Models.Service updatedService, CancellationToken cancellationToken = default)
    {
        var existingService = await GetServiceByIdAsync(
            id, cancellationToken);

        if (existingService is null)
            return null;

        // provera da li drugi servis već koristi dati tip
        // hotel ima samo jednu teretanu, spa centar, igraonicu...
        var duplicateService = await _services
            .Find(s => s.Type == updatedService.Type && s.Id != id)
            .FirstOrDefaultAsync(cancellationToken);

        if (duplicateService is not null)
            throw new InvalidOperationException(
                $"Servis tipa '{updatedService.Type}' već postoji.");

        // koristi se MongoDB $set operacija, ne menja se ceo dokument
        var update = Builders<Models.Service>.Update
            .Set(s => s.Type, updatedService.Type)
            .Set(s => s.Price, updatedService.Price)
            .Set(s => s.Unit, updatedService.Unit)
            .Set(s => s.Capacity, updatedService.Capacity)
            .Set(s => s.Available, updatedService.Available)
            .Set(s => s.Description, updatedService.Description);

        await _services.UpdateOneAsync(
            s => s.Id == id,
            update,
            cancellationToken: cancellationToken);

        return await GetServiceByIdAsync(id, cancellationToken);
    }

    // DELETE
    public async Task<bool> DeleteServiceAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var result = await _services.DeleteOneAsync(
            s => s.Id == id,
            cancellationToken);

        return result.DeletedCount > 0;
    }
}