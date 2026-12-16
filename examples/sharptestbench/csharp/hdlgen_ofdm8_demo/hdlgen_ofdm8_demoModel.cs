namespace hdlgen_ofdm8_demoBench;

/// <summary>Bit-exact fixed-point Radix-2 DIT FFT reference model for 'hdlgen_ofdm8_demo'.</summary>
public sealed class hdlgen_ofdm8_demoModel
{
    public const int Size = 8;
    public const int LogN = 3;
    public const int DataWidth = 16;
    public const int TwiddleBits = 12;
    public const bool Scaled = true;
    private static readonly int[] BitRev = [0, 4, 2, 6, 1, 5, 3, 7];
    private static readonly (int Re, int Im)[] Twiddles = [(2047, 0), (1447, 1447), (0, 2047), (-1447, 1447)];
    private static readonly (int Top, int Bot, int Tw)[][] Stages = [
        [(0, 1, 0), (2, 3, 0), (4, 5, 0), (6, 7, 0)],
        [(0, 2, 0), (1, 3, 2), (4, 6, 0), (5, 7, 2)],
        [(0, 4, 0), (1, 5, 1), (2, 6, 2), (3, 7, 3)],
    ];

    private static int Trunc(long v)
    {
        long mask = (1L << DataWidth) - 1;
        long sign = 1L << (DataWidth - 1);
        long t = v & mask;
        return (t & sign) != 0 ? (int)(t - (1L << DataWidth)) : (int)t;
    }

    public (int[] Re, int[] Im) Transform(int[] inRe, int[] inIm)
    {
        int fracShift = TwiddleBits - 1;
        var bufRe = new int[Size]; var bufIm = new int[Size];
        for (int i = 0; i < Size; i++) { bufRe[i] = inRe[BitRev[i]]; bufIm[i] = inIm[BitRev[i]]; }
        foreach (var stage in Stages)
        {
            var nextRe = (int[])bufRe.Clone(); var nextIm = (int[])bufIm.Clone();
            foreach (var (top, bot, tw) in stage)
            {
                var (wr, wi) = Twiddles[tw];
                long tRe = ((long)bufRe[bot] * wr - (long)bufIm[bot] * wi) >> fracShift;
                long tIm = ((long)bufRe[bot] * wi + (long)bufIm[bot] * wr) >> fracShift;
                long sumRe = bufRe[top] + tRe; long sumIm = bufIm[top] + tIm;
                long difRe = bufRe[top] - tRe; long difIm = bufIm[top] - tIm;
                nextRe[top] = Trunc(Scaled ? sumRe >> 1 : sumRe);
                nextIm[top] = Trunc(Scaled ? sumIm >> 1 : sumIm);
                nextRe[bot] = Trunc(Scaled ? difRe >> 1 : difRe);
                nextIm[bot] = Trunc(Scaled ? difIm >> 1 : difIm);
            }
            bufRe = nextRe; bufIm = nextIm;
        }
        int[] cpMap = [6, 7, 0, 1, 2, 3, 4, 5, 6, 7];
        var outRe = new int[cpMap.Length]; var outIm = new int[cpMap.Length];
        for (int i = 0; i < cpMap.Length; i++) { outRe[i] = bufRe[cpMap[i]]; outIm[i] = bufIm[cpMap[i]]; }
        return (outRe, outIm);
    }
}
