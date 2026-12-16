using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_perm_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WData : IWidth { public static int Bits => 16; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_perm_demo(TestContext c)
    {
        var model = new hdlgen_perm_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
        var ins = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"in_{i}").Signal<WData>()).ToArray();
        var outs = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"out_{i}").Signal<WData>()).ToArray();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        var vec = Enumerable.Range(0, 8).Select(i => 10 + i).ToArray();
        var exp = model.Permute(vec);
        inV.WriteBit(true);
        for (int i = 0; i < 8; i++) ins[i].Write(new UInt<WData>((ulong)vec[i]));
        await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
        if (!outV.ReadBit()) throw new Exception("Perm out_valid not asserted");
        for (int i = 0; i < 8; i++)
            if ((int)(ulong)outs[i].ReadUInt().Value != exp[i]) throw new Exception($"Perm mismatch idx={i}");
    }
}