using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_wht8_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WIn : IWidth { public static int Bits => 16; }
    public readonly struct WOut : IWidth { public static int Bits => 19; }
    private static int Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~m)) : (int)v; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_wht8_demo(TestContext c)
    {
        var model = new hdlgen_wht8_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
        var ins = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"in_{i}").Signal<WIn>()).ToArray();
        var outs = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"out_{i}").Signal<WOut>()).ToArray();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        var vec = Enumerable.Range(1, 8).ToArray(); var exp = model.Transform(vec);
        inV.WriteBit(true); for (int i = 0; i < 8; i++) ins[i].Write(new UInt<WIn>((ulong)vec[i]));
        await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
        if (!outV.ReadBit()) throw new Exception("WHT out_valid not asserted");
        for (int i = 0; i < 8; i++)
            if (Sext((ulong)outs[i].ReadUInt().Value, 19) != exp[i]) throw new Exception($"WHT mismatch idx={i}");
    }
}