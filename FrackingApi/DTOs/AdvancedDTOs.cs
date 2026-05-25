namespace FrackingApi.DTOs;

// ── Breakdown Advanced ──────────────────────────────────────────────────────

public record BreakdownPhaseDto(string Name, double Time, int Index);

public record BreakdownEventDto(
    int StartIndex, int EndIndex,
    double StartTime, double EndTime,
    double Capacity, bool IsTooSmall, bool IsLarge);

public class BreakdownAdvancedRequest
{
    public string FileName { get; set; } = "";
    public double AverageIntervalSlurryRate { get; set; } = 10;
    public double AverageIntervalTreatingPressure { get; set; } = 10;
    public double PropConMinThreshold { get; set; } = 0.01;
    public int VolumeLeapsScanInterval { get; set; } = 5;
    public double WellBoreVolumeCoefficient { get; set; } = 1;
    public double OutputVolumeBreakdownThreshold { get; set; } = 0.001;
    public double MaxTimeoutBetweenBreakdowns { get; set; } = 15;
    public double RateAndPressureDerAverageInterval { get; set; } = 5;
    public double SlurRateDerThreshold { get; set; } = 0.05;
    public double TreatingPressureDerThreshold { get; set; } = 1;
    public double RateAndPressureAverageInterval { get; set; } = 5;
    public double AverageRateBreakdownFilterThreshold { get; set; } = 10;
    public double AveragePressureBreakdownFilterThreshold { get; set; } = 3000;
    public double BreakdownCapacityThreshold { get; set; } = 0.2;
    public double FppTimeInterval { get; set; } = 10;
    public double FppVolumePerSecondThreshold { get; set; } = 0.02;
    public double FppAveragePressureThreshold { get; set; } = 100;
    public double PropantPumpingInterval { get; set; } = 10;
    public double PropantPumpingRateThreshold { get; set; } = 0.5;
    public double PerforationsDepth { get; set; } = 8450;
    public double FiltrationArea { get; set; } = 100;
    public double ReservoirPressure { get; set; } = 4000;
    public double FracturingFluidViscosity { get; set; } = 15;
    public double FracturingFluidDensity { get; set; } = 1020;
    public int IntervalAveragingPermeability { get; set; } = 20;
    public int PermeabilityDerivativeAveragingInterval { get; set; } = 10;
    public double PermeabilityDerivativeThreshold { get; set; } = 0.02;
    public bool UsePermeabilityModel { get; set; } = true;
    public bool ApplyFilters { get; set; } = true;
}

public class BreakdownAdvancedResponse
{
    public List<double> Times { get; set; } = new();
    public List<double> TreatingPressure { get; set; } = new();
    public List<double> SlurryRate { get; set; } = new();
    public List<double?> Permeability { get; set; } = new();
    public List<double?> PermeabilitySmoothed { get; set; } = new();
    public List<double> DeltaVTimes { get; set; } = new();
    public List<double> DeltaVPressure { get; set; } = new();
    public List<double> DeltaVInput { get; set; } = new();
    public List<double> DeltaVOutput { get; set; } = new();
    public List<BreakdownPhaseDto> Phases { get; set; } = new();
    public List<BreakdownEventDto> Breakdowns { get; set; } = new();
    public string Log { get; set; } = "";
}

// ── Depth Shifting ──────────────────────────────────────────────────────────

public class DepthShiftingRequest
{
    public string SourceFileName { get; set; } = "";
    public string SourceParam { get; set; } = "TrPress";
    public string TargetFileName { get; set; } = "";
    public string TargetParam { get; set; } = "TrPress";
    public double BetaMax { get; set; } = 50;
    public double BetaDerivativeMax { get; set; } = 0.5;
    public int BetaLocalHalfIntervalCount { get; set; } = 3;
    public int BetaValueStepCount { get; set; } = 5;
    public double BetaStep { get; set; } = 100;
    public int BetaStepCount { get; set; } = 1;
    public bool IsReverse { get; set; } = false;
    public int MaxPoints { get; set; } = 300;
}

public class DepthShiftingResponse
{
    public List<double> SourceX { get; set; } = new();
    public List<double> SourceY { get; set; } = new();
    public List<double> TargetX { get; set; } = new();
    public List<double> TargetY { get; set; } = new();
    public List<double> ShiftedX { get; set; } = new();
    public List<double> BetaX { get; set; } = new();
    public List<double> BetaY { get; set; } = new();
    public List<double> BetaDerivativeX { get; set; } = new();
    public List<double> BetaDerivativeY { get; set; } = new();
}

// ── Formation Picking ───────────────────────────────────────────────────────

public class FormationPickingRequest
{
    public string SourceFileName { get; set; } = "";
    public string TargetFileName { get; set; } = "";
    public double DepthStepFt { get; set; } = 0.1;
    public double SigmaFt { get; set; } = 3;
    public double MaxLagFt { get; set; } = 6;
    public double CuttingFt { get; set; } = 2;
    public int DrawStep { get; set; } = 5;
}

public class CorrelationPoint
{
    public double SourceDepth { get; set; }
    public double TargetDepth { get; set; }
    public double SourceGr { get; set; }
    public double TargetGr { get; set; }
}

public class FormationPickingResponse
{
    public List<double> SourceDepth { get; set; } = new();
    public List<double> SourceGr { get; set; } = new();
    public List<double> TargetDepth { get; set; } = new();
    public List<double> TargetGr { get; set; } = new();
    public List<double> ShiftedDepth { get; set; } = new();
    public List<double> ShiftedGr { get; set; } = new();
    public List<CorrelationPoint> CorrelationLines { get; set; } = new();
    public List<double> QualityX { get; set; } = new();
    public List<double> QualityY { get; set; } = new();
}
