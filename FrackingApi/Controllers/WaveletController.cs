using FrackingApi.Services;
using FrackingApi.Session;
using Microsoft.AspNetCore.Mvc;

namespace FrackingApi.Controllers;

[ApiController]
[Route("api/wavelet")]
public class WaveletController : ControllerBase
{
    private readonly WellDataSession _session;
    private readonly WaveletDwtService _svc;

    public WaveletController(WellDataSession session)
    {
        _session = session;
        _svc = new WaveletDwtService();
    }

    public record WaveletAnalyzeRequest(
        string FileName,
        string Parameter = "TrPress",
        string Wavelet = "db7",
        int MaxLevel = 5,
        double AnomalyZThreshold = 4.0
    );

    [HttpPost("analyze")]
    public IActionResult Analyze(
        [FromHeader(Name = "X-Session-Id")] string sessionId,
        [FromBody] WaveletAnalyzeRequest req)
    {
        if (string.IsNullOrEmpty(sessionId))
            return BadRequest("X-Session-Id header is required.");

        var files = _session.GetFiles(sessionId);
        if (!files.TryGetValue(req.FileName, out var records))
            return NotFound($"File '{req.FileName}' not found in session.");

        var result = _svc.Analyze(
            records,
            req.Parameter,
            req.Wavelet,
            req.MaxLevel,
            req.AnomalyZThreshold);

        return Ok(result);
    }
}
