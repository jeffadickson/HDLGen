using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_fftmul_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WOp : IWidth { public static int Bits => 16; }
    public readonly struct WProd : IWidth { public static int Bits => 32; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_fftmul_demo(TestContext c)
    {
        var model = new hdlgen_fftmul_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var start = c.Dut.Child("start").Signal<W1>(); var done = c.Dut.Child("done").Signal<W1>();
        var a = c.Dut.Child("a").Signal<WOp>(); var b = c.Dut.Child("b").Signal<WOp>();
        var prod = c.Dut.Child("product").Signal<WProd>();
        clk.WriteBit(false); rst.WriteBit(true); start.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        foreach (var (av, bv) in new (ulong, ulong)[] { (13, 29), (255, 255), (0x1234, 0x5678) })
        {
            start.WriteBit(true); a.Write(new UInt<WOp>(av)); b.Write(new UInt<WOp>(bv));
            await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); start.WriteBit(false);
            for (int cyc = 0; cyc < 8; cyc++) { await Timer(5); clk.WriteBit(true); if (cyc + 1 == 8) { await Timer(1); await ReadOnly(); } else { await Timer(5); clk.WriteBit(false); } }
            if (!done.ReadBit() || (ulong)prod.ReadUInt().Value != model.Multiply(av, bv))
                throw new Exception($"FftMul mismatch {av}*{bv}");
            await Timer(4); clk.WriteBit(false);
        }
    }
}