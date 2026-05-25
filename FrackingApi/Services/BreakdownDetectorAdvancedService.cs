using System.Globalization;
using System.Text.RegularExpressions;

namespace FrackingApi.Services;

public class BreakdownDetectorAdvancedService
{
    private static readonly Regex[] TrPressureRegex =
    {
        new(@"^\s*TR[\s,_]*PRESS\s*$", RegexOptions.IgnoreCase),
        new(@"\s*Treating[\s,_]*Pressure\s*", RegexOptions.IgnoreCase),
        new(@"^\s*Well\s*Head\s*Pressure\s*\(.+\)\s*$", RegexOptions.IgnoreCase)
    };
    private static readonly Regex[] SlurRateRegex =
    {
        new(@"^\s*SLUR[\s,_]*RATE\s*$", RegexOptions.IgnoreCase),
        new(@"\s*Slurry[\s,_]*Rate\s*", RegexOptions.IgnoreCase),
        new(@"^\s*Discharge\s*Rate\s*\(.+\)\s*$", RegexOptions.IgnoreCase)
    };
    private static readonly Regex[] TimeRegex =
    {
        new(@"^\s*Job[\s,_]*Time\s*$", RegexOptions.IgnoreCase),
        new(@"^\s*Time[\s,_]*$", RegexOptions.IgnoreCase)
    };
    private static readonly Regex[] PropConRegex =
    {
        new(@"^\s*PROP[\s,_]*CON\s*$", RegexOptions.IgnoreCase),
        new(@"\s*Slurry[\s,_]*Proppant\s*Con\s*", RegexOptions.IgnoreCase),
        new(@"\s*Slurry[\s,_]*Prop\s*Con\s*", RegexOptions.IgnoreCase),
        new(@"^\s*Blender\s*Conc\s*\(.+\)\s*$", RegexOptions.IgnoreCase)
    };
    private static readonly Regex[] BhPropConRegex =
    {
        new(@"^\s*BH[\s,_]*PROP\s*CON\s*$", RegexOptions.IgnoreCase),
        new(@"\s*BH[\s,_]*Proppant\s*Con\s*$", RegexOptions.IgnoreCase),
        new(@"^\s*BH\sSand\s*Conc\s*\(.+\)\s*$", RegexOptions.IgnoreCase)
    };

    public record BreakdownPhase(string Name, double Time, int Index);
    public record BreakdownEvent(int StartIndex, int EndIndex, double StartTime, double EndTime,
        double Capacity, bool IsTooSmall, bool IsLarge);

    public class Result
    {
        public double[] Times = [];
        public double[] TreatingPressure = [];
        public double[] SlurryRate = [];
        public double?[] Permeability = [];
        public double?[] PermeabilitySmoothed = [];
        public double[] DvTimes = [];
        public double[] DvPressure = [];
        public double[] DvInput = [];
        public double[] DvOutput = [];
        public List<BreakdownPhase> Phases = [];
        public List<BreakdownEvent> Breakdowns = [];
    }

    public class Params
    {
        public double AvgIntervalSlurryRate { get; set; } = 10;
        public double AvgIntervalTreatPress { get; set; } = 10;
        public double PropConMinThreshold { get; set; } = 0.01;
        public int VolumeLeapsScanInterval { get; set; } = 5;
        public double WellBoreVolumeCoefficient { get; set; } = 1;
        public double OutputVolumeBreakdownThreshold { get; set; } = 0.001;
        public double MaxTimeoutBetweenBreakdowns { get; set; } = 15;
        public double RatePressDerAvgInterval { get; set; } = 5;
        public double SlurRateDerThreshold { get; set; } = 0.05;
        public double TrPressDerThreshold { get; set; } = 1;
        public double RatePressAvgInterval { get; set; } = 5;
        public double AvgRateBreakdownFilterThreshold { get; set; } = 10;
        public double AvgPressureBreakdownFilterThreshold { get; set; } = 3000;
        public double BreakdownCapacityThreshold { get; set; } = 0.2;
        public double FppTimeInterval { get; set; } = 10;
        public double FppVolumePerSecondThreshold { get; set; } = 0.02;
        public double FppAvgPressureThreshold { get; set; } = 100;
        public double PropantPumpingInterval { get; set; } = 10;
        public double PropantPumpingRateThreshold { get; set; } = 0.5;
        public double PerforationsDepth { get; set; } = 8450;
        public double FiltrationArea { get; set; } = 100;
        public double ReservoirPressure { get; set; } = 4000;
        public double FracturingFluidViscosity { get; set; } = 15;
        public double FracturingFluidDensity { get; set; } = 1020;
        public int IntervalAvgPermeability { get; set; } = 20;
        public int PermDerivativeAvgInterval { get; set; } = 10;
        public double PermDerivativeThreshold { get; set; } = 0.02;
        public bool UsePermeabilityModel { get; set; } = true;
        public bool ApplyFilters { get; set; } = true;
    }

    private record BdInfo(int StartIndex, double StartTime);

    public Result Analyze(List<FrackingApi.Models.WellDataRecord> records, Params p)
    {
        if (records.Count < 2) throw new Exception("Not enough data");

        var t0 = records[0].Time;
        var times = records.Select(r => (r.Time - t0).TotalSeconds).ToList();
        var tp    = records.Select(r => r.TrPress).ToList();
        var slur  = records.Select(r => r.SlurRate).ToList();
        var pc    = records.Select(r => r.PropCon).ToList();
        var bh    = records.Select(r => r.BhPropCon).ToList();

        return AnalyzeCore(times, tp, slur, pc, bh, p);
    }

    public Result Analyze(Stream stream, Params p)
    {
        using var sr = new StreamReader(stream);
        var content = sr.ReadToEnd();
        var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 3) throw new Exception("File too short");

        var headers = lines[0].Split('\t', StringSplitOptions.RemoveEmptyEntries);
        int tpIdx = FindCol(headers, TrPressureRegex);
        int srIdx = FindCol(headers, SlurRateRegex);
        int tIdx = FindCol(headers, TimeRegex);
        int pcIdx = FindCol(headers, PropConRegex);
        int bhIdx = FindCol(headers, BhPropConRegex);

        if (tpIdx < 0) throw new Exception("TrPress column not found");
        if (srIdx < 0) throw new Exception("SlurRate column not found");
        if (tIdx < 0) throw new Exception("Time column not found");

        int startRow = lines.Length > 1 && !TryParse(lines[1].Split('\t')[Math.Min(tpIdx, lines[1].Split('\t').Length - 1)], out _) ? 2 : 1;

        var times = new List<double>();
        var tp = new List<double>();
        var slur = new List<double>();
        var pc = new List<double>();
        var bh = new List<double>();
        var splitter = new Regex(@"^\s*[_\-=]+\s*$");
        const string fmt = "MM:dd:yyyy:HH:mm:ss";
        DateTime? t0 = null;

        for (int r = startRow; r < lines.Length; r++)
        {
            var v = lines[r].Split('\t', StringSplitOptions.RemoveEmptyEntries);
            if (v.Length == 0 || splitter.IsMatch(v[0])) continue;
            int need = Math.Max(tpIdx, Math.Max(srIdx, tIdx));
            if (v.Length <= need) continue;

            double t;
            if (DateTime.TryParseExact(v[tIdx], fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            {
                t0 ??= new DateTime(dt.Year, dt.Month, dt.Day);
                t = (dt - t0.Value).TotalSeconds;
            }
            else if (!TryParse(v[tIdx], out t)) continue;

            if (!TryParse(v[tpIdx], out double tpv)) continue;
            if (!TryParse(v[srIdx], out double srv)) continue;

            times.Add(t); tp.Add(tpv); slur.Add(srv);
            pc.Add(pcIdx >= 0 && pcIdx < v.Length && TryParse(v[pcIdx], out double pv) ? pv : 0);
            bh.Add(bhIdx >= 0 && bhIdx < v.Length && TryParse(v[bhIdx], out double bv) ? bv : 0);
        }

        if (times.Count < 2) throw new Exception("Not enough data");

        return AnalyzeCore(times, tp, slur, pc, bh, p);
    }
    
    private Result AnalyzeCore(List<double> times, List<double> tp, List<double> slur,
                            List<double> pc, List<double> bh, Params p)
    {
        double[] ta = [.. times];
        double[] tpa = AvgCurve(ta, [.. tp], p.AvgIntervalTreatPress);
        double[] sra = AvgCurve(ta, [.. slur], p.AvgIntervalSlurryRate);
        double[] pca = [.. pc];
        double[] bha = [.. bh];
        int n = ta.Length;

        var phases = new Dictionary<string, int>
        {
            ["start"] = 0, ["end"] = n - 1,
            ["start_fluid_pumping"] = -1, ["start_1st_major_breakdown"] = -1,
            ["end_1st_major_breakdown"] = -1,
            ["start_propropant_first_stage_pumping"] = -1,
            ["start_propropant_first_stage_come_to_bottom"] = -1,
            ["start_propropant_pumping"] = -1, ["start_propropant_come_to_bottom"] = -1,
            ["ISIP"] = -1, ["ISIPplus5min"] = -1, ["ISIPplus10min"] = -1
        };

        // PropCon phases
            for (int i = 0; i < pca.Length; i++)
                if (pca[i] > p.PropConMinThreshold) { phases["start_propropant_first_stage_pumping"] = i; break; }
            for (int i = 0; i < bha.Length; i++)
                if (bha[i] > p.PropConMinThreshold) { phases["start_propropant_first_stage_come_to_bottom"] = i; break; }

        // Well bore volume
        double volume = 500;
        int ps = phases["start_propropant_first_stage_pumping"];
        int pb = phases["start_propropant_first_stage_come_to_bottom"];
        if (ps >= 0 && pb >= 0 && pb > ps)
        {
            volume = 0;
            for (int i = ps; i < pb; i++)
                volume += ((sra[i] + sra[i + 1]) / 2.0) * (ta[i + 1] - ta[i]);
            volume /= 60;
        }
        volume /= 8.3864;
        volume *= p.WellBoreVolumeCoefficient;

        // DeltaV
        int step = p.VolumeLeapsScanInterval;
        int newSize = Math.Max(1, n / step - 1);
        double[] dvT = new double[newSize], dvP = new double[newSize],
                 dvI = new double[newSize], dvO = new double[newSize];
        double waterCoef = 0.49e-9;

        for (int i = 0; i < newSize; i++)
        {
            int i1 = i * step, i2 = Math.Min(i1 + step, n - 1);
            dvT[i] = ta[i1];
            dvP[i] = -waterCoef * volume * (tpa[i2] - tpa[i1]) * 6894.757293178;
            double dvi = 0;
            for (int j = i1; j < i2; j++)
                dvi += ((sra[j] + sra[j + 1]) / 2.0) * (ta[j + 1] - ta[j]);
            dvi -= sra[i1] * (ta[i2] - ta[i1]);
            dvI[i] = dvi / (60 * 8.3864);
            dvO[i] = dvP[i] + dvI[i];
        }
        dvP = Smooth(dvP, 1); dvI = Smooth(dvI, 1); dvO = Smooth(dvO, 1);

        // FPP
        for (int i = 0; i < n; i++)
        {
            double integral = 0, avgP = tpa[i];
            double endT = ta[i] + p.FppTimeInterval;
            int j = i, nj = j + 1;
            while (nj < n && ta[nj] <= endT)
            {
                if (Math.Abs(ta[nj] - ta[j]) >= 1e-6)
                    integral += ((sra[nj] + sra[j]) / 2.0) * (ta[nj] - ta[j]);
                j = nj; nj++;
            }
            integral /= 60 * 8.3864;
            j = i; int cnt = 1;
            while (j + 1 < n && ta[j + 1] <= endT) { avgP += tpa[j + 1]; j++; cnt++; }
            avgP = avgP / cnt * 6894.757293178;
            if (integral > p.FppVolumePerSecondThreshold && avgP > p.FppAvgPressureThreshold)
            { phases["start_fluid_pumping"] = i; break; }
        }
        if (phases["start_fluid_pumping"] < 0) throw new Exception("FPP not found");

        // ISIP
        for (int i = n - 1; i >= 0; i--)
        {
            double integral = 0;
            double startT = ta[i] - p.FppTimeInterval;
            int j = i, pj = j - 1;
            while (pj >= 0 && ta[pj] >= startT)
            {
                if (Math.Abs(ta[j] - ta[pj]) >= 1e-6)
                    integral += ((sra[j] + sra[pj]) / 2.0) * (ta[j] - ta[pj]);
                j = pj; pj--;
            }
            integral /= 60 * 8.3864;
            if (integral > p.FppVolumePerSecondThreshold) { phases["ISIP"] = i; break; }
        }
        if (phases["ISIP"] >= 0)
            for (int i = phases["ISIP"] + 1; i < n; i++)
            {
                double dt = ta[i] - ta[phases["ISIP"]];
                if (dt > 5 * 60 && phases["ISIPplus5min"] < 0) phases["ISIPplus5min"] = i;
                if (dt > 10 * 60) { phases["ISIPplus10min"] = i; break; }
            }

        // Proppant pumping phases
            for (int i = 0; i < n; i++)
            {
                double avg = 0; double eT = ta[i] + p.PropantPumpingInterval;
                int j = i, c2 = 0;
                while (j < n && ta[j] <= eT) { avg += pca[j]; j++; c2++; }
                if (c2 > 0 && avg / c2 > p.PropantPumpingRateThreshold) { phases["start_propropant_pumping"] = i; break; }
            }
            for (int i = 0; i < n; i++)
            {
                double avg = 0; double eT = ta[i] + p.PropantPumpingInterval;
                int j = i, c2 = 0;
                while (j < n && ta[j] <= eT) { avg += bha[j]; j++; c2++; }
                if (c2 > 0 && avg / c2 > p.PropantPumpingRateThreshold) { phases["start_propropant_come_to_bottom"] = i; break; }
            }

        // Permeability
        double H_m = p.PerforationsDepth * 0.3048;
        double Ph = p.FracturingFluidDensity * 9.8 * H_m;
        double P_bot = p.ReservoirPressure * 6894.757293178;
        double miu = p.FracturingFluidViscosity / 1e3;
        int fppI = phases["start_fluid_pumping"];

        double[] perm = new double[n];
        for (int i = 0; i < n; i++)
        {
            if (i < fppI) { perm[i] = double.NaN; continue; }
            double _P = tpa[i] * 6894.757293178;
            double _Q = sra[i] / 8.3864 / 60;
            if (_P + Ph - P_bot < 0) { perm[i] = double.NaN; continue; }
            perm[i] = miu * _Q / (Math.Sqrt(4 * Math.PI * p.FiltrationArea) * (_P + Ph - P_bot));
            perm[i] = perm[i] / 9.869233e-13 * 1000;
        }
        double[] permSm = SmoothNaN(perm, p.IntervalAvgPermeability);

        // Breakdown detection
        var evts = new List<BreakdownEvent>();
        BdInfo? cur = null;
        int fpp = phases["start_fluid_pumping"], endI = phases["end"];

        if (p.UsePermeabilityModel)
        {
            int endSearch = endI - p.PermDerivativeAvgInterval;
            for (int i = fpp; i < endSearch; i++)
            {
                double pdAvg = 0; int c2 = 0;
                for (int j = i; j < Math.Min(n - 1, i + p.PermDerivativeAvgInterval); j++)
                    if (Math.Abs(ta[j + 1] - ta[j]) >= 1e-6)
                    { pdAvg += (permSm[j + 1] - permSm[j]) / (ta[j + 1] - ta[j]); c2++; }
                if (c2 > 0) pdAvg /= c2;
                if (double.IsNaN(pdAvg)) pdAvg = 0;

                (double srd, double tpd) = DerAvg(ta, sra, tpa, i, p.RatePressDerAvgInterval, n);
                (double avSr, double avTp) = ValAvg(ta, sra, tpa, i, p.RatePressAvgInterval, n);

                if (cur == null)
                {
                    bool open = pdAvg > p.PermDerivativeThreshold;
                    if (open && p.ApplyFilters) open = !Filtered(srd, tpd, avSr, avTp, p);
                    if (open) cur = new BdInfo(i, ta[i]);
                }
                else
                {
                    bool close = i >= endSearch - 1 || pdAvg <= p.PermDerivativeThreshold;
                    if (!close && p.ApplyFilters) close = Filtered(srd, tpd, avSr, avTp, p);
                    if (close)
                    {
                        var ev = MakeEvent(cur, i, ta[i], dvO, step, n);
                        AddOrJoin(evts, ev, ta, p.MaxTimeoutBetweenBreakdowns);
                        cur = null;
                    }
                }
            }
        }
        else
        {
            int s0 = fpp / step, e0 = endI / step - step;
            for (int i = s0; i < e0 && i < dvO.Length; i++)
            {
                int ji = Math.Min(i * step, n - 1);
                (double srd, double tpd) = DerAvg(ta, sra, tpa, ji, p.RatePressDerAvgInterval, n);
                (double avSr, double avTp) = ValAvg(ta, sra, tpa, ji, p.RatePressAvgInterval, n);

                if (cur == null)
                {
                    bool open = dvO[i] > p.OutputVolumeBreakdownThreshold && !Filtered(srd, tpd, avSr, avTp, p);
                    if (open) cur = new BdInfo(ji, ta[ji]);
                }
                else
                {
                    bool close = i >= e0 - 1 || dvO[i] <= p.OutputVolumeBreakdownThreshold || Filtered(srd, tpd, avSr, avTp, p);
                    if (close)
                    {
                        int ri = Math.Min(i * step, n - 1);
                        var ev = MakeEvent(cur, ri, ta[ri], dvO, step, n);
                        AddOrJoin(evts, ev, ta, p.MaxTimeoutBetweenBreakdowns);
                        cur = null;
                    }
                }
            }
        }

        // Mark large/small
        double avgCap = 0; int largeCnt = 0;
        foreach (var e in evts) if (e.Capacity > p.BreakdownCapacityThreshold) { avgCap += e.Capacity; largeCnt++; }
        avgCap = largeCnt > 0 ? avgCap / largeCnt : 0;

        var finalEvts = evts.Select(e => e with
        {
            IsTooSmall = e.Capacity < p.BreakdownCapacityThreshold,
            IsLarge = e.Capacity >= avgCap && e.Capacity >= p.BreakdownCapacityThreshold
        }).ToList();

        var firstMajor = finalEvts.FirstOrDefault(e => e.IsLarge);
        if (firstMajor != null)
        {
            phases["start_1st_major_breakdown"] = firstMajor.StartIndex;
            phases["end_1st_major_breakdown"] = firstMajor.EndIndex;
        }

        return new Result
        {
            Times = ta,
            TreatingPressure = tpa,
            SlurryRate = sra,
            Permeability = perm.Select(v => double.IsNaN(v) ? (double?)null : v).ToArray(),
            PermeabilitySmoothed = permSm.Select(v => double.IsNaN(v) ? (double?)null : v).ToArray(),
            DvTimes = dvT, DvPressure = dvP, DvInput = dvI, DvOutput = dvO,
            Phases = phases.Where(kv => kv.Value >= 0)
                           .Select(kv => new BreakdownPhase(kv.Key, ta[kv.Value], kv.Value)).ToList(),
            Breakdowns = finalEvts
        };
    }

    private static void AddOrJoin(List<BreakdownEvent> list, BreakdownEvent ev, double[] ta, double maxGap)
    {
        if (list.Count > 0 && ta[ev.StartIndex] - ta[list[^1].EndIndex] < maxGap)
            list[^1] = list[^1] with { EndIndex = ev.EndIndex, EndTime = ev.EndTime };
        else
            list.Add(ev);
    }

    private static BreakdownEvent MakeEvent(BdInfo info, int endIdx, double endTime,
        double[] dvO, int step, int n)
    {
        int dvS = info.StartIndex / step, dvE = Math.Min(endIdx / step, dvO.Length - 1);
        double cap = 0;
        for (int i = dvS; i <= dvE; i++) cap += dvO[i];
        return new BreakdownEvent(info.StartIndex, endIdx, info.StartTime, endTime, Math.Abs(cap), false, false);
    }

    private static bool Filtered(double srd, double tpd, double avSr, double avTp, Params p)
    {
        if (srd > p.SlurRateDerThreshold && tpd > p.TrPressDerThreshold) return true;
        if (srd < -p.SlurRateDerThreshold && tpd < -p.TrPressDerThreshold) return true;
        if (avSr < p.AvgRateBreakdownFilterThreshold) return true;
        if (avTp < p.AvgPressureBreakdownFilterThreshold) return true;
        return false;
    }

    private static (double da, double db) DerAvg(double[] t, double[] a, double[] b, int i0, double interval, int n)
    {
        double da = 0, db = 0; int c = 0;
        double eT = t[i0] + interval;
        for (int j = i0; j + 1 < n && (t[j + 1] <= eT || j == i0); j++)
        {
            double dt = t[j + 1] - t[j];
            if (Math.Abs(dt) < 1e-6) continue;
            da += (a[j + 1] - a[j]) / dt; db += (b[j + 1] - b[j]) / dt; c++;
        }
        return c > 0 ? (da / c, db / c) : (0, 0);
    }

    private static (double avA, double avB) ValAvg(double[] t, double[] a, double[] b, int i0, double interval, int n)
    {
        double sa = 0, sb = 0; int c = 0;
        double eT = t[i0] + interval;
        for (int j = i0; j < n && (t[j] <= eT || j == i0); j++) { sa += a[j]; sb += b[j]; c++; }
        return c > 0 ? (sa / c, sb / c) : (0, 0);
    }

    private static double[] AvgCurve(double[] x, double[] y, double interval)
    {
        var res = new double[y.Length];
        for (int i = 0; i < y.Length; i++)
        {
            double avg = 0; int cnt = 0;
            int j = i;
            while (j >= 0 && x[j] >= x[i] - interval / 2) { avg += y[j]; j--; cnt++; }
            j = i + 1;
            while (j < y.Length && x[j] <= x[i] + interval / 2) { avg += y[j]; j++; cnt++; }
            if (cnt > 0) res[i] = avg / cnt;
        }
        return res;
    }

    private static double[] Smooth(double[] arr, int len)
    {
        var res = new double[arr.Length];
        for (int i = 0; i < arr.Length; i++)
        {
            double avg = 0; int c = 0;
            for (int j = Math.Max(0, i - len); j < Math.Min(arr.Length, i + len + 1); j++) { avg += arr[j]; c++; }
            if (c > 0) res[i] = avg / c;
        }
        return res;
    }

    private static double[] SmoothNaN(double[] arr, int len)
    {
        var res = new double[arr.Length];
        for (int i = 0; i < arr.Length; i++)
        {
            double avg = 0; int c = 0;
            for (int j = Math.Max(0, i - len); j < Math.Min(arr.Length, i + len + 1); j++)
                if (!double.IsNaN(arr[j])) { avg += arr[j]; c++; }
            res[i] = c > 0 ? avg / c : double.NaN;
        }
        return res;
    }

    private static int FindCol(string[] headers, Regex[] patterns)
    {
        for (int i = 0; i < headers.Length; i++)
            foreach (var rx in patterns)
                if (rx.IsMatch(headers[i])) return i;
        return -1;
    }

    private static bool TryParse(string s, out double val)
        => double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out val);
}
