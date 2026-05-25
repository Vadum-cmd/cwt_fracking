using FrackingApi.Models;

namespace FrackingApi.Services
{
    public class FractureConds
    {
        public class FractureCondition
        {
            public DateTime BreakdownStart { get; set; }
            public Dictionary<string, double> Slopes { get; set; } = new();
        }

        public Dictionary<string, double> AverageSlopesAcrossFiles { get; private set; } = new();

        public List<FractureCondition> AnalyzePreBreakdownConditions(
            List<WellDataRecord> data,
            List<DateTime> breakdowns,
            int preBreakdownWindow = 30)
        {
            var conditions = new List<FractureCondition>();
            var sortedData = data.OrderBy(d => d.Time).ToList();

            foreach (var breakdown in breakdowns)
            {
                var windowStart = breakdown - TimeSpan.FromSeconds(preBreakdownWindow);
                var windowData = sortedData
                    .Where(r => r.Time >= windowStart && r.Time <= breakdown)
                    .ToList();

                if (windowData.Count < 2)
                    continue;

                var slopes = new Dictionary<string, double>();
                AnalyzeSlope(slopes, "BhPress", windowData, windowStart, r => r.BhPress);
                AnalyzeSlope(slopes, "SlurRate", windowData, windowStart, r => r.SlurRate);
                AnalyzeSlope(slopes, "CfldRate", windowData, windowStart, r => r.CfldRate);
                AnalyzeSlope(slopes, "NetPress", windowData, windowStart, r => r.NetPress);

                conditions.Add(new FractureCondition { BreakdownStart = breakdown, Slopes = slopes });
            }

            return conditions;
        }

        public Dictionary<string, double> CalculateSlopes(List<WellDataRecord> windowData)
        {
            var slopes = new Dictionary<string, double>();
            var startTime = windowData.First().Time;

            AnalyzeSlopeFromStart(slopes, "BhPress", windowData, startTime, r => r.BhPress);
            AnalyzeSlopeFromStart(slopes, "SlurRate", windowData, startTime, r => r.SlurRate);
            AnalyzeSlopeFromStart(slopes, "CfldRate", windowData, startTime, r => r.CfldRate);
            AnalyzeSlopeFromStart(slopes, "NetPress", windowData, startTime, r => r.NetPress);

            return slopes;
        }

        public bool IsSimilarToFavorable(Dictionary<string, double> candidate, Dictionary<string, double> favorable,
            double tolerance = 0.1, double absoluteTolerance = 0.01, double requiredMatchRatio = 0.9)
        {
            int total = favorable.Count;
            int matches = 0;

            foreach (var kvp in favorable)
            {
                string param = kvp.Key;
                double favorableSlope = kvp.Value;

                if (!candidate.TryGetValue(param, out double testSlope))
                    continue;

                if (double.IsNaN(testSlope) || double.IsNaN(favorableSlope))
                    continue;

                if (Math.Abs(favorableSlope) < 1e-4 && Math.Abs(testSlope) < 1e-4)
                {
                    matches++;
                    continue;
                }

                double absDiff = Math.Abs(testSlope - favorableSlope);
                double ratio = Math.Abs((testSlope - favorableSlope) / (Math.Abs(favorableSlope) + 1e-6));

                if (ratio <= tolerance || absDiff <= absoluteTolerance)
                    matches++;
            }

            return (double)matches / total >= requiredMatchRatio;
        }

        public void AnalyzeMultipleFiles(
            List<List<WellDataRecord>> allFilesData,
            List<List<DateTime>> allBreakdowns,
            int preBreakdownWindow = 30)
        {
            var slopeSums = new Dictionary<string, double>();
            var slopeCounts = new Dictionary<string, int>();

            for (int i = 0; i < allFilesData.Count; i++)
            {
                var conditions = AnalyzePreBreakdownConditions(allFilesData[i], allBreakdowns[i], preBreakdownWindow);

                foreach (var cond in conditions)
                {
                    foreach (var kvp in cond.Slopes)
                    {
                        if (double.IsNaN(kvp.Value)) continue;

                        if (!slopeSums.ContainsKey(kvp.Key))
                        {
                            slopeSums[kvp.Key] = 0;
                            slopeCounts[kvp.Key] = 0;
                        }

                        slopeSums[kvp.Key] += kvp.Value;
                        slopeCounts[kvp.Key]++;
                    }
                }
            }

            AverageSlopesAcrossFiles = slopeSums.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value / slopeCounts[kvp.Key]);
        }

        private static void AnalyzeSlope(Dictionary<string, double> slopes, string name,
            List<WellDataRecord> windowData, DateTime windowStart, Func<WellDataRecord, double> selector)
        {
            var points = windowData
                .Select(r => new { X = r.Time.Subtract(windowStart).TotalSeconds, Y = selector(r) })
                .ToList();

            slopes[name] = ComputeSlope(points.Select(p => (p.X, p.Y)).ToList());
        }

        private static void AnalyzeSlopeFromStart(Dictionary<string, double> slopes, string name,
            List<WellDataRecord> windowData, DateTime startTime, Func<WellDataRecord, double> selector)
        {
            var points = windowData
                .Select(r => (r.Time.Subtract(startTime).TotalSeconds, selector(r)))
                .ToList();

            slopes[name] = ComputeSlope(points);
        }

        private static double ComputeSlope(List<(double X, double Y)> points)
        {
            int n = points.Count;
            if (n < 2) return double.NaN;

            double sumX = points.Sum(p => p.X);
            double sumY = points.Sum(p => p.Y);
            double sumXY = points.Sum(p => p.X * p.Y);
            double sumXX = points.Sum(p => p.X * p.X);
            double denom = n * sumXX - sumX * sumX;

            if (Math.Abs(denom) < 1e-8) return double.NaN;

            return (n * sumXY - sumX * sumY) / denom;
        }
    }
}
