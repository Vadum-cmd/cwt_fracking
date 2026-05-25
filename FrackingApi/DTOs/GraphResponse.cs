namespace FrackingApi.DTOs
{
    public record DataInfo(
        int RecordCount,
        string StartTime,
        string EndTime,
        double DurationMinutes,
        int FractureCount
    );

    public record GraphResponse(
        string FileName,
        int TotalRecords,
        int ResampledCount,
        List<string> Times,
        Dictionary<string, List<double>> Series,
        List<string> FractureMoments,
        DataInfo DataInfo
    );
}
