namespace FrackingApi.Services
{
    public class HausdorffDist
    {
        public double? GetHausdorffDist(List<DateTime> darcy, List<DateTime> trends)
        {
            if (darcy.Count == 0 || trends.Count == 0)
                return null;

            double maxDarcyToTrends = darcy.Max(d => trends.Min(t => Math.Abs((d - t).TotalSeconds)));
            double maxTrendsToDarcy = trends.Max(t => darcy.Min(d => Math.Abs((t - d).TotalSeconds)));

            return Math.Max(maxDarcyToTrends, maxTrendsToDarcy);
        }
    }
}
