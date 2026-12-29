namespace backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RoomController : ControllerBase
{
    private readonly RoomService _roomService;

    public RoomController(RoomService roomService)
    {
        _roomService = roomService;
    }

    [HttpGet("GetRoomByNumber/{roomNumber}")]
    public async Task<ActionResult<Room>> GetRoomByNumber(int roomNumber, CancellationToken cancellationToken)
    {
        var room = await _roomService.GetRoomByNumberAsync(roomNumber, cancellationToken);

        if (room is null)
            return NotFound(new { message = $"Soba sa brojem {roomNumber} nije pronadjena." });

        return Ok(room);
    }

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] Room room, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _roomService.CreateRoomAsync(room, cancellationToken);
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}