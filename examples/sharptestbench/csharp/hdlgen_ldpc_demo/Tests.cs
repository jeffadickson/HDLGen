using SharpTestBench;
using System.Runtime.InteropServices;
using static SharpTestBench.Triggers;

namespace hdlgen_ldpc_demoBench;

public static class Entry
{
    [UnmanagedCallersOnly]
    public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

    public readonly struct WVars : IWidth { public static int Bits => 16; }
    public readonly struct WChecks : IWidth { public static int Bits => 8; }

    [SimTest(TimeoutSteps = 1_000_000)]
    public static async Task Verify_hdlgen_ldpc_demo(TestContext c)
    {
        var model = new hdlgen_ldpc_demoModel();
        var clk = c.Dut.Child("clk").Signal<W1>();
        var rst = c.Dut.Child("rst").Signal<W1>();
        var inValid = c.Dut.Child("in_valid").Signal<W1>();
        var cw = c.Dut.Child("codeword").Signal<WVars>();
        var outValid = c.Dut.Child("out_valid").Signal<W1>();
        var syn = c.Dut.Child("syndrome").Signal<WChecks>();
        var validCw = c.Dut.Child("valid_codeword").Signal<W1>();

        clk.WriteBit(false); rst.WriteBit(true); inValid.WriteBit(false);
        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
        rst.WriteBit(false);

        foreach (ulong word in new ulong[] { 0UL, 1UL, 5UL })
        {
            inValid.WriteBit(true);
            cw.Write(new UInt<WVars>(word));
            await Timer(5); clk.WriteBit(true);
            await Timer(1); await ReadOnly();
            ulong expSyn = model.ComputeSyndrome(word);
            ulong gotSyn = (ulong)syn.ReadUInt().Value;
            if (!outValid.ReadBit() || gotSyn != expSyn || validCw.ReadBit() != (expSyn == 0))
                throw new Exception($"LDPC mismatch word={word}: gotSyn={gotSyn} expSyn={expSyn}");
            await Timer(4); clk.WriteBit(false);
        }
    }
}