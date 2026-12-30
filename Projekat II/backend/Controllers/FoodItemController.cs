using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FoodItemController : ControllerBase
{
    private readonly FoodItemService _foodItemService;

    public FoodItemController(FoodItemService foodItemService)
    {
        _foodItemService = foodItemService;
    }

    // Vracanje svih proizvoda.
    [HttpGet("GetAll")]
    public async Task<ActionResult<List<FoodItem>>> GetAll(CancellationToken cancellationToken)
    {
        var items = await _foodItemService.GetAllAsync(cancellationToken);
        return Ok(items);
    }

    // Vracanje svih aktivnih proizvoda.
    [HttpGet("GetActive")]
    public async Task<ActionResult<List<FoodItem>>> GetActive(CancellationToken cancellationToken)
    {
        var items = await _foodItemService.GetActiveAsync(cancellationToken);
        return Ok(items);
    }

    // Vracanje proizvoda po id-u.
    [HttpGet("GetById/{id}")]
    public async Task<ActionResult<FoodItem>> GetById(string id, CancellationToken cancellationToken)
    {
        try
        {
            var item = await _foodItemService.GetByIdAsync(id, cancellationToken);
            return item is null ? NotFound() : Ok(item);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Vracanje proizvoda po imenu.
    [HttpGet("GetByName/{name}")]
    public async Task<ActionResult<FoodItem>> GetByName(string name, CancellationToken cancellationToken)
    {
        try
        {
            var item = await _foodItemService.GetByNameAsync(name, cancellationToken);
            return item is null ? NotFound() : Ok(item);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Kreiranje proizvoda.
    [HttpPost("Create")]
    public async Task<ActionResult<FoodItem>> Create(
        [FromBody] FoodItem item,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _foodItemService.CreateAsync(item, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex) // hvata i ArgumentOutOfRangeException
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // Azuriranje podataka o proizvodu:
    [HttpPut("Update/{id}")]
    public async Task<ActionResult<FoodItem>> Update(
        string id,
        [FromBody] FoodItem updatedItem,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _foodItemService.UpdateAsync(id, updatedItem, cancellationToken);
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

    // Brisanje podataka o proizvodu.
    [HttpDelete("Delete/{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        try
        {
            await _foodItemService.DeleteAsync(id, cancellationToken);
            return NoContent();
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

    // Promena informacija o tome da li je proizvod dostupan korisnicima.
    [HttpPatch("SetActive/{id}/active")]
    public async Task<ActionResult<FoodItem>> SetActive(
        string id,
        [FromQuery] bool isActive,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _foodItemService.SetActiveAsync(id, isActive, cancellationToken);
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

    // Azuriranje informacije o zalihama proizvoda.
    // PATCH - delimicna zamena objekta, a ne u celini.
    [HttpPatch("SetStockStatus/{id}/stock-status")]
    public async Task<ActionResult<FoodItem>> SetStockStatus(
        string id,
        [FromQuery] StockStatus status,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _foodItemService.SetStockStatusAsync(id, status, cancellationToken);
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

    // Razlicite vrste filtera i pregleda implementirani preko
    // jedinstvene metode.
    [HttpGet("Query")]
	public async Task<ActionResult<List<FoodItem>>> Query(
		[FromQuery] FoodCategory? category,
		[FromQuery] MealType? mealType,
		[FromQuery] bool? isActive,
		[FromQuery] string? sortBy,
		[FromQuery] bool descending = false,
		CancellationToken cancellationToken = default)
	{
		var items = await _foodItemService.QueryAsync(
			category, mealType, isActive, sortBy, descending, cancellationToken);
            
		return Ok(items);
	}
}