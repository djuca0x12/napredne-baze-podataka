using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PromoCodeController : ControllerBase
{
    private readonly PromoCodeService _promoCodeService;

    public PromoCodeController(PromoCodeService promoCodeService)
    {
        _promoCodeService = promoCodeService;
    }

    // Vraca sve promo-kodove.
    [HttpGet("GetAll")]
    public async Task<ActionResult<List<PromoCode>>> GetAll(CancellationToken cancellationToken)
    {
        var promoCodes = await _promoCodeService.GetAllAsync(cancellationToken);
        return Ok(promoCodes);
    }

    // Vraca sve aktivne promo-kodove.
    [HttpGet("GetActive")]
    public async Task<ActionResult<List<PromoCode>>> GetActive(CancellationToken cancellationToken)
    {
        var promoCodes = await _promoCodeService.GetActiveAsync(cancellationToken);
        return Ok(promoCodes);
    }

    // Vraca promo-kod po samom kodu.
    [HttpGet("GetByCode/{code}")]
    public async Task<ActionResult<PromoCode>> GetByCode(string code, CancellationToken cancellationToken)
    {
        try
        {
            var promoCode = await _promoCodeService.GetByCodeAsync(code, cancellationToken);
            return promoCode is null ? NotFound() : Ok(promoCode);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Kreiranje promo-koda.
    [HttpPost("Create")]
    public async Task<ActionResult<PromoCode>> Create(
        [FromBody] PromoCode promoCode,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _promoCodeService.CreateAsync(promoCode, cancellationToken);
            return CreatedAtAction(nameof(GetByCode), new { code = created.Code }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // Azuriranje promo-koda.
    [HttpPut("Update/{id}")]
    public async Task<ActionResult<PromoCode>> Update(
        string id,
        [FromBody] PromoCode updatedPromoCode,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _promoCodeService.UpdateAsync(id, updatedPromoCode, cancellationToken);
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // Brisanje promo-koda.
    [HttpDelete("DeleteByCode/{code}")]
    public async Task<IActionResult> DeleteByCode(string code, CancellationToken cancellationToken)
    {
        try
        {
            await _promoCodeService.DeleteByCodeAsync(code, cancellationToken);
            return Ok("Promo-kod je uspesno obrisan.");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // Ukljucivanje/iskljucivanje promo-koda.
    [HttpPatch("SetActive/{id}/active")]
    public async Task<ActionResult<PromoCode>> SetActive(
        string id,
        [FromQuery] bool isActive,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _promoCodeService.SetActiveAsync(id, isActive, cancellationToken);
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // Inkrementiranje broja aktivnih korisnika.
    [HttpPost("IncrementUsage/{code}")]
    public async Task<ActionResult<PromoCode>> IncrementUsage(
        string code,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _promoCodeService.IncrementUsageAsync(code, cancellationToken: cancellationToken);
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}