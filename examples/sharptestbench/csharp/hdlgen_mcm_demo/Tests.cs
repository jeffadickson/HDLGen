using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;

namespace hdlgen_mcm_demoBench;

public static class Entry
{
    [UnmanagedCallersOnly]
    public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

    public readonly struct WIn : IWidth { public static int Bits => 16; }
    public readonly struct WOut : IWidth { public static int Bits => 24; }

    private static long SignExtend(ulong raw, int bits)
    {
        ulong mask = bits >= 64 ? ulong.MaxValue : ((1UL << bits) - 1UL);
        ulong v = raw & mask;
        if (bits < 64 && (v & (1UL << (bits - 1))) != 0)
            return unchecked((long)(v | ~mask));
        return unchecked((long)v);
    }

    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_mcm_demo(TestContext c)
    {
        var model = new hdlgen_mcm_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>();
        var rst = c.Dut.Child("rst").Signal<W1>();
        var inValid = c.Dut.Child("in_valid").Signal<W1>();
        var xSig = c.Dut.Child("x").Signal<WIn>();
        var outValid = c.Dut.Child("out_valid").Signal<W1>();
        var y_0 = c.Dut.Child("y_0").Signal<WOut>();
        var y_1 = c.Dut.Child("y_1").Signal<WOut>();
        var y_2 = c.Dut.Child("y_2").Signal<WOut>();
        var y_3 = c.Dut.Child("y_3").Signal<WOut>();
        var y_4 = c.Dut.Child("y_4").Signal<WOut>();
        var y_5 = c.Dut.Child("y_5").Signal<WOut>();

        clk.WriteBit(false); rst.WriteBit(true); inValid.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);

        int[] vectors = [0, 1, -1, 7, -13, 42, 127, -256];
        foreach (int xv in vectors)
        {
            ulong xRaw = unchecked((ulong)(long)xv) & ((1UL << 16) - 1UL);
            inValid.WriteBit(true);
            xSig.Write(new UInt<WIn>(xRaw));
            await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
            if (!outValid.ReadBit()) throw new Exception("out_valid not asserted");
            long[] exp = model.Evaluate(xv);
            long got_0 = SignExtend((ulong)y_0.ReadUInt().Value, 24);
            if (got_0 != exp[0]) throw new Exception($"MCM mismatch y_0 for x={xv}: got={got_0} exp={exp[0]}");
            long got_1 = SignExtend((ulong)y_1.ReadUInt().Value, 24);
            if (got_1 != exp[1]) throw new Exception($"MCM mismatch y_1 for x={xv}: got={got_1} exp={exp[1]}");
            long got_2 = SignExtend((ulong)y_2.ReadUInt().Value, 24);
            if (got_2 != exp[2]) throw new Exception($"MCM mismatch y_2 for x={xv}: got={got_2} exp={exp[2]}");
            long got_3 = SignExtend((ulong)y_3.ReadUInt().Value, 24);
            if (got_3 != exp[3]) throw new Exception($"MCM mismatch y_3 for x={xv}: got={got_3} exp={exp[3]}");
            long got_4 = SignExtend((ulong)y_4.ReadUInt().Value, 24);
            if (got_4 != exp[4]) throw new Exception($"MCM mismatch y_4 for x={xv}: got={got_4} exp={exp[4]}");
            long got_5 = SignExtend((ulong)y_5.ReadUInt().Value, 24);
            if (got_5 != exp[5]) throw new Exception($"MCM mismatch y_5 for x={xv}: got={got_5} exp={exp[5]}");
            await Timer(4); clk.WriteBit(false);
        }
    }
}
