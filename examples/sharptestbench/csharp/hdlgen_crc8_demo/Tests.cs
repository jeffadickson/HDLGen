using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;
namespace hdlgen_crc8_demoBench;
public static class Entry
{
    [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
    public readonly struct WData : IWidth { public static int Bits => 8; }
    public readonly struct WCrc : IWidth { public static int Bits => 8; }
    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_crc8_demo(TestContext c)
    {
        var model = new hdlgen_crc8_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
        var inV = c.Dut.Child("in_valid").Signal<W1>(); var dataIn = c.Dut.Child("data_in").Signal<WData>(); var crcOut = c.Dut.Child("crc_out").Signal<WCrc>();
        clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);
        uint st = 0;
        foreach (uint b in new uint[] { 0xA5, 0x3C })
        {
            inV.WriteBit(true); dataIn.Write(new UInt<WData>(b));
            await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
            st = model.Step(st, b);
            if ((uint)(ulong)crcOut.ReadUInt().Value != st) throw new Exception($"CRC mismatch byte=0x{b:X}");
            await Timer(4); clk.WriteBit(false);
        }
    }
}