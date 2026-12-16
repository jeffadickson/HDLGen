using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;

namespace hdlgen_ofdm8_demoBench;

public static class Entry
{
    [UnmanagedCallersOnly]
    public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

    public readonly struct WData : IWidth { public static int Bits => 16; }

    private static int SignExtend(ulong raw, int bits)
    {
        ulong mask = (1UL << bits) - 1UL;
        ulong v = raw & mask;
        return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~mask)) : (int)v;
    }

    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_ofdm8_demo(TestContext c)
    {
        var model = new hdlgen_ofdm8_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>();
        var rst = c.Dut.Child("rst").Signal<W1>();
        var start = c.Dut.Child("start").Signal<W1>();
        var done = c.Dut.Child("done").Signal<W1>();
        var inRe = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"in_re_{i}").Signal<WData>()).ToArray();
        var inIm = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"in_im_{i}").Signal<WData>()).ToArray();
        var outRe = Enumerable.Range(0, 10).Select(i => c.Dut.Child($"out_re_{i}").Signal<WData>()).ToArray();
        var outIm = Enumerable.Range(0, 10).Select(i => c.Dut.Child($"out_im_{i}").Signal<WData>()).ToArray();

        clk.WriteBit(false); rst.WriteBit(true); start.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);

        var vecRe = new int[8]; var vecIm = new int[8];
        vecRe[0] = 256;
        var (expRe, expIm) = model.Transform(vecRe, vecIm);

        start.WriteBit(true);
        for (int i = 0; i < 8; i++)
        {
            inRe[i].Write(new UInt<WData>(unchecked((ulong)(long)vecRe[i]) & ((1UL << 16) - 1UL)));
            inIm[i].Write(new UInt<WData>(unchecked((ulong)(long)vecIm[i]) & ((1UL << 16) - 1UL)));
        }
        await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false);
        start.WriteBit(false);

        for (int s = 0; s < 3; s++)
        {
            await Timer(5); clk.WriteBit(true);
            if (s + 1 == 3) { await Timer(1); await ReadOnly(); }
            else { await Timer(5); clk.WriteBit(false); }
        }
        if (!done.ReadBit()) throw new Exception("OFDM done not asserted");
        for (int i = 0; i < 10; i++)
        {
            int gotRe = SignExtend((ulong)outRe[i].ReadUInt().Value, 16);
            int gotIm = SignExtend((ulong)outIm[i].ReadUInt().Value, 16);
            if (gotRe != expRe[i] || gotIm != expIm[i])
                throw new Exception($"OFDM sample {i} mismatch: got=({gotRe},{gotIm}) exp=({expRe[i]},{expIm[i]})");
        }
    }
}