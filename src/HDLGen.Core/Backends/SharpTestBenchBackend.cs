using System.Text;
using HDLGen.Core.Ir;

namespace HDLGen.Core.Backends;

/// <summary>
/// Generates C# .NET 11 golden reference models and SharpTestBench VPI verification suites.
/// </summary>
public sealed partial class SharpTestBenchBackend(string? sharpTestBenchCsprojPath = null) : IHdlBackend
{
    private readonly string _stbCsproj = sharpTestBenchCsprojPath ?? @"c:\dev\SharpTestBench\src\SharpTestBench\SharpTestBench.csproj";

    public string TargetName => "csharp";
    public bool IsImplemented => true;

    public IReadOnlyList<GeneratedFile> Generate(HardwareDesign design, bool generateTestbench)
    {
        string dir = $"csharp/{design.ModuleName}";
        var files = new List<GeneratedFile>
        {
            new($"{dir}/{design.ModuleName}.csproj", EmitCsproj(design.ModuleName)),
            new($"{dir}/{design.ModuleName}Model.cs", EmitModel(design))
        };
        if (generateTestbench)
        {
            files.Add(new GeneratedFile($"{dir}/Tests.cs", EmitTests(design)));
        }
        return files;
    }

    private string EmitCsproj(string moduleName) => $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>net11.0</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
            <GenerateRuntimeConfigurationFiles>true</GenerateRuntimeConfigurationFiles>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="{_stbCsproj}" />
          </ItemGroup>
        </Project>
        """;

    private static string EmitModel(HardwareDesign design) => design switch
    {
        McmDesign mcm => EmitMcmModel(mcm),
        FirDesign fir => EmitFirModel(fir),
        IirDesign iir => EmitIirModel(iir),
        SortDesign sort => EmitSortModel(sort),
        FftDesign fft => EmitFftModel(fft),
        LdpcDesign ldpc => EmitLdpcModel(ldpc),
        OfdmDesign ofdm => EmitOfdmModel(ofdm),
        _ => EmitExtraModel(design)
    };

    private static string EmitTests(HardwareDesign design) => design switch
    {
        McmDesign mcm => EmitMcmTests(mcm),
        FirDesign fir => EmitFirTests(fir),
        IirDesign iir => EmitIirTests(iir),
        SortDesign sort => EmitSortTests(sort),
        FftDesign fft => EmitFftTests(fft),
        LdpcDesign ldpc => EmitLdpcTests(ldpc),
        OfdmDesign ofdm => EmitOfdmTests(ofdm),
        _ => EmitExtraTests(design)
    };

    private static string EmitMcmModel(McmDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"namespace {d.ModuleName}Bench;");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Cycle-accurate reference model for multiplierless MCM block '{d.ModuleName}'.</summary>");
        sb.AppendLine($"public sealed class {d.ModuleName}Model");
        sb.AppendLine("{");
        sb.AppendLine($"    public static readonly int[] Constants = [{string.Join(", ", d.Graph.TargetConstants)}];");
        sb.AppendLine("    public long[] Evaluate(long x)");
        sb.AppendLine("    {");
        sb.AppendLine("        var res = new long[Constants.Length];");
        sb.AppendLine("        for (int i = 0; i < Constants.Length; i++) res[i] = x * Constants[i];");
        sb.AppendLine("        return res;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitMcmTests(McmDesign d)
    {
        int outW = d.Graph.OutputWidth(d.DataWidth);
        int[] vectors = d.Signed ? [0, 1, -1, 7, -13, 42, 127, -256] : [0, 1, 2, 7, 13, 42, 127, 255];
        var sb = new StringBuilder();
        sb.AppendLine("using SharpTestBench;");
        sb.AppendLine("using System.Runtime.InteropServices;");
        sb.AppendLine("using static SharpTestBench.Triggers;");
        sb.AppendLine();
        sb.AppendLine($"namespace {d.ModuleName}Bench;");
        sb.AppendLine();
        sb.AppendLine("public static class Entry");
        sb.AppendLine("{");
        sb.AppendLine("    [UnmanagedCallersOnly]");
        sb.AppendLine("    public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);");
        sb.AppendLine();
        sb.AppendLine($"    public readonly struct WIn : IWidth {{ public static int Bits => {d.DataWidth}; }}");
        sb.AppendLine($"    public readonly struct WOut : IWidth {{ public static int Bits => {outW}; }}");
        sb.AppendLine();
        sb.AppendLine("    private static long SignExtend(ulong raw, int bits)");
        sb.AppendLine("    {");
        sb.AppendLine("        ulong mask = bits >= 64 ? ulong.MaxValue : ((1UL << bits) - 1UL);");
        sb.AppendLine("        ulong v = raw & mask;");
        sb.AppendLine("        if (bits < 64 && (v & (1UL << (bits - 1))) != 0)");
        sb.AppendLine("            return unchecked((long)(v | ~mask));");
        sb.AppendLine("        return unchecked((long)v);");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    [SimTest(TimeoutSteps = 1_000_000)]");
        sb.AppendLine($"    public static async Task Verify_{d.ModuleName}(TestContext c)");
        sb.AppendLine("    {");
        sb.AppendLine($"        var model = new {d.ModuleName}Model();");
        sb.AppendLine("        var clk = c.Dut.Child(\"clk\").Signal<W1>();");
        sb.AppendLine("        var rst = c.Dut.Child(\"rst\").Signal<W1>();");
        sb.AppendLine("        var inValid = c.Dut.Child(\"in_valid\").Signal<W1>();");
        sb.AppendLine("        var xSig = c.Dut.Child(\"x\").Signal<WIn>();");
        sb.AppendLine("        var outValid = c.Dut.Child(\"out_valid\").Signal<W1>();");
        for (int i = 0; i < d.Graph.TargetConstants.Count; i++)
            sb.AppendLine($"        var y_{i} = c.Dut.Child(\"y_{i}\").Signal<WOut>();");
        sb.AppendLine();
        sb.AppendLine("        clk.WriteBit(false); rst.WriteBit(true); inValid.WriteBit(false);");
        sb.AppendLine("        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }");
        sb.AppendLine("        rst.WriteBit(false);");
        sb.AppendLine();
        sb.AppendLine($"        int[] vectors = [{string.Join(", ", vectors)}];");
        sb.AppendLine("        foreach (int xv in vectors)");
        sb.AppendLine("        {");
        sb.AppendLine($"            ulong xRaw = unchecked((ulong)(long)xv) & ((1UL << {d.DataWidth}) - 1UL);");
        sb.AppendLine("            inValid.WriteBit(true);");
        sb.AppendLine("            xSig.Write(new UInt<WIn>(xRaw));");
        if (d.Registered)
            sb.AppendLine("            await Timer(5); clk.WriteBit(true); await Timer(1); await ReadOnly();");
        else
            sb.AppendLine("            await Timer(1); await ReadOnly();");
        sb.AppendLine("            if (!outValid.ReadBit()) throw new Exception(\"out_valid not asserted\");");
        sb.AppendLine("            long[] exp = model.Evaluate(xv);");
        for (int i = 0; i < d.Graph.TargetConstants.Count; i++)
        {
            string readExpr = d.Signed
                ? $"SignExtend((ulong)y_{i}.ReadUInt().Value, {outW})"
                : $"(long)(ulong)y_{i}.ReadUInt().Value";
            sb.AppendLine($"            long got_{i} = {readExpr};");
            sb.AppendLine($"            if (got_{i} != exp[{i}]) throw new Exception($\"MCM mismatch y_{i} for x={{xv}}: got={{got_{i}}} exp={{exp[{i}]}}\");");
        }
        if (d.Registered)
            sb.AppendLine("            await Timer(4); clk.WriteBit(false);");
        else
            sb.AppendLine("            await Timer(4);");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitFirModel(FirDesign d) => $$"""
        namespace {{d.ModuleName}}Bench;

        /// <summary>Cycle-accurate Transposed Direct Form FIR reference model.</summary>
        public sealed class {{d.ModuleName}}Model
        {
            public static readonly int[] Coefficients = [{{string.Join(", ", d.Coefficients)}}];
            private readonly long[] _state = new long[Math.Max(0, Coefficients.Length - 1)];

            public void Reset() => Array.Clear(_state);

            public long Step(long x)
            {
                long y = Coefficients[0] * x + (_state.Length > 0 ? _state[0] : 0);
                for (int i = 0; i < _state.Length; i++)
                {
                    long next = Coefficients[i + 1] * x + (i + 1 < _state.Length ? _state[i + 1] : 0);
                    _state[i] = next;
                }
                return y;
            }
        }
        """;

    private static string EmitFirTests(FirDesign d) => $$"""
        using SharpTestBench;
        using System.Runtime.InteropServices;
        using static SharpTestBench.Triggers;

        namespace {{d.ModuleName}}Bench;

        public static class Entry
        {
            [UnmanagedCallersOnly]
            public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

            public readonly struct WIn : IWidth { public static int Bits => {{d.DataWidth}}; }
            public readonly struct WAcc : IWidth { public static int Bits => {{d.AccumulatorWidth}}; }

            private static long SignExtend(ulong raw, int bits)
            {
                ulong mask = bits >= 64 ? ulong.MaxValue : ((1UL << bits) - 1UL);
                ulong v = raw & mask;
                return bits < 64 && (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~mask)) : unchecked((long)v);
            }

            [SimTest(TimeoutSteps = 1_000_000)]
            public static async Task Verify_{{d.ModuleName}}(TestContext c)
            {
                var model = new {{d.ModuleName}}Model();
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
                    ulong xRaw = unchecked((ulong)(long)s) & ((1UL << {{d.DataWidth}}) - 1UL);
                    inValid.WriteBit(true);
                    xSig.Write(new UInt<WIn>(xRaw));
                    await Timer(5); clk.WriteBit(true);
                    await Timer(1); await ReadOnly();
                    long exp = model.Step(s);
                    long got = SignExtend((ulong)ySig.ReadUInt().Value, {{d.AccumulatorWidth}});
                    if (!outValid.ReadBit() || got != exp)
                        throw new Exception($"FIR mismatch for x={s}: got={got} exp={exp}");
                    await Timer(4); clk.WriteBit(false);
                }
            }
        }
        """;

    private static string EmitIirModel(IirDesign d) => $$"""
        namespace {{d.ModuleName}}Bench;

        /// <summary>Cycle-accurate Transposed Direct Form II IIR reference model.</summary>
        public sealed class {{d.ModuleName}}Model
        {
            public static readonly int[] B = [{{string.Join(", ", d.B)}}];
            public static readonly int[] AFeedback = [{{string.Join(", ", d.AFeedback)}}];
            public const int FractionalBits = {{d.FractionalBits}};
            private readonly long[] _state = new long[Math.Max(B.Length, AFeedback.Length + 1) - 1];

            public void Reset() => Array.Clear(_state);

            public long Step(long x)
            {
                long yComb = B[0] * x + (_state.Length > 0 ? _state[0] : 0);
                long yFb = FractionalBits > 0 ? (yComb >> FractionalBits) : yComb;
                var next = new long[_state.Length];
                for (int i = 0; i < _state.Length; i++)
                {
                    long v = 0;
                    if (i + 1 < B.Length) v += B[i + 1] * x;
                    if (i < AFeedback.Length) v -= AFeedback[i] * yFb;
                    if (i + 1 < _state.Length) v += _state[i + 1];
                    next[i] = v;
                }
                Array.Copy(next, _state, _state.Length);
                return yComb;
            }
        }
        """;

    private static string EmitIirTests(IirDesign d) => $$"""
        using SharpTestBench;
        using System.Runtime.InteropServices;
        using static SharpTestBench.Triggers;

        namespace {{d.ModuleName}}Bench;

        public static class Entry
        {
            [UnmanagedCallersOnly]
            public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

            public readonly struct WIn : IWidth { public static int Bits => {{d.DataWidth}}; }
            public readonly struct WAcc : IWidth { public static int Bits => {{d.AccumulatorWidth}}; }

            private static long SignExtend(ulong raw, int bits)
            {
                ulong mask = bits >= 64 ? ulong.MaxValue : ((1UL << bits) - 1UL);
                ulong v = raw & mask;
                return bits < 64 && (v & (1UL << (bits - 1))) != 0 ? unchecked((long)(v | ~mask)) : unchecked((long)v);
            }

            [SimTest(TimeoutSteps = 1_000_000)]
            public static async Task Verify_{{d.ModuleName}}(TestContext c)
            {
                var model = new {{d.ModuleName}}Model();
                var clk = c.Dut.Child("clk").Signal<W1>();
                var rst = c.Dut.Child("rst").Signal<W1>();
                var inValid = c.Dut.Child("in_valid").Signal<W1>();
                var xSig = c.Dut.Child("x").Signal<WIn>();
                var outValid = c.Dut.Child("out_valid").Signal<W1>();
                var ySig = c.Dut.Child("y").Signal<WAcc>();

                clk.WriteBit(false); rst.WriteBit(true); inValid.WriteBit(false);
                for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                rst.WriteBit(false);

                int[] samples = [16, 0, 0, 0, 0, 0, 32, -16, 8, 0, 0, 0];
                foreach (int s in samples)
                {
                    ulong xRaw = unchecked((ulong)(long)s) & ((1UL << {{d.DataWidth}}) - 1UL);
                    inValid.WriteBit(true);
                    xSig.Write(new UInt<WIn>(xRaw));
                    await Timer(5); clk.WriteBit(true);
                    await Timer(1); await ReadOnly();
                    long exp = model.Step(s);
                    long got = SignExtend((ulong)ySig.ReadUInt().Value, {{d.AccumulatorWidth}});
                    if (!outValid.ReadBit() || got != exp)
                        throw new Exception($"IIR mismatch for x={s}: got={got} exp={exp}");
                    await Timer(4); clk.WriteBit(false);
                }
            }
        }
        """;

    private static string EmitSortModel(SortDesign d) => $$"""
        namespace {{d.ModuleName}}Bench;

        /// <summary>Reference model for {{d.Size}}-element Bitonic Sorting Network.</summary>
        public sealed class {{d.ModuleName}}Model
        {
            public const int Size = {{d.Size}};
            public const int Latency = {{(d.Pipelined ? d.Stages.Count : 0)}};
            public const bool Ascending = {{(d.Ascending ? "true" : "false")}};

            public int[] Sort(int[] input)
            {
                var copy = (int[])input.Clone();
                Array.Sort(copy);
                {{(d.Ascending ? "" : "Array.Reverse(copy);")}}
                return copy;
            }
        }
        """;

    private static string EmitSortTests(SortDesign d)
    {
        int latency = d.Pipelined ? d.Stages.Count : 0;
        var sb = new StringBuilder();
        sb.AppendLine("using SharpTestBench;");
        sb.AppendLine("using System.Runtime.InteropServices;");
        sb.AppendLine("using static SharpTestBench.Triggers;");
        sb.AppendLine();
        sb.AppendLine($"namespace {d.ModuleName}Bench;");
        sb.AppendLine();
        sb.AppendLine("public static class Entry");
        sb.AppendLine("{");
        sb.AppendLine("    [UnmanagedCallersOnly]");
        sb.AppendLine("    public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);");
        sb.AppendLine();
        sb.AppendLine($"    public readonly struct WData : IWidth {{ public static int Bits => {d.DataWidth}; }}");
        sb.AppendLine();
        sb.AppendLine("    private static int SignExtend(ulong raw, int bits)");
        sb.AppendLine("    {");
        sb.AppendLine("        ulong mask = (1UL << bits) - 1UL;");
        sb.AppendLine("        ulong v = raw & mask;");
        sb.AppendLine("        return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~mask)) : (int)v;");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    [SimTest(TimeoutSteps = 1_000_000)]");
        sb.AppendLine($"    public static async Task Verify_{d.ModuleName}(TestContext c)");
        sb.AppendLine("    {");
        sb.AppendLine($"        var model = new {d.ModuleName}Model();");
        sb.AppendLine("        var clk = c.Dut.Child(\"clk\").Signal<W1>();");
        sb.AppendLine("        var rst = c.Dut.Child(\"rst\").Signal<W1>();");
        sb.AppendLine("        var inValid = c.Dut.Child(\"in_valid\").Signal<W1>();");
        sb.AppendLine("        var outValid = c.Dut.Child(\"out_valid\").Signal<W1>();");
        sb.AppendLine($"        var ins = Enumerable.Range(0, {d.Size}).Select(i => c.Dut.Child($\"in_{{i}}\").Signal<WData>()).ToArray();");
        sb.AppendLine($"        var outs = Enumerable.Range(0, {d.Size}).Select(i => c.Dut.Child($\"out_{{i}}\").Signal<WData>()).ToArray();");
        sb.AppendLine();
        sb.AppendLine("        clk.WriteBit(false); rst.WriteBit(true); inValid.WriteBit(false);");
        sb.AppendLine("        for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }");
        sb.AppendLine("        rst.WriteBit(false);");
        sb.AppendLine();
        sb.AppendLine("        for (int trial = 0; trial < 8; trial++)");
        sb.AppendLine("        {");
        sb.AppendLine($"            var vec = Enumerable.Range(0, {d.Size}).Select(_ => {(d.Signed ? "c.Random.Next(400) - 200" : "c.Random.Next(400)")}).ToArray();");
        sb.AppendLine("            var exp = model.Sort(vec);");
        sb.AppendLine("            inValid.WriteBit(true);");
        sb.AppendLine($"            for (int i = 0; i < {d.Size}; i++) ins[i].Write(new UInt<WData>(unchecked((ulong)(long)vec[i]) & ((1UL << {d.DataWidth}) - 1UL)));");
        if (latency > 0)
        {
            sb.AppendLine("            await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false);");
            sb.AppendLine("            inValid.WriteBit(false);");
            sb.AppendLine($"            for (int st = 1; st < {latency}; st++) {{ await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }}");
            sb.AppendLine("            await Timer(1); await ReadOnly();");
        }
        else
        {
            sb.AppendLine("            await Timer(1); await ReadOnly();");
        }
        sb.AppendLine("            if (!outValid.ReadBit()) throw new Exception(\"out_valid not asserted\");");
        sb.AppendLine($"            for (int i = 0; i < {d.Size}; i++)");
        sb.AppendLine("            {");
        string readVal = d.Signed ? $"SignExtend((ulong)outs[i].ReadUInt().Value, {d.DataWidth})" : "(int)(ulong)outs[i].ReadUInt().Value";
        sb.AppendLine($"                int got = {readVal};");
        sb.AppendLine("                if (got != exp[i]) throw new Exception($\"Sort mismatch trial={trial} idx={i}: got={got} exp={exp[i]}\");");
        sb.AppendLine("            }");
        sb.AppendLine("            await Timer(4);");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitFftModel(FftDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"namespace {d.ModuleName}Bench;");
        sb.AppendLine();
        sb.AppendLine($"/// <summary>Bit-exact fixed-point Radix-2 DIT FFT reference model for '{d.ModuleName}'.</summary>");
        sb.AppendLine($"public sealed class {d.ModuleName}Model");
        sb.AppendLine("{");
        sb.AppendLine($"    public const int Size = {d.Size};");
        sb.AppendLine($"    public const int LogN = {d.LogN};");
        sb.AppendLine($"    public const int DataWidth = {d.DataWidth};");
        sb.AppendLine($"    public const int TwiddleBits = {d.TwiddleBits};");
        sb.AppendLine($"    public const bool Scaled = {(d.Scaled ? "true" : "false")};");
        sb.AppendLine($"    private static readonly int[] BitRev = [{string.Join(", ", d.BitReversal)}];");
        sb.AppendLine($"    private static readonly (int Re, int Im)[] Twiddles = [{string.Join(", ", d.Twiddles.Select(t => $"({t.Real}, {t.Imag})"))}];");
        sb.AppendLine("    private static readonly (int Top, int Bot, int Tw)[][] Stages = [");
        foreach (var st in d.Stages)
            sb.AppendLine($"        [{string.Join(", ", st.Select(b => $"({b.Top}, {b.Bot}, {b.TwiddleIndex})"))}],");
        sb.AppendLine("    ];");
        sb.AppendLine();
        sb.AppendLine("    private static int Trunc(long v)");
        sb.AppendLine("    {");
        sb.AppendLine("        long mask = (1L << DataWidth) - 1;");
        sb.AppendLine("        long sign = 1L << (DataWidth - 1);");
        sb.AppendLine("        long t = v & mask;");
        sb.AppendLine("        return (t & sign) != 0 ? (int)(t - (1L << DataWidth)) : (int)t;");
        sb.AppendLine("    }");
        sb.AppendLine();
        sb.AppendLine("    public (int[] Re, int[] Im) Transform(int[] inRe, int[] inIm)");
        sb.AppendLine("    {");
        sb.AppendLine("        int fracShift = TwiddleBits - 1;");
        sb.AppendLine("        var bufRe = new int[Size]; var bufIm = new int[Size];");
        sb.AppendLine("        for (int i = 0; i < Size; i++) { bufRe[i] = inRe[BitRev[i]]; bufIm[i] = inIm[BitRev[i]]; }");
        sb.AppendLine("        foreach (var stage in Stages)");
        sb.AppendLine("        {");
        sb.AppendLine("            var nextRe = (int[])bufRe.Clone(); var nextIm = (int[])bufIm.Clone();");
        sb.AppendLine("            foreach (var (top, bot, tw) in stage)");
        sb.AppendLine("            {");
        sb.AppendLine("                var (wr, wi) = Twiddles[tw];");
        sb.AppendLine("                long tRe = ((long)bufRe[bot] * wr - (long)bufIm[bot] * wi) >> fracShift;");
        sb.AppendLine("                long tIm = ((long)bufRe[bot] * wi + (long)bufIm[bot] * wr) >> fracShift;");
        sb.AppendLine("                long sumRe = bufRe[top] + tRe; long sumIm = bufIm[top] + tIm;");
        sb.AppendLine("                long difRe = bufRe[top] - tRe; long difIm = bufIm[top] - tIm;");
        sb.AppendLine("                nextRe[top] = Trunc(Scaled ? sumRe >> 1 : sumRe);");
        sb.AppendLine("                nextIm[top] = Trunc(Scaled ? sumIm >> 1 : sumIm);");
        sb.AppendLine("                nextRe[bot] = Trunc(Scaled ? difRe >> 1 : difRe);");
        sb.AppendLine("                nextIm[bot] = Trunc(Scaled ? difIm >> 1 : difIm);");
        sb.AppendLine("            }");
        sb.AppendLine("            bufRe = nextRe; bufIm = nextIm;");
        sb.AppendLine("        }");
        sb.AppendLine("        return (bufRe, bufIm);");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitFftTests(FftDesign d) => $$"""
        using SharpTestBench;
        using System.Runtime.InteropServices;
        using static SharpTestBench.Triggers;

        namespace {{d.ModuleName}}Bench;

        public static class Entry
        {
            [UnmanagedCallersOnly]
            public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

            public readonly struct WData : IWidth { public static int Bits => {{d.DataWidth}}; }

            private static int SignExtend(ulong raw, int bits)
            {
                ulong mask = (1UL << bits) - 1UL;
                ulong v = raw & mask;
                return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~mask)) : (int)v;
            }

            [SimTest(TimeoutSteps = 1_000_000)]
            public static async Task Verify_{{d.ModuleName}}(TestContext c)
            {
                var model = new {{d.ModuleName}}Model();
                var clk = c.Dut.Child("clk").Signal<W1>();
                var rst = c.Dut.Child("rst").Signal<W1>();
                var start = c.Dut.Child("start").Signal<W1>();
                var done = c.Dut.Child("done").Signal<W1>();
                var inRe = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"in_re_{i}").Signal<WData>()).ToArray();
                var inIm = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"in_im_{i}").Signal<WData>()).ToArray();
                var outRe = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"out_re_{i}").Signal<WData>()).ToArray();
                var outIm = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"out_im_{i}").Signal<WData>()).ToArray();

                clk.WriteBit(false); rst.WriteBit(true); start.WriteBit(false);
                for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                rst.WriteBit(false);

                var vecRe = new int[{{d.Size}}];
                var vecIm = new int[{{d.Size}}];
                vecRe[0] = 256;
                var (expRe, expIm) = model.Transform(vecRe, vecIm);

                start.WriteBit(true);
                for (int i = 0; i < {{d.Size}}; i++)
                {
                    inRe[i].Write(new UInt<WData>(unchecked((ulong)(long)vecRe[i]) & ((1UL << {{d.DataWidth}}) - 1UL)));
                    inIm[i].Write(new UInt<WData>(unchecked((ulong)(long)vecIm[i]) & ((1UL << {{d.DataWidth}}) - 1UL)));
                }
                await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false);
                start.WriteBit(false);

                for (int s = 0; s < {{d.LogN}}; s++)
                {
                    await Timer(5); clk.WriteBit(true);
                    if (s + 1 == {{d.LogN}}) { await Timer(1); await ReadOnly(); }
                    else { await Timer(5); clk.WriteBit(false); }
                }
                if (!done.ReadBit()) throw new Exception("FFT done not asserted");
                for (int i = 0; i < {{d.Size}}; i++)
                {
                    int gotRe = SignExtend((ulong)outRe[i].ReadUInt().Value, {{d.DataWidth}});
                    int gotIm = SignExtend((ulong)outIm[i].ReadUInt().Value, {{d.DataWidth}});
                    if (gotRe != expRe[i] || gotIm != expIm[i])
                        throw new Exception($"FFT bin {i} mismatch: got=({gotRe},{gotIm}) exp=({expRe[i]},{expIm[i]})");
                }
            }
        }
        """;

    private static string EmitLdpcModel(LdpcDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"namespace {d.ModuleName}Bench;");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {d.ModuleName}Model");
        sb.AppendLine("{");
        sb.AppendLine("    private static readonly int[][] Checks = [");
        foreach (var eq in d.CheckEquations)
            sb.AppendLine($"        [{string.Join(", ", eq)}],");
        sb.AppendLine("    ];");
        sb.AppendLine("    public ulong ComputeSyndrome(ulong codeword)");
        sb.AppendLine("    {");
        sb.AppendLine("        ulong syn = 0;");
        sb.AppendLine("        for (int c = 0; c < Checks.Length; c++)");
        sb.AppendLine("        {");
        sb.AppendLine("            ulong parity = 0;");
        sb.AppendLine("            foreach (int v in Checks[c]) parity ^= (codeword >> v) & 1UL;");
        sb.AppendLine("            syn |= parity << c;");
        sb.AppendLine("        }");
        sb.AppendLine("        return syn;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitLdpcTests(LdpcDesign d) => $$"""
        using SharpTestBench;
        using System.Runtime.InteropServices;
        using static SharpTestBench.Triggers;

        namespace {{d.ModuleName}}Bench;

        public static class Entry
        {
            [UnmanagedCallersOnly]
            public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

            public readonly struct WVars : IWidth { public static int Bits => {{d.NumVars}}; }
            public readonly struct WChecks : IWidth { public static int Bits => {{d.NumChecks}}; }

            [SimTest(TimeoutSteps = 1_000_000)]
            public static async Task Verify_{{d.ModuleName}}(TestContext c)
            {
                var model = new {{d.ModuleName}}Model();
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
        """;

    private static string EmitOfdmModel(OfdmDesign d)
    {
        var fftModel = EmitFftModel(new FftDesign(d.ModuleName, d.DataWidth, d.Signed, d.Size, d.LogN, Inverse: true,
            d.TwiddleBits, d.Scaled, d.BitReversal, d.Stages, d.Twiddles));
        return fftModel.Replace(
            "        return (bufRe, bufIm);",
            $$"""
                    int[] cpMap = [{{string.Join(", ", d.CpMap)}}];
                    var outRe = new int[cpMap.Length]; var outIm = new int[cpMap.Length];
                    for (int i = 0; i < cpMap.Length; i++) { outRe[i] = bufRe[cpMap[i]]; outIm[i] = bufIm[cpMap[i]]; }
                    return (outRe, outIm);
            """);
    }

    private static string EmitOfdmTests(OfdmDesign d) => $$"""
        using SharpTestBench;
        using System.Runtime.InteropServices;
        using static SharpTestBench.Triggers;

        namespace {{d.ModuleName}}Bench;

        public static class Entry
        {
            [UnmanagedCallersOnly]
            public static int Initialize(nint p, int n) => Regression.Initialize(typeof(Entry).Assembly);

            public readonly struct WData : IWidth { public static int Bits => {{d.DataWidth}}; }

            private static int SignExtend(ulong raw, int bits)
            {
                ulong mask = (1UL << bits) - 1UL;
                ulong v = raw & mask;
                return (v & (1UL << (bits - 1))) != 0 ? unchecked((int)(v | ~mask)) : (int)v;
            }

            [SimTest(TimeoutSteps = 1_000_000)]
            public static async Task Verify_{{d.ModuleName}}(TestContext c)
            {
                var model = new {{d.ModuleName}}Model();
                var clk = c.Dut.Child("clk").Signal<W1>();
                var rst = c.Dut.Child("rst").Signal<W1>();
                var start = c.Dut.Child("start").Signal<W1>();
                var done = c.Dut.Child("done").Signal<W1>();
                var inRe = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"in_re_{i}").Signal<WData>()).ToArray();
                var inIm = Enumerable.Range(0, {{d.Size}}).Select(i => c.Dut.Child($"in_im_{i}").Signal<WData>()).ToArray();
                var outRe = Enumerable.Range(0, {{d.FrameLength}}).Select(i => c.Dut.Child($"out_re_{i}").Signal<WData>()).ToArray();
                var outIm = Enumerable.Range(0, {{d.FrameLength}}).Select(i => c.Dut.Child($"out_im_{i}").Signal<WData>()).ToArray();

                clk.WriteBit(false); rst.WriteBit(true); start.WriteBit(false);
                for (int r = 0; r < 2; r++) { await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false); }
                rst.WriteBit(false);

                var vecRe = new int[{{d.Size}}]; var vecIm = new int[{{d.Size}}];
                vecRe[0] = 256;
                var (expRe, expIm) = model.Transform(vecRe, vecIm);

                start.WriteBit(true);
                for (int i = 0; i < {{d.Size}}; i++)
                {
                    inRe[i].Write(new UInt<WData>(unchecked((ulong)(long)vecRe[i]) & ((1UL << {{d.DataWidth}}) - 1UL)));
                    inIm[i].Write(new UInt<WData>(unchecked((ulong)(long)vecIm[i]) & ((1UL << {{d.DataWidth}}) - 1UL)));
                }
                await Timer(5); clk.WriteBit(true); await Timer(5); clk.WriteBit(false);
                start.WriteBit(false);

                for (int s = 0; s < {{d.LogN}}; s++)
                {
                    await Timer(5); clk.WriteBit(true);
                    if (s + 1 == {{d.LogN}}) { await Timer(1); await ReadOnly(); }
                    else { await Timer(5); clk.WriteBit(false); }
                }
                if (!done.ReadBit()) throw new Exception("OFDM done not asserted");
                for (int i = 0; i < {{d.FrameLength}}; i++)
                {
                    int gotRe = SignExtend((ulong)outRe[i].ReadUInt().Value, {{d.DataWidth}});
                    int gotIm = SignExtend((ulong)outIm[i].ReadUInt().Value, {{d.DataWidth}});
                    if (gotRe != expRe[i] || gotIm != expIm[i])
                        throw new Exception($"OFDM sample {i} mismatch: got=({gotRe},{gotIm}) exp=({expRe[i]},{expIm[i]})");
                }
            }
        }
        """;
}
