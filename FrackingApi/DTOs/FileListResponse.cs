namespace FrackingApi.DTOs
{
    public record FileInfoDto(
        string Name,
        int RecordCount,
        string? FirstTime,
        string? LastTime
    );

    public record FileListResponse(List<FileInfoDto> Files);
}
