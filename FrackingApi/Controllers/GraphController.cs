using FrackingApi.DTOs;
using FrackingApi.Models;
using FrackingApi.Services;
using FrackingApi.Session;
using Microsoft.AspNetCore.Mvc;

namespace FrackingApi.Controllers
{
    [ApiController]
    [Route("api/graph")]
    public class GraphController : ControllerBase
    {
        private readonly WellDataSession _session;
        private readonly BreakdownDetector _detector;

        public GraphController(WellDataSession session)
        {
            _session = session;
            _detector = new BreakdownDetector();
        }

        private string GetSessionId() =>
            Request.Headers.TryGetValue("X-Session-Id", out var v) ? v.ToString() : string.Empty;

        [HttpGet("{fileName}")]
        public ActionResult<GraphResponse> GetGraphData(
            string fileName,
            [FromQuery] string? parameters,
            [FromQuery] int maxPoints = 200)
        {
            var sessionId = GetSessionId();
            if (string.IsNullOrEmpty(sessionId))
                return BadRequest("X-Session-Id header is required.");

            var files = _session.GetFiles(sessionId);
            if (!files.TryGetValue(fileName, out var records))
                return NotFound($"File '{fileName}' not found in session.");

            if (records.Count == 0)
                return BadRequest("File has no records.");

            // Параметри для графіку
            var requestedParams = string.IsNullOrEmpty(parameters)
                ? AllParameters.All
                : parameters.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();

            // Resampling
            var resampled = Resample(records, maxPoints);

            // Детекція тріщин (по всіх даних, не по ресемплованих)
            var fractureMoments = _detector.DetectFractureMoments(records);

            // Будуємо series
            var series = BuildSeries(resampled, requestedParams);

            var times = resampled.Select(r => r.Time.ToString("HH:mm:ss")).ToList();
            var fractureTimes = fractureMoments.Select(t => t.ToString("HH:mm:ss")).ToList();

            var firstTime = records.First().Time;
            var lastTime = records.Last().Time;
            var duration = (lastTime - firstTime).TotalMinutes;

            var dataInfo = new DataInfo(
                records.Count,
                firstTime.ToString("HH:mm:ss"),
                lastTime.ToString("HH:mm:ss"),
                Math.Round(duration, 2),
                fractureMoments.Count
            );

            return Ok(new GraphResponse(
                fileName,
                records.Count,
                resampled.Count,
                times,
                series,
                fractureTimes,
                dataInfo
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

        private static Dictionary<string, List<double>> BuildSeries(
            List<WellDataRecord> data, List<string> paramNames)
        {
            var result = new Dictionary<string, List<double>>();
            var props = typeof(WellDataRecord).GetProperties()
                .Where(p => p.PropertyType == typeof(double) || p.PropertyType == typeof(double?))
                .ToDictionary(p => p.Name, p => p);

            foreach (var param in paramNames)
            {
                if (!props.TryGetValue(param, out var prop)) continue;

                result[param] = data.Select(r =>
                {
                    var val = prop.GetValue(r);
                    return val switch
                    {
                        double d => d,
                        _ => (val as double?) ?? 0.0
                    };
                }).ToList();
            }

            return result;
        }
    }
}
