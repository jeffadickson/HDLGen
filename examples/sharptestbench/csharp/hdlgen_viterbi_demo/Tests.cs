using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_viterbi_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct W2 : IWidth { public static int Bits => 2; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_viterbi_demo(TestContext c)
    {
        var model = new hdlgen_viterbi_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var inBit = c.Dut.Child("in_bit").Signal<W1>();
        var outV = c.Dut.Child("out_valid").Signal<W1>(); var codeOut = c.Dut.Child("code_out").Signal<W2>();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        foreach (int bit in new[] { 1, 0, 1, 1, 0, 0 })
        {
            inV.WriteBit(true); inBit.WriteBit(bit != 0);
            await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
            if (!outV.ReadBit() || (int)(ulong)codeOut.ReadUInt().Value != model.Step(bit)) throw new Exception("Viterbi mismatch");
            await Timer(4); clk.WriteBit(false);
        }
    }
}