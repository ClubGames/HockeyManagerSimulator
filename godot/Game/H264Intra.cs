using System;
using System.Collections.Generic;
using System.IO;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// A small H.264 encoder for the replay videos (the web version's MP4 export through WebCodecs): Constrained Baseline,
/// CAVLC, every frame an IDR picture of Intra 16×16 macroblocks (vertical / horizontal / DC prediction, chroma DC) at a
/// fixed QP. No dependencies, the same output on every platform; any player and phone gallery plays it. Its
/// reconstruction is the decoder's own (bit-exact, checked against FFmpeg in godot/tests/h264).
/// </summary>
public sealed class H264IntraEncoder
{
    public int Width { get; }
    public int Height { get; }
    public int Fps { get; }
    public int Qp { get; }
    public bool Deblock { get; }
    public int MbW { get; }
    public int MbH { get; }
    /// <summary>Padded plane sizes (whole macroblocks): luma PW×PH, chroma PW/2×PH/2.</summary>
    public int PW => MbW * 16;
    public int PH => MbH * 16;
    private int _frame;
    // the reconstruction (the decoder's picture before deblocking) and the coefficient counts per 4×4 block
    public readonly byte[] RecY, RecU, RecV;
    private readonly int[] _nzY, _nzU, _nzV;

    public H264IntraEncoder(int width, int height, int fps, int qp = 26, bool deblock = true)
    {
        if (width < 16 || height < 16 || width % 2 != 0 || height % 2 != 0 || width > 4096 || height > 2304) throw new ArgumentException("Неподдерживаемый размер видео.");
        Width = width; Height = height; Fps = Math.Clamp(fps, 1, 120); Qp = Math.Clamp(qp, 0, 51); Deblock = deblock;
        MbW = (width + 15) / 16; MbH = (height + 15) / 16;
        RecY = new byte[PW * PH]; RecU = new byte[PW * PH / 4]; RecV = new byte[PW * PH / 4];
        _nzY = new int[MbW * 4 * MbH * 4]; _nzU = new int[MbW * 2 * MbH * 2]; _nzV = new int[MbW * 2 * MbH * 2];
    }

    /* ---------------- bit writer ---------------- */

    private sealed class Bits
    {
        private byte[] _buf = new byte[1 << 16]; private int _len; private uint _acc; private int _n;
        public void U(int n, uint v)
        {
            for (int i = n - 1; i >= 0; i--)
            {
                _acc = (_acc << 1) | ((v >> i) & 1); _n++;
                if (_n == 8) { if (_len == _buf.Length) Array.Resize(ref _buf, _buf.Length * 2); _buf[_len++] = (byte)_acc; _acc = 0; _n = 0; }
            }
        }
        public void U(int n, int v) => U(n, (uint)v);
        public void Ue(int v) { uint x = (uint)v + 1; int l = 32 - System.Numerics.BitOperations.LeadingZeroCount(x); U(l - 1, 0); U(l, x); }
        public void Se(int v) => Ue(v > 0 ? 2 * v - 1 : -2 * v);
        public void Trailing() { U(1, 1); while (_n != 0) U(1, 0); }
        /// <summary>The NAL unit: header byte, the payload with emulation prevention bytes.</summary>
        public byte[] Nal(byte header)
        {
            var o = new List<byte>(_len + _len / 64 + 2) { header }; int z = 0;
            for (int i = 0; i < _len; i++)
            {
                byte b = _buf[i];
                if (z >= 2 && b <= 3) { o.Add(3); z = 0; }
                o.Add(b); z = b == 0 ? z + 1 : 0;
            }
            return o.ToArray();
        }
    }

    /* ---------------- parameter sets ---------------- */

    public byte[] Sps()
    {
        var b = new Bits();
        int mbs = MbW * MbH;
        int level = mbs * Fps <= 108000 && mbs <= 3600 ? 31 : mbs * Fps <= 245760 && mbs <= 8192 ? 40 : mbs * Fps <= 522240 && mbs <= 8704 ? 42 : 51;
        b.U(8, 66); b.U(8, 0xC0); b.U(8, level); // Constrained Baseline
        b.Ue(0); b.Ue(0); b.Ue(2); b.Ue(1); b.U(1, 0);
        b.Ue(MbW - 1); b.Ue(MbH - 1); b.U(1, 1); b.U(1, 1);
        int cr = (PW - Width) / 2, cb = (PH - Height) / 2;
        if (cr != 0 || cb != 0) { b.U(1, 1); b.Ue(0); b.Ue(cr); b.Ue(0); b.Ue(cb); } else b.U(1, 0);
        // VUI: limited range BT.709, the frame rate
        b.U(1, 1);
        b.U(1, 0); b.U(1, 0); b.U(1, 1); b.U(3, 5); b.U(1, 0); b.U(1, 1); b.U(8, 1); b.U(8, 1); b.U(8, 1);
        b.U(1, 0); b.U(1, 1); b.U(32, 1u); b.U(32, (uint)(2 * Fps)); b.U(1, 1); b.U(1, 0); b.U(1, 0); b.U(1, 0); b.U(1, 0);
        b.Trailing(); return b.Nal(0x67);
    }
    public byte[] Pps()
    {
        var b = new Bits(); b.Ue(0); b.Ue(0); b.U(1, 0); b.U(1, 0); b.Ue(0); b.Ue(0); b.Ue(0); b.U(1, 0); b.U(2, 0);
        b.Se(0); b.Se(0); b.Se(0); b.U(1, 1); b.U(1, 0); b.U(1, 0); b.Trailing(); return b.Nal(0x68);
    }

    /* ---------------- tables ---------------- */

    private static readonly int[] Zig = { 0, 1, 4, 8, 5, 2, 3, 6, 9, 12, 13, 10, 7, 11, 14, 15 };
    private static readonly int[,] Mf = { { 13107, 5243, 8066 }, { 11916, 4660, 7490 }, { 10082, 4194, 6554 }, { 9362, 3647, 5825 }, { 8192, 3355, 5243 }, { 7282, 2893, 4559 } };
    private static readonly int[,] Vs = { { 10, 16, 13 }, { 11, 18, 14 }, { 13, 20, 16 }, { 14, 23, 18 }, { 16, 25, 20 }, { 18, 29, 23 } };
    private static readonly int[] QpcHigh = { 29, 30, 31, 32, 32, 33, 34, 34, 35, 35, 36, 36, 37, 37, 37, 38, 38, 38, 39, 39, 39, 39 };
    private static int Qpc(int qp) => qp < 30 ? qp : QpcHigh[Math.Min(51, qp) - 30];
    /// <summary>Position class of a 4×4 coefficient (raster index): 0 both even, 1 both odd, 2 mixed.</summary>
    private static readonly int[] Pc = BuildPc();
    private static int[] BuildPc() { var p = new int[16]; for (int i = 0; i < 16; i++) { int r = i >> 2, c = i & 3; p[i] = r % 2 == 0 && c % 2 == 0 ? 0 : r % 2 == 1 && c % 2 == 1 ? 1 : 2; } return p; }
    private const int LevelMax = 2063; // level codes stay inside the 12-bit escape for every suffix length

    /* ---------------- transforms ---------------- */

    private static void Fwd4(int[] x, int[] w)
    {
        Span<int> t = stackalloc int[16];
        for (int i = 0; i < 4; i++)
        {
            int a = x[i * 4], b = x[i * 4 + 1], c = x[i * 4 + 2], d = x[i * 4 + 3];
            int s03 = a + d, d03 = a - d, s12 = b + c, d12 = b - c;
            t[i * 4] = s03 + s12; t[i * 4 + 1] = 2 * d03 + d12; t[i * 4 + 2] = s03 - s12; t[i * 4 + 3] = d03 - 2 * d12;
        }
        for (int j = 0; j < 4; j++)
        {
            int a = t[j], b = t[4 + j], c = t[8 + j], d = t[12 + j];
            int s03 = a + d, d03 = a - d, s12 = b + c, d12 = b - c;
            w[j] = s03 + s12; w[4 + j] = 2 * d03 + d12; w[8 + j] = s03 - s12; w[12 + j] = d03 - 2 * d12;
        }
    }
    /// <summary>The decoder's inverse transform (8.5.12.2): scaled coefficients → residual.</summary>
    private static void Inv4(int[] d, int[] r)
    {
        Span<int> f = stackalloc int[16];
        for (int i = 0; i < 4; i++)
        {
            int d0 = d[i * 4], d1 = d[i * 4 + 1], d2 = d[i * 4 + 2], d3 = d[i * 4 + 3];
            int e0 = d0 + d2, e1 = d0 - d2, e2 = (d1 >> 1) - d3, e3 = d1 + (d3 >> 1);
            f[i * 4] = e0 + e3; f[i * 4 + 1] = e1 + e2; f[i * 4 + 2] = e1 - e2; f[i * 4 + 3] = e0 - e3;
        }
        for (int j = 0; j < 4; j++)
        {
            int f0 = f[j], f1 = f[4 + j], f2 = f[8 + j], f3 = f[12 + j];
            int g0 = f0 + f2, g1 = f0 - f2, g2 = (f1 >> 1) - f3, g3 = f1 + (f3 >> 1);
            r[j] = (g0 + g3 + 32) >> 6; r[4 + j] = (g1 + g2 + 32) >> 6; r[8 + j] = (g1 - g2 + 32) >> 6; r[12 + j] = (g0 - g3 + 32) >> 6;
        }
    }
    private static void Had4(int[] x, int[] w)
    {
        Span<int> t = stackalloc int[16];
        for (int i = 0; i < 4; i++)
        {
            int a = x[i * 4], b = x[i * 4 + 1], c = x[i * 4 + 2], d = x[i * 4 + 3];
            t[i * 4] = a + b + c + d; t[i * 4 + 1] = a + b - c - d; t[i * 4 + 2] = a - b - c + d; t[i * 4 + 3] = a - b + c - d;
        }
        for (int j = 0; j < 4; j++)
        {
            int a = t[j], b = t[4 + j], c = t[8 + j], d = t[12 + j];
            w[j] = a + b + c + d; w[4 + j] = a + b - c - d; w[8 + j] = a - b - c + d; w[12 + j] = a - b + c - d;
        }
    }
    private static int Quant(int v, int mf, int qbits, int f)
    {
        int q = (int)(((long)Math.Abs(v) * mf + f) >> qbits);
        q = Math.Min(q, LevelMax);
        return v < 0 ? -q : q;
    }
    private static byte Clip(int v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v);

    /* ---------------- CAVLC ---------------- */

    /// <summary>residual_block_cavlc: `coef` in scan order (maxNum of them). Returns TotalCoeff.</summary>
    private static int WriteBlock(Bits bs, int[] coef, int maxNum, int nC)
    {
        Span<int> nz = stackalloc int[16]; int total = 0;
        for (int i = 0; i < maxNum; i++) if (coef[i] != 0) nz[total++] = i;
        int t1 = 0;
        for (int k = total - 1; k >= 0; k--) { if (Math.Abs(coef[nz[k]]) == 1 && t1 < 3) t1++; else break; }
        int tab = nC == -1 ? 4 : nC < 2 ? 0 : nC < 4 ? 1 : nC < 8 ? 2 : 3;
        if (total == 0) { var z = H264Vlc.Coeff0[tab]; bs.U(z.Len, z.Code); return 0; }
        var ct = H264Vlc.CoeffToken[tab][total - 1][t1]; bs.U(ct.Len, ct.Code);
        Span<int> levels = stackalloc int[16];
        for (int k = 0; k < total; k++) levels[k] = coef[nz[total - 1 - k]];
        for (int i = 0; i < t1; i++) bs.U(1, levels[i] < 0 ? 1 : 0);
        int sl = total > 10 && t1 < 3 ? 1 : 0;
        for (int i = t1; i < total; i++)
        {
            int lv = levels[i];
            int code = lv > 0 ? 2 * lv - 2 : -2 * lv - 1;
            if (i == t1 && t1 < 3) code -= 2;
            if (sl == 0)
            {
                if (code < 14) { bs.U(code, 0); bs.U(1, 1); }
                else if (code < 30) { bs.U(14, 0); bs.U(1, 1); bs.U(4, code - 14); }
                else { bs.U(15, 0); bs.U(1, 1); bs.U(12, code - 30); }
            }
            else
            {
                if (code < (15 << sl)) { bs.U(code >> sl, 0); bs.U(1, 1); bs.U(sl, code & ((1 << sl) - 1)); }
                else { bs.U(15, 0); bs.U(1, 1); bs.U(12, code - (15 << sl)); }
            }
            if (sl == 0) sl = 1;
            if (Math.Abs(lv) > (3 << (sl - 1)) && sl < 6) sl++;
        }
        int zeros = 0;
        if (total < maxNum)
        {
            zeros = nz[total - 1] + 1 - total;
            var tz = maxNum == 4 ? H264Vlc.TotalZerosDc[total - 1][zeros] : H264Vlc.TotalZeros[total - 1][zeros]; bs.U(tz.Len, tz.Code);
        }
        int left = zeros;
        for (int k = total - 1; k > 0 && left > 0; k--)
        {
            int run = nz[k] - nz[k - 1] - 1;
            var rb = H264Vlc.RunBefore[Math.Min(left - 1, 6)][run]; bs.U(rb.Len, rb.Code);
            left -= run;
        }
        return total;
    }

    /* ---------------- a picture ---------------- */

    // per-macroblock work buffers
    private readonly int[] _orig = new int[256], _pred = new int[256], _cand = new int[256], _res = new int[16], _w = new int[16], _dcs = new int[16], _hd = new int[16], _dcq = new int[16], _dcy = new int[16];
    private readonly int[][] _ac = Jag(16, 16);
    private readonly int[][] _corig = Jag(2, 64), _cpred = Jag(2, 64), _cdc = Jag(2, 4);
    private readonly int[][][] _cac = { Jag(4, 16), Jag(4, 16) };
    private readonly int[] _c4 = new int[4];
    private readonly int[] _d = new int[16], _r = new int[16], _scan = new int[16];
    private static int[][] Jag(int n, int m) { var a = new int[n][]; for (int i = 0; i < n; i++) a[i] = new int[m]; return a; }

    private static (int X, int Y) BlockPos(int blk) => (((blk >> 2) & 1) * 8 + (blk & 1) * 4, (blk >> 3) * 8 + ((blk >> 1) & 1) * 4);

    /// <summary>Encodes one picture: planes of the padded size (luma PW×PH, chroma PW/2×PH/2). Returns the IDR slice NAL.
    /// `index` — the picture's number in the stream when several encoders share one (consecutive IDR pictures need
    /// different idr_pic_id); by default this encoder's own count.</summary>
    public byte[] Encode(byte[] y, byte[] u, byte[] v, int index = -1)
    {
        int W = PW, CW = PW / 2;
        if (y.Length < W * PH || u.Length < CW * PH / 2 || v.Length < CW * PH / 2) throw new ArgumentException("Размер кадра не совпадает.");
        var b = new Bits(); int qp = Qp;
        b.Ue(0); b.Ue(7); b.Ue(0); b.U(4, 0); b.Ue((index >= 0 ? index : _frame) & 1); b.U(1, 0); b.U(1, 0); b.Se(qp - 26);
        if (Deblock) { b.Ue(0); b.Se(0); b.Se(0); } else b.Ue(1);
        _frame++;
        int qbits = 15 + qp / 6, fi = (1 << qbits) / 3, m = qp % 6;
        int qpc = Qpc(qp), qbc = 15 + qpc / 6, fc = (1 << qbc) / 3, mc = qpc % 6;
        int nzw = MbW * 4, cnzw = MbW * 2;
        for (int my = 0; my < MbH; my++)
            for (int mx = 0; mx < MbW; mx++)
            {
                int x0 = mx * 16, y0 = my * 16;
                bool hasTop = my > 0, hasLeft = mx > 0;
                for (int r = 0; r < 16; r++) for (int c = 0; c < 16; c++) _orig[r * 16 + c] = y[(y0 + r) * W + x0 + c];
                // the prediction: the cheapest of vertical, horizontal and DC (sum of absolute differences)
                int sumTop = 0, sumLeft = 0;
                if (hasTop) for (int i = 0; i < 16; i++) sumTop += RecY[(y0 - 1) * W + x0 + i];
                if (hasLeft) for (int i = 0; i < 16; i++) sumLeft += RecY[(y0 + i) * W + x0 - 1];
                int dc = hasTop && hasLeft ? (sumTop + sumLeft + 16) >> 5 : hasTop ? (sumTop + 8) >> 4 : hasLeft ? (sumLeft + 8) >> 4 : 128;
                int mode = 2; long best = 0;
                for (int i = 0; i < 256; i++) { _pred[i] = dc; best += Math.Abs(_orig[i] - dc); }
                if (hasTop)
                {
                    long sad = 0;
                    for (int r = 0; r < 16; r++) for (int c = 0; c < 16; c++) { int p = RecY[(y0 - 1) * W + x0 + c]; _cand[r * 16 + c] = p; sad += Math.Abs(_orig[r * 16 + c] - p); }
                    if (sad < best) { best = sad; mode = 0; Array.Copy(_cand, _pred, 256); }
                }
                if (hasLeft)
                {
                    long sad = 0;
                    for (int r = 0; r < 16; r++) { int p = RecY[(y0 + r) * W + x0 - 1]; for (int c = 0; c < 16; c++) { _cand[r * 16 + c] = p; sad += Math.Abs(_orig[r * 16 + c] - p); } }
                    if (sad < best) { best = sad; mode = 1; Array.Copy(_cand, _pred, 256); }
                }
                // the 16 luma blocks: their DCs gathered (spatially) for the Hadamard, the AC quantised
                bool anyAc = false;
                for (int blk = 0; blk < 16; blk++)
                {
                    var (bx, by) = BlockPos(blk);
                    for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) _res[r * 4 + c] = _orig[(by + r) * 16 + bx + c] - _pred[(by + r) * 16 + bx + c];
                    Fwd4(_res, _w);
                    _dcs[(by / 4) * 4 + bx / 4] = _w[0];
                    var q = _ac[blk]; q[0] = 0;
                    for (int i = 1; i < 16; i++) { q[i] = Quant(_w[i], Mf[m, Pc[i]], qbits, fi); if (q[i] != 0) anyAc = true; }
                }
                Had4(_dcs, _hd);
                for (int i = 0; i < 16; i++) _dcq[i] = Quant(_hd[i] >> 1, Mf[m, 0], qbits + 1, 2 * fi);
                int cbpl = anyAc ? 15 : 0;
                // chroma: DC prediction per 4×4 block (8.3.4), the 2×2 DC transform, the AC
                bool chromaAc = false, chromaDc = false;
                for (int comp = 0; comp < 2; comp++)
                {
                    var P = comp == 0 ? u : v; var R = comp == 0 ? RecU : RecV;
                    int cx0 = mx * 8, cy0 = my * 8;
                    var pr = _cpred[comp]; var o = _corig[comp];
                    for (int cb = 0; cb < 4; cb++)
                    {
                        int bx = (cb & 1) * 4, by = (cb >> 1) * 4;
                        int st = 0, sl = 0;
                        if (hasTop) for (int i = 0; i < 4; i++) st += R[(cy0 - 1) * CW + cx0 + bx + i];
                        if (hasLeft) for (int i = 0; i < 4; i++) sl += R[(cy0 + by + i) * CW + cx0 - 1];
                        int val;
                        if ((bx == 0 && by == 0) || (bx == 4 && by == 4))
                            val = hasTop && hasLeft ? (st + sl + 4) >> 3 : hasLeft ? (sl + 2) >> 2 : hasTop ? (st + 2) >> 2 : 128;
                        else if (bx == 4) val = hasTop ? (st + 2) >> 2 : hasLeft ? (sl + 2) >> 2 : 128;
                        else val = hasLeft ? (sl + 2) >> 2 : hasTop ? (st + 2) >> 2 : 128;
                        for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) pr[(by + r) * 8 + bx + c] = val;
                    }
                    for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++) o[r * 8 + c] = P[(cy0 + r) * CW + cx0 + c];
                    var d = _c4;
                    for (int cb = 0; cb < 4; cb++)
                    {
                        int bx = (cb & 1) * 4, by = (cb >> 1) * 4;
                        for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) _res[r * 4 + c] = o[(by + r) * 8 + bx + c] - pr[(by + r) * 8 + bx + c];
                        Fwd4(_res, _w);
                        d[cb] = _w[0]; var q = _cac[comp][cb]; q[0] = 0;
                        for (int i = 1; i < 16; i++) { q[i] = Quant(_w[i], Mf[mc, Pc[i]], qbc, fc); if (q[i] != 0) chromaAc = true; }
                    }
                    var cd = _cdc[comp];
                    cd[0] = Quant(d[0] + d[1] + d[2] + d[3], Mf[mc, 0], qbc + 1, 2 * fc); cd[1] = Quant(d[0] - d[1] + d[2] - d[3], Mf[mc, 0], qbc + 1, 2 * fc);
                    cd[2] = Quant(d[0] + d[1] - d[2] - d[3], Mf[mc, 0], qbc + 1, 2 * fc); cd[3] = Quant(d[0] - d[1] - d[2] + d[3], Mf[mc, 0], qbc + 1, 2 * fc);
                    if (cd[0] != 0 || cd[1] != 0 || cd[2] != 0 || cd[3] != 0) chromaDc = true;
                }
                int cbpc = chromaAc ? 2 : chromaDc ? 1 : 0;
                // the macroblock: I_16x16 with its prediction and coded block pattern, chroma DC prediction, no QP change
                b.Ue(1 + mode + 4 * cbpc + (cbpl != 0 ? 12 : 0)); b.Ue(0); b.Se(0);
                int gx = mx * 4, gy = my * 4;
                for (int i = 0; i < 16; i++) _scan[i] = _dcq[Zig[i]];
                WriteBlock(b, _scan, 16, Nc(_nzY, nzw, gx, gy));
                for (int blk = 0; blk < 16; blk++)
                {
                    var (bx, by) = BlockPos(blk); int bx4 = gx + bx / 4, by4 = gy + by / 4;
                    if (cbpl != 0) { var q = _ac[blk]; for (int i = 1; i < 16; i++) _scan[i - 1] = q[Zig[i]]; _nzY[by4 * nzw + bx4] = WriteBlock(b, _scan, 15, Nc(_nzY, nzw, bx4, by4)); }
                    else _nzY[by4 * nzw + bx4] = 0;
                }
                if (cbpc != 0) for (int comp = 0; comp < 2; comp++) WriteBlock(b, _cdc[comp], 4, -1);
                for (int comp = 0; comp < 2; comp++)
                {
                    var nz = comp == 0 ? _nzU : _nzV;
                    for (int cb = 0; cb < 4; cb++)
                    {
                        int bx4 = mx * 2 + (cb & 1), by4 = my * 2 + (cb >> 1);
                        if (cbpc == 2) { var q = _cac[comp][cb]; for (int i = 1; i < 16; i++) _scan[i - 1] = q[Zig[i]]; nz[by4 * cnzw + bx4] = WriteBlock(b, _scan, 15, Nc(nz, cnzw, bx4, by4)); }
                        else nz[by4 * cnzw + bx4] = 0;
                    }
                }
                // the reconstruction, exactly as the decoder makes it (the next macroblocks predict from it)
                int ls0 = 16 * Vs[m, 0];
                Had4(_dcq, _hd);
                for (int i = 0; i < 16; i++) _dcy[i] = qp >= 36 ? (_hd[i] * ls0) << (qp / 6 - 6) : (_hd[i] * ls0 + (1 << (5 - qp / 6))) >> (6 - qp / 6);
                for (int blk = 0; blk < 16; blk++)
                {
                    var (bx, by) = BlockPos(blk); var q = _ac[blk];
                    for (int i = 1; i < 16; i++) { int c = cbpl != 0 ? q[i] : 0, ls = 16 * Vs[m, Pc[i]]; _d[i] = qp >= 24 ? (c * ls) << (qp / 6 - 4) : (c * ls + (1 << (3 - qp / 6))) >> (4 - qp / 6); }
                    _d[0] = _dcy[(by / 4) * 4 + bx / 4];
                    Inv4(_d, _r);
                    for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) RecY[(y0 + by + r) * W + x0 + bx + c] = Clip(_pred[(by + r) * 16 + bx + c] + _r[r * 4 + c]);
                }
                for (int comp = 0; comp < 2; comp++)
                {
                    var R = comp == 0 ? RecU : RecV; var c4 = _cdc[comp];
                    int c0 = cbpc != 0 ? c4[0] : 0, c1 = cbpc != 0 ? c4[1] : 0, c2 = cbpc != 0 ? c4[2] : 0, c3 = cbpc != 0 ? c4[3] : 0;
                    var f = _c4; f[0] = c0 + c1 + c2 + c3; f[1] = c0 - c1 + c2 - c3; f[2] = c0 + c1 - c2 - c3; f[3] = c0 - c1 - c2 + c3;
                    int lsc = 16 * Vs[mc, 0];
                    for (int cb = 0; cb < 4; cb++)
                    {
                        int bx = (cb & 1) * 4, by = (cb >> 1) * 4; var q = _cac[comp][cb];
                        for (int i = 1; i < 16; i++) { int cv = cbpc == 2 ? q[i] : 0, ls = 16 * Vs[mc, Pc[i]]; _d[i] = qpc >= 24 ? (cv * ls) << (qpc / 6 - 4) : (cv * ls + (1 << (3 - qpc / 6))) >> (4 - qpc / 6); }
                        _d[0] = ((f[cb] * lsc) << (qpc / 6)) >> 5;
                        Inv4(_d, _r);
                        for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) R[(my * 8 + by + r) * CW + mx * 8 + bx + c] = Clip(_cpred[comp][(by + r) * 8 + bx + c] + _r[r * 4 + c]);
                    }
                }
            }
        b.Trailing();
        return b.Nal(0x65);
    }
    /// <summary>nC of a 4×4 block from its left and upper neighbours' coefficient counts (9.2.1).</summary>
    private static int Nc(int[] nz, int stride, int bx, int by)
    {
        bool a = bx > 0, t = by > 0;
        int na = a ? nz[by * stride + bx - 1] : 0, nb = t ? nz[(by - 1) * stride + bx] : 0;
        return a && t ? (na + nb + 1) >> 1 : a ? na : t ? nb : 0;
    }

    /// <summary>RGBA (8 bits a channel, rows of `stride` bytes) → limited-range BT.709 Y′CbCr 4:2:0 in the padded
    /// planes; the picture's last row and column repeat into the padding.</summary>
    public void FromRgba(ReadOnlySpan<byte> rgba, int width, int height, int stride, int channels, byte[] y, byte[] u, byte[] v)
    {
        int W = PW, CW = PW / 2;
        for (int py = 0; py < PH; py++)
        {
            int sy = Math.Min(py, height - 1);
            for (int px = 0; px < W; px++)
            {
                int sx = Math.Min(px, width - 1), o = sy * stride + sx * channels;
                int r = rgba[o], g = rgba[o + 1], bl = rgba[o + 2];
                // 219/255 · (0.2126, 0.7152, 0.0722) in 1/65536
                y[py * W + px] = (byte)((11966 * r + 40254 * g + 4064 * bl + (16 << 16) + 32768) >> 16);
            }
        }
        for (int cy = 0; cy < PH / 2; cy++)
            for (int cx = 0; cx < CW; cx++)
            {
                int r = 0, g = 0, bl = 0;
                for (int k = 0; k < 4; k++)
                {
                    int sx = Math.Min(cx * 2 + (k & 1), width - 1), sy = Math.Min(cy * 2 + (k >> 1), height - 1), o = sy * stride + sx * channels;
                    r += rgba[o]; g += rgba[o + 1]; bl += rgba[o + 2];
                }
                // 224/255 · (−0.1146, −0.3854, 0.5) and (0.5, −0.4542, −0.0458), the four samples summed
                u[cy * CW + cx] = Clip((-6596 * r - 22189 * g + 28784 * bl + (128 << 18) + (1 << 17)) >> 18);
                v[cy * CW + cx] = Clip((28784 * r - 26145 * g - 2639 * bl + (128 << 18) + (1 << 17)) >> 18);
            }
    }
}

/// <summary>
/// An MP4 file (ISO BMFF) of one H.264 video track written as it is encoded: ftyp, the samples in mdat, then moov
/// with the sample tables (all samples are sync samples).
/// </summary>
public sealed class Mp4Writer : IDisposable
{
    private readonly Stream _s; private readonly int _w, _h, _fps; private readonly long _mdatStart;
    private readonly List<uint> _sizes = new(); private readonly List<long> _offsets = new();
    private byte[]? _sps, _pps; private bool _done;
    public Mp4Writer(Stream s, int width, int height, int fps)
    {
        _s = s; _w = width; _h = height; _fps = fps;
        Box("ftyp", w => { w.Write(Ascii("isom")); BE(w, 0x200u); w.Write(Ascii("isom")); w.Write(Ascii("iso2")); w.Write(Ascii("avc1")); w.Write(Ascii("mp41")); });
        _mdatStart = _s.Position;
        var bw = new BinaryWriter(_s, System.Text.Encoding.ASCII, true);
        BE(bw, 1u); bw.Write(Ascii("mdat")); BE64(bw, 0); bw.Flush(); // 64-bit size, patched at the end
    }
    public long Frames => _sizes.Count;
    /// <summary>One frame: the slice NAL units (without start codes); the SPS and PPS go into the sample description.</summary>
    public void Add(byte[] sps, byte[] pps, params byte[][] nals)
    {
        _sps ??= sps; _pps ??= pps;
        var bw = new BinaryWriter(_s, System.Text.Encoding.ASCII, true);
        _offsets.Add(_s.Position); uint size = 0;
        foreach (var n in nals) { BE(bw, (uint)n.Length); bw.Write(n); size += 4 + (uint)n.Length; }
        bw.Flush(); _sizes.Add(size);
    }
    public void Finish()
    {
        if (_done) return; _done = true;
        long end = _s.Position;
        _s.Position = _mdatStart + 8; var bw = new BinaryWriter(_s, System.Text.Encoding.ASCII, true); BE64(bw, (ulong)(end - _mdatStart)); bw.Flush();
        _s.Position = end;
        uint n = (uint)_sizes.Count, timescale = (uint)(_fps * 1000), delta = 1000, duration = n * delta;
        bool co64 = end > uint.MaxValue;
        Box("moov", m =>
        {
            Sub(m, "mvhd", w => { BE(w, 0u); BE(w, 0u); BE(w, 0u); BE(w, timescale); BE(w, duration); BE(w, 0x00010000u); BEs(w, 0x0100); BEs(w, 0); BE(w, 0u); BE(w, 0u); Matrix(w); for (int i = 0; i < 6; i++) BE(w, 0u); BE(w, 2u); });
            Sub(m, "trak", t =>
            {
                Sub(t, "tkhd", w => { BE(w, 3u); BE(w, 0u); BE(w, 0u); BE(w, 1u); BE(w, 0u); BE(w, duration); BE(w, 0u); BE(w, 0u); BEs(w, 0); BEs(w, 0); BEs(w, 0); BEs(w, 0); Matrix(w); BE(w, (uint)_w << 16); BE(w, (uint)_h << 16); });
                Sub(t, "mdia", md =>
                {
                    Sub(md, "mdhd", w => { BE(w, 0u); BE(w, 0u); BE(w, 0u); BE(w, timescale); BE(w, duration); BEs(w, 0x55C4); BEs(w, 0); });
                    Sub(md, "hdlr", w => { BE(w, 0u); BE(w, 0u); w.Write(Ascii("vide")); BE(w, 0u); BE(w, 0u); BE(w, 0u); w.Write(Ascii("Hockey Manager replay")); w.Write((byte)0); });
                    Sub(md, "minf", mi =>
                    {
                        Sub(mi, "vmhd", w => { BE(w, 1u); BEs(w, 0); BEs(w, 0); BEs(w, 0); BEs(w, 0); });
                        Sub(mi, "dinf", di => Sub(di, "dref", w => { BE(w, 0u); BE(w, 1u); Sub(w, "url ", u => BE(u, 1u)); }));
                        Sub(mi, "stbl", st =>
                        {
                            Sub(st, "stsd", w =>
                            {
                                BE(w, 0u); BE(w, 1u);
                                Sub(w, "avc1", a =>
                                {
                                    for (int i = 0; i < 6; i++) a.Write((byte)0); BEs(a, 1); BEs(a, 0); BEs(a, 0); BE(a, 0u); BE(a, 0u); BE(a, 0u);
                                    BEs(a, (ushort)_w); BEs(a, (ushort)_h); BE(a, 0x00480000u); BE(a, 0x00480000u); BE(a, 0u); BEs(a, 1);
                                    var name = new byte[32]; a.Write(name); BEs(a, 0x18); BEs(a, 0xFFFF);
                                    Sub(a, "avcC", c =>
                                    {
                                        var sps = _sps ?? Array.Empty<byte>(); var pps = _pps ?? Array.Empty<byte>();
                                        c.Write((byte)1); c.Write(sps.Length > 3 ? sps[1] : (byte)66); c.Write(sps.Length > 3 ? sps[2] : (byte)0xC0); c.Write(sps.Length > 3 ? sps[3] : (byte)31);
                                        c.Write((byte)0xFF); c.Write((byte)0xE1); BEs(c, (ushort)sps.Length); c.Write(sps); c.Write((byte)1); BEs(c, (ushort)pps.Length); c.Write(pps);
                                    });
                                });
                            });
                            Sub(st, "stts", w => { BE(w, 0u); BE(w, 1u); BE(w, n); BE(w, delta); });
                            Sub(st, "stsc", w => { BE(w, 0u); BE(w, 1u); BE(w, 1u); BE(w, 1u); BE(w, 1u); });
                            Sub(st, "stsz", w => { BE(w, 0u); BE(w, 0u); BE(w, n); foreach (var s in _sizes) BE(w, s); });
                            if (co64) Sub(st, "co64", w => { BE(w, 0u); BE(w, n); foreach (var o in _offsets) BE64(w, (ulong)o); });
                            else Sub(st, "stco", w => { BE(w, 0u); BE(w, n); foreach (var o in _offsets) BE(w, (uint)o); });
                        });
                    });
                });
            });
        });
        _s.Flush();
    }
    public void Dispose() { Finish(); }

    private static byte[] Ascii(string s) => System.Text.Encoding.ASCII.GetBytes(s);
    private static void BE(BinaryWriter w, uint v) { w.Write((byte)(v >> 24)); w.Write((byte)(v >> 16)); w.Write((byte)(v >> 8)); w.Write((byte)v); }
    private static void BEs(BinaryWriter w, ushort v) { w.Write((byte)(v >> 8)); w.Write((byte)v); }
    private static void BEs(BinaryWriter w, int v) => BEs(w, (ushort)v);
    private static void BE64(BinaryWriter w, ulong v) { BE(w, (uint)(v >> 32)); BE(w, (uint)v); }
    private static void Matrix(BinaryWriter w) { foreach (uint v in new uint[] { 0x00010000, 0, 0, 0, 0x00010000, 0, 0, 0, 0x40000000 }) BE(w, v); }
    private static byte[] Build(string type, Action<BinaryWriter> body)
    {
        using var ms = new MemoryStream(); using var w = new BinaryWriter(ms);
        w.Write(new byte[4]); w.Write(Ascii(type)); body(w); w.Flush();
        var a = ms.ToArray(); uint len = (uint)a.Length; a[0] = (byte)(len >> 24); a[1] = (byte)(len >> 16); a[2] = (byte)(len >> 8); a[3] = (byte)len; return a;
    }
    private static void Sub(BinaryWriter parent, string type, Action<BinaryWriter> body) => parent.Write(Build(type, body));
    private void Box(string type, Action<BinaryWriter> body) { var a = Build(type, body); _s.Write(a, 0, a.Length); }
}
