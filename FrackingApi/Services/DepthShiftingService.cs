namespace FrackingApi.Services;

/// <summary>
/// Pure C# port of the DepthShifting algorithm.
/// Aligns a source curve to a target curve by optimising a piecewise-linear
/// shift function beta(x) under the H1 × (1-Pearson) objective.
/// </summary>
public class DepthShiftingService
{
    // ── Utils ────────────────────────────────────────────────────────────────

    /// <summary>Linear interpolation between (x1,y1)→(x2,y2) at x.
    /// If maxDerivative >= 0 the slope is clamped to [-maxDerivative, maxDerivative].</summary>
    private static double LinePoint(double x1, double y1, double x2, double y2,
                                    double x, double maxDerivative)
    {
        double dx = x2 - x1;
        if (Math.Abs(dx) < 1e-14) return y1;
        double k = (y2 - y1) / dx;
        if (maxDerivative >= 0) k = Math.Clamp(k, -maxDerivative, maxDerivative);
        return y1 + k * (x - x1);
    }

    /// <summary>Returns [-max, -max+step, …, 0, …, max] (2*n+1 values where n = floor(max/step)).</summary>
    private static double[] DivideByStep(double max, double step)
    {
        if (step <= 0 || max <= 0) return [0.0];
        int count = (int)(2.0 * max / step) + 1;
        var r = new double[count];
        for (int i = 0; i < count; i++) r[i] = -max + i * step;
        return r;
    }

    // ── Algorithm state ──────────────────────────────────────────────────────

    private double[] _srcX = [], _srcY = [], _dstX = [], _dstY = [];
    private double[] _srcXShifted = [];
    public double[] BetaX = [], BetaY = [];

    private int[] _srcBetaMap = [], _betaSrcMap = [], _betaDstMap = [];
    private double[][] _testBeta = [];
    private int _testBetaStartShift, _testBetaEndShift;

    private double _betaMax, _betaDerivMax;
    private int _betaLocalHalf, _betaValueStepCount, _betaStepCount;
    private double _betaStep;

    private const int BufMax = 2000;
    private double[] _xBuf = new double[BufMax], _srcBuf = new double[BufMax],
                     _dstBuf = new double[BufMax], _betaBuf = new double[BufMax],
                     _betaLocalBuf = new double[BufMax];
    private int _bufLen;

    public void Init(double[] srcX, double[] srcY, double[] dstX, double[] dstY,
                     double betaMax, double betaDerivMax,
                     int betaLocalHalfIntervalCount, int betaValueStepCount,
                     double betaStep, int betaStepCount)
    {
        if (srcX.Length < 2) throw new Exception("srcX too short");
        if (srcX.Length != srcY.Length) throw new Exception("src length mismatch");
        if (dstX.Length < 2) throw new Exception("dstX too short");
        if (dstX.Length != dstY.Length) throw new Exception("dst length mismatch");

        _srcX = srcX; _srcY = srcY; _dstX = dstX; _dstY = dstY;
        _srcXShifted = new double[srcX.Length];
        _betaMax = betaMax; _betaDerivMax = betaDerivMax;
        _betaLocalHalf = betaLocalHalfIntervalCount;
        _betaValueStepCount = betaValueStepCount;
        _betaStepCount = betaStepCount;

        int betaCount = (int)((srcX[^1] - srcX[0]) / betaStep);
        if (betaCount < 2) betaCount = 2;
        _betaStep = betaStep = (srcX[^1] - srcX[0]) / betaCount;

        BetaX = new double[betaCount];
        BetaY = new double[betaCount];

        // src→beta map
        _srcBetaMap = new int[srcX.Length];
        BetaX[0] = srcX[0];
        int bi = 0;
        for (int i = 1; i < betaCount - 1; i++)
        {
            BetaX[i] = srcX[0] + i * betaStep;
            while (bi < srcX.Length - 1 && srcX[bi] < BetaX[i]) { _srcBetaMap[bi] = i; bi++; }
        }
        BetaX[^1] = srcX[^1];
        for (int i = bi; i < _srcBetaMap.Length; i++) _srcBetaMap[i] = betaCount - 1;

        // beta→src map
        _betaSrcMap = new int[betaCount];
        int idx = 0;
        for (int i = 0; i < srcX.Length && idx < betaCount; i++)
            while (idx < betaCount && BetaX[idx] < srcX[i]) _betaSrcMap[idx++] = i;

        // beta→dst map
        _betaDstMap = new int[betaCount];
        idx = 0;
        for (int i = 0; i < dstX.Length && idx < betaCount; i++)
            while (idx < betaCount && BetaX[idx] < dstX[i]) _betaDstMap[idx++] = i;

        BuildTestBetaArray();
    }

    private void BuildTestBetaArray()
    {
        int localCount = _betaLocalHalf * 2 + 1;
        double testStep = _betaMax / _betaValueStepCount;
        _testBetaStartShift = 1; _testBetaEndShift = 1;
        _testBeta = new double[localCount][];
        _testBeta[_betaLocalHalf] = DivideByStep(_betaMax, testStep);

        for (int i = 1; i < _betaLocalHalf; i++)
        {
            double maxI = LinePoint(0, _betaMax, _betaStep * _betaLocalHalf, 0, i * _betaStep, _betaDerivMax);
            var arr = DivideByStep(maxI, testStep);
            if (arr.Length <= 1)
            {
                _testBeta[_betaLocalHalf + i] = null!;
                _testBeta[_betaLocalHalf - i] = null!;
                _testBetaStartShift++; _testBetaEndShift++;
            }
            else
            {
                _testBeta[_betaLocalHalf + i] = arr;
                _testBeta[_betaLocalHalf - i] = (double[])arr.Clone();
            }
        }
    }

    public double[] Run(bool isReverse = false)
    {
        if (!isReverse)
        {
            int c = 0;
            while (c <= BetaX.Length - 1) { OptimalLocalShift(c); c += _betaStepCount; }
        }
        else
        {
            int c = BetaX.Length - 1;
            while (c >= 0) { OptimalLocalShift(c); c -= _betaStepCount; }
        }
        UpdateShifted(); return _srcXShifted;
    }

    public void GetBetaDerivative(out double[] bdX, out double[] bdY)
    {
        bdX = new double[BetaX.Length - 1];
        bdY = new double[BetaX.Length - 1];
        for (int i = 0; i < bdX.Length; i++)
        {
            bdX[i] = (BetaX[i + 1] + BetaX[i]) / 2;
            bdY[i] = (BetaY[i + 1] - BetaY[i]) / (BetaX[i + 1] - BetaX[i]);
        }
    }

    private void UpdateShifted()
    {
        for (int i = 0; i < _srcX.Length; i++)
        {
            int bi = _srcBetaMap[i];
            if (bi == 0) bi = 1;
            double beta = LinePoint(BetaX[bi - 1], BetaY[bi - 1], BetaX[bi], BetaY[bi], _srcX[i], _betaDerivMax);
            _srcXShifted[i] = _srcX[i] + beta;
        }
    }

    private void OptimalLocalShift(int centerIdx)
    {
        int localStart = Math.Max(1, _testBetaStartShift + Math.Max(0, _betaLocalHalf - centerIdx));
        int betaStartIdx = localStart + centerIdx - _betaLocalHalf;
        if (betaStartIdx < 1) betaStartIdx = 1;

        int localEnd = Math.Max(1, _testBetaEndShift + Math.Max(0, centerIdx + _betaLocalHalf - (BetaX.Length - 1)));
        int betaEndIdx = centerIdx + _betaLocalHalf - localEnd;
        if (betaEndIdx >= BetaX.Length) betaEndIdx = BetaX.Length - 1;

        int len = betaEndIdx - betaStartIdx + 1;
        if (len <= 0) return;

        int[] testIdx = new int[len];
        int[] optIdx = new int[len];
        double optNorm = double.MaxValue;

        int cur = 0;
        while (cur < testIdx.Length)
        {
            // advance indices
            bool reset = false, stop = false;
            while (cur < testIdx.Length)
            {
                var arr = _testBeta[localStart + cur];
                if (arr == null || testIdx[cur] >= arr.Length)
                {
                    if (++cur >= testIdx.Length) { stop = true; break; }
                    testIdx[cur]++;
                    reset = true;
                }
                else break;
            }
            if (stop) break;
            if (reset) { for (int k = 0; k < cur; k++) testIdx[k] = 0; cur = 0; }

            // check derivative constraint
            bool bad = false;
            for (int k = betaStartIdx - 1; k <= betaEndIdx && !bad; k++)
            {
                double b1 = GetShift(BetaX[k], k, betaStartIdx, localStart, testIdx);
                double b2 = GetShift(BetaX[k + 1], k + 1, betaStartIdx, localStart, testIdx);
                double deriv = (b2 - b1) / (BetaX[k + 1] - BetaX[k]);
                if (Math.Abs(deriv) > _betaDerivMax) bad = true;
            }
            if (bad) { testIdx[cur]++; continue; }

            double norm = CalcNorm(testIdx, betaStartIdx, localStart, false);
            if (!double.IsNaN(norm) && norm < optNorm) { optNorm = norm; Array.Copy(testIdx, optIdx, len); }
            testIdx[cur]++;
        }

        if (optNorm == double.MaxValue) return; // no valid shift found – skip
        CalcNorm(optIdx, betaStartIdx, localStart, true);
        for (int k = 0; k < optIdx.Length; k++)
        {
            var arr = _testBeta[localStart + k];
            if (arr != null && optIdx[k] < arr.Length)
                BetaY[betaStartIdx + k] += arr[optIdx[k]];
        }
    }

    private double CalcNorm(int[] testIdx, int betaStartIdx, int totalShift, bool fillBuf)
    {
        int idx = 0;
        int betaIdx = betaStartIdx - 1;
        double x = BetaX[betaIdx];

        int srcIdx = _betaSrcMap[betaIdx];
        while (srcIdx > 0 && _srcX[srcIdx] + GetShift(_srcX[srcIdx], _srcBetaMap[srcIdx], betaStartIdx, totalShift, testIdx) > x)
            srcIdx--;

        int dstIdx = _betaDstMap[betaIdx];
        while (dstIdx > 0 && _dstX[dstIdx] > x) dstIdx--;

        double srcAvg = 0, dstAvg = 0;
        double maxSrc = double.MinValue, minSrc = double.MaxValue;
        double maxDst = double.MinValue, minDst = double.MaxValue;

        int endBeta = betaStartIdx + testIdx.Length;

        do
        {
            while (srcIdx < _srcX.Length && _srcX[srcIdx] + GetShift(_srcX[srcIdx], _srcBetaMap[srcIdx], betaStartIdx, totalShift, testIdx) < x) srcIdx++;
            while (dstIdx < _dstX.Length && _dstX[dstIdx] < x) dstIdx++;
            while (betaIdx < BetaX.Length - 1 && BetaX[betaIdx] < x) betaIdx++;

            if (srcIdx >= _srcX.Length || dstIdx >= _dstX.Length || betaIdx >= BetaX.Length) break;

            _xBuf[idx] = x;

            // src value at x
            double sx2 = srcIdx < _srcX.Length ? _srcX[srcIdx] + GetShift(_srcX[srcIdx], _srcBetaMap[srcIdx], betaStartIdx, totalShift, testIdx) : x;
            double sx1 = srcIdx > 0 ? _srcX[srcIdx - 1] + GetShift(_srcX[srcIdx - 1], _srcBetaMap[srcIdx - 1], betaStartIdx, totalShift, testIdx) : sx2;
            double sv = LinePoint(sx1, srcIdx > 0 ? _srcY[srcIdx - 1] : _srcY[srcIdx], sx2, _srcY[srcIdx], x, -1);
            _srcBuf[idx] = sv; srcAvg += sv;
            if (sv > maxSrc) maxSrc = sv; if (sv < minSrc) minSrc = sv;

            // dst value at x
            double dv = dstIdx > 0
                ? LinePoint(_dstX[dstIdx - 1], _dstY[dstIdx - 1], _dstX[dstIdx], _dstY[dstIdx], x, -1)
                : _dstY[dstIdx];
            _dstBuf[idx] = dv; dstAvg += dv;
            if (dv > maxDst) maxDst = dv; if (dv < minDst) minDst = dv;

            if (fillBuf)
            {
                _betaBuf[idx] = betaIdx > 0 ? GetShift(x, betaIdx, betaStartIdx, totalShift, testIdx) : BetaY[betaIdx];
                _betaLocalBuf[idx] = betaIdx > 0 ? GetLocalShift(x, betaIdx, betaStartIdx, totalShift, testIdx) : 0;
            }

            // next x = min of next src, dst, beta
            double nextX = double.MaxValue;
            if (srcIdx < _srcX.Length) nextX = Math.Min(nextX, _srcX[srcIdx] + GetShift(_srcX[srcIdx], _srcBetaMap[srcIdx], betaStartIdx, totalShift, testIdx));
            if (dstIdx < _dstX.Length) nextX = Math.Min(nextX, _dstX[dstIdx]);
            if (betaIdx < BetaX.Length) nextX = Math.Min(nextX, BetaX[betaIdx]);

            if (nextX <= x) { srcIdx++; dstIdx++; betaIdx++; nextX = BetaX[Math.Min(betaIdx, BetaX.Length - 1)]; }
            x = nextX; idx++;
            if (idx >= BufMax || (betaIdx < BetaX.Length && x >= BetaX[Math.Min(endBeta, BetaX.Length - 1)])) break;
        } while (true);

        _bufLen = idx;
        if (idx < 2) return double.NaN;

        dstAvg /= idx; srcAvg /= idx;
        double diff = dstAvg - srcAvg;
        for (int i = 0; i < idx; i++) _srcBuf[i] += diff;
        srcAvg += diff; maxSrc += diff; minSrc += diff;

        if (Math.Abs(maxSrc - minSrc) > 1e-5 && Math.Abs(maxDst - minDst) > 1e-5)
        {
            double coef = (maxDst - minDst) / (maxSrc - minSrc);
            for (int i = 0; i < idx; i++) _srcBuf[i] = minDst + coef * (_srcBuf[i] - minSrc);
            srcAvg = minDst + coef * (srcAvg - minSrc);
        }

        double H1 = 0, absN = 0;
        for (int i = 0; i < idx - 1; i++)
        {
            double h = _xBuf[i + 1] - _xBuf[i];
            if (Math.Abs(h) < 1e-14) continue;
            double d1 = _srcBuf[i] - _dstBuf[i]; d1 *= d1;
            double d2 = _srcBuf[i + 1] - _dstBuf[i + 1]; d2 *= d2;
            double ds = (_srcBuf[i + 1] - _srcBuf[i]) / h;
            double dd = (_dstBuf[i + 1] - _dstBuf[i]) / h;
            H1 += ((d1 + d2) / 2 + (ds - dd) * (ds - dd)) * h;
            absN += ((_dstBuf[i] * _dstBuf[i] + _dstBuf[i + 1] * _dstBuf[i + 1]) / 2 + dd * dd) * h;
        }
        if (absN < 1e-14) return double.NaN;

        double h1rel = Math.Sqrt(H1 / absN);

        double ch = 0, s1 = 0, s2 = 0;
        for (int i = 0; i < idx; i++)
        {
            double da = _srcBuf[i] - srcAvg, db = _dstBuf[i] - dstAvg;
            ch += da * db; s1 += da * da; s2 += db * db;
        }
        double pearson = ch == 0 ? 1 : (s1 < 1e-14 || s2 < 1e-14 ? 0 : ch / Math.Sqrt(s1 * s2));
        if (pearson < 0) pearson = 0;

        return h1rel * (1 - pearson);
    }

    private double GetShift(double x, int betaIdx, int bStart, int arrShift, int[] testIdx)
    {
        if (x <= BetaX[0] || x >= BetaX[^1]) return 0;
        int bi = betaIdx < 1 ? 1 : betaIdx;
        double y1 = BetaY[bi - 1];
        if (bi - 1 >= bStart && bi - 1 < bStart + testIdx.Length)
        {
            int li = bi - 1 - bStart;
            var a = _testBeta[arrShift + li];
            if (a != null && testIdx[li] < a.Length) y1 += a[testIdx[li]];
        }
        double y2 = BetaY[bi];
        if (bi >= bStart && bi < bStart + testIdx.Length)
        {
            int li = bi - bStart;
            var a = _testBeta[arrShift + li];
            if (a != null && testIdx[li] < a.Length) y2 += a[testIdx[li]];
        }
        return LinePoint(BetaX[bi - 1], y1, BetaX[bi], y2, x, _betaDerivMax);
    }

    private double GetLocalShift(double x, int betaIdx, int bStart, int arrShift, int[] testIdx)
    {
        if (x <= BetaX[0] || x >= BetaX[^1]) return 0;
        int bi = betaIdx < 1 ? 1 : betaIdx;
        double y1 = 0, y2 = 0;
        if (bi - 1 >= bStart && bi - 1 < bStart + testIdx.Length)
        {
            int li = bi - 1 - bStart;
            var a = _testBeta[arrShift + li];
            if (a != null && testIdx[li] < a.Length) y1 = a[testIdx[li]];
        }
        if (bi >= bStart && bi < bStart + testIdx.Length)
        {
            int li = bi - bStart;
            var a = _testBeta[arrShift + li];
            if (a != null && testIdx[li] < a.Length) y2 = a[testIdx[li]];
        }
        return LinePoint(BetaX[bi - 1], y1, BetaX[bi], y2, x, -1);
    }
}
