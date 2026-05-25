namespace FrackingApi.DTOs
{
    public record UploadedFileInfo(string Name, int RecordCount);

    public record UploadResponse(
        string SessionId,
        List<UploadedFileInfo> UploadedFiles,
        int TotalFiles
    );
}
