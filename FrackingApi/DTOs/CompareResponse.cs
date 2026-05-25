namespace FrackingApi.DTOs
{
    public record AnalyzeFavorableResponse(
        Dictionary<string, double> FavorableConditions,
        int TrainingFileCount,
        int ParameterCount
    );

    public record ResampledChartData(
        List<string> Times,
        List<double> TrPress,
        List<double> SlurRate
    );

    public record CompareResponse(
        string FileName,
        List<string> BreakdownsDarcy,
        List<string> BreakdownsTrend,
        double? HausdorffDistanceSeconds,
        int DarcyCount,
        int TrendCount,
        ResampledChartData ResampledData
    );
}
