using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_cic_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WIn : IWidth { public static int Bits => 16; }
    public readonly struct WOut : IWidth { public static int Bits => 22; }
    private static long Sext(ulong raw, int bits) { ulong m = bits >= 64 ? ulong.MaxValue : (1UL << bits) - 1UL; ulong v = raw & m; return bits < 64 && (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~m)) : unchecked((long)v); }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_cic_demo(TestContext c)
    {
        var model = new hdlgen_cic_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var x = c.Dut.Child("x").Signal<WIn>();
        var outV = c.Dut.Child("out_valid").Signal<W1>(); var y = c.Dut.Child("y").Signal<WOut>();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        for (int i = 0; i < 12; i++)
        {
            inV.WriteBit(true); x.Write(new UInt<WIn>(10));
            await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
            long? exp = model.Step(10);
            if (exp.HasValue && (!outV.ReadBit() || Sext((ulong)y.ReadUInt().Value, 22) != exp.Value))
                throw new Exception($"CIC mismatch sample={i}");
            await Timer(4); clk.WriteBit(false);
        }
    }
}