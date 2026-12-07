using FrackingApi.Models;

namespace FrackingApi.Services;

public class WaveletDwtService
{
    public record WaveletAnalysisResult(
        List<string> Times,
        List<double> OriginalSignal,
        List<double> Approximation,
        Dictionary<int, List<double>> Details,
        List<WaveletAnomaly> Anomalies
    );

    public record WaveletAnomaly(
        int Index,
        string Time,
        int Level,
        double Value,
        double ZScore
    );

    // Orthonormal Daubechies decomposition low-pass filters (LoD)
    private static readonly Dictionary<string, double[]> DaubechiesLoD = new(StringComparer.OrdinalIgnoreCase)
    {
        ["db1"] = NormalizeFilter([0.7071067811865476, 0.7071067811865476]),
        ["db2"] = NormalizeFilter([-0.1294095225512604, 0.2241438680420134, 0.8365163037378079, 0.4829629131445341]),
        ["db4"] = NormalizeFilter([
            -0.0105974017850690, 0.0328830116668852, 0.0308413818355607, -0.1870348117190931,
            -0.0279837694168599, 0.6308807679298589, 0.7148465705529157, 0.2303778133088965
        ]),
        ["db7"] = NormalizeFilter([
            -0.0004021999109356, 0.0014384434561602, 0.0002802711469952, -0.0067432994492038,
            0.0033443678180992, 0.0172579772926947, -0.0211625411997367, -0.0253528459792074,
            0.0684439022668104, 0.0037117031943787, -0.1636493561371130, 0.1056777908483995,
            0.5754802483786875, 0.6656455188015111, 0.3125711302274907, 0.0566037252157631
        ]),
    };

    public static IReadOnlyCollection<string> SupportedWavelets => DaubechiesLoD.Keys;

    public WaveletAnalysisResult Analyze(
        List<WellDataRecord> records,
        string parameter = "BhPress",
        string wavelet = "db7",
        int maxLevel = 5,
        double anomalyZThreshold = 4.0,
        int maxChartPoints = 600)
    {
        if (records.Count == 0)
            return new WaveletAnalysisResult([], [], [], new(), []);

        if (!DaubechiesLoD.TryGetValue(wavelet, out var loD))
            loD = DaubechiesLoD["db7"];

        maxLevel = Math.Clamp(maxLevel, 1, 8);

        var (hiD, loR, hiR) = BuildFilterBank(loD);

        double[] signal = records.Select(r => ExtractParam(r, parameter)).ToArray();
        int n = signal.Length;

        // Multi-level decomposition
        var detailCoeffs = new List<double[]>(maxLevel);
        var lengths = new List<int>(maxLevel + 1) { n };
        double[] current = signal;

        for (int lvl = 0; lvl < maxLevel; lvl++)
        {
            if (current.Length < 2) break;
            var (cA, cD) = DwtStep(current, loD, hiD);
            detailCoeffs.Add(cD);
            lengths.Add(cA.Length);
            current = cA;
        }

        int actualLevels = detailCoeffs.Count;

        // Reconstruct each detail level d_j at full original length
        var reconstructedDetails = new Dictionary<int, double[]>();
        for (int lvl = 0; lvl < actualLevels; lvl++)
        {
            double[] d = detailCoeffs[lvl];
            for (int up = lvl; up >= 0; up--)
            {
                int targetLen = lengths[up];
                d = IdwtStep(
                    up == lvl ? new double[d.Length] : d,
                    up == lvl ? d : new double[d.Length],
                    loR, hiR, targetLen);
            }
            reconstructedDetails[lvl + 1] = d;
        }

        // Reconstruct final approximation a_J at full original length
        double[] approx = current;
        for (int up = actualLevels - 1; up >= 0; up--)
        {
            int targetLen = lengths[up];
            approx = IdwtStep(approx, new double[approx.Length], loR, hiR, targetLen);
        }

        // Detect anomalies using robust MAD and excluding boundary artifacts
        var anomalies = new List<WaveletAnomaly>();
        foreach (var (lvl, d) in reconstructedDetails)
        {
            // Boundary cone of influence where filter reflection creates startup/shutdown spikes
            int edgeMargin = Math.Min(n / 10, (loD.Length / 2) * (1 << lvl));
            int validStart = edgeMargin;
            int validEnd = n - edgeMargin;

            if (validEnd - validStart < 10) continue;

            var interior = d.Skip(validStart).Take(validEnd - validStart).ToArray();
            double median = ComputeMedian(interior);
            double mad = ComputeMedian(interior.Select(v => Math.Abs(v - median)).ToArray());

            // Consistent estimator for standard deviation under normal distribution
            double robustStd = 1.4826 * mad;
            if (robustStd < 1e-9) continue;

            int minGap = Math.Max(5, n / 100);
            int lastIdx = -minGap;

            for (int i = validStart; i < validEnd; i++)
            {
                double z = Math.Abs(d[i] - median) / robustStd;
                if (z >= anomalyZThreshold && i - lastIdx >= minGap)
                {
                    anomalies.Add(new WaveletAnomaly(
                        i,
                        records[i].Time.ToString("HH:mm:ss"),
                        lvl,
                        Math.Round(d[i], 4),
                        Math.Round(z, 2)
                    ));
                    lastIdx = i;
                }
            }
        }

        // Downsample for chart while preserving peaks in each bin
        var indices = BuildBinIndices(n, maxChartPoints);
        var timesOut = indices.Select(i => records[i].Time.ToString("HH:mm:ss")).ToList();
        var origOut = indices.Select(i => Math.Round(signal[i], 3)).ToList();
        var approxOut = indices.Select(i => Math.Round(approx[i], 3)).ToList();

        var detailsOut = new Dictionary<int, List<double>>();
        foreach (var (lvl, d) in reconstructedDetails)
        {
            detailsOut[lvl] = DownsamplePeakPreserving(d, n, maxChartPoints);
        }

        return new WaveletAnalysisResult(timesOut, origOut, approxOut, detailsOut, anomalies);
    }

    private static double[] NormalizeFilter(double[] coeffs)
    {
        double norm = Math.Sqrt(coeffs.Sum(c => c * c));
        return norm > 0 ? coeffs.Select(c => c / norm).ToArray() : coeffs;
    }

    private static double ComputeMedian(double[] values)
    {
        if (values.Length == 0) return 0;
        var sorted = (double[])values.Clone();
        Array.Sort(sorted);
        int mid = sorted.Length / 2;
        return sorted.Length % 2 == 0
            ? (sorted[mid - 1] + sorted[mid]) / 2.0
            : sorted[mid];
    }

    private static (double[] hiD, double[] loR, double[] hiR) BuildFilterBank(double[] loD)
    {
        int len = loD.Length;
        var hiD = new double[len];
        var loR = new double[len];
        var hiR = new double[len];

        for (int k = 0; k < len; k++)
        {
            loR[k] = loD[len - 1 - k];
            hiD[k] = (k % 2 == 0 ? 1.0 : -1.0) * loD[len - 1 - k];
            hiR[k] = (k % 2 == 0 ? -1.0 : 1.0) * loD[k];
        }
        return (hiD, loR, hiR);
    }

    private static (double[] cA, double[] cD) DwtStep(double[] x, double[] loD, double[] hiD)
    {
        int n = x.Length;
        int fLen = loD.Length;
        int outLen = (n + fLen - 1) / 2;
        var cA = new double[outLen];
        var cD = new double[outLen];

        for (int i = 0; i < outLen; i++)
        {
            int baseIdx = 2 * i + 1;
            double sumA = 0, sumD = 0;
            for (int k = 0; k < fLen; k++)
            {
                int idx = ReflectIndex(baseIdx - k, n);
                sumA += x[idx] * loD[k];
                sumD += x[idx] * hiD[k];
            }
            cA[i] = sumA;
            cD[i] = sumD;
        }
        return (cA, cD);
    }

    private static double[] IdwtStep(double[] cA, double[] cD, double[] loR, double[] hiR, int targetLen)
    {
        int fLen = loR.Length;
        var result = new double[targetLen];
        int cLen = cA.Length;

        for (int i = 0; i < cLen; i++)
        {
            for (int k = 0; k < fLen; k++)
            {
                int pos = 2 * i + k - (fLen - 2);
                if (pos >= 0 && pos < targetLen)
                {
                    result[pos] += cA[i] * loR[k] + cD[i] * hiR[k];
                }
            }
        }
        return result;
    }

    private static int ReflectIndex(int idx, int n)
    {
        if (n <= 1) return 0;
        while (idx < 0 || idx >= n)
        {
            if (idx < 0) idx = -idx - 1;
            if (idx >= n) idx = 2 * n - idx - 1;
        }
        return idx;
    }

    private static List<int> BuildBinIndices(int n, int maxPoints)
    {
        if (n <= maxPoints) return Enumerable.Range(0, n).ToList();
        var list = new List<int>(maxPoints);
        double step = (double)(n - 1) / (maxPoints - 1);
        for (int i = 0; i < maxPoints; i++)
            list.Add((int)Math.Round(i * step));
        return list;
    }

    private static List<double> DownsamplePeakPreserving(double[] data, int n, int maxPoints)
    {
        if (n <= maxPoints) return data.Select(v => Math.Round(v, 4)).ToList();
        var result = new List<double>(maxPoints);
        double binSize = (double)n / maxPoints;
        for (int i = 0; i < maxPoints; i++)
        {
            int start = (int)(i * binSize);
            int end = Math.Min(n, (int)((i + 1) * binSize));
            double peak = data[start];
            for (int j = start + 1; j < end; j++)
            {
                if (Math.Abs(data[j]) > Math.Abs(peak))
                    peak = data[j];
            }
            result.Add(Math.Round(peak, 4));
        }
        return result;
    }

    private static double ExtractParam(WellDataRecord r, string param) => param switch
    {
        "BhPress" => r.BhPress,
        "NetPress" => r.NetPress,
        "AnPress" => r.AnPress,
        "SlurRate" => r.SlurRate,
        _ => r.TrPress,
    };
}