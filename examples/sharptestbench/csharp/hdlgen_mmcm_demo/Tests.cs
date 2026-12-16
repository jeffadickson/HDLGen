using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_mmcm_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WSel : IWidth { public static int Bits => 2; }
    public readonly struct WIn : IWidth { public static int Bits => 16; }
    public readonly struct WOut : IWidth { public static int Bits => 23; }
    private static long Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~m)) : unchecked((long)v); }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_mmcm_demo(TestContext c)
    {
        var model = new hdlgen_mmcm_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var sel = c.Dut.Child("sel").Signal<WSel>();
        var x = c.Dut.Child("x").Signal<WIn>(); var outV = c.Dut.Child("out_valid").Signal<W1>(); var y = c.Dut.Child("y").Signal<WOut>();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        for (int s = 0; s < 4; s++)
        {
            inV.WriteBit(true); sel.Write(new UInt<WSel>((ulong)s)); x.Write(new UInt<WIn>(13));
            await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
            long got = Sext((ulong)y.ReadUInt().Value, 23);
            if (!outV.ReadBit() || got != model.Evaluate(s, 13)) throw new Exception($"MMCM mismatch sel={s}");
            await Timer(4); clk.WriteBit(false);
        }
    }
}