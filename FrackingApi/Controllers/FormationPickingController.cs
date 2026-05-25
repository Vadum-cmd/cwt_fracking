using FrackingApi.DTOs;
using FrackingApi.Services;
using FrackingApi.Session;
using Microsoft.AspNetCore.Mvc;

namespace FrackingApi.Controllers;

[ApiController]
[Route("api/formation-picking")]
public class FormationPickingController : ControllerBase
{
    private readonly WellDataSession _session;
    private readonly FormationPickingService _svc = new();

    public FormationPickingController(WellDataSession session) => _session = session;

    /// <summary>Correlate two uploaded well-log text files (depth + GR columns).</summary>
    [HttpPost("correlate")]
    public IActionResult Correlate([FromHeader(Name = "X-Session-Id")] string sessionId,
                                    [FromBody] FormationPickingRequest req)
    {
        var files = _session.GetRawFiles(sessionId);
        if (!files.TryGetValue(req.SourceFileName, out var srcData))
            return NotFound($"Source file '{req.SourceFileName}' not found");
        if (!files.TryGetValue(req.TargetFileName, out var tgtData))
            return NotFound($"Target file '{req.TargetFileName}' not found");

        try
        {
            var srcText = System.Text.Encoding.UTF8.GetString(srcData);
            var tgtText = System.Text.Encoding.UTF8.GetString(tgtData);

            var (srcDepth, srcGr) = FormationPickingService.LoadFromText(srcText);
            var (tgtDepth, tgtGr) = FormationPickingService.LoadFromText(tgtText);

            if (srcDepth.Length < 4 || tgtDepth.Length < 4)
                return BadRequest(new { error = "Not enough data in log files" });

            var result = _svc.Correlate(srcDepth, srcGr, tgtDepth, tgtGr,
                req.DepthStepFt, req.SigmaFt, req.MaxLagFt, req.CuttingFt);

            int n = result.Source.Depth.Length;
            int drawStep = Math.Max(1, req.DrawStep);

            var corrLines = new List<CorrelationPoint>();
            for (int c = 0; c < n; c += drawStep)
            {
                int ti = c + result.Map[c];
                if (ti < 0 || ti >= result.Target.Depth.Length) continue;
                corrLines.Add(new CorrelationPoint
                {
                    SourceDepth = result.Source.Depth[c],
                    TargetDepth = result.Target.Depth[ti],
                    SourceGr = result.Source.Gr[c],
                    TargetGr = result.Target.Gr[ti]
                });
            }

            return Ok(new FormationPickingResponse
            {
                SourceDepth = result.Source.Depth.ToList(),
                SourceGr = result.Source.Gr.ToList(),
                TargetDepth = result.Target.Depth.ToList(),
                TargetGr = result.Target.Gr.ToList(),
                ShiftedDepth = result.ShiftedDepth.ToList(),
                ShiftedGr = result.Source.Gr.ToList(),
                CorrelationLines = corrLines,
                QualityX = result.Source.Depth.ToList(),
                QualityY = result.L2Quality.Select((v, i) => v * (1 - result.PearsonQuality[i])).ToList()
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
