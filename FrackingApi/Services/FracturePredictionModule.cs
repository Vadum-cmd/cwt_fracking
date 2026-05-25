using FrackingApi.Models;

namespace FrackingApi.Services
{
    public class FracturePredictionModule
    {
        private readonly BreakdownDetector _detector;
        private readonly FractureConds _fractureConds;

        public Dictionary<string, List<DateTime>> DetectedBreakdowns { get; private set; } = new();
        public Dictionary<string, double> FavorableConditions { get; set; } = new();

        public FracturePredictionModule()
        {
            _detector = new BreakdownDetector();
            _fractureConds = new FractureConds();
        }

        public void DetectBreakdownsForFiles(Dictionary<string, List<WellDataRecord>> files)
        {
            DetectedBreakdowns.Clear();

            foreach (var kvp in files)
            {
                var breakdowns = _detector.DetectFractureMoments(kvp.Value);
                DetectedBreakdowns[kvp.Key] = breakdowns;
            }
        }

        public void AnalyzeFavorableConditions(Dictionary<string, List<WellDataRecord>> files)
        {
            var allData = new List<List<WellDataRecord>>();
            var allBreakdowns = new List<List<DateTime>>();

            foreach (var kvp in files)
            {
                if (!DetectedBreakdowns.TryGetValue(kvp.Key, out var breakdowns))
                    continue;

                allData.Add(kvp.Value);
                allBreakdowns.Add(breakdowns);
            }

            _fractureConds.AnalyzeMultipleFiles(allData, allBreakdowns);
            FavorableConditions = _fractureConds.AverageSlopesAcrossFiles;
        }

        public (List<DateTime> Darcy, List<DateTime> Trend) ApplyConditionsToNewFile(List<WellDataRecord> newFileData)
        {
            if (FavorableConditions == null || FavorableConditions.Count == 0)
                throw new InvalidOperationException("Сприятливі умови ще не були проаналізовані.");

            var breakdownsDarcy = _detector.DetectFractureMoments(newFileData);
            var breakdownsTrend = new List<DateTime>();

            int windowSeconds = 60;
            int offsetSeconds = 30;

            for (int i = 0; i < newFileData.Count; i++)
            {
                var currentTime = newFileData[i].Time;
                var windowStart = currentTime.AddSeconds(-windowSeconds);

                var windowData = newFileData
                    .Where(r => r.Time >= windowStart && r.Time <= currentTime)
                    .ToList();

                if (windowData.Count < 2)
                    continue;

                var condition = _fractureConds.CalculateSlopes(windowData);

                if (_fractureConds.IsSimilarToFavorable(condition, FavorableConditions))
                {
                    var recordAfterOffset = newFileData.FirstOrDefault(r => r.Time >= currentTime.AddSeconds(offsetSeconds));
                    if (recordAfterOffset != null)
                        breakdownsTrend.Add(recordAfterOffset.Time);
                }
            }

            return (breakdownsDarcy, breakdownsTrend);
        }
    }
}
