using Arc.Shared.Scheduler.DTOs.Requests;
using Arc.Shared.Scheduler.DTOs.Responses;
using Arc.Shared.Scheduler.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Arc.Shared.Scheduler.Api;

[Produces("application/json")]
[Route("api/[controller]")]
[ApiController]
public class SchedulesController : ControllerBase
{
    private readonly ISchedulerService _service;
    private readonly Arc.Shared.Log.ILogger _logger;

    public SchedulesController(ISchedulerService service, Arc.Shared.Log.ILogger logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ScheduleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateScheduleRequest request)
    {
        try
        {
            var result = await _service.CreateScheduleAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (DuplicateScheduleException ex)
        {
            return Conflict(new { error = ex.Message, existingId = ex.ExistingId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error creating schedule: {ex.Message}");
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ScheduleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _service.GetByIdAsync(id);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<ScheduleResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Query(
        [FromQuery] string system,
        [FromQuery] string? type,
        [FromQuery] string? status,
        [FromQuery] string? correlationId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _service.QueryAsync(system, type, status, correlationId, page, pageSize);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var success = await _service.CancelAsync(id);
        return success ? NoContent() : NotFound();
    }

    [HttpPost("{id:guid}/trigger")]
    [ProducesResponseType(typeof(ScheduleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ManualTrigger(Guid id, [FromBody] TriggerScheduleRequest? request)
    {
        var result = await _service.ManualTriggerAsync(id, request?.Reason);
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("{id:guid}/history")]
    [ProducesResponseType(typeof(List<ScheduleExecutionResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHistory(Guid id)
    {
        var result = await _service.GetHistoryAsync(id);
        return Ok(result);
    }
}
