using Microsoft.AspNetCore.Mvc;

namespace InventoryHold.WebApi.Controllers;

[ApiController]
public sealed class HealthController : ControllerBase
{
    [HttpGet("/healthz")]
    public IActionResult Healthz() => Ok(new { status = "ok" });

    [HttpGet("/readyz")]
    public IActionResult Readyz() => Ok(new { status = "ready" });
}
