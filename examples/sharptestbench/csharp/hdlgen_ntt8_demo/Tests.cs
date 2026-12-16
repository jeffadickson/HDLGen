using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_ntt8_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WData : IWidth { public static int Bits => 16; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_ntt8_demo(TestContext c)
    {
        var model = new hdlgen_ntt8_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var start = c.Dut.Child("start").Signal<W1>(); var done = c.Dut.Child("done").Signal<W1>();
        var ins = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"in_{i}").Signal<WData>()).ToArray();
        var outs = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"out_{i}").Signal<WData>()).ToArray();
        clk.WriteBit(false); rst.WriteBit(true); start.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        var vec = Enumerable.Range(0, 8).Select(i => (i + 1) % 257).ToArray(); var exp = model.Transform(vec);
        start.WriteBit(true); for (int i = 0; i < 8; i++) ins[i].Write(new UInt<WData>((ulong)vec[i]));
        await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); start.WriteBit(false);
        for (int s = 0; s < 3; s++) { await Timer(5); clk.WriteBit(true); if (s + 1 == 3) { await Timer(1); await ReadOnly(); } else { await Timer(5); clk.WriteBit(false); } }
        if (!done.ReadBit()) throw new Exception("NTT done not asserted");
        for (int i = 0; i < 8; i++)
            if ((int)(ulong)outs[i].ReadUInt().Value != exp[i]) throw new Exception($"NTT mismatch idx={i}");
    }
}