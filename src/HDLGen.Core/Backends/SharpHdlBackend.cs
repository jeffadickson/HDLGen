using System.Text;
using HDLGen.Core.Ir;

namespace HDLGen.Core.Backends;

/// <summary>
/// Generates Amaranth-style SharpHDL.Core.Rtl (IElaboratable) modules + runnable AsyncRtlSimulator testbenches.
/// </summary>
public sealed partial class SharpHdlBackend(
    string? sharpHdlCoreCsproj = null,
    string? sharpHdlSimCsproj = null) : IHdlBackend
{
    private readonly string _coreCsproj = sharpHdlCoreCsproj ?? @"c:\dev\SharpHDL\src\SharpHDL.Core\SharpHDL.Core.csproj";
    private readonly string _simCsproj = sharpHdlSimCsproj ?? @"c:\dev\SharpHDL\src\SharpHDL.Simulation\SharpHDL.Simulation.csproj";

    public string TargetName => "sharphdl";
    public bool IsImplemented => true;

    public IReadOnlyList<GeneratedFile> Generate(HardwareDesign design, bool generateTestbench)
    {
        string dir = $"sharphdl/{design.ModuleName}";
        var files = new List<GeneratedFile>
        {
            new($"{dir}/{design.ModuleName}.SharpHdl.csproj", EmitCsproj(generateTestbench)),
            new($"{dir}/{design.ModuleName}Rtl.cs", EmitRtl(design))
        };
        if (generateTestbench)
            files.Add(new GeneratedFile($"{dir}/Program.cs", EmitTestbench(design)));
        return files;
    }

    private string EmitCsproj(bool exe) => $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            {(exe ? "<OutputType>Exe</OutputType>" : "")}
            <TargetFramework>net11.0</TargetFramework>
            <ImplicitUsings>enable</ImplicitUsings>
            <Nullable>enable</Nullable>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="{_coreCsproj}" />
            <ProjectReference Include="{_simCsproj}" />
          </ItemGroup>
        </Project>
        """;

    private static string SigCtor(bool signed, int width, string name) =>
        signed ? $"RtlSignal.SignedOf({width}, \"{name}\")" : $"RtlSignal.Unsigned({width}, \"{name}\")";

    private static void EmitMcmDag(StringBuilder sb, McmGraphIr graph, string prefix, string inputExpr, int workWidth, bool signed)
    {
        string shapeExpr = signed ? $"Shape.SignedOf({workWidth})" : $"Shape.Unsigned({workWidth})";
        foreach (var n in graph.Nodes)
        {
            string expr = n.Kind switch
            {
                McmOpKind.Input => $"({inputExpr}).Resize({shapeExpr})",
                McmOpKind.Shift => $"({prefix}{n.SrcA} << {n.SrcBOrShift}).Resize({shapeExpr})",
                McmOpKind.Add => $"({prefix}{n.SrcA} + {prefix}{n.SrcBOrShift}).Resize({shapeExpr})",
                McmOpKind.Sub => $"({prefix}{n.SrcA} - {prefix}{n.SrcBOrShift}).Resize({shapeExpr})",
                McmOpKind.Neg => $"(-{prefix}{n.SrcA}).Resize({shapeExpr})",
                _ => throw new InvalidOperationException()
            };
            sb.AppendLine($"        Value {prefix}{n.Index} = {expr}; // coeff = {n.Coeff}");
        }
    }

    private static string EmitRtl(HardwareDesign design) => design switch
    {
        McmDesign mcm => EmitMcmRtl(mcm),
        FirDesign fir => EmitFirRtl(fir),
        IirDesign iir => EmitIirRtl(iir),
        SortDesign sort => EmitSortRtl(sort),
        FftDesign fft => EmitFftRtl(fft),
        LdpcDesign ldpc => EmitLdpcRtl(ldpc),
        OfdmDesign ofdm => EmitOfdmRtl(ofdm),
        _ => EmitExtraRtl(design)
    };

    private static string EmitTestbench(HardwareDesign design) => design switch
    {
        McmDesign mcm => EmitMcmTb(mcm),
        FirDesign fir => EmitFirTb(fir),
        IirDesign iir => EmitIirTb(iir),
        SortDesign sort => EmitSortTb(sort),
        FftDesign fft => EmitFftTb(fft),
        LdpcDesign ldpc => EmitLdpcTb(ldpc),
        OfdmDesign ofdm => EmitOfdmTb(ofdm),
        _ => EmitExtraTb(design)
    };

    // ==================== MCM ====================

    private static string EmitMcmRtl(McmDesign d)
    {
        int outW = d.Graph.OutputWidth(d.DataWidth);
        var sb = new StringBuilder();
        sb.AppendLine("using SharpHDL.Core.Rtl;");
        sb.AppendLine();
        sb.AppendLine($"namespace {d.ModuleName}SharpHdl;");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable");
        sb.AppendLine("{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal X {{ get; }} = {SigCtor(d.Signed, d.DataWidth, "x")};");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal[] Y {{ get; }} = [");
        for (int i = 0; i < d.Graph.TargetConstants.Count; i++)
            sb.AppendLine($"        {SigCtor(d.Signed, outW, $"y_{i}")},");
        sb.AppendLine("    ];");
        sb.AppendLine();
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform)");
        sb.AppendLine("    {");
        sb.AppendLine("        var m = new RtlModule();");
        EmitMcmDag(sb, d.Graph, "n_", "X", outW, d.Signed);
        string dom = d.Registered ? "Sync" : "Comb";
        sb.AppendLine($"        m.{dom}.Assign(OutValid, InValid);");
        for (int i = 0; i < d.Graph.OutputNodeIndices.Count; i++)
            sb.AppendLine($"        m.{dom}.Assign(Y[{i}], n_{d.Graph.OutputNodeIndices[i]});");
        sb.AppendLine("        return m;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitMcmTb(McmDesign d)
    {
        int[] vectors = d.Signed ? [0, 1, -1, 7, -13, 42, 127, -256] : [0, 1, 2, 7, 13, 42, 127, 255];
        return $$"""
            using System.Numerics;
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;

            var dut = new {{d.ModuleName}}Rtl();
            var design = RtlDesign.Elaborate(dut);
            var sim = new AsyncRtlSimulator(design, compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] constants = [{{string.Join(", ", d.Graph.TargetConstants)}}];
            int[] vectors = [{{string.Join(", ", vectors)}}];
            sim.AddTestbench(async ctx =>
            {
                foreach (int xv in vectors)
                {
                    ctx.Set(dut.InValid, 1);
                    ctx.Set(dut.X, xv);
                    {{(d.Registered ? "await ctx.Tick();" : "await ctx.DelayPs(1_000);")}}
                    if (ctx.Get(dut.OutValid) != 1) throw new Exception("out_valid not asserted");
                    for (int i = 0; i < constants.Length; i++)
                    {
                        BigInteger got = {{(d.Signed ? "ctx.GetSigned(dut.Y[i])" : "ctx.Get(dut.Y[i])")}};
                        BigInteger exp = (BigInteger)xv * constants[i];
                        if (got != exp) throw new Exception($"MCM mismatch y_{i} for x={xv}: got={got} exp={exp}");
                    }
                }
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """;
    }

    // ==================== FIR ====================

    private static string EmitFirRtl(FirDesign d)
    {
        int taps = d.Coefficients.Count;
        var sb = new StringBuilder();
        sb.AppendLine("using SharpHDL.Core.Rtl;");
        sb.AppendLine();
        sb.AppendLine($"namespace {d.ModuleName}SharpHdl;");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable");
        sb.AppendLine("{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal X {{ get; }} = RtlSignal.SignedOf({d.DataWidth}, \"x\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal Y {{ get; }} = RtlSignal.SignedOf({d.AccumulatorWidth}, \"y\");");
        sb.AppendLine();
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform)");
        sb.AppendLine("    {");
        sb.AppendLine("        var m = new RtlModule();");
        sb.AppendLine($"        var accShape = Shape.SignedOf({d.AccumulatorWidth});");
        EmitMcmDag(sb, d.MultiplierBlock, "m_", "X", d.AccumulatorWidth, signed: true);
        for (int i = 0; i < taps - 1; i++)
            sb.AppendLine($"        var d_{i} = RtlSignal.SignedOf({d.AccumulatorWidth}, \"d_{i}\");");
        sb.AppendLine("        m.Sync.Assign(OutValid, InValid);");
        sb.AppendLine("        m.If(InValid, () =>");
        sb.AppendLine("        {");
        if (taps == 1)
        {
            sb.AppendLine($"            m.Sync.Assign(Y, m_{d.MultiplierBlock.OutputNodeIndices[0]});");
        }
        else
        {
            sb.AppendLine($"            m.Sync.Assign(Y, (m_{d.MultiplierBlock.OutputNodeIndices[0]} + d_0).Resize(accShape));");
            for (int i = 0; i < taps - 2; i++)
                sb.AppendLine($"            m.Sync.Assign(d_{i}, (m_{d.MultiplierBlock.OutputNodeIndices[i + 1]} + d_{i + 1}).Resize(accShape));");
            sb.AppendLine($"            m.Sync.Assign(d_{taps - 2}, m_{d.MultiplierBlock.OutputNodeIndices[taps - 1]});");
        }
        sb.AppendLine("        });");
        sb.AppendLine("        return m;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitFirTb(FirDesign d) => $$"""
        using System.Numerics;
        using SharpHDL.Core.Rtl;
        using SharpHDL.Simulation;
        using {{d.ModuleName}}SharpHdl;

        var dut = new {{d.ModuleName}}Rtl();
        var design = RtlDesign.Elaborate(dut);
        var sim = new AsyncRtlSimulator(design, compiled: true);
        sim.AddClock("sync", periodPs: 10_000);
        int[] coeffs = [{{string.Join(", ", d.Coefficients)}}];
        int[] samples = [1, 0, 0, 0, 0, 0, 5, -3, 12, -7, 4, 2, -1, 0, 0, 0];
        sim.AddTestbench(async ctx =>
        {
            for (int n = 0; n < samples.Length; n++)
            {
                ctx.Set(dut.InValid, 1);
                ctx.Set(dut.X, samples[n]);
                await ctx.Tick();
                long exp = 0;
                for (int k = 0; k < coeffs.Length && k <= n; k++) exp += (long)coeffs[k] * samples[n - k];
                BigInteger got = ctx.GetSigned(dut.Y);
                if (ctx.Get(dut.OutValid) != 1 || got != exp)
                    throw new Exception($"FIR mismatch n={n}: got={got} exp={exp}");
            }
        });
        sim.Run();
        Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
        """;

    // ==================== IIR ====================

    private static string EmitIirRtl(IirDesign d)
    {
        int order = Math.Max(d.B.Count, d.AFeedback.Count + 1) - 1;
        var sb = new StringBuilder();
        sb.AppendLine("using SharpHDL.Core.Rtl;");
        sb.AppendLine();
        sb.AppendLine($"namespace {d.ModuleName}SharpHdl;");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable");
        sb.AppendLine("{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal X {{ get; }} = RtlSignal.SignedOf({d.DataWidth}, \"x\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal Y {{ get; }} = RtlSignal.SignedOf({d.AccumulatorWidth}, \"y\");");
        sb.AppendLine();
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform)");
        sb.AppendLine("    {");
        sb.AppendLine("        var m = new RtlModule();");
        sb.AppendLine($"        var accShape = Shape.SignedOf({d.AccumulatorWidth});");
        EmitMcmDag(sb, d.BMultiplierBlock, "bm_", "X", d.AccumulatorWidth, signed: true);
        for (int i = 0; i < order; i++)
            sb.AppendLine($"        var d_{i} = RtlSignal.SignedOf({d.AccumulatorWidth}, \"d_{i}\");");
        string yCombExpr = order > 0
            ? $"(bm_{d.BMultiplierBlock.OutputNodeIndices[0]} + d_0).Resize(accShape)"
            : $"bm_{d.BMultiplierBlock.OutputNodeIndices[0]}";
        sb.AppendLine($"        Value yComb = {yCombExpr};");
        string yFbExpr = d.FractionalBits > 0 ? $"(yComb >> {d.FractionalBits}).Resize(accShape)" : "yComb";
        sb.AppendLine($"        Value yFb = {yFbExpr};");
        if (d.AFeedback.Count > 0)
            EmitMcmDag(sb, d.AMultiplierBlock, "am_", "yFb", d.AccumulatorWidth, signed: true);
        sb.AppendLine("        m.Sync.Assign(OutValid, InValid);");
        sb.AppendLine("        m.If(InValid, () =>");
        sb.AppendLine("        {");
        sb.AppendLine("            m.Sync.Assign(Y, yComb);");
        for (int i = 0; i < order; i++)
        {
            var terms = new List<string>();
            if (i + 1 < d.B.Count) terms.Add($"bm_{d.BMultiplierBlock.OutputNodeIndices[i + 1]}");
            if (i < d.AFeedback.Count) terms.Add($"(-am_{d.AMultiplierBlock.OutputNodeIndices[i]}).Resize(accShape)");
            if (i + 1 < order) terms.Add($"d_{i + 1}");
            string rhs = terms.Count == 0 ? "Const.SignedOf(0, accShape.Width)" : $"({string.Join(" + ", terms)}).Resize(accShape)";
            sb.AppendLine($"            m.Sync.Assign(d_{i}, {rhs});");
        }
        sb.AppendLine("        });");
        sb.AppendLine("        return m;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitIirTb(IirDesign d) => $$"""
        using System.Numerics;
        using SharpHDL.Core.Rtl;
        using SharpHDL.Simulation;
        using {{d.ModuleName}}SharpHdl;

        var dut = new {{d.ModuleName}}Rtl();
        var design = RtlDesign.Elaborate(dut);
        var sim = new AsyncRtlSimulator(design, compiled: true);
        sim.AddClock("sync", periodPs: 10_000);
        int[] b = [{{string.Join(", ", d.B)}}];
        int[] aFb = [{{string.Join(", ", d.AFeedback)}}];
        int fracBits = {{d.FractionalBits}};
        int order = Math.Max(b.Length, aFb.Length + 1) - 1;
        long[] state = new long[order];
        int[] samples = [16, 0, 0, 0, 0, 0, 32, -16, 8, 0, 0, 0];
        sim.AddTestbench(async ctx =>
        {
            foreach (int xv in samples)
            {
                ctx.Set(dut.InValid, 1);
                ctx.Set(dut.X, xv);
                await ctx.Tick();
                long yComb = (long)b[0] * xv + (order > 0 ? state[0] : 0);
                long yFb = fracBits > 0 ? (yComb >> fracBits) : yComb;
                var next = new long[order];
                for (int i = 0; i < order; i++)
                {
                    long v = 0;
                    if (i + 1 < b.Length) v += (long)b[i + 1] * xv;
                    if (i < aFb.Length) v -= (long)aFb[i] * yFb;
                    if (i + 1 < order) v += state[i + 1];
                    next[i] = v;
                }
                state = next;
                BigInteger got = ctx.GetSigned(dut.Y);
                if (ctx.Get(dut.OutValid) != 1 || got != yComb)
                    throw new Exception($"IIR mismatch x={xv}: got={got} exp={yComb}");
            }
        });
        sim.Run();
        Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
        """;

    // ==================== SORT ====================

    private static string EmitSortRtl(SortDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using SharpHDL.Core.Rtl;");
        sb.AppendLine();
        sb.AppendLine($"namespace {d.ModuleName}SharpHdl;");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable");
        sb.AppendLine("{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine("    public RtlSignal[] In { get; } = [");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        {SigCtor(d.Signed, d.DataWidth, $"in_{i}")},");
        sb.AppendLine("    ];");
        sb.AppendLine("    public RtlSignal[] Out { get; } = [");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        {SigCtor(d.Signed, d.DataWidth, $"out_{i}")},");
        sb.AppendLine("    ];");
        sb.AppendLine();
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform)");
        sb.AppendLine("    {");
        sb.AppendLine("        var m = new RtlModule();");
        sb.AppendLine("        Value vCur = InValid;");
        sb.AppendLine($"        Value[] cur = [{string.Join(", ", Enumerable.Range(0, d.Size).Select(i => $"In[{i}]"))}];");
        for (int s = 0; s < d.Stages.Count; s++)
        {
            sb.AppendLine($"        var next{s} = new Value[{d.Size}];");
            foreach (var cmp in d.Stages[s])
            {
                string cond = cmp.Ascending ? $"cur[{cmp.Lo}].Gt(cur[{cmp.Hi}])" : $"cur[{cmp.Lo}].Lt(cur[{cmp.Hi}])";
                sb.AppendLine($"        next{s}[{cmp.Lo}] = Value.Mux({cond}, cur[{cmp.Hi}], cur[{cmp.Lo}]);");
                sb.AppendLine($"        next{s}[{cmp.Hi}] = Value.Mux({cond}, cur[{cmp.Lo}], cur[{cmp.Hi}]);");
            }
            if (d.Pipelined)
            {
                sb.AppendLine($"        var vReg{s} = RtlSignal.Bit(\"v_{s}\");");
                sb.AppendLine($"        m.Sync.Assign(vReg{s}, vCur);");
                sb.AppendLine($"        vCur = vReg{s};");
                sb.AppendLine($"        var reg{s} = new RtlSignal[{d.Size}];");
                sb.AppendLine($"        for (int i = 0; i < {d.Size}; i++) {{ reg{s}[i] = {(d.Signed ? $"RtlSignal.SignedOf({d.DataWidth}, $\"s{s}_{{i}}\")" : $"RtlSignal.Unsigned({d.DataWidth}, $\"s{s}_{{i}}\")")}; m.Sync.Assign(reg{s}[i], next{s}[i]); }}");
                sb.AppendLine($"        cur = reg{s};");
            }
            else
            {
                sb.AppendLine($"        cur = next{s};");
            }
        }
        sb.AppendLine("        m.Comb.Assign(OutValid, vCur);");
        sb.AppendLine($"        for (int i = 0; i < {d.Size}; i++) m.Comb.Assign(Out[i], cur[i]);");
        sb.AppendLine("        return m;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitSortTb(SortDesign d)
    {
        int latency = d.Pipelined ? d.Stages.Count : 0;
        return $$"""
            using System.Numerics;
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;

            var dut = new {{d.ModuleName}}Rtl();
            var design = RtlDesign.Elaborate(dut);
            var sim = new AsyncRtlSimulator(design, compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            var rng = new Random(42);
            sim.AddTestbench(async ctx =>
            {
                for (int t = 0; t < 5; t++)
                {
                    var vec = Enumerable.Range(0, {{d.Size}}).Select(_ => {{(d.Signed ? "rng.Next(-200, 200)" : "rng.Next(0, 400)")}}).ToArray();
                    var exp = {{(d.Ascending ? "vec.OrderBy(v => v).ToArray()" : "vec.OrderByDescending(v => v).ToArray()")}};
                    ctx.Set(dut.InValid, 1);
                    for (int i = 0; i < {{d.Size}}; i++) ctx.Set(dut.In[i], vec[i]);
                    {{(latency > 0 ? $"await ctx.Tick(); ctx.Set(dut.InValid, 0); if ({latency} > 1) await ctx.Tick(\"sync\", {latency - 1});" : "await ctx.DelayPs(1_000);")}}
                    if (ctx.Get(dut.OutValid) != 1) throw new Exception("out_valid not asserted");
                    for (int i = 0; i < {{d.Size}}; i++)
                    {
                        BigInteger got = {{(d.Signed ? "ctx.GetSigned(dut.Out[i])" : "ctx.Get(dut.Out[i])")}};
                        if (got != exp[i]) throw new Exception($"Sort mismatch t={t} i={i}: got={got} exp={exp[i]}");
                    }
                }
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """;
    }

    // ==================== FFT ====================

    private static string EmitFftRtl(FftDesign d) => EmitButterflyCoreRtl(
        d.ModuleName, d.DataWidth, d.Size, d.LogN, d.TwiddleBits, d.Scaled, d.BitReversal, d.Stages, d.Twiddles, cpMap: null);

    private static string EmitFftTb(FftDesign d)
    {
        var inRe = new int[d.Size];
        var inIm = new int[d.Size];
        inRe[0] = 256;
        var (expRe, expIm) = VerilogBackend.RunFftGolden(d, inRe, inIm);
        return $$"""
            using System.Numerics;
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;

            var dut = new {{d.ModuleName}}Rtl();
            var design = RtlDesign.Elaborate(dut);
            var sim = new AsyncRtlSimulator(design, compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] inRe = [{{string.Join(", ", inRe)}}];
            int[] inIm = [{{string.Join(", ", inIm)}}];
            int[] expRe = [{{string.Join(", ", expRe)}}];
            int[] expIm = [{{string.Join(", ", expIm)}}];
            sim.AddTestbench(async ctx =>
            {
                ctx.Set(dut.Start, 1);
                for (int i = 0; i < {{d.Size}}; i++) { ctx.Set(dut.InRe[i], inRe[i]); ctx.Set(dut.InIm[i], inIm[i]); }
                await ctx.Tick();
                ctx.Set(dut.Start, 0);
                await ctx.Tick("sync", {{d.LogN}});
                if (ctx.Get(dut.Done) != 1) throw new Exception("FFT done not asserted");
                for (int i = 0; i < {{d.Size}}; i++)
                {
                    if (ctx.GetSigned(dut.OutRe[i]) != expRe[i] || ctx.GetSigned(dut.OutIm[i]) != expIm[i])
                        throw new Exception($"FFT bin {i} mismatch");
                }
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """;
    }

    // ==================== LDPC ====================

    private static string EmitLdpcRtl(LdpcDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("using SharpHDL.Core.Rtl;");
        sb.AppendLine();
        sb.AppendLine($"namespace {d.ModuleName}SharpHdl;");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable");
        sb.AppendLine("{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal Codeword {{ get; }} = RtlSignal.Unsigned({d.NumVars}, \"codeword\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal Syndrome {{ get; }} = RtlSignal.Unsigned({d.NumChecks}, \"syndrome\");");
        sb.AppendLine("    public RtlSignal ValidCodeword { get; } = RtlSignal.Bit(\"valid_codeword\");");
        sb.AppendLine();
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform)");
        sb.AppendLine("    {");
        sb.AppendLine("        var m = new RtlModule();");
        sb.AppendLine($"        var chkBits = new Value[{d.NumChecks}];");
        for (int c = 0; c < d.NumChecks; c++)
        {
            var vars = d.CheckEquations[c];
            string expr = vars.Count == 0
                ? "Const.Bit(false)"
                : string.Join(" ^ ", vars.Select(v => $"Codeword[{v}]"));
            sb.AppendLine($"        chkBits[{c}] = {expr};");
        }
        sb.AppendLine("        Value synComb = Value.Cat(chkBits);");
        sb.AppendLine("        m.Sync.Assign(OutValid, InValid);");
        sb.AppendLine("        m.Sync.Assign(Syndrome, synComb);");
        sb.AppendLine("        m.Sync.Assign(ValidCodeword, synComb.Eq(0));");
        sb.AppendLine("        return m;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static string EmitLdpcTb(LdpcDesign d) => $$"""
        using System.Numerics;
        using SharpHDL.Core.Rtl;
        using SharpHDL.Simulation;
        using {{d.ModuleName}}SharpHdl;

        var dut = new {{d.ModuleName}}Rtl();
        var design = RtlDesign.Elaborate(dut);
        var sim = new AsyncRtlSimulator(design, compiled: true);
        sim.AddClock("sync", periodPs: 10_000);
        sim.AddTestbench(async ctx =>
        {
            // All-zero codeword must always produce zero syndrome (valid_codeword == 1)
            ctx.Set(dut.InValid, 1);
            ctx.Set(dut.Codeword, 0);
            await ctx.Tick();
            if (ctx.Get(dut.OutValid) != 1 || ctx.Get(dut.Syndrome) != 0 || ctx.Get(dut.ValidCodeword) != 1)
                throw new Exception("All-zero codeword failed LDPC check");
            // Single-bit error at bit 0 must trigger non-zero syndrome
            ctx.Set(dut.Codeword, 1);
            await ctx.Tick();
            if (ctx.Get(dut.ValidCodeword) != 0)
                throw new Exception("Single-bit error was not detected by LDPC syndrome");
        });
        sim.Run();
        Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
        """;

    // ==================== OFDM ====================

    private static string EmitOfdmRtl(OfdmDesign d) => EmitButterflyCoreRtl(
        d.ModuleName, d.DataWidth, d.Size, d.LogN, d.TwiddleBits, d.Scaled, d.BitReversal, d.Stages, d.Twiddles, cpMap: d.CpMap);

    private static string EmitOfdmTb(OfdmDesign d)
    {
        var inRe = new int[d.Size];
        var inIm = new int[d.Size];
        inRe[0] = 256;
        var (ifftRe, ifftIm) = VerilogBackend.RunOfdmGolden(d, inRe, inIm);
        return $$"""
            using System.Numerics;
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;

            var dut = new {{d.ModuleName}}Rtl();
            var design = RtlDesign.Elaborate(dut);
            var sim = new AsyncRtlSimulator(design, compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] inRe = [{{string.Join(", ", inRe)}}];
            int[] inIm = [{{string.Join(", ", inIm)}}];
            int[] expRe = [{{string.Join(", ", ifftRe)}}];
            int[] expIm = [{{string.Join(", ", ifftIm)}}];
            sim.AddTestbench(async ctx =>
            {
                ctx.Set(dut.Start, 1);
                for (int i = 0; i < {{d.Size}}; i++) { ctx.Set(dut.InRe[i], inRe[i]); ctx.Set(dut.InIm[i], inIm[i]); }
                await ctx.Tick();
                ctx.Set(dut.Start, 0);
                await ctx.Tick("sync", {{d.LogN}});
                if (ctx.Get(dut.Done) != 1) throw new Exception("OFDM done not asserted");
                for (int i = 0; i < {{d.FrameLength}}; i++)
                {
                    if (ctx.GetSigned(dut.OutRe[i]) != expRe[i] || ctx.GetSigned(dut.OutIm[i]) != expIm[i])
                        throw new Exception($"OFDM sample {i} mismatch");
                }
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """;
    }

    private static string EmitButterflyCoreRtl(
        string moduleName, int dataWidth, int size, int logN, int twiddleBits, bool scaled,
        IReadOnlyList<int> bitRev, IReadOnlyList<IReadOnlyList<ButterflyIr>> stages,
        IReadOnlyList<(int Real, int Imag)> twiddles, IReadOnlyList<int>? cpMap)
    {
        int outCount = cpMap?.Count ?? size;
        int fracShift = twiddleBits - 1;
        var sb = new StringBuilder();
        sb.AppendLine("using SharpHDL.Core.Rtl;");
        sb.AppendLine();
        sb.AppendLine($"namespace {moduleName}SharpHdl;");
        sb.AppendLine();
        sb.AppendLine($"public sealed class {moduleName}Rtl : IElaboratable");
        sb.AppendLine("{");
        sb.AppendLine("    public RtlSignal Start { get; } = RtlSignal.Bit(\"start\");");
        sb.AppendLine("    public RtlSignal Done { get; } = RtlSignal.Bit(\"done\");");
        sb.AppendLine("    public RtlSignal[] InRe { get; } = [");
        for (int i = 0; i < size; i++) sb.AppendLine($"        RtlSignal.SignedOf({dataWidth}, \"in_re_{i}\"),");
        sb.AppendLine("    ];");
        sb.AppendLine("    public RtlSignal[] InIm { get; } = [");
        for (int i = 0; i < size; i++) sb.AppendLine($"        RtlSignal.SignedOf({dataWidth}, \"in_im_{i}\"),");
        sb.AppendLine("    ];");
        sb.AppendLine("    public RtlSignal[] OutRe { get; } = [");
        for (int i = 0; i < outCount; i++) sb.AppendLine($"        RtlSignal.SignedOf({dataWidth}, \"out_re_{i}\"),");
        sb.AppendLine("    ];");
        sb.AppendLine("    public RtlSignal[] OutIm { get; } = [");
        for (int i = 0; i < outCount; i++) sb.AppendLine($"        RtlSignal.SignedOf({dataWidth}, \"out_im_{i}\"),");
        sb.AppendLine("    ];");
        sb.AppendLine();
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform)");
        sb.AppendLine("    {");
        sb.AppendLine("        var m = new RtlModule();");
        sb.AppendLine($"        var dataShape = Shape.SignedOf({dataWidth});");
        sb.AppendLine($"        var bufRe = Enumerable.Range(0, {size}).Select(i => RtlSignal.SignedOf({dataWidth}, $\"buf_re_{{i}}\")).ToArray();");
        sb.AppendLine($"        var bufIm = Enumerable.Range(0, {size}).Select(i => RtlSignal.SignedOf({dataWidth}, $\"buf_im_{{i}}\")).ToArray();");
        sb.AppendLine("        var busy = RtlSignal.Bit(\"busy\");");
        sb.AppendLine("        var stage = RtlSignal.Unsigned(4, \"stage\");");
        sb.AppendLine("        m.Sync.Assign(Done, Const.Bit(false));");
        sb.AppendLine("        m.If((~busy & Start).Bool(), () =>");
        sb.AppendLine("        {");
        for (int i = 0; i < size; i++)
        {
            sb.AppendLine($"            m.Sync.Assign(bufRe[{i}], InRe[{bitRev[i]}]);");
            sb.AppendLine($"            m.Sync.Assign(bufIm[{i}], InIm[{bitRev[i]}]);");
        }
        sb.AppendLine("            m.Sync.Assign(busy, Const.Bit(true));");
        sb.AppendLine("            m.Sync.Assign(stage, Const.Unsigned(0, 4));");
        sb.AppendLine("        }).Elif(busy, () =>");
        sb.AppendLine("        {");
        sb.AppendLine("            m.Switch(stage, sw =>");
        sb.AppendLine("            {");
        for (int s = 0; s < logN; s++)
        {
            sb.AppendLine($"                sw.Case({s}, () =>");
            sb.AppendLine("                {");
            foreach (var bf in stages[s])
            {
                var (wr, wi) = twiddles[bf.TwiddleIndex];
                sb.AppendLine($"                    Value tRe_{bf.Top} = ((bufRe[{bf.Bot}] * Const.SignedOf({wr}, {twiddleBits}) - bufIm[{bf.Bot}] * Const.SignedOf({wi}, {twiddleBits})) >> {fracShift});");
                sb.AppendLine($"                    Value tIm_{bf.Top} = ((bufRe[{bf.Bot}] * Const.SignedOf({wi}, {twiddleBits}) + bufIm[{bf.Bot}] * Const.SignedOf({wr}, {twiddleBits})) >> {fracShift});");
                string sumRe = scaled ? $"((bufRe[{bf.Top}] + tRe_{bf.Top}) >> 1).Resize(dataShape)" : $"(bufRe[{bf.Top}] + tRe_{bf.Top}).Resize(dataShape)";
                string sumIm = scaled ? $"((bufIm[{bf.Top}] + tIm_{bf.Top}) >> 1).Resize(dataShape)" : $"(bufIm[{bf.Top}] + tIm_{bf.Top}).Resize(dataShape)";
                string difRe = scaled ? $"((bufRe[{bf.Top}] - tRe_{bf.Top}) >> 1).Resize(dataShape)" : $"(bufRe[{bf.Top}] - tRe_{bf.Top}).Resize(dataShape)";
                string difIm = scaled ? $"((bufIm[{bf.Top}] - tIm_{bf.Top}) >> 1).Resize(dataShape)" : $"(bufIm[{bf.Top}] - tIm_{bf.Top}).Resize(dataShape)";
                sb.AppendLine($"                    m.Sync.Assign(bufRe[{bf.Top}], {sumRe});");
                sb.AppendLine($"                    m.Sync.Assign(bufIm[{bf.Top}], {sumIm});");
                sb.AppendLine($"                    m.Sync.Assign(bufRe[{bf.Bot}], {difRe});");
                sb.AppendLine($"                    m.Sync.Assign(bufIm[{bf.Bot}], {difIm});");
            }
            if (s + 1 == logN)
            {
                sb.AppendLine("                    m.Sync.Assign(busy, Const.Bit(false));");
                sb.AppendLine("                    m.Sync.Assign(Done, Const.Bit(true));");
            }
            else
            {
                sb.AppendLine($"                    m.Sync.Assign(stage, Const.Unsigned({s + 1}, 4));");
            }
            sb.AppendLine("                });");
        }
        sb.AppendLine("            });");
        sb.AppendLine("        });");
        for (int i = 0; i < outCount; i++)
        {
            int src = cpMap is not null ? cpMap[i] : i;
            sb.AppendLine($"        m.Comb.Assign(OutRe[{i}], bufRe[{src}]);");
            sb.AppendLine($"        m.Comb.Assign(OutIm[{i}], bufIm[{src}]);");
        }
        sb.AppendLine("        return m;");
        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }
}
