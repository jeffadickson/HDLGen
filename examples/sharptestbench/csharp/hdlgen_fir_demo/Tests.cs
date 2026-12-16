using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;

namespace hdlgen_fir_demoBench;

public static class Entry
{
    [UnmanagedCallersOnly]
    public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

    public readonly struct WIn : IWidth { public static int Bits => 16; }
    public readonly struct WAcc : IWidth { public static int Bits => 32; }

    private static long SignExtend(ulong raw, int bits)
    {
        ulong mask = bits >= 64 ? ulong.MaxValue : ((1UL << bits) - 1UL);
        ulong v = raw & mask;
        return bits < 64 && (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~mask)) : unchecked((long)v);
    }

    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_fir_demo(TestContext c)
    {
        var model = new hdlgen_fir_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>();
        var rst = c.Dut.Child("rst").Signal<W1>();
        var inValid = c.Dut.Child("in_valid").Signal<W1>();
        var xSig = c.Dut.Child("x").Signal<WIn>();
        var outValid = c.Dut.Child("out_valid").Signal<W1>();
        var ySig = c.Dut.Child("y").Signal<WAcc>();

        clk.WriteBit(false); rst.WriteBit(true); inValid.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);

        int[] samples = [1, 0, 0, 0, 0, 0, 5, -3, 12, -7, 4, 2, -1, 0, 0, 0];
        foreach (int s in samples)
        {
            ulong xRaw = unchecked((ulong)(long)s) & ((1UL << 16) - 1UL);
            inValid.WriteBit(true);
            xSig.Write(new UInt<WIn>(xRaw));
            await Timer(5); clk.WriteBit(true);
            await Timer(1); await ReadOnly();
            long exp = model.Step(s);
            long got = SignExtend((ulong)ySig.ReadUInt().Value, 32);
            if (!outValid.ReadBit() || got != exp)
                throw new Exception($"FIR mismatch for x={s}: got={got} exp={exp}");
            await Timer(4); clk.WriteBit(false);
        }
    }
}