using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;

namespace hdlgen_sort8_demoBench;

public static class Entry
{
    [UnmanagedCallersOnly]
    public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

    public readonly struct WData : IWidth { public static int Bits => 16; }

    private static int SignExtend(ulong raw, int bits)
    {
        ulong mask = (1UL << bits) - 1UL;
        ulong v = raw & mask;
        return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~mask)) : (int)v;
    }

    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_sort8_demo(TestContext c)
    {
        var model = new hdlgen_sort8_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>();
        var rst = c.Dut.Child("rst").Signal<W1>();
        var inValid = c.Dut.Child("in_valid").Signal<W1>();
        var outValid = c.Dut.Child("out_valid").Signal<W1>();
        var ins = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"in_{i}").Signal<WData>()).ToArray();
        var outs = Enumerable.Range(0, 8).Select(i => c.Dut.Child($"out_{i}").Signal<WData>()).ToArray();

        clk.WriteBit(false); rst.WriteBit(true); inValid.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);

        for (int trial = 0; trial < 8; trial++)
        {
            var vec = Enumerable.Range(0, 8).Select(_ => c.Random.Next(400) - 200).ToArray();
            var exp = model.Sort(vec);
            inValid.WriteBit(true);
            for (int i = 0; i < 8; i++) ins[i].Write(new UInt<WData>(unchecked((ulong)(long)vec[i]) & ((1UL << 16) - 1UL)));
            await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false);
            inValid.WriteBit(false);
            for (int st = 1; st < 6; st++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
            await Timer(1); await ReadOnly();
            if (!outValid.ReadBit()) throw new Exception("out_valid not asserted");
            for (int i = 0; i < 8; i++)
            {
                int got = SignExtend((ulong)outs[i].ReadUInt().Value, 16);
                if (got != exp[i]) throw new Exception($"Sort mismatch trial={trial} idx={i}: got={got} exp={exp[i]}");
            }
            await Timer(4);
        }
    }
}
