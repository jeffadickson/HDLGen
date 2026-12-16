using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_compressor_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WIn : IWidth { public static int Bits => 16; }
    public readonly struct WOut : IWidth { public static int Bits => 20; }
    private static long Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~m)) : unchecked((long)v); }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_compressor_demo(TestContext c)
    {
        var model = new hdlgen_compressor_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
        var ins = Enumerable.Range(0, 7).Select(i => c.Dut.Child($"in_{i}").Signal<WIn>()).ToArray();
        var sumOut = c.Dut.Child("sum_out").Signal<WOut>();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        var vals = Enumerable.Range(0, 7).Select(i => i % 2 == 0 ? i + 5 : -(i + 2)).ToArray();
        inV.WriteBit(true);
        for (int i = 0; i < 7; i++) ins[i].Write(new UInt<WIn>(unchecked((ulong)(long)vals[i]) & ((1UL << 16) - 1UL)));
        await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
        long got = Sext((ulong)sumOut.ReadUInt().Value, 20);
        if (!outV.ReadBit() || got != model.Sum(vals)) throw new Exception("Compressor mismatch");
    }
}