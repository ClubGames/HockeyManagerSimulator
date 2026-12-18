namespace HockeyManagerSimulator.Game;

/// <summary>The CAVLC code tables of H.264 (Tables 9-5, 9-7, 9-8, 9-9, 9-10) as (code, length); generated from x264's common/tables.c.</summary>
internal static class H264Vlc
{
    internal readonly record struct Vlc(int Code, int Len);
    /// <summary>coeff_token with no coefficients, by table (nC 0–1, 2–3, 4–7, 8+, chroma DC).</summary>
    internal static readonly Vlc[] Coeff0 = { new(1,1), new(3,2), new(15,4), new(3,6), new(1,2) };
    /// <summary>coeff_token [table][TotalCoeff−1][TrailingOnes].</summary>
    internal static readonly Vlc[][][] CoeffToken = {
        new Vlc[][] {
            new Vlc[] { new(5,6), new(1,2), default, default },
            new Vlc[] { new(7,8), new(4,6), new(1,3), default },
            new Vlc[] { new(7,9), new(6,8), new(5,7), new(3,5) },
            new Vlc[] { new(7,10), new(6,9), new(5,8), new(3,6) },
            new Vlc[] { new(7,11), new(6,10), new(5,9), new(4,7) },
            new Vlc[] { new(15,13), new(6,11), new(5,10), new(4,8) },
            new Vlc[] { new(11,13), new(14,13), new(5,11), new(4,9) },
            new Vlc[] { new(8,13), new(10,13), new(13,13), new(4,10) },
            new Vlc[] { new(15,14), new(14,14), new(9,13), new(4,11) },
            new Vlc[] { new(11,14), new(10,14), new(13,14), new(12,13) },
            new Vlc[] { new(15,15), new(14,15), new(9,14), new(12,14) },
            new Vlc[] { new(11,15), new(10,15), new(13,15), new(8,14) },
            new Vlc[] { new(15,16), new(1,15), new(9,15), new(12,15) },
            new Vlc[] { new(11,16), new(14,16), new(13,16), new(8,15) },
            new Vlc[] { new(7,16), new(10,16), new(9,16), new(12,16) },
            new Vlc[] { new(4,16), new(6,16), new(5,16), new(8,16) } },
        new Vlc[][] {
            new Vlc[] { new(11,6), new(2,2), default, default },
            new Vlc[] { new(7,6), new(7,5), new(3,3), default },
            new Vlc[] { new(7,7), new(10,6), new(9,6), new(5,4) },
            new Vlc[] { new(7,8), new(6,6), new(5,6), new(4,4) },
            new Vlc[] { new(4,8), new(6,7), new(5,7), new(6,5) },
            new Vlc[] { new(7,9), new(6,8), new(5,8), new(8,6) },
            new Vlc[] { new(15,11), new(6,9), new(5,9), new(4,6) },
            new Vlc[] { new(11,11), new(14,11), new(13,11), new(4,7) },
            new Vlc[] { new(15,12), new(10,11), new(9,11), new(4,9) },
            new Vlc[] { new(11,12), new(14,12), new(13,12), new(12,11) },
            new Vlc[] { new(8,12), new(10,12), new(9,12), new(8,11) },
            new Vlc[] { new(15,13), new(14,13), new(13,13), new(12,12) },
            new Vlc[] { new(11,13), new(10,13), new(9,13), new(12,13) },
            new Vlc[] { new(7,13), new(11,14), new(6,13), new(8,13) },
            new Vlc[] { new(9,14), new(8,14), new(10,14), new(1,13) },
            new Vlc[] { new(7,14), new(6,14), new(5,14), new(4,14) } },
        new Vlc[][] {
            new Vlc[] { new(15,6), new(14,4), default, default },
            new Vlc[] { new(11,6), new(15,5), new(13,4), default },
            new Vlc[] { new(8,6), new(12,5), new(14,5), new(12,4) },
            new Vlc[] { new(15,7), new(10,5), new(11,5), new(11,4) },
            new Vlc[] { new(11,7), new(8,5), new(9,5), new(10,4) },
            new Vlc[] { new(9,7), new(14,6), new(13,6), new(9,4) },
            new Vlc[] { new(8,7), new(10,6), new(9,6), new(8,4) },
            new Vlc[] { new(15,8), new(14,7), new(13,7), new(13,5) },
            new Vlc[] { new(11,8), new(14,8), new(10,7), new(12,6) },
            new Vlc[] { new(15,9), new(10,8), new(13,8), new(12,7) },
            new Vlc[] { new(11,9), new(14,9), new(9,8), new(12,8) },
            new Vlc[] { new(8,9), new(10,9), new(13,9), new(8,8) },
            new Vlc[] { new(13,10), new(7,9), new(9,9), new(12,9) },
            new Vlc[] { new(9,10), new(12,10), new(11,10), new(10,10) },
            new Vlc[] { new(5,10), new(8,10), new(7,10), new(6,10) },
            new Vlc[] { new(1,10), new(4,10), new(3,10), new(2,10) } },
        new Vlc[][] {
            new Vlc[] { new(0,6), new(1,6), default, default },
            new Vlc[] { new(4,6), new(5,6), new(6,6), default },
            new Vlc[] { new(8,6), new(9,6), new(10,6), new(11,6) },
            new Vlc[] { new(12,6), new(13,6), new(14,6), new(15,6) },
            new Vlc[] { new(16,6), new(17,6), new(18,6), new(19,6) },
            new Vlc[] { new(20,6), new(21,6), new(22,6), new(23,6) },
            new Vlc[] { new(24,6), new(25,6), new(26,6), new(27,6) },
            new Vlc[] { new(28,6), new(29,6), new(30,6), new(31,6) },
            new Vlc[] { new(32,6), new(33,6), new(34,6), new(35,6) },
            new Vlc[] { new(36,6), new(37,6), new(38,6), new(39,6) },
            new Vlc[] { new(40,6), new(41,6), new(42,6), new(43,6) },
            new Vlc[] { new(44,6), new(45,6), new(46,6), new(47,6) },
            new Vlc[] { new(48,6), new(49,6), new(50,6), new(51,6) },
            new Vlc[] { new(52,6), new(53,6), new(54,6), new(55,6) },
            new Vlc[] { new(56,6), new(57,6), new(58,6), new(59,6) },
            new Vlc[] { new(60,6), new(61,6), new(62,6), new(63,6) } },
        new Vlc[][] {
            new Vlc[] { new(7,6), new(1,1), default, default },
            new Vlc[] { new(4,6), new(6,6), new(1,3), default },
            new Vlc[] { new(3,6), new(3,7), new(2,7), new(5,6) },
            new Vlc[] { new(2,6), new(3,8), new(2,8), new(0,7) } } };
    /// <summary>total_zeros [TotalCoeff−1][zeros] for 4×4 blocks.</summary>
    internal static readonly Vlc[][] TotalZeros = {
        new Vlc[] { new(1,1), new(3,3), new(2,3), new(3,4), new(2,4), new(3,5), new(2,5), new(3,6), new(2,6), new(3,7), new(2,7), new(3,8), new(2,8), new(3,9), new(2,9), new(1,9) },
        new Vlc[] { new(7,3), new(6,3), new(5,3), new(4,3), new(3,3), new(5,4), new(4,4), new(3,4), new(2,4), new(3,5), new(2,5), new(3,6), new(2,6), new(1,6), new(0,6), default },
        new Vlc[] { new(5,4), new(7,3), new(6,3), new(5,3), new(4,4), new(3,4), new(4,3), new(3,3), new(2,4), new(3,5), new(2,5), new(1,6), new(1,5), new(0,6), default, default },
        new Vlc[] { new(3,5), new(7,3), new(5,4), new(4,4), new(6,3), new(5,3), new(4,3), new(3,4), new(3,3), new(2,4), new(2,5), new(1,5), new(0,5), default, default, default },
        new Vlc[] { new(5,4), new(4,4), new(3,4), new(7,3), new(6,3), new(5,3), new(4,3), new(3,3), new(2,4), new(1,5), new(1,4), new(0,5), default, default, default, default },
        new Vlc[] { new(1,6), new(1,5), new(7,3), new(6,3), new(5,3), new(4,3), new(3,3), new(2,3), new(1,4), new(1,3), new(0,6), default, default, default, default, default },
        new Vlc[] { new(1,6), new(1,5), new(5,3), new(4,3), new(3,3), new(3,2), new(2,3), new(1,4), new(1,3), new(0,6), default, default, default, default, default, default },
        new Vlc[] { new(1,6), new(1,4), new(1,5), new(3,3), new(3,2), new(2,2), new(2,3), new(1,3), new(0,6), default, default, default, default, default, default, default },
        new Vlc[] { new(1,6), new(0,6), new(1,4), new(3,2), new(2,2), new(1,3), new(1,2), new(1,5), default, default, default, default, default, default, default, default },
        new Vlc[] { new(1,5), new(0,5), new(1,3), new(3,2), new(2,2), new(1,2), new(1,4), default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(0,4), new(1,4), new(1,3), new(2,3), new(1,1), new(3,3), default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(0,4), new(1,4), new(1,2), new(1,1), new(1,3), default, default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(0,3), new(1,3), new(1,1), new(1,2), default, default, default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(0,2), new(1,2), new(1,1), default, default, default, default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(0,1), new(1,1), default, default, default, default, default, default, default, default, default, default, default, default, default, default } };
    /// <summary>total_zeros [TotalCoeff−1][zeros] for the chroma DC (2×2).</summary>
    internal static readonly Vlc[][] TotalZerosDc = {
        new Vlc[] { new(1,1), new(1,2), new(1,3), new(0,3) },
        new Vlc[] { new(1,1), new(1,2), new(0,2), default },
        new Vlc[] { new(1,1), new(0,1), default, default } };
    /// <summary>run_before [min(zerosLeft−1, 6)][run].</summary>
    internal static readonly Vlc[][] RunBefore = {
        new Vlc[] { new(1,1), new(0,1), default, default, default, default, default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(1,1), new(1,2), new(0,2), default, default, default, default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(3,2), new(2,2), new(1,2), new(0,2), default, default, default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(3,2), new(2,2), new(1,2), new(1,3), new(0,3), default, default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(3,2), new(2,2), new(3,3), new(2,3), new(1,3), new(0,3), default, default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(3,2), new(0,3), new(1,3), new(3,3), new(2,3), new(5,3), new(4,3), default, default, default, default, default, default, default, default, default },
        new Vlc[] { new(7,3), new(6,3), new(5,3), new(4,3), new(3,3), new(2,3), new(1,3), new(1,4), new(1,5), new(1,6), new(1,7), new(1,8), new(1,9), new(1,10), new(1,11), default } };
}
