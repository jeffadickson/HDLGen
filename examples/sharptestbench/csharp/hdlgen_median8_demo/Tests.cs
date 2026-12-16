using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_median8_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WData : IWidth { public static int Bits => 16; }
    private static int Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~m)) : (int)v; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_median8_demo(TestContext c)
    {
        var model = new hdlgen_median8_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
        var ins = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"in_{i}").Signal<WData>()).ToArray();
        var medOut = c.Dut.Child("median_out").Signal<WData>();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        var vals = Enumerable.Range(0, 8).Select(i => (i * 7 + 3) % 29).ToArray();
        inV.WriteBit(true);
        for (int i = 0; i < 8; i++) ins[i].Write(new UInt<WData>((ulong)vals[i]));
        await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
        int got = Sext((ulong)medOut.ReadUInt().Value, 16);
        if (!outV.ReadBit() || got != model.Median(vals)) throw new Exception("Median mismatch");
    }
}