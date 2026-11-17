using Insightboard.Api.Services.Abstractions;
using Insightboard.Api.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Insightboard.Api.Controllers;

[ApiController]
[Route("[controller]")]
public class DashboardsController : ControllerBase
{
    private readonly DashboardStore _store;
    private readonly IDashboardService _dashboardService;

    public DashboardsController(DashboardStore store, IDashboardService dashboardService)
    {
        _store = store;
        _dashboardService = dashboardService;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid Id)
    {
        var job = await _store.Get(Id);
        if (job == null)
        {
            return NotFound();
        }
        else
        {
            return Ok(job);
        }
    }

    [EnableRateLimiting("uploads")]
    [HttpPost]
    public async Task<IActionResult> Create(IFormFile file, [FromForm] int? chartCount)
    {
        using var stream = file.OpenReadStream();

        var result = await _dashboardService.CreateAsync(stream, file.FileName, chartCount);
        if (result.IsSuccess == false)
        {
            return BadRequest(new { error = result.Error });
        }
        else
        {
            return Accepted(new { id = result.Id });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _dashboardService.GetAll());
    }
}
