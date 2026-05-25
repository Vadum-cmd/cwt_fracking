using FrackingApi.DTOs;
using FrackingApi.Services;
using FrackingApi.Session;
using Microsoft.AspNetCore.Mvc;

namespace FrackingApi.Controllers;

[ApiController]
[Route("api/breakdown-advanced")]
public class BreakdownAdvancedController : ControllerBase
{
    private readonly WellDataSession _session;
    private readonly BreakdownDetectorAdvancedService _svc;

    public BreakdownAdvancedController(WellDataSession session)
    {
        _session = session;
        _svc = new BreakdownDetectorAdvancedService();
    }

    [HttpPost("analyze")]
    public IActionResult Analyze([FromHeader(Name = "X-Session-Id")] string sessionId,
                                  [FromBody] BreakdownAdvancedRequest req)
    {
        var files = _session.GetFiles(sessionId);
        if (!files.TryGetValue(req.FileName, out var data))
            return NotFound($"File '{req.FileName}' not found in session");

        var p = new BreakdownDetectorAdvancedService.Params
        {
            AvgIntervalSlurryRate = req.AverageIntervalSlurryRate,
            AvgIntervalTreatPress = req.AverageIntervalTreatingPressure,
            PropConMinThreshold = req.PropConMinThreshold,
            VolumeLeapsScanInterval = req.VolumeLeapsScanInterval,
            WellBoreVolumeCoefficient = req.WellBoreVolumeCoefficient,
            OutputVolumeBreakdownThreshold = req.OutputVolumeBreakdownThreshold,
            MaxTimeoutBetweenBreakdowns = req.MaxTimeoutBetweenBreakdowns,
            RatePressDerAvgInterval = req.RateAndPressureDerAverageInterval,
            SlurRateDerThreshold = req.SlurRateDerThreshold,
            TrPressDerThreshold = req.TreatingPressureDerThreshold,
            RatePressAvgInterval = req.RateAndPressureAverageInterval,
            AvgRateBreakdownFilterThreshold = req.AverageRateBreakdownFilterThreshold,
            AvgPressureBreakdownFilterThreshold = req.AveragePressureBreakdownFilterThreshold,
            BreakdownCapacityThreshold = req.BreakdownCapacityThreshold,
            FppTimeInterval = req.FppTimeInterval,
            FppVolumePerSecondThreshold = req.FppVolumePerSecondThreshold,
            FppAvgPressureThreshold = req.FppAveragePressureThreshold,
            PropantPumpingInterval = req.PropantPumpingInterval,
            PropantPumpingRateThreshold = req.PropantPumpingRateThreshold,
            PerforationsDepth = req.PerforationsDepth,
            FiltrationArea = req.FiltrationArea,
            ReservoirPressure = req.ReservoirPressure,
            FracturingFluidViscosity = req.FracturingFluidViscosity,
            FracturingFluidDensity = req.FracturingFluidDensity,
            IntervalAvgPermeability = req.IntervalAveragingPermeability,
            PermDerivativeAvgInterval = req.PermeabilityDerivativeAveragingInterval,
            PermDerivativeThreshold = req.PermeabilityDerivativeThreshold,
            UsePermeabilityModel = req.UsePermeabilityModel,
            ApplyFilters = req.ApplyFilters
        };

        try
        {
            var result = _svc.Analyze(data, p);

            int maxPts = 500;
            int skip = Math.Max(1, result.Times.Length / maxPts);

            var resp = new BreakdownAdvancedResponse
            {
                Times = result.Times.Where((_, i) => i % skip == 0).ToList(),
                TreatingPressure = result.TreatingPressure.Where((_, i) => i % skip == 0).ToList(),
                SlurryRate = result.SlurryRate.Where((_, i) => i % skip == 0).ToList(),
                Permeability = result.Permeability.Where((_, i) => i % skip == 0).ToList(),
                PermeabilitySmoothed = result.PermeabilitySmoothed.Where((_, i) => i % skip == 0).ToList(),
                DeltaVTimes = result.DvTimes.ToList(),
                DeltaVPressure = result.DvPressure.ToList(),
                DeltaVInput = result.DvInput.ToList(),
                DeltaVOutput = result.DvOutput.ToList(),
                Phases = result.Phases.Select(ph => new BreakdownPhaseDto(ph.Name, ph.Time, ph.Index)).ToList(),
                Breakdowns = result.Breakdowns.Select(b => new BreakdownEventDto(
                    b.StartIndex, b.EndIndex, b.StartTime, b.EndTime,
                    b.Capacity, b.IsTooSmall, b.IsLarge)).ToList()
            };
            return Ok(resp);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
