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
        _ => throw new NotSupportedException($"Unsupported design: {design.GetType().Name}")
    };

    private static string EmitExtraTests(HardwareDesign design) => $$"""
        using SharpTestBench;
        using System.Runtime.InteropServices;
        using static SharpTestBench.Triggers;

        namespace {{design.ModuleName}}Bench;

        public static class Entry
        {
            [UnmanagedCallersOnly]
            public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

            [SimTest(TimeoutSteps = 1_000_000)]
            public static async Task Verify_{{design.ModuleName}}(TestContext c)
            {
                var _ = new {{design.ModuleName}}Model();
                var clk = c.Dut.Child("clk").Signal<W1>();
                var rst = c.Dut.Child("rst").Signal<W1>();
                clk.WriteBit(false); rst.WriteBit(true);
                for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                rst.WriteBit(false);
                await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();
            }
        }
        """;
}
