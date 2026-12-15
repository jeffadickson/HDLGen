using HDLGen.Core.Ir;

namespace HDLGen.Core.Backends;

public sealed partial class SharpTestBenchBackend
{
    private static string EmitExtraModel(HardwareDesign design) => design switch
    {
        MmcmDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                public static readonly int[] Constants = [{{string.Join(", ", d.Graph.TargetConstants)}}];
                public long Evaluate(int sel, long x) => sel >= 0 && sel < Constants.Length ? x * Constants[sel] : 0;
            }
            """,
        PermDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                public static readonly int[] Map = [{{string.Join(", ", d.Map)}}];
                public int[] Permute(int[] input) { var o = new int[Map.Length]; for (int i = 0; i < Map.Length; i++) o[Map[i]] = input[i]; return o; }
            }
            """,
        WhtDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                public const int Size = {{d.Size}};
                public int[] Transform(int[] x)
                {
                    var cur = (int[])x.Clone();
                    for (int half = 1; half < Size; half <<= 1)
                        for (int g = 0; g < Size; g += half << 1)
                            for (int i = 0; i < half; i++) { int a = cur[g+i], b = cur[g+i+half]; cur[g+i] = a+b; cur[g+i+half] = a-b; }
                    return cur;
                }
            }
            """,
        NttDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                public const int Size = {{d.Size}}, Modulus = {{d.Modulus}};
                public int[] Transform(int[] input)
                {
                    int[] br = [{{string.Join(", ", d.BitReversal)}}];
                    int[] tw = [{{string.Join(", ", d.Twiddles)}}];
                    var buf = new int[Size];
                    for (int i = 0; i < Size; i++) buf[i] = ((input[br[i]] % Modulus) + Modulus) % Modulus;
                    for (int half = 1, twStep = Size / 2; half < Size; half <<= 1, twStep >>= 1)
                        for (int g = 0; g < Size; g += half << 1)
                            for (int i = 0; i < half; i++)
                            {
                                long u = buf[g+i], v = ((long)buf[g+i+half] * tw[i * twStep]) % Modulus;
                                buf[g+i] = (int)((u + v) % Modulus); buf[g+i+half] = (int)((u + Modulus - v) % Modulus);
                            }
                    return buf;
                }
            }
            """,
        CordicDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                public static readonly int[] Atan = [{{string.Join(", ", d.AtanTable)}}];
                public (int X, int Y, int Z) Rotate(int x, int y, int z)
                {
                    for (int i = 0; i < Atan.Length; i++)
                    {
                        if (z >= 0) (x, y, z) = (x - (y >> i), y + (x >> i), z - Atan[i]);
                        else (x, y, z) = (x + (y >> i), y - (x >> i), z + Atan[i]);
                    }
                    return (x, y, z);
                }
            }
            """,
        CicDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                private readonly long[] _integ = new long[{{d.Stages}}], _comb = new long[{{d.Stages}}];
                private int _cnt;
                public long? Step(long x)
                {
                    long v = x;
                    for (int s = 0; s < _integ.Length; s++) { _integ[s] += v; v = _integ[s]; }
                    if (++_cnt < {{d.Decimation}}) return null;
                    _cnt = 0;
                    for (int s = 0; s < _comb.Length; s++) { long diff = v - _comb[s]; _comb[s] = v; v = diff; }
                    return v;
                }
            }
            """,
        CrcDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                public uint Step(uint state, uint data)
                {
                    uint mask = (1U << {{d.CrcWidth}}) - 1U, st = state & mask;
                    for (int b = {{d.DataWidth - 1}}; b >= 0; b--)
                    {
                        uint fb = ((st >> {{d.CrcWidth - 1}}) ^ ((data >> b) & 1U)) & 1U;
                        st = ((st << 1) & mask) ^ (fb != 0 ? {{d.Polynomial}}U & mask : 0U);
                    }
                    return st;
                }
            }
            """,
        RsDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                private static readonly int[][] Rows = [{{string.Join(", ", d.XorRows.Select(r => $"[{string.Join(", ", r)}]"))}}];
                public int Multiply(int sym)
                {
                    int res = 0;
                    for (int r = 0; r < Rows.Length; r++) { int b = 0; foreach (int c in Rows[r]) b ^= (sym >> c) & 1; res |= b << r; }
                    return res;
                }
            }
            """,
        ViterbiDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model
            {
                private static readonly (int Ns0, int Ns1, int O0, int O1)[] Table = [{{string.Join(", ", d.Table.Select(e => $"({e.NextState0},{e.NextState1},{e.Out0},{e.Out1})"))}}];
                private int _state;
                public int Step(int bit) { var e = Table[_state]; _state = bit != 0 ? e.Ns1 : e.Ns0; return bit != 0 ? e.O1 : e.O0; }
            }
            """,
        CompressorDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model { public long Sum(int[] vals) => vals.Sum(v => (long)v); }
            """,
        MedianDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model { public int Median(int[] vals) => vals.OrderBy(v => v).ElementAt({{d.MedianIndex}}); }
            """,
        FftMulDesign d => $$"""
            namespace {{d.ModuleName}}Bench;
            public sealed class {{d.ModuleName}}Model { public ulong Multiply(ulong a, ulong b) => a * b; }
            """,
        _ => throw new NotSupportedException($"Unsupported design: {design.GetType().Name}")
    };

    private static string EmitExtraTests(HardwareDesign design) => design switch
    {
        MmcmDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WSel : IWidth { public static int Bits => {{d.SelWidth}}; }
                public readonly struct WIn : IWidth { public static int Bits => {{d.DataWidth}}; }
                public readonly struct WOut : IWidth { public static int Bits => {{d.Graph.OutputWidth(d.DataWidth)}}; }
                private static long Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~m)) : unchecked((long)v); }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var inV = c.Dut.Child("in_valid").Signal<W1>(); var sel = c.Dut.Child("sel").Signal<WSel>();
                    var x = c.Dut.Child("x").Signal<WIn>(); var outV = c.Dut.Child("out_valid").Signal<W1>(); var y = c.Dut.Child("y").Signal<WOut>();
                    clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    for (int s = 0; s < {{d.Graph.TargetConstants.Count}}; s++)
                    {
                        inV.WriteBit(true); sel.Write(new UInt<WSel>((ulong)s)); x.Write(new UInt<WIn>(13));
                        await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
                        long got = {{(d.Signed ? $"Sext((ulong)y.ReadUInt().Value, {d.Graph.OutputWidth(d.DataWidth)})" : "(long)(ulong)y.ReadUInt().Value")}};
                        if (!outV.ReadBit() || got != model.Evaluate(s, 13)) throw new Exception($"MMCM mismatch sel={s}");
                        await Timer(4); clk.WriteBit(false);
                    }
                }
            }
            """,
        PermDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WData : IWidth { public static int Bits => {{d.DataWidth}}; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
                    var ins = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"in_{i}").Signal<WData>()).ToArray();
                    var outs = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"out_{i}").Signal<WData>()).ToArray();
                    clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    var vec = Enumerable.Range(0, {{d.Size}}).Select(i => 10 + i).ToArray();
                    var exp = model.Permute(vec);
                    inV.WriteBit(true);
                    for (int i = 0; i < {{d.Size}}; i++) ins[i].Write(new UInt<WData>((ulong)vec[i]));
                    await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
                    if (!outV.ReadBit()) throw new Exception("Perm out_valid not asserted");
                    for (int i = 0; i < {{d.Size}}; i++)
                        if ((int)(ulong)outs[i].ReadUInt().Value != exp[i]) throw new Exception($"Perm mismatch idx={i}");
                }
            }
            """,
        WhtDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WIn : IWidth { public static int Bits => {{d.DataWidth}}; }
                public readonly struct WOut : IWidth { public static int Bits => {{d.DataWidth + d.LogN}}; }
                private static int Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~m)) : (int)v; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
                    var ins = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"in_{i}").Signal<WIn>()).ToArray();
                    var outs = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"out_{i}").Signal<WOut>()).ToArray();
                    clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    var vec = Enumerable.Range(1, {{d.Size}}).ToArray(); var exp = model.Transform(vec);
                    inV.WriteBit(true); for (int i = 0; i < {{d.Size}}; i++) ins[i].Write(new UInt<WIn>((ulong)vec[i]));
                    await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
                    if (!outV.ReadBit()) throw new Exception("WHT out_valid not asserted");
                    for (int i = 0; i < {{d.Size}}; i++)
                        if (Sext((ulong)outs[i].ReadUInt().Value, {{d.DataWidth + d.LogN}}) != exp[i]) throw new Exception($"WHT mismatch idx={i}");
                }
            }
            """,
        NttDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WData : IWidth { public static int Bits => {{d.DataWidth}}; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var start = c.Dut.Child("start").Signal<W1>(); var done = c.Dut.Child("done").Signal<W1>();
                    var ins = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"in_{i}").Signal<WData>()).ToArray();
                    var outs = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"out_{i}").Signal<WData>()).ToArray();
                    clk.WriteBit(false); rst.WriteBit(true); start.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    var vec = Enumerable.Range(0, {{d.Size}}).Select(i => (i + 1) % {{d.Modulus}}).ToArray(); var exp = model.Transform(vec);
                    start.WriteBit(true); for (int i = 0; i < {{d.Size}}; i++) ins[i].Write(new UInt<WData>((ulong)vec[i]));
                    await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); start.WriteBit(false);
                    for (int s = 0; s < {{d.LogN}}; s++) { await Timer(5); clk.WriteBit(true); if (s + 1 == {{d.LogN}}) { await Timer(1); await ReadOnly(); } else { await Timer(5); clk.WriteBit(false); } }
                    if (!done.ReadBit()) throw new Exception("NTT done not asserted");
                    for (int i = 0; i < {{d.Size}}; i++)
                        if ((int)(ulong)outs[i].ReadUInt().Value != exp[i]) throw new Exception($"NTT mismatch idx={i}");
                }
            }
            """,
        CordicDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WData : IWidth { public static int Bits => {{d.DataWidth}}; }
                private static int Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~m)) : (int)v; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
                    var xIn = c.Dut.Child("x_in").Signal<WData>(); var yIn = c.Dut.Child("y_in").Signal<WData>(); var zIn = c.Dut.Child("z_in").Signal<WData>();
                    var xOut = c.Dut.Child("x_out").Signal<WData>(); var yOut = c.Dut.Child("y_out").Signal<WData>(); var zOut = c.Dut.Child("z_out").Signal<WData>();
                    clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    var (ex, ey, ez) = model.Rotate(1000, 0, {{d.AtanTable[0]}});
                    inV.WriteBit(true); xIn.Write(new UInt<WData>(1000)); yIn.Write(new UInt<WData>(0)); zIn.Write(new UInt<WData>((ulong){{d.AtanTable[0]}}));
                    await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); inV.WriteBit(false);
                    for (int i = 1; i < {{d.Iterations}}; i++) { await Timer(5); clk.WriteBit(true); if (i + 1 == {{d.Iterations}}) { await Timer(1); await ReadOnly(); } else { await Timer(5); clk.WriteBit(false); } }
                    if (!outV.ReadBit() || Sext((ulong)xOut.ReadUInt().Value, {{d.DataWidth}}) != ex || Sext((ulong)yOut.ReadUInt().Value, {{d.DataWidth}}) != ey || Sext((ulong)zOut.ReadUInt().Value, {{d.DataWidth}}) != ez)
                        throw new Exception("CORDIC mismatch");
                }
            }
            """,
        CicDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WIn : IWidth { public static int Bits => {{d.DataWidth}}; }
                public readonly struct WOut : IWidth { public static int Bits => {{d.WorkWidth}}; }
                private static long Sext(ulong raw, int bits) { ulong m = bits >= 64 ? ulong.MaxValue : (1UL << bits) - 1UL; ulong v = raw & m; return bits < 64 && (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~m)) : unchecked((long)v); }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var inV = c.Dut.Child("in_valid").Signal<W1>(); var x = c.Dut.Child("x").Signal<WIn>();
                    var outV = c.Dut.Child("out_valid").Signal<W1>(); var y = c.Dut.Child("y").Signal<WOut>();
                    clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    for (int i = 0; i < {{d.Decimation * 3}}; i++)
                    {
                        inV.WriteBit(true); x.Write(new UInt<WIn>(10));
                        await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
                        long? exp = model.Step(10);
                        if (exp.HasValue && (!outV.ReadBit() || Sext((ulong)y.ReadUInt().Value, {{d.WorkWidth}}) != exp.Value))
                            throw new Exception($"CIC mismatch sample={i}");
                        await Timer(4); clk.WriteBit(false);
                    }
                }
            }
            """,
        CrcDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WData : IWidth { public static int Bits => {{d.DataWidth}}; }
                public readonly struct WCrc : IWidth { public static int Bits => {{d.CrcWidth}}; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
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
            """,
        RsDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WSym : IWidth { public static int Bits => {{d.SymbolBits}}; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var inV = c.Dut.Child("in_valid").Signal<W1>(); var symIn = c.Dut.Child("sym_in").Signal<WSym>();
                    var outV = c.Dut.Child("out_valid").Signal<W1>(); var symOut = c.Dut.Child("sym_out").Signal<WSym>();
                    clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    int inp = {{0x15 & ((1 << d.SymbolBits) - 1)}};
                    inV.WriteBit(true); symIn.Write(new UInt<WSym>((ulong)inp));
                    await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
                    if (!outV.ReadBit() || (int)(ulong)symOut.ReadUInt().Value != model.Multiply(inp)) throw new Exception("RS mismatch");
                }
            }
            """,
        ViterbiDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct W2 : IWidth { public static int Bits => 2; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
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
            """,
        CompressorDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WIn : IWidth { public static int Bits => {{d.DataWidth}}; }
                public readonly struct WOut : IWidth { public static int Bits => {{d.OutWidth}}; }
                private static long Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~m)) : unchecked((long)v); }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
                    var ins = Enumerable.Range(0, {{d.Operands}}).Select(i => c.Dut.Child($"in_{i}").Signal<WIn>()).ToArray();
                    var sumOut = c.Dut.Child("sum_out").Signal<WOut>();
                    clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    var vals = Enumerable.Range(0, {{d.Operands}}).Select(i => {{(d.Signed ? "i % 2 == 0 ? i + 5 : -(i + 2)" : "i + 3")}}).ToArray();
                    inV.WriteBit(true);
                    for (int i = 0; i < {{d.Operands}}; i++) ins[i].Write(new UInt<WIn>(unchecked((ulong)(long)vals[i]) & ((1UL << {{d.DataWidth}}) - 1UL)));
                    await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
                    long got = {{(d.Signed ? $"Sext((ulong)sumOut.ReadUInt().Value, {d.OutWidth})" : "(long)(ulong)sumOut.ReadUInt().Value")}};
                    if (!outV.ReadBit() || got != model.Sum(vals)) throw new Exception("Compressor mismatch");
                }
            }
            """,
        MedianDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WData : IWidth { public static int Bits => {{d.DataWidth}}; }
                private static int Sext(ulong raw, int bits) { ulong m = (1UL << bits) - 1UL; ulong v = raw & m; return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~m)) : (int)v; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var inV = c.Dut.Child("in_valid").Signal<W1>(); var outV = c.Dut.Child("out_valid").Signal<W1>();
                    var ins = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"in_{i}").Signal<WData>()).ToArray();
                    var medOut = c.Dut.Child("median_out").Signal<WData>();
                    clk.WriteBit(false); rst.WriteBit(true); inV.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    var vals = Enumerable.Range(0, {{d.Size}}).Select(i => (i * 7 + 3) % 29).ToArray();
                    inV.WriteBit(true);
                    for (int i = 0; i < {{d.Size}}; i++) ins[i].Write(new UInt<WData>((ulong)vals[i]));
                    await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
                    int got = {{(d.Signed ? $"Sext((ulong)medOut.ReadUInt().Value, {d.DataWidth})" : "(int)(ulong)medOut.ReadUInt().Value")}};
                    if (!outV.ReadBit() || got != model.Median(vals)) throw new Exception("Median mismatch");
                }
            }
            """,
        FftMulDesign d => $$"""
            using SharpTestBench;
            using System.Runtime.InteropServices;
            using static SharpTestBench.Triggers;
            namespace {{d.ModuleName}}Bench;
            public static class Entry
            {
                [UnmanagedCallersOnly] public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);
                public readonly struct WOp : IWidth { public static int Bits => {{d.OperandBits}}; }
                public readonly struct WProd : IWidth { public static int Bits => {{d.ProductBits}}; }
                [SimTest(TimeoutSteps = 1_000_000)]
                public static async Task Verify_{{d.ModuleName}}(TestContext c)
                {
                    var model = new {{d.ModuleName}}Model();
                    var clk = c.Dut.Child("clk").Signal<W1>(); var rst = c.Dut.Child("rst").Signal<W1>();
                    var start = c.Dut.Child("start").Signal<W1>(); var done = c.Dut.Child("done").Signal<W1>();
                    var a = c.Dut.Child("a").Signal<WOp>(); var b = c.Dut.Child("b").Signal<WOp>();
                    var prod = c.Dut.Child("product").Signal<WProd>();
                    clk.WriteBit(false); rst.WriteBit(true); start.WriteBit(false);
                    for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                    rst.WriteBit(false);
                    foreach (var (av, bv) in new (ulong, ulong)[] { (13, 29), (255, 255), (0x1234, 0x5678) })
                    {
                        start.WriteBit(true); a.Write(new UInt<WOp>(av)); b.Write(new UInt<WOp>(bv));
                        await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); start.WriteBit(false);
                        for (int cyc = 0; cyc < {{2 * d.LogN + 2}}; cyc++) { await Timer(5); clk.WriteBit(true); if (cyc + 1 == {{2 * d.LogN + 2}}) { await Timer(1); await ReadOnly(); } else { await Timer(5); clk.WriteBit(false); } }
                        if (!done.ReadBit() || (ulong)prod.ReadUInt().Value != model.Multiply(av, bv))
                            throw new Exception($"FftMul mismatch {av}*{bv}");
                        await Timer(4); clk.WriteBit(false);
                    }
                }
            }
            """,
        _ => throw new NotSupportedException($"Unsupported design: {design.GetType().Name}")
    };
}
