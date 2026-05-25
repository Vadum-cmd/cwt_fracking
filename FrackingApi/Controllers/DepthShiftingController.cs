using FrackingApi.DTOs;
using FrackingApi.Services;
using FrackingApi.Session;
using Microsoft.AspNetCore.Mvc;

namespace FrackingApi.Controllers;

[ApiController]
[Route("api/depth-shifting")]
public class DepthShiftingController : ControllerBase
{
    private readonly WellDataSession _session;
    private readonly WellDataExtractService _extract;

    public DepthShiftingController(WellDataSession session, WellDataExtractService extract)
    {
        _session = session;
        _extract = extract;
    }

    [HttpPost("shift")]
    public async Task<IActionResult> Shift([FromHeader(Name = "X-Session-Id")] string sessionId,
                                            [FromBody] DepthShiftingRequest req)
    {
        var files = _session.GetGammaFiles(sessionId);
        if (!files.TryGetValue(req.SourceFileName, out var srcData))
            return NotFound($"Source file '{req.SourceFileName}' not found");
        if (!files.TryGetValue(req.TargetFileName, out var tgtData))
            return NotFound($"Target file '{req.TargetFileName}' not found");

        if (srcData.Count < 2 || tgtData.Count < 2)
            return BadRequest(new { error = "Not enough data points" });

        double[] srcX = srcData.Select(r => r.DepthM).ToArray();
        double[] srcY = srcData.Select(r => r.GammaRayApi).ToArray();
        double[] tgtX = tgtData.Select(r => r.DepthM).ToArray();
        double[] tgtY = tgtData.Select(r => r.GammaRayApi).ToArray();

        // Resample for performance
        int maxPts = req.MaxPoints;
        (srcX, srcY) = Resample(srcX, srcY, maxPts);
        (tgtX, tgtY) = Resample(tgtX, tgtY, maxPts);

        // Validate domain overlap
        if (srcX[0] < tgtX[0] || srcX[^1] > tgtX[^1])
        {
            // Trim src to dst domain
            int s = 0; while (s < srcX.Length - 1 && srcX[s] < tgtX[0]) s++;
            int e = srcX.Length - 1; while (e > 0 && srcX[e] > tgtX[^1]) e--;
            if (e <= s) return BadRequest(new { error = "Source and target domains do not overlap" });
            srcX = srcX[s..(e + 1)]; srcY = srcY[s..(e + 1)];
        }

        var algo = new DepthShiftingService();
        try
        {
            algo.Init(srcX, srcY, tgtX, tgtY,
                      req.BetaMax, req.BetaDerivativeMax,
                      req.BetaLocalHalfIntervalCount, req.BetaValueStepCount,
                      req.BetaStep, req.BetaStepCount);
            double[] shifted = algo.Run(req.IsReverse);
            algo.GetBetaDerivative(out var bdX, out var bdY);

            return Ok(new DepthShiftingResponse
            {
                SourceX = srcX.ToList(),
                SourceY = srcY.ToList(),
                TargetX = tgtX.ToList(),
                TargetY = tgtY.ToList(),
                ShiftedX = shifted.ToList(),
                BetaX = algo.BetaX.ToList(),
                BetaY = algo.BetaY.ToList(),
                BetaDerivativeX = bdX.ToList(),
                BetaDerivativeY = bdY.ToList()
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private static (double[] x, double[] y) Resample(double[] x, double[] y, int maxPts)
    {
        if (x.Length <= maxPts) return (x, y);
        int step = x.Length / maxPts;
        return (x.Where((_, i) => i % step == 0).ToArray(),
                y.Where((_, i) => i % step == 0).ToArray());
    }
}
