using FrackingApi.DTOs;
using FrackingApi.Models;
using FrackingApi.Services;
using FrackingApi.Session;
using Microsoft.AspNetCore.Mvc;

namespace FrackingApi.Controllers
{
    [ApiController]
    [Route("api/compare")]
    public class CompareController : ControllerBase
    {
        private readonly WellDataSession _session;
        private readonly HausdorffDist _hausdorff;

        public CompareController(WellDataSession session)
        {
            _session = session;
            _hausdorff = new HausdorffDist();
        }

        private string GetSessionId() =>
            Request.Headers.TryGetValue("X-Session-Id", out var v) ? v.ToString() : string.Empty;

        [HttpPost("analyze-favorable")]
        public ActionResult<AnalyzeFavorableResponse> AnalyzeFavorable(
            [FromBody] AnalyzeFavorableRequest request)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var allFiles = _session.GetFiles(sessionId);

            var trainingFiles = request.TrainingFileNames
                .Where(name => allFiles.ContainsKey(name))
                .ToDictionary(name => name, name => allFiles[name]);

            if (trainingFiles.Count == 0)
                return BadRequest("No valid training files found in session.");

            var module = new FracturePredictionModule();
            module.DetectBreakdownsForFiles(trainingFiles);
            module.AnalyzeFavorableConditions(trainingFiles);

            var conditions = module.FavorableConditions;
            _session.SetFavorableConditions(sessionId, conditions);

            return Ok(new AnalyzeFavorableResponse(conditions, trainingFiles.Count, conditions.Count));
        }

        [HttpPost("apply")]
        public ActionResult<CompareResponse> Apply([FromBody] ApplyConditionsRequest request)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var allFiles = _session.GetFiles(sessionId);
            if (!allFiles.TryGetValue(request.TargetFileName, out var targetData))
                return NotFound($"File '{request.TargetFileName}' not found in session.");

            var conditions = _session.GetFavorableConditions(sessionId);
            if (conditions == null || conditions.Count == 0)
                return BadRequest("Favorable conditions not analyzed yet. Call /analyze-favorable first.");

            var module = new FracturePredictionModule { FavorableConditions = conditions };

            var (breakdownsDarcy, breakdownsTrend) = module.ApplyConditionsToNewFile(targetData);

            var hausdorff = _hausdorff.GetHausdorffDist(breakdownsDarcy, breakdownsTrend);

            // Resampled дані для графіку
            var resampled = Resample(targetData, 200);
            var chartData = new ResampledChartData(
                resampled.Select(r => r.Time.ToString("HH:mm:ss")).ToList(),
                resampled.Select(r => r.TrPress).ToList(),
                resampled.Select(r => r.SlurRate).ToList()
            );

            return Ok(new CompareResponse(
                request.TargetFileName,
                breakdownsDarcy.Select(t => t.ToString("HH:mm:ss")).ToList(),
                breakdownsTrend.Select(t => t.ToString("HH:mm:ss")).ToList(),
                hausdorff,
                breakdownsDarcy.Count,
                breakdownsTrend.Count,
                chartData
            ));
        }

        private static List<WellDataRecord> Resample(List<WellDataRecord> data, int maxPoints)
        {
            if (data.Count <= maxPoints) return data;

            var result = new List<WellDataRecord>(maxPoints);
            double step = (double)(data.Count - 1) / (maxPoints - 1);

            for (int i = 0; i < maxPoints; i++)
            {
                int index = (int)Math.Round(i * step);
                result.Add(data[Math.Min(index, data.Count - 1)]);
            }

            return result;
        }
    }
}
