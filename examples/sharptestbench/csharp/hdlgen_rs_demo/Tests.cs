using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_rs_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WSym : IWidth { public static int Bits => 8; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_rs_demo(TestContext c)
    {
        var model = new hdlgen_rs_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var symIn = c.Dut.Child("sym_in").Signal<WSym>();
        var outV = c.Dut.Child("out_valid").Signal<W1>(); var symOut = c.Dut.Child("sym_out").Signal<WSym>();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        int inp = 21;
        inV.WriteBit(true); symIn.Write(new UInt<WSym>((ulong)inp));
        await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
        if (!outV.ReadBit() || (int)(ulong)symOut.ReadUInt().Value != model.Multiply(inp)) throw new Exception("RS mismatch");
    }
}