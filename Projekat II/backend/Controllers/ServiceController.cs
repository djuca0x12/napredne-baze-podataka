namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ServiceController : ControllerBase
{
    private readonly ServicesService _servicesService;

    public ServiceController(ServicesService servicesService)
    {
        _servicesService = servicesService;
    }

    // GET: api/Service
    [HttpGet]
    public async Task<ActionResult<List<Service>>> GetAll(CancellationToken cancellationToken)
    {
        var services = await _servicesService.GetAllServicesAsync(cancellationToken);

        return Ok(services);
    }

    // GET: api/Service/{id}
    [HttpGet("{id}")]
    public async Task<ActionResult<Service>> GetById(string id, CancellationToken cancellationToken)
    {
        var service = await _servicesService.GetServiceByIdAsync(id, cancellationToken);

        if (service is null)
            return NotFound(new
            {
                message = $"Servis sa ID '{id}' nije pronađen."
            });

        return Ok(service);
    }

    // POST: api/Service
    [HttpPost]
    public async Task<ActionResult<Service>> Create([FromBody] Service service, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _servicesService.CreateServiceAsync(service, cancellationToken);

            return CreatedAtAction(
                nameof(GetById),
                new { id = created.Id },
                created);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // PUT: api/Service/{id}
    [HttpPut("{id}")]
    public async Task<ActionResult<Service>> Update(string id, [FromBody] Service service, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _servicesService.UpdateServiceAsync(id, service, cancellationToken);

            if (updated is null)
                return NotFound(new
                {
                    message = $"Servis sa ID '{id}' nije pronadjen."
                });

            return Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // DELETE: api/Service/{id}
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        var deleted = await _servicesService.DeleteServiceAsync(
            id, cancellationToken);

        if (!deleted)
            return NotFound(new
            {
                message = $"Servis sa ID '{id}' nije pronadjen."
            });

        return NoContent();
    }
}