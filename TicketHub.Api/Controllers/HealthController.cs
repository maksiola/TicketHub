using Microsoft.AspNetCore.Mvc;

namespace TicketHub.Api.Controllers;

/// <summary>Odpowiada load balancerowi, że serwer żyje.</summary>
/// <remarks>
/// Celowo nie sprawdza bazy: przy krótkiej awarii RDS Auto Scaling uznałby wszystkie
/// serwery za uszkodzone i wymieniał je bez potrzeby.
/// </remarks>
[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok" });
}
