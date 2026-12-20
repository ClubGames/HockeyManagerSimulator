using System;
using Jint;
using Jint.Native;
using Jint.Runtime;
using Jint.Runtime.Interop;

namespace HockeyManagerSimulator.Game;

/// <summary>
/// Bit-for-bit ports of the Math functions that Node 22 (V8 12.4, built without
/// V8_USE_LIBM_TRIG_FUNCTIONS) uses: the fdlibm code in deps/v8/src/base/ieee754.cc
/// and MathHypot from deps/v8/src/builtins/math.tq. Jint forwards Math.sin/cos/atan2/
/// pow/... to System.Math, i.e. to the platform C library (glibc, the MSVC CRT or
/// bionic), and those differ from V8 in the last bit for a few percent of the
/// arguments PlayRink actually produces; Jint's hypot is a plain sqrt(Σx²). One-ulp
/// differences compound in the rink simulation until a discrete decision flips.
///
/// Only the engines that run the original PlayRink/GameSim code use this; it does
/// not change the TypeScript engine. sin/cos arguments beyond 2^19·π/2 (never
/// produced by the rink) fall back to System.Math, because the large-argument
/// Payne–Hanek reduction (__kernel_rem_pio2) is not ported.
/// </summary>
public static class V8Math
{
    private static readonly string[] Unary = { "sin", "cos", "acos", "exp", "log", "log2" };

    /// <summary>Replaces Math.sin/cos/acos/exp/log/log2/atan2/pow/hypot with the V8 ports.
    /// Call before executing the bundle so captured references see the replacements.</summary>
    public static void Install(Engine engine)
    {
        Func<double, double>[] unary = { Sin, Cos, Acos, Exp, Log, Log2 };
        for (int i = 0; i < Unary.Length; i++)
        {
            var f = unary[i];
            engine.SetValue("__hmsV8_" + Unary[i], new ClrFunction(engine, Unary[i], (_, a) => JsNumber.Create(f(Arg(a, 0))), 1));
        }
        engine.SetValue("__hmsV8_atan2", new ClrFunction(engine, "atan2", (_, a) => JsNumber.Create(Atan2(Arg(a, 0), Arg(a, 1))), 2));
        engine.SetValue("__hmsV8_pow", new ClrFunction(engine, "pow", (_, a) => JsNumber.Create(Pow(Arg(a, 0), Arg(a, 1))), 2));
        engine.SetValue("__hmsV8_hypot", new ClrFunction(engine, "hypot", (_, a) =>
        {
            Span<double> values = a.Length <= 8 ? stackalloc double[a.Length] : new double[a.Length];
            for (int i = 0; i < a.Length; i++) values[i] = TypeConverter.ToNumber(a[i]);
            return JsNumber.Create(Hypot(values));
        }, 2));
        engine.Execute("(function(){var n=['sin','cos','acos','exp','log','log2','atan2','pow','hypot'];for(var i=0;i<n.length;i++){var k='__hmsV8_'+n[i];" +
                       "Object.defineProperty(Math,n[i],{value:globalThis[k],writable:true,enumerable:false,configurable:true});delete globalThis[k];}})();");
    }

    private static double Arg(JsValue[] a, int i) => i < a.Length ? TypeConverter.ToNumber(a[i]) : double.NaN;

    // ---- word access (EXTRACT_WORDS / GET_HIGH_WORD / INSERT_WORDS / SET_*_WORD) ----
    private static int Hi(double d) => (int)(BitConverter.DoubleToInt64Bits(d) >> 32);
    private static uint Lo(double d) => unchecked((uint)BitConverter.DoubleToInt64Bits(d));
    private static double FromWords(int hi, uint lo) => BitConverter.Int64BitsToDouble(((long)hi << 32) | lo);
    private static double WithHi(double d, int hi) => FromWords(hi, Lo(d));
    private static double WithLo(double d, uint lo) => FromWords(Hi(d), lo);

    // ---- argument reduction for |x| <= 2^19·π/2 (__ieee754_rem_pio2 without Payne–Hanek) ----
    private static readonly int[] Npio2Hw =
    {
        0x3FF921FB, 0x400921FB, 0x4012D97C, 0x401921FB, 0x401F6A7A, 0x4022D97C,
        0x4025FDBB, 0x402921FB, 0x402C463A, 0x402F6A7A, 0x4031475C, 0x4032D97C,
        0x40346B9C, 0x4035FDBB, 0x40378FDB, 0x403921FB, 0x403AB41B, 0x403C463A,
        0x403DD85A, 0x403F6A7A, 0x40407E4C, 0x4041475C, 0x4042106C, 0x4042D97C,
        0x4043A28C, 0x40446B9C, 0x404534AC, 0x4045FDBB, 0x4046C6CB, 0x40478FDB,
        0x404858EB, 0x404921FB,
    };

    private static int RemPio2(double x, out double y0, out double y1)
    {
        const double half = 5.00000000000000000000e-01,
            invpio2 = 6.36619772367581382433e-01,
            pio2_1 = 1.57079632673412561417e+00,
            pio2_1t = 6.07710050650619224932e-11,
            pio2_2 = 6.07710050630396597660e-11,
            pio2_2t = 2.02226624879595063154e-21,
            pio2_3 = 2.02226624871116645580e-21,
            pio2_3t = 8.47842766036889956997e-32;
        int hx = Hi(x), ix = hx & 0x7FFFFFFF;
        if (ix <= 0x3FE921FB) { y0 = x; y1 = 0; return 0; }
        if (ix < 0x4002D97C)
        {
            double z;
            if (hx > 0)
            {
                z = x - pio2_1;
                if (ix != 0x3FF921FB) { y0 = z - pio2_1t; y1 = (z - y0) - pio2_1t; }
                else { z -= pio2_2; y0 = z - pio2_2t; y1 = (z - y0) - pio2_2t; }
                return 1;
            }
            z = x + pio2_1;
            if (ix != 0x3FF921FB) { y0 = z + pio2_1t; y1 = (z - y0) + pio2_1t; }
            else { z += pio2_2; y0 = z + pio2_2t; y1 = (z - y0) + pio2_2t; }
            return -1;
        }
        // Medium size; callers route ix > 0x413921FB elsewhere.
        double t = Math.Abs(x);
        int n = (int)(t * invpio2 + half);
        double fn = n;
        double r = t - fn * pio2_1;
        double w = fn * pio2_1t;
        if (n < 32 && ix != Npio2Hw[n - 1])
        {
            y0 = r - w;
        }
        else
        {
            int j = ix >> 20;
            y0 = r - w;
            uint high = (uint)Hi(y0);
            int i = j - (int)((high >> 20) & 0x7FF);
            if (i > 16)
            {
                t = r;
                w = fn * pio2_2;
                r = t - w;
                w = fn * pio2_2t - ((t - r) - w);
                y0 = r - w;
                high = (uint)Hi(y0);
                i = j - (int)((high >> 20) & 0x7FF);
                if (i > 49)
                {
                    t = r;
                    w = fn * pio2_3;
                    r = t - w;
                    w = fn * pio2_3t - ((t - r) - w);
                    y0 = r - w;
                }
            }
        }
        y1 = (r - y0) - w;
        if (hx < 0) { y0 = -y0; y1 = -y1; return -n; }
        return n;
    }

    private static double KernelCos(double x, double y)
    {
        const double one = 1.00000000000000000000e+00,
            C1 = 4.16666666666666019037e-02,
            C2 = -1.38888888888741095749e-03,
            C3 = 2.48015872894767294178e-05,
            C4 = -2.75573143513906633035e-07,
            C5 = 2.08757232129817482790e-09,
            C6 = -1.13596475577881948265e-11;
        int ix = Hi(x) & 0x7FFFFFFF;
        if (ix < 0x3E400000 && (int)x == 0) return one;
        double z = x * x;
        double r = z * (C1 + z * (C2 + z * (C3 + z * (C4 + z * (C5 + z * C6)))));
        if (ix < 0x3FD33333) return one - (0.5 * z - (z * r - x * y));
        double qx = ix > 0x3FE90000 ? 0.28125 : FromWords(ix - 0x00200000, 0);
        double iz = 0.5 * z - qx;
        double a = one - qx;
        return a - (iz - (z * r - x * y));
    }

    private static double KernelSin(double x, double y, int iy)
    {
        const double half = 5.00000000000000000000e-01,
            S1 = -1.66666666666666324348e-01,
            S2 = 8.33333333332248946124e-03,
            S3 = -1.98412698298579493134e-04,
            S4 = 2.75573137070700676789e-06,
            S5 = -2.50507602534068634195e-08,
            S6 = 1.58969099521155010221e-10;
        int ix = Hi(x) & 0x7FFFFFFF;
        if (ix < 0x3E400000 && (int)x == 0) return x;
        double z = x * x;
        double v = z * x;
        double r = S2 + z * (S3 + z * (S4 + z * (S5 + z * S6)));
        if (iy == 0) return x + v * (S1 + z * r);
        return x - ((z * (half * y - v * r) - y) - v * S1);
    }

    public static double Sin(double x)
    {
        int ix = Hi(x) & 0x7FFFFFFF;
        if (ix <= 0x3FE921FB) return KernelSin(x, 0.0, 0);
        if (ix >= 0x7FF00000) return x - x;
        if (ix > 0x413921FB) return Math.Sin(x);
        int n = RemPio2(x, out double y0, out double y1);
        switch (n & 3)
        {
            case 0: return KernelSin(y0, y1, 1);
            case 1: return KernelCos(y0, y1);
            case 2: return -KernelSin(y0, y1, 1);
            default: return -KernelCos(y0, y1);
        }
    }

    public static double Cos(double x)
    {
        int ix = Hi(x) & 0x7FFFFFFF;
        if (ix <= 0x3FE921FB) return KernelCos(x, 0.0);
        if (ix >= 0x7FF00000) return x - x;
        if (ix > 0x413921FB) return Math.Cos(x);
        int n = RemPio2(x, out double y0, out double y1);
        switch (n & 3)
        {
            case 0: return KernelCos(y0, y1);
            case 1: return -KernelSin(y0, y1, 1);
            case 2: return -KernelCos(y0, y1);
            default: return KernelSin(y0, y1, 1);
        }
    }

    public static double Acos(double x)
    {
        const double one = 1.00000000000000000000e+00,
            pi = 3.14159265358979311600e+00,
            pio2_hi = 1.57079632679489655800e+00,
            pio2_lo = 6.12323399573676603587e-17,
            pS0 = 1.66666666666666657415e-01,
            pS1 = -3.25565818622400915405e-01,
            pS2 = 2.01212532134862925881e-01,
            pS3 = -4.00555345006794114027e-02,
            pS4 = 7.91534994289814532176e-04,
            pS5 = 3.47933107596021167570e-05,
            qS1 = -2.40339491173441421878e+00,
            qS2 = 2.02094576023350569471e+00,
            qS3 = -6.88283971605453293030e-01,
            qS4 = 7.70381505559019352791e-02;
        double z, p, q, r, w, s, c, df;
        int hx = Hi(x), ix = hx & 0x7FFFFFFF;
        if (ix >= 0x3FF00000)
        {
            uint lx = Lo(x);
            if (((uint)(ix - 0x3FF00000) | lx) == 0) return hx > 0 ? 0.0 : pi + 2.0 * pio2_lo;
            return double.NaN;
        }
        if (ix < 0x3FE00000)
        {
            if (ix <= 0x3C600000) return pio2_hi + pio2_lo;
            z = x * x;
            p = z * (pS0 + z * (pS1 + z * (pS2 + z * (pS3 + z * (pS4 + z * pS5)))));
            q = one + z * (qS1 + z * (qS2 + z * (qS3 + z * qS4)));
            r = p / q;
            return pio2_hi - (x - (pio2_lo - x * r));
        }
        if (hx < 0)
        {
            z = (one + x) * 0.5;
            p = z * (pS0 + z * (pS1 + z * (pS2 + z * (pS3 + z * (pS4 + z * pS5)))));
            q = one + z * (qS1 + z * (qS2 + z * (qS3 + z * qS4)));
            s = Math.Sqrt(z);
            r = p / q;
            w = r * s - pio2_lo;
            return pi - 2.0 * (s + w);
        }
        z = (one - x) * 0.5;
        s = Math.Sqrt(z);
        df = WithLo(s, 0);
        c = (z - df * df) / (s + df);
        p = z * (pS0 + z * (pS1 + z * (pS2 + z * (pS3 + z * (pS4 + z * pS5)))));
        q = one + z * (qS1 + z * (qS2 + z * (qS3 + z * qS4)));
        r = p / q;
        w = r * s + c;
        return 2.0 * (df + w);
    }

    private static readonly double[] AtanHi = { 4.63647609000806093515e-01, 7.85398163397448278999e-01, 9.82793723247329054082e-01, 1.57079632679489655800e+00 };
    private static readonly double[] AtanLo = { 2.26987774529616870924e-17, 3.06161699786838301793e-17, 1.39033110312309984516e-17, 6.12323399573676603587e-17 };
    private static readonly double[] AT =
    {
        3.33333333333329318027e-01, -1.99999999998764832476e-01, 1.42857142725034663711e-01,
        -1.11111104054623557880e-01, 9.09088713343650656196e-02, -7.69187620504482999495e-02,
        6.66107313738753120669e-02, -5.83357013379057348645e-02, 4.97687799461593236017e-02,
        -3.65315727442169155270e-02, 1.62858201153657823623e-02,
    };

    public static double Atan(double x)
    {
        const double one = 1.0;
        double w, s1, s2, z;
        int id;
        int hx = Hi(x), ix = hx & 0x7FFFFFFF;
        if (ix >= 0x44100000)
        {
            uint low = Lo(x);
            if (ix > 0x7FF00000 || (ix == 0x7FF00000 && low != 0)) return x + x;
            return hx > 0 ? AtanHi[3] + AtanLo[3] : -AtanHi[3] - AtanLo[3];
        }
        if (ix < 0x3FDC0000)
        {
            if (ix < 0x3E400000) return x; // huge + x > one always holds
            id = -1;
        }
        else
        {
            x = Math.Abs(x);
            if (ix < 0x3FF30000)
            {
                if (ix < 0x3FE60000) { id = 0; x = (2.0 * x - one) / (2.0 + x); }
                else { id = 1; x = (x - one) / (x + one); }
            }
            else
            {
                if (ix < 0x40038000) { id = 2; x = (x - 1.5) / (one + 1.5 * x); }
                else { id = 3; x = -1.0 / x; }
            }
        }
        z = x * x;
        w = z * z;
        s1 = z * (AT[0] + w * (AT[2] + w * (AT[4] + w * (AT[6] + w * (AT[8] + w * AT[10])))));
        s2 = w * (AT[1] + w * (AT[3] + w * (AT[5] + w * (AT[7] + w * AT[9]))));
        if (id < 0) return x - x * (s1 + s2);
        z = AtanHi[id] - ((x * (s1 + s2) - AtanLo[id]) - x);
        return hx < 0 ? -z : z;
    }

    public static double Atan2(double y, double x)
    {
        // tiny and pi_lo are volatile in V8; the values are the same.
        double tiny = 1.0e-300, pi_lo = 1.2246467991473531772E-16;
        const double zero = 0.0,
            pi_o_4 = 7.8539816339744827900E-01,
            pi_o_2 = 1.5707963267948965580E+00,
            pi = 3.1415926535897931160E+00;
        unchecked
        {
            double z;
            int k, m;
            int hx = Hi(x); uint lx = Lo(x); int ix = hx & 0x7FFFFFFF;
            int hy = Hi(y); uint ly = Lo(y); int iy = hy & 0x7FFFFFFF;
            if (((uint)ix | ((lx | (uint)(-(int)lx)) >> 31)) > 0x7FF00000u ||
                ((uint)iy | ((ly | (uint)(-(int)ly)) >> 31)) > 0x7FF00000u)
                return x + y;
            if (((uint)(hx - 0x3FF00000) | lx) == 0) return Atan(y);
            m = ((hy >> 31) & 1) | ((hx >> 30) & 2);
            if (((uint)iy | ly) == 0)
            {
                switch (m)
                {
                    case 0:
                    case 1: return y;
                    case 2: return pi + tiny;
                    default: return -pi - tiny;
                }
            }
            if (((uint)ix | lx) == 0) return hy < 0 ? -pi_o_2 - tiny : pi_o_2 + tiny;
            if (ix == 0x7FF00000)
            {
                if (iy == 0x7FF00000)
                {
                    switch (m)
                    {
                        case 0: return pi_o_4 + tiny;
                        case 1: return -pi_o_4 - tiny;
                        case 2: return 3.0 * pi_o_4 + tiny;
                        default: return -3.0 * pi_o_4 - tiny;
                    }
                }
                switch (m)
                {
                    case 0: return zero;
                    case 1: return -zero;
                    case 2: return pi + tiny;
                    default: return -pi - tiny;
                }
            }
            if (iy == 0x7FF00000) return hy < 0 ? -pi_o_2 - tiny : pi_o_2 + tiny;
            k = (iy - ix) >> 20;
            if (k > 60) { z = pi_o_2 + 0.5 * pi_lo; m &= 1; }
            else if (hx < 0 && k < -60) z = 0.0;
            else z = Atan(Math.Abs(y / x));
            switch (m)
            {
                case 0: return z;
                case 1: return -z;
                case 2: return pi - (z - pi_lo);
                default: return (z - pi_lo) - pi;
            }
        }
    }

    public static double Exp(double x)
    {
        const double one = 1.0,
            o_threshold = 7.09782712893383973096e+02,
            u_threshold = -7.45133219101941108420e+02,
            ln2HI0 = 6.93147180369123816490e-01,
            ln2LO0 = 1.90821492927058770002e-10,
            invln2 = 1.44269504088896338700e+00,
            P1 = 1.66666666666666019037e-01,
            P2 = -2.77777777770155933842e-03,
            P3 = 6.61375632143793436117e-05,
            P4 = -1.65339022054652515390e-06,
            P5 = 4.13813679705723846039e-08,
            E = 2.718281828459045;
        double huge = 1.0e+300, twom1000 = 9.33263618503218878990e-302, two1023 = 8.988465674311579539e307;
        double y, hi = 0.0, lo = 0.0, c, t, twopk;
        int k = 0;
        uint hx = (uint)Hi(x);
        int xsb = (int)((hx >> 31) & 1);
        hx &= 0x7FFFFFFF;
        if (hx >= 0x40862E42)
        {
            if (hx >= 0x7FF00000)
            {
                uint lx = Lo(x);
                if (((hx & 0xFFFFF) | lx) != 0) return x + x;
                return xsb == 0 ? x : 0.0;
            }
            if (x > o_threshold) return huge * huge;
            if (x < u_threshold) return twom1000 * twom1000;
        }
        if (hx > 0x3FD62E42)
        {
            if (hx < 0x3FF0A2B2)
            {
                if (x == 1.0) return E;
                hi = x - (xsb == 0 ? ln2HI0 : -ln2HI0);
                lo = xsb == 0 ? ln2LO0 : -ln2LO0;
                k = 1 - xsb - xsb;
            }
            else
            {
                k = (int)(invln2 * x + (xsb == 0 ? 0.5 : -0.5));
                t = k;
                hi = x - t * ln2HI0;
                lo = t * ln2LO0;
            }
            x = hi - lo;
        }
        else if (hx < 0x3E300000)
        {
            return one + x; // huge + x > one always holds
        }
        else
        {
            k = 0;
        }
        t = x * x;
        twopk = k >= -1021
            ? FromWords(unchecked(0x3FF00000 + (int)((uint)k << 20)), 0)
            : FromWords(unchecked((int)(0x3FF00000u + ((uint)(k + 1000) << 20))), 0);
        c = x - t * (P1 + t * (P2 + t * (P3 + t * (P4 + t * P5))));
        if (k == 0) return one - ((x * c) / (c - 2.0) - x);
        y = one - ((lo - (x * c) / (2.0 - c)) - hi);
        if (k >= -1021)
        {
            if (k == 1024) return y * 2.0 * two1023;
            return y * twopk;
        }
        return y * twopk * twom1000;
    }

    public static double Log(double x)
    {
        const double ln2_hi = 6.93147180369123816490e-01,
            ln2_lo = 1.90821492927058770002e-10,
            two54 = 1.80143985094819840000e+16,
            Lg1 = 6.666666666666735130e-01,
            Lg2 = 3.999999999940941908e-01,
            Lg3 = 2.857142874366239149e-01,
            Lg4 = 2.222219843214978396e-01,
            Lg5 = 1.818357216161805012e-01,
            Lg6 = 1.531383769920937332e-01,
            Lg7 = 1.479819860511658591e-01,
            zero = 0.0;
        double hfsq, f, s, z, R, w, t1, t2, dk;
        int k, i, j;
        int hx = Hi(x); uint lx = Lo(x);
        k = 0;
        if (hx < 0x00100000)
        {
            if (((uint)(hx & 0x7FFFFFFF) | lx) == 0) return double.NegativeInfinity;
            if (hx < 0) return double.NaN;
            k -= 54;
            x *= two54;
            hx = Hi(x);
        }
        if (hx >= 0x7FF00000) return x + x;
        k += (hx >> 20) - 1023;
        hx &= 0x000FFFFF;
        i = (hx + 0x95F64) & 0x100000;
        x = WithHi(x, hx | (i ^ 0x3FF00000));
        k += i >> 20;
        f = x - 1.0;
        if ((0x000FFFFF & (2 + hx)) < 3)
        {
            if (f == zero)
            {
                if (k == 0) return zero;
                dk = k;
                return dk * ln2_hi + dk * ln2_lo;
            }
            R = f * f * (0.5 - 0.33333333333333333 * f);
            if (k == 0) return f - R;
            dk = k;
            return dk * ln2_hi - ((R - dk * ln2_lo) - f);
        }
        s = f / (2.0 + f);
        dk = k;
        z = s * s;
        i = hx - 0x6147A;
        w = z * z;
        j = 0x6B851 - hx;
        t1 = w * (Lg2 + w * (Lg4 + w * Lg6));
        t2 = z * (Lg1 + w * (Lg3 + w * (Lg5 + w * Lg7)));
        i |= j;
        R = t2 + t1;
        if (i > 0)
        {
            hfsq = 0.5 * f * f;
            if (k == 0) return f - (hfsq - s * (hfsq + R));
            return dk * ln2_hi - ((hfsq - (s * (hfsq + R) + dk * ln2_lo)) - f);
        }
        if (k == 0) return f - s * (f - R);
        return dk * ln2_hi - ((s * (f - R) - dk * ln2_lo) - f);
    }

    private static double KLog1p(double f)
    {
        const double Lg1 = 6.666666666666735130e-01,
            Lg2 = 3.999999999940941908e-01,
            Lg3 = 2.857142874366239149e-01,
            Lg4 = 2.222219843214978396e-01,
            Lg5 = 1.818357216161805012e-01,
            Lg6 = 1.531383769920937332e-01,
            Lg7 = 1.479819860511658591e-01;
        double s = f / (2.0 + f);
        double z = s * s;
        double w = z * z;
        double t1 = w * (Lg2 + w * (Lg4 + w * Lg6));
        double t2 = z * (Lg1 + w * (Lg3 + w * (Lg5 + w * Lg7)));
        double R = t2 + t1;
        double hfsq = 0.5 * f * f;
        return s * (hfsq + R);
    }

    public static double Log2(double x)
    {
        const double two54 = 1.80143985094819840000e+16,
            ivln2hi = 1.44269504072144627571e+00,
            ivln2lo = 1.67517131648865118353e-10;
        double f, hfsq, hi, lo, r, val_hi, val_lo, w, y;
        int i, k;
        int hx = Hi(x); uint lx = Lo(x);
        k = 0;
        if (hx < 0x00100000)
        {
            if (((uint)(hx & 0x7FFFFFFF) | lx) == 0) return double.NegativeInfinity;
            if (hx < 0) return double.NaN;
            k -= 54;
            x *= two54;
            hx = Hi(x);
        }
        if (hx >= 0x7FF00000) return x + x;
        if (hx == 0x3FF00000 && lx == 0) return 0.0;
        k += (hx >> 20) - 1023;
        hx &= 0x000FFFFF;
        i = (hx + 0x95F64) & 0x100000;
        x = WithHi(x, hx | (i ^ 0x3FF00000));
        k += i >> 20;
        y = k;
        f = x - 1.0;
        hfsq = 0.5 * f * f;
        r = KLog1p(f);
        hi = f - hfsq;
        hi = WithLo(hi, 0);
        lo = (f - hi) - hfsq + r;
        val_hi = hi * ivln2hi;
        val_lo = (lo + hi) * ivln2lo + lo * ivln2hi;
        w = y + val_hi;
        val_lo += (y - w) + val_hi;
        val_hi = w;
        return val_lo + val_hi;
    }

    public static double Pow(double x, double y)
    {
        const double zero = 0.0, one = 1.0, two = 2.0,
            two53 = 9007199254740992.0,
            huge = 1.0e300, tiny = 1.0e-300,
            L1 = 5.99999999999994648725e-01,
            L2 = 4.28571428578550184252e-01,
            L3 = 3.33333329818377432918e-01,
            L4 = 2.72728123808534006489e-01,
            L5 = 2.30660745775561754067e-01,
            L6 = 2.06975017800338417784e-01,
            P1 = 1.66666666666666019037e-01,
            P2 = -2.77777777770155933842e-03,
            P3 = 6.61375632143793436117e-05,
            P4 = -1.65339022054652515390e-06,
            P5 = 4.13813679705723846039e-08,
            lg2 = 6.93147180559945286227e-01,
            lg2_h = 6.93147182464599609375e-01,
            lg2_l = -1.90465429995776804525e-09,
            ovt = 8.0085662595372944372e-0017,
            cp = 9.61796693925975554329e-01,
            cp_h = 9.61796700954437255859e-01,
            cp_l = -7.02846165095275826516e-09,
            ivln2 = 1.44269504088896338700e+00,
            ivln2_h = 1.44269502162933349609e+00,
            ivln2_l = 1.92596299112661746887e-08;
        unchecked
        {
            double z, ax, z_h, z_l, p_h, p_l;
            double y1, t1, t2, r, s, t, u, v, w;
            int i, j, k, yisint, n;
            int hx = Hi(x); uint lx = Lo(x);
            int hy = Hi(y); uint ly = Lo(y);
            int ix = hx & 0x7fffffff, iy = hy & 0x7fffffff;
            if (((uint)iy | ly) == 0) return one;
            if (ix > 0x7ff00000 || (ix == 0x7ff00000 && lx != 0) || iy > 0x7ff00000 || (iy == 0x7ff00000 && ly != 0))
                return x + y;
            yisint = 0;
            if (hx < 0)
            {
                if (iy >= 0x43400000) yisint = 2;
                else if (iy >= 0x3ff00000)
                {
                    k = (iy >> 20) - 0x3ff;
                    if (k > 20)
                    {
                        j = (int)(ly >> (52 - k));
                        if ((j << (52 - k)) == (int)ly) yisint = 2 - (j & 1);
                    }
                    else if (ly == 0)
                    {
                        j = iy >> (20 - k);
                        if ((j << (20 - k)) == iy) yisint = 2 - (j & 1);
                    }
                }
            }
            if (ly == 0)
            {
                if (iy == 0x7ff00000)
                {
                    if (((uint)(ix - 0x3ff00000) | lx) == 0) return y - y;
                    if (ix >= 0x3ff00000) return hy >= 0 ? y : zero;
                    return hy < 0 ? -y : zero;
                }
                if (iy == 0x3ff00000) return hy < 0 ? one / x : x;
                if (hy == 0x40000000) return x * x;
                if (hy == 0x3fe00000 && hx >= 0) return Math.Sqrt(x);
            }
            ax = Math.Abs(x);
            if (lx == 0)
            {
                if (ix == 0x7ff00000 || ix == 0 || ix == 0x3ff00000)
                {
                    z = ax;
                    if (hy < 0) z = one / z;
                    if (hx < 0)
                    {
                        if (((ix - 0x3ff00000) | yisint) == 0) z = double.NaN;
                        else if (yisint == 1) z = -z;
                    }
                    return z;
                }
            }
            n = (hx >> 31) + 1;
            if ((n | yisint) == 0) return double.NaN;
            s = one;
            if ((n | (yisint - 1)) == 0) s = -one;
            if (iy > 0x41e00000)
            {
                if (iy > 0x43f00000)
                {
                    if (ix <= 0x3fefffff) return hy < 0 ? huge * huge : tiny * tiny;
                    if (ix >= 0x3ff00000) return hy > 0 ? huge * huge : tiny * tiny;
                }
                if (ix < 0x3fefffff) return hy < 0 ? s * huge * huge : s * tiny * tiny;
                if (ix > 0x3ff00000) return hy > 0 ? s * huge * huge : s * tiny * tiny;
                t = ax - one;
                w = (t * t) * (0.5 - t * (0.3333333333333333333333 - t * 0.25));
                u = ivln2_h * t;
                v = t * ivln2_l - w * ivln2;
                t1 = u + v;
                t1 = WithLo(t1, 0);
                t2 = v - (t1 - u);
            }
            else
            {
                double ss, s2, s_h, s_l, t_h, t_l;
                n = 0;
                if (ix < 0x00100000)
                {
                    ax *= two53;
                    n -= 53;
                    ix = Hi(ax);
                }
                n += (ix >> 20) - 0x3ff;
                j = ix & 0x000fffff;
                ix = j | 0x3ff00000;
                if (j <= 0x3988E) k = 0;
                else if (j < 0xBB67A) k = 1;
                else { k = 0; n += 1; ix -= 0x00100000; }
                ax = WithHi(ax, ix);
                double bp = k == 0 ? 1.0 : 1.5;
                double dp_h = k == 0 ? 0.0 : 5.84962487220764160156e-01;
                double dp_l = k == 0 ? 0.0 : 1.35003920212974897128e-08;
                u = ax - bp;
                v = one / (ax + bp);
                ss = u * v;
                s_h = WithLo(ss, 0);
                t_h = WithHi(zero, ((ix >> 1) | 0x20000000) + 0x00080000 + (k << 18));
                t_l = ax - (t_h - bp);
                s_l = v * ((u - s_h * t_h) - s_h * t_l);
                s2 = ss * ss;
                r = s2 * s2 * (L1 + s2 * (L2 + s2 * (L3 + s2 * (L4 + s2 * (L5 + s2 * L6)))));
                r += s_l * (s_h + ss);
                s2 = s_h * s_h;
                t_h = 3.0 + s2 + r;
                t_h = WithLo(t_h, 0);
                t_l = r - ((t_h - 3.0) - s2);
                u = s_h * t_h;
                v = s_l * t_h + t_l * ss;
                p_h = u + v;
                p_h = WithLo(p_h, 0);
                p_l = v - (p_h - u);
                z_h = cp_h * p_h;
                z_l = cp_l * p_h + p_l * cp + dp_l;
                t = n;
                t1 = ((z_h + z_l) + dp_h) + t;
                t1 = WithLo(t1, 0);
                t2 = z_l - (((t1 - t) - dp_h) - z_h);
            }
            y1 = WithLo(y, 0);
            p_l = (y - y1) * t1 + y * t2;
            p_h = y1 * t1;
            z = p_l + p_h;
            j = Hi(z); i = (int)Lo(z);
            if (j >= 0x40900000)
            {
                if (((j - 0x40900000) | i) != 0) return s * huge * huge;
                if (p_l + ovt > z - p_h) return s * huge * huge;
            }
            else if ((j & 0x7fffffff) >= 0x4090cc00)
            {
                if ((((uint)j - 0xc090cc00u) | (uint)i) != 0) return s * tiny * tiny;
                if (p_l <= z - p_h) return s * tiny * tiny;
            }
            i = j & 0x7fffffff;
            k = (i >> 20) - 0x3ff;
            n = 0;
            if (i > 0x3fe00000)
            {
                n = j + (0x00100000 >> (k + 1));
                k = ((n & 0x7fffffff) >> 20) - 0x3ff;
                t = WithHi(zero, n & ~(0x000fffff >> k));
                n = ((n & 0x000fffff) | 0x00100000) >> (20 - k);
                if (j < 0) n = -n;
                p_h -= t;
            }
            t = p_l + p_h;
            t = WithLo(t, 0);
            u = t * lg2_h;
            v = (p_l - (t - p_h)) * lg2 + t * lg2_l;
            z = u + v;
            w = v - (z - u);
            t = z * z;
            t1 = z - t * (P1 + t * (P2 + t * (P3 + t * (P4 + t * P5))));
            r = (z * t1) / ((t1 - two) - (w + z * w));
            z = one - (r - z);
            j = Hi(z);
            j += (int)((uint)n << 20);
            if ((j >> 20) <= 0) z = Math.ScaleB(z, n);
            else z = WithHi(z, Hi(z) + (int)((uint)n << 20));
            return s * z;
        }
    }

    /// <summary>MathHypot from V8 12.4 math.tq: normalised by the largest magnitude, Kahan-summed.</summary>
    public static double Hypot(ReadOnlySpan<double> values)
    {
        if (values.Length == 0) return 0;
        bool oneArgIsNaN = false;
        double max = 0;
        for (int i = 0; i < values.Length; i++)
        {
            double value = values[i];
            if (double.IsNaN(value)) oneArgIsNaN = true;
            else
            {
                double abs = Math.Abs(value);
                if (abs > max) max = abs;
            }
        }
        if (max == double.PositiveInfinity) return double.PositiveInfinity;
        if (oneArgIsNaN) return double.NaN;
        if (max == 0) return 0;
        double sum = 0, compensation = 0;
        for (int i = 0; i < values.Length; i++)
        {
            double n = Math.Abs(values[i]) / max;
            double summand = n * n - compensation;
            double preliminary = sum + summand;
            compensation = (preliminary - sum) - summand;
            sum = preliminary;
        }
        return Math.Sqrt(sum) * max;
    }
}
