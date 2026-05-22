using Microsoft.AspNetCore.Mvc;

namespace MarketSignal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "ok",
        service = "MarketSignal API",
        timestamp = DateTime.UtcNow
    });
}
