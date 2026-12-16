using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_cordic_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WData : IWidth { public static int Bits => 16; }
    private static int Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~m)) : (int)v; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_cordic_demo(TestContext c)
    {
        var model = new hdlgen_cordic_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
        var xIn = c.Dut.Child("x_in").Signal<WData>(); var yIn = c.Dut.Child("y_in").Signal<WData>(); var zIn = c.Dut.Child("z_in").Signal<WData>();
        var xOut = c.Dut.Child("x_out").Signal<WData>(); var yOut = c.Dut.Child("y_out").Signal<WData>(); var zOut = c.Dut.Child("z_out").Signal<WData>();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        var (ex, ey, ez) = model.Rotate(1000, 0, 8192);
        inV.WriteBit(true); xIn.Write(new UInt<WData>(1000)); yIn.Write(new UInt<WData>(0)); zIn.Write(new UInt<WData>((ulong)8192));
        await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); inV.WriteBit(false);
        for (int i = 1; i < 8; i++) { await Timer(5); clk.WriteBit(true); if (i + 1 == 8) { await Timer(1); await ReadOnly(); } else { await Timer(5); clk.WriteBit(false); } }
        if (!outV.ReadBit() || Sext((ulong)xOut.ReadUInt().Value, 16) != ex || Sext((ulong)yOut.ReadUInt().Value, 16) != ey || Sext((ulong)zOut.ReadUInt().Value, 16) != ez)
            throw new Exception("CORDIC mismatch");
    }
}