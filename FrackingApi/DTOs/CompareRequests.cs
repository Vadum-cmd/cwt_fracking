namespace FrackingApi.DTOs
{
    public record AnalyzeFavorableRequest(List<string> TrainingFileNames);

    public record ApplyConditionsRequest(string TargetFileName);
}
