namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomController : ControllerBase
{
    // pristup servisu sobe.
    private readonly RoomService _roomService;

    public RoomController(RoomService roomService)
    {
        _roomService = roomService;
    }

    // Citanje svih soba.
    [HttpGet("GetAllRooms")]
    public async Task<ActionResult<List<Room>>> GetAllRooms(CancellationToken cancellationToken)
    {
        var rooms = await _roomService.GetAllRoomsAsync(cancellationToken);
        return Ok(rooms);
    }

    // Citanje svih slobodnih soba.
    [HttpGet("GetAllAvailableRooms")]
    public async Task<ActionResult<List<Room>>> GetAllAvailableRooms(CancellationToken cancellationToken)
    {
        var rooms = await _roomService.GetAllAvailableRoomsAsync(cancellationToken);
        return Ok(rooms);
    }

    // Vracanje sobe po broju sobe.
    [HttpGet("GetRoomByNumber/{roomNumber}")]
    public async Task<ActionResult<Room>> GetRoomByNumber(int roomNumber, CancellationToken cancellationToken)
    {
        try
        {
            var room = await _roomService.GetRoomByNumberAsync(roomNumber, cancellationToken);

            if (room is null)
                return NotFound(new { message = $"Soba sa brojem {roomNumber} nije pronadjena." });

            return Ok(room);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // Kreiranje sobe.
    [HttpPost("CreateRoom")]
    public async Task<ActionResult<Room>> CreateRoom([FromBody] Room room, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomService.CreateRoomAsync(room, cancellationToken);

            return CreatedAtAction(
                nameof(GetRoomByNumber),
                new { roomNumber = created.RoomNumber },
                created);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // Azuriranje sobe po broju.
    [HttpPut("UpdateRoom/{roomNumber}")]
    public async Task<ActionResult<Room>> UpdateRoom(
        int roomNumber,
        [FromBody] Room updatedRoom,
        CancellationToken cancellationToken)
    {
        try
        {
            var room = await _roomService.UpdateRoomAsync(roomNumber, updatedRoom, cancellationToken);
            return Ok(room);
        }
        catch (ArgumentOutOfRangeException ex)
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

    // Brisanje sobe po broju.
    [HttpDelete("DeleteRoomByNumber/{roomNumber}")]
    public async Task<IActionResult> DeleteRoomByNumber(int roomNumber, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _roomService.DeleteRoomByNumberAsync(roomNumber, cancellationToken);

            if (!deleted)
                return NotFound(new { message = $"Soba sa brojem {roomNumber} nije pronadjena." });

            return Ok($"Soba je uspesno obrisana.");
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // Conflict - metoda nije prosla zbog lose poslovne logike.
            return Conflict(new { message = ex.Message });
        }
    }

    // Izvestaj: broj soba po statusu.
    [HttpGet("GetStatusCounts")]
    public async Task<ActionResult<RoomStatusCountsDto>> GetStatusCounts(CancellationToken cancellationToken)
    {
        var counts = await _roomService.GetStatusCountsAsync(cancellationToken);
        return Ok(counts);
    }

    // Izvestaj: statistika cena po kategoriji.
    [HttpGet("GetPriceStatsByCategory")]
    public async Task<ActionResult<List<RoomPriceStatsDto>>> GetPriceStatsByCategory(CancellationToken cancellationToken)
    {
        var stats = await _roomService.GetPriceStatsByCategoryAsync(cancellationToken);
        return Ok(stats);
    }
}