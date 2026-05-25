using System.Globalization;

namespace FrackingApi.Services;

/// <summary>
/// Pure-C# formation correlation (replaces the native geologyMathLib.dll).
/// For each source depth point, finds the best-matching target depth via a
/// sliding-window L2 × Pearson metric (lag-matrix DTW approach).
/// </summary>
public class FormationPickingService
{
    public record WellLog(double[] Depth, double[] Gr);

    public class CorrelationResult
    {
        public WellLog Source = new([], []);
        public WellLog Target = new([], []);
        public double[] ShiftedDepth = [];
        public int[] Map = [];          // map[i] = offset in target for source index i
        public double[] L2Quality = [];
        public double[] PearsonQuality = [];
    }

    // ── Public entry point ───────────────────────────────────────────────────

    public CorrelationResult Correlate(
        double[] srcDepth, double[] srcGr,
        double[] tgtDepth, double[] tgtGr,
        double depthStep, double sigmaFt, double maxLagFt, double cuttingFt)
    {
        var (pdSrc, pgSrc) = PrepareData(srcDepth, srcGr, depthStep);
        var (pdTgt, pgTgt) = PrepareData(tgtDepth, tgtGr, depthStep);

        double dH = pdSrc.Length > 1 ? pdSrc[1] - pdSrc[0] : depthStep;
        int sampleCut = (int)(cuttingFt / dH);
        int maxLag = (int)(maxLagFt / dH);

        var map = ComputeMap(pgSrc, pgTgt, sampleCut, sigmaFt / dH, maxLag);

        int n = pdSrc.Length;
        double[] shifted = new double[n];
        for (int i = 0; i < n; i++)
        {
            int ti = i + map[i];
            shifted[i] = ti >= 0 && ti < pdTgt.Length ? pdTgt[ti] : pdSrc[i];
        }

        var (l2q, pq) = ComputeQuality(pgSrc, pgTgt, map, sampleCut, (int)(sigmaFt / dH));

        return new CorrelationResult
        {
            Source = new WellLog(pdSrc, pgSrc),
            Target = new WellLog(pdTgt, pgTgt),
            ShiftedDepth = shifted,
            Map = map,
            L2Quality = l2q,
            PearsonQuality = pq
        };
    }

    // ── Data loading ─────────────────────────────────────────────────────────

    public static (double[] depth, double[] gr) LoadFromText(string text)
    {
        var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        var depth = new List<double>();
        var gr = new List<double>();
        foreach (var line in lines)
        {
            var parts = line.Split(new[] { '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2
                && double.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out double d)
                && double.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double g))
            { depth.Add(d); gr.Add(g); }
        }
        return ([.. depth], [.. gr]);
    }

    // ── prepareData ──────────────────────────────────────────────────────────

    private static (double[] x, double[] y) PrepareData(double[] x, double[] y, double step)
    {
        const double NO_VALUE = -100;
        int s = 0, e = y.Length - 1;
        while (s < y.Length && y[s] < NO_VALUE) s++;
        while (e >= 0 && y[e] < NO_VALUE) e--;
        if (s > e) return (x, y);

        double a = x[s], b = x[e];
        int N = Math.Max(2, (int)((b - a) / step));
        double[] px = new double[N];
        for (int i = 0; i < N; i++) px[i] = a + i * step;

        double[] py = LinearInterp(x[s..(e + 1)], y[s..(e + 1)], px);
        return (px, py);
    }

    private static double[] LinearInterp(double[] xSrc, double[] ySrc, double[] xOut)
    {
        var res = new double[xOut.Length];
        int j = 0;
        for (int i = 0; i < xOut.Length; i++)
        {
            while (j < xSrc.Length - 1 && xSrc[j + 1] < xOut[i]) j++;
            if (j >= xSrc.Length - 1) { res[i] = ySrc[^1]; continue; }
            double t = (xSrc[j + 1] - xSrc[j]) < 1e-12 ? 0
                : (xOut[i] - xSrc[j]) / (xSrc[j + 1] - xSrc[j]);
            res[i] = ySrc[j] + t * (ySrc[j + 1] - ySrc[j]);
        }
        return res;
    }

    // ── Lag-matrix DTW ───────────────────────────────────────────────────────

    private static int[] ComputeMap(double[] src, double[] tgt, int cut, double sigma, int maxLag)
    {
        int n = src.Length;
        int lagLen = 2 * maxLag + 1;

        // Build lag matrix: for each (row=source_idx, col=lag) → combined cost
        double[] lagMat = new double[n * lagLen];

        for (int c = 0; c < n; c++)
        {
            int winHalf = (int)(sigma * 2);
            for (int l = -maxLag; l <= maxLag; l++)
            {
                double l2 = 0, pearson = 0;
                double sumA = 0, sumB = 0, sumA2 = 0, sumB2 = 0, sumAB = 0;
                int cnt = 0;
                for (int k = -winHalf; k <= winHalf; k++)
                {
                    int si = c + k;
                    int ti = c + k + l;
                    if (si < 0 || si >= n || ti < 0 || ti >= tgt.Length) continue;
                    double a = src[si], b = tgt[ti];
                    double diff = a - b;
                    l2 += diff * diff;
                    sumA += a; sumB += b; sumA2 += a * a; sumB2 += b * b; sumAB += a * b;
                    cnt++;
                }
                if (cnt > 0)
                {
                    l2 /= cnt;
                    double denom = Math.Sqrt((sumA2 - sumA * sumA / cnt) * (sumB2 - sumB * sumB / cnt));
                    pearson = denom > 1e-10 ? (sumAB - sumA * sumB / cnt) / denom : 0;
                }
                double combined = l2 * (1 - Math.Max(0, pearson));
                lagMat[(maxLag + l) * n + c] = combined;
            }
        }

        // DTW forward pass along depth axis
        double[] dist = (double[])lagMat.Clone();
        for (int c = 1; c < n; c++)
        {
            for (int r = 0; r < lagLen; r++)
            {
                double minPrev = dist[r * n + c - 1];
                if (r > 0) minPrev = Math.Min(minPrev, dist[(r - 1) * n + c - 1]);
                if (r < lagLen - 1) minPrev = Math.Min(minPrev, dist[(r + 1) * n + c - 1]);
                dist[r * n + c] += minPrev;
            }
        }

        // Backtrack
        int[] map = new int[n];
        // find best lag at last column
        int bestL = 0;
        double bestV = double.MaxValue;
        for (int r = 0; r < lagLen; r++)
            if (dist[r * n + n - 1] < bestV) { bestV = dist[r * n + n - 1]; bestL = r; }

        map[n - 1] = bestL - maxLag;
        for (int c = n - 2; c >= 0; c--)
        {
            int r = bestL;
            double cur = dist[r * n + c];
            if (r > 0 && dist[(r - 1) * n + c] < cur) { cur = dist[(r - 1) * n + c]; bestL = r - 1; }
            if (r < lagLen - 1 && dist[(r + 1) * n + c] < cur) { bestL = r + 1; }
            map[c] = bestL - maxLag;
        }

        return map;
    }

    private static (double[] l2, double[] pearson) ComputeQuality(
        double[] src, double[] tgt, int[] map, int cut, int sigma)
    {
        int n = src.Length;
        double[] l2 = new double[n], pearson = new double[n];
        int win = Math.Max(1, sigma * 2);
        for (int c = 0; c < n; c++)
        {
            double sumA = 0, sumB = 0, sumA2 = 0, sumB2 = 0, sumAB = 0, sumL2 = 0;
            int cnt = 0;
            for (int k = -win; k <= win; k++)
            {
                int si = c + k, ti = c + k + map[c];
                if (si < 0 || si >= n || ti < 0 || ti >= tgt.Length) continue;
                double a = src[si], b = tgt[ti], d = a - b;
                sumL2 += d * d; sumA += a; sumB += b;
                sumA2 += a * a; sumB2 += b * b; sumAB += a * b; cnt++;
            }
            l2[c] = cnt > 0 ? sumL2 / cnt : 0;
            double denom = cnt > 0 ? Math.Sqrt((sumA2 - sumA * sumA / cnt) * (sumB2 - sumB * sumB / cnt)) : 0;
            pearson[c] = denom > 1e-10 ? (sumAB - sumA * sumB / cnt) / denom : 0;
        }
        return (l2, pearson);
    }
}
