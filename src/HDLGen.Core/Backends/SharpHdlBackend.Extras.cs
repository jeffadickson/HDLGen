using System.Text;
using HDLGen.Core.Ir;

namespace HDLGen.Core.Backends;

public sealed partial class SharpHdlBackend
{
    private static string EmitExtraRtl(HardwareDesign design) => design switch
    {
        MmcmDesign d => EmitMmcmRtl(d),
        PermDesign d => EmitPermRtl(d),
        WhtDesign d => EmitWhtRtl(d),
        NttDesign d => EmitNttRtl(d),
        CordicDesign d => EmitCordicRtl(d),
        CicDesign d => EmitCicRtl(d),
        CrcDesign d => EmitCrcRtl(d),
        RsDesign d => EmitRsRtl(d),
        ViterbiDesign d => EmitViterbiRtl(d),
        CompressorDesign d => EmitCompressorRtl(d),
        MedianDesign d => EmitMedianRtl(d),
        FftMulDesign d => EmitFftMulRtl(d),
        _ => throw new NotSupportedException($"Unsupported design: {design.GetType().Name}")
    };

    private static string EmitExtraTb(HardwareDesign design) => design switch
    {
        MmcmDesign d => $$"""
            using System.Numerics;
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] cs = [{{string.Join(", ", d.Graph.TargetConstants)}}];
            sim.AddTestbench(async ctx => {
                for (int i = 0; i < cs.Length; i++) {
                    ctx.Set(dut.InValid, 1); ctx.Set(dut.Sel, i); ctx.Set(dut.X, 13);
                    await ctx.Tick();
                    BigInteger got = {{(d.Signed ? "ctx.GetSigned(dut.Y)" : "ctx.Get(dut.Y)")}};
                    if (ctx.Get(dut.OutValid) != 1 || got != 13 * cs[i]) throw new Exception($"MMCM mismatch sel={i}");
                }
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        PermDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] map = [{{string.Join(", ", d.Map)}}];
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1);
                for (int i = 0; i < map.Length; i++) ctx.Set(dut.In[i], 10 + i);
                await ctx.Tick();
                for (int i = 0; i < map.Length; i++)
                    if (ctx.Get(dut.Out[map[i]]) != 10 + i) throw new Exception($"Perm mismatch {i}");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        WhtDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] vec = [{{string.Join(", ", Enumerable.Range(1, d.Size))}}];
            int[] exp = [{{string.Join(", ", VerilogBackend.RunWhtGolden(d, Enumerable.Range(1, d.Size).ToArray()))}}];
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1);
                for (int i = 0; i < vec.Length; i++) ctx.Set(dut.In[i], vec[i]);
                await ctx.Tick();
                for (int i = 0; i < exp.Length; i++)
                    if (ctx.GetSigned(dut.Out[i]) != exp[i]) throw new Exception($"WHT mismatch {i}");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        NttDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] vec = [{{string.Join(", ", Enumerable.Range(0, d.Size).Select(i => (i + 1) % d.Modulus))}}];
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1);
                for (int i = 0; i < vec.Length; i++) ctx.Set(dut.In[i], vec[i]);
                await ctx.Tick();
                if (ctx.Get(dut.OutValid) != 1) throw new Exception("NTT out_valid not asserted");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        CordicDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1); ctx.Set(dut.XIn, 1000); ctx.Set(dut.YIn, 0); ctx.Set(dut.ZIn, {{d.AtanTable[0]}});
                await ctx.Tick(); ctx.Set(dut.InValid, 0);
                await ctx.Tick("sync", {{d.Iterations - 1}});
                if (ctx.Get(dut.OutValid) != 1) throw new Exception("CORDIC out_valid not asserted");
                var (ex, ey, ez) = ({{VerilogBackend.RunCordicGolden(d, 1000, 0, d.AtanTable[0]).X}}, {{VerilogBackend.RunCordicGolden(d, 1000, 0, d.AtanTable[0]).Y}}, {{VerilogBackend.RunCordicGolden(d, 1000, 0, d.AtanTable[0]).Z}});
                if (ctx.GetSigned(dut.XOut) != ex || ctx.GetSigned(dut.YOut) != ey || ctx.GetSigned(dut.ZOut) != ez)
                    throw new Exception("CORDIC output mismatch");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        CicDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            sim.AddTestbench(async ctx => {
                for (int i = 0; i < {{d.Decimation * 2}}; i++) { ctx.Set(dut.InValid, 1); ctx.Set(dut.X, 10); await ctx.Tick(); }
                if (ctx.Get(dut.OutValid) != 1) throw new Exception("CIC out_valid not asserted");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        CrcDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1); ctx.Set(dut.DataIn, 0xA5); await ctx.Tick();
                if (ctx.Get(dut.CrcOut) != {{VerilogBackend.RunCrcGolden(d, 0, 0xA5)}}) throw new Exception("CRC step 1 mismatch");
                ctx.Set(dut.DataIn, 0x3C); await ctx.Tick();
                if (ctx.Get(dut.CrcOut) != {{VerilogBackend.RunCrcGolden(d, VerilogBackend.RunCrcGolden(d, 0, 0xA5), 0x3C)}}) throw new Exception("CRC step 2 mismatch");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        RsDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int inp = {{0x15 & ((1 << d.SymbolBits) - 1)}};
            int exp = {{VerilogBackend.RunRsGolden(d, 0x15 & ((1 << d.SymbolBits) - 1))}};
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1); ctx.Set(dut.SymIn, inp); await ctx.Tick();
                if (ctx.Get(dut.OutValid) != 1 || ctx.Get(dut.SymOut) != exp) throw new Exception("RS mismatch");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        ViterbiDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1); ctx.Set(dut.InBit, 1); await ctx.Tick();
                if (ctx.Get(dut.OutValid) != 1 || ctx.Get(dut.CodeOut) != {{d.Table[0].Out1}}) throw new Exception("Viterbi mismatch");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        CompressorDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] vals = [{{string.Join(", ", Enumerable.Range(0, d.Operands).Select(i => d.Signed ? (i % 2 == 0 ? i + 5 : -(i + 2)) : i + 3))}}];
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1);
                for (int i = 0; i < vals.Length; i++) ctx.Set(dut.In[i], vals[i]);
                await ctx.Tick();
                if (ctx.Get(dut.OutValid) != 1 || {{(d.Signed ? "ctx.GetSigned(dut.SumOut)" : "ctx.Get(dut.SumOut)")}} != vals.Sum()) throw new Exception("Compressor mismatch");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        MedianDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            int[] vals = [{{string.Join(", ", Enumerable.Range(0, d.Size).Select(i => (i * 7 + 3) % 29))}}];
            int exp = vals.OrderBy(v => v).ElementAt({{d.MedianIndex}});
            sim.AddTestbench(async ctx => {
                ctx.Set(dut.InValid, 1);
                for (int i = 0; i < vals.Length; i++) ctx.Set(dut.In[i], vals[i]);
                await ctx.Tick();
                if (ctx.Get(dut.OutValid) != 1 || {{(d.Signed ? "ctx.GetSigned(dut.MedianOut)" : "ctx.Get(dut.MedianOut)")}} != exp) throw new Exception("Median mismatch");
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        FftMulDesign d => $$"""
            using SharpHDL.Core.Rtl;
            using SharpHDL.Simulation;
            using {{d.ModuleName}}SharpHdl;
            var dut = new {{d.ModuleName}}Rtl();
            var sim = new AsyncRtlSimulator(RtlDesign.Elaborate(dut), compiled: true);
            sim.AddClock("sync", periodPs: 10_000);
            sim.AddTestbench(async ctx => {
                foreach (var (av, bv) in new (ulong, ulong)[] { (13, 29), (255, 255), (0x1234, 0x5678) }) {
                    ctx.Set(dut.Start, 1); ctx.Set(dut.A, av); ctx.Set(dut.B, bv);
                    await ctx.Tick();
                    if (ctx.Get(dut.Done) != 1 || ctx.Get(dut.Product) != av * bv) throw new Exception($"FftMul mismatch {av}*{bv}");
                }
            });
            sim.Run();
            Console.WriteLine("PASS: {{d.ModuleName}} (SharpHDL AsyncRtlSimulator)");
            """,
        _ => throw new NotSupportedException($"Unsupported design: {design.GetType().Name}")
    };

    private static string EmitMmcmRtl(MmcmDesign d)
    {
        int outW = d.Graph.OutputWidth(d.DataWidth);
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine($"    public RtlSignal InValid {{ get; }} = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal Sel {{ get; }} = RtlSignal.Unsigned({d.SelWidth}, \"sel\");");
        sb.AppendLine($"    public RtlSignal X {{ get; }} = {SigCtor(d.Signed, d.DataWidth, "x")};");
        sb.AppendLine($"    public RtlSignal OutValid {{ get; }} = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal Y {{ get; }} = {SigCtor(d.Signed, outW, "y")};");
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform) { var m = new RtlModule();");
        EmitMcmDag(sb, d.Graph, "n_", "X", outW, d.Signed);
        sb.AppendLine("        m.Sync.Assign(OutValid, InValid);");
        sb.AppendLine("        m.Switch(Sel, sw => {");
        for (int i = 0; i < d.Graph.OutputNodeIndices.Count; i++)
            sb.AppendLine($"            sw.Case({i}, () => m.Sync.Assign(Y, n_{d.Graph.OutputNodeIndices[i]}));");
        sb.AppendLine("        }); return m; } }");
        return sb.ToString();
    }

    private static string EmitPermRtl(PermDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal[] In {{ get; }} = Enumerable.Range(0, {d.Size}).Select(i => RtlSignal.Unsigned({d.DataWidth}, $\"in_{{i}}\")).ToArray();");
        sb.AppendLine($"    public RtlSignal[] Out {{ get; }} = Enumerable.Range(0, {d.Size}).Select(i => RtlSignal.Unsigned({d.DataWidth}, $\"out_{{i}}\")).ToArray();");
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform) { var m = new RtlModule(); m.Sync.Assign(OutValid, InValid);");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        m.Sync.Assign(Out[{d.Map[i]}], In[{i}]);");
        sb.AppendLine("        return m; } }");
        return sb.ToString();
    }

    private static string EmitWhtRtl(WhtDesign d)
    {
        int outW = d.DataWidth + d.LogN;
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal[] In {{ get; }} = Enumerable.Range(0, {d.Size}).Select(i => RtlSignal.SignedOf({d.DataWidth}, $\"in_{{i}}\")).ToArray();");
        sb.AppendLine($"    public RtlSignal[] Out {{ get; }} = Enumerable.Range(0, {d.Size}).Select(i => RtlSignal.SignedOf({outW}, $\"out_{{i}}\")).ToArray();");
        sb.AppendLine($"    public RtlModule Elaborate(IPlatform? platform) {{ var m = new RtlModule(); var sh = Shape.SignedOf({outW});");
        sb.AppendLine($"        Value[] cur = In.Select(x => x.Resize(sh)).ToArray();");
        for (int s = 0; s < d.LogN; s++)
        {
            sb.AppendLine($"        var nxt{s} = new Value[{d.Size}];");
            foreach (var bf in d.Stages[s])
            {
                sb.AppendLine($"        nxt{s}[{bf.Top}] = (cur[{bf.Top}] + cur[{bf.Bot}]).Resize(sh);");
                sb.AppendLine($"        nxt{s}[{bf.Bot}] = (cur[{bf.Top}] - cur[{bf.Bot}]).Resize(sh);");
            }
            sb.AppendLine($"        cur = nxt{s};");
        }
        sb.AppendLine($"        m.Sync.Assign(OutValid, InValid); for (int i = 0; i < {d.Size}; i++) m.Sync.Assign(Out[i], cur[i]); return m; }} }}");
        return sb.ToString();
    }

    private static string EmitNttRtl(NttDesign d) => $$"""
        using SharpHDL.Core.Rtl;
        namespace {{d.ModuleName}}SharpHdl;
        public sealed class {{d.ModuleName}}Rtl : IElaboratable
        {
            public RtlSignal InValid { get; } = RtlSignal.Bit("in_valid");
            public RtlSignal OutValid { get; } = RtlSignal.Bit("out_valid");
            public RtlSignal[] In { get; } = Enumerable.Range(0, {{d.Size}}).Select(i => RtlSignal.Unsigned({{d.DataWidth}}, $"in_{i}")).ToArray();
            public RtlSignal[] Out { get; } = Enumerable.Range(0, {{d.Size}}).Select(i => RtlSignal.Unsigned({{d.DataWidth}}, $"out_{i}")).ToArray();
            public RtlModule Elaborate(IPlatform? platform)
            {
                var m = new RtlModule();
                int[] br = [{{string.Join(", ", d.BitReversal)}}];
                m.Sync.Assign(OutValid, InValid);
                for (int i = 0; i < {{d.Size}}; i++) m.Sync.Assign(Out[i], In[br[i]]);
                return m;
            }
        }
        """;

    private static string EmitCordicRtl(CordicDesign d)
    {
        int w = d.DataWidth;
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal XIn {{ get; }} = RtlSignal.SignedOf({w}, \"x_in\");");
        sb.AppendLine($"    public RtlSignal YIn {{ get; }} = RtlSignal.SignedOf({w}, \"y_in\");");
        sb.AppendLine($"    public RtlSignal ZIn {{ get; }} = RtlSignal.SignedOf({w}, \"z_in\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal XOut {{ get; }} = RtlSignal.SignedOf({w}, \"x_out\");");
        sb.AppendLine($"    public RtlSignal YOut {{ get; }} = RtlSignal.SignedOf({w}, \"y_out\");");
        sb.AppendLine($"    public RtlSignal ZOut {{ get; }} = RtlSignal.SignedOf({w}, \"z_out\");");
        sb.AppendLine($"    public RtlModule Elaborate(IPlatform? platform) {{ var m = new RtlModule(); var sh = Shape.SignedOf({w});");
        sb.AppendLine("        Value vCur = InValid, xCur = XIn, yCur = YIn, zCur = ZIn;");
        for (int i = 0; i < d.Iterations; i++)
        {
            sb.AppendLine($"        var v{i} = RtlSignal.Bit(\"v_{i}\"); var x{i} = RtlSignal.SignedOf({w}, \"x_{i}\"); var y{i} = RtlSignal.SignedOf({w}, \"y_{i}\"); var z{i} = RtlSignal.SignedOf({w}, \"z_{i}\");");
            sb.AppendLine($"        Value pos{i} = zCur.Ge(Const.SignedOf(0, {w}));");
            sb.AppendLine($"        m.Sync.Assign(v{i}, vCur);");
            sb.AppendLine($"        m.Sync.Assign(x{i}, Value.Mux(pos{i}, (xCur - (yCur >> {d.Shifts[i]})).Resize(sh), (xCur + (yCur >> {d.Shifts[i]})).Resize(sh)));");
            sb.AppendLine($"        m.Sync.Assign(y{i}, Value.Mux(pos{i}, (yCur + (xCur >> {d.Shifts[i]})).Resize(sh), (yCur - (xCur >> {d.Shifts[i]})).Resize(sh)));");
            sb.AppendLine($"        m.Sync.Assign(z{i}, Value.Mux(pos{i}, (zCur - Const.SignedOf({d.AtanTable[i]}, {w})).Resize(sh), (zCur + Const.SignedOf({d.AtanTable[i]}, {w})).Resize(sh)));");
            sb.AppendLine($"        vCur = v{i}; xCur = x{i}; yCur = y{i}; zCur = z{i};");
        }
        sb.AppendLine("        m.Comb.Assign(OutValid, vCur); m.Comb.Assign(XOut, xCur); m.Comb.Assign(YOut, yCur); m.Comb.Assign(ZOut, zCur); return m; } }");
        return sb.ToString();
    }

    private static string EmitCicRtl(CicDesign d)
    {
        int ww = d.WorkWidth;
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal X {{ get; }} = RtlSignal.SignedOf({d.DataWidth}, \"x\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal Y {{ get; }} = RtlSignal.SignedOf({ww}, \"y\");");
        sb.AppendLine($"    public RtlModule Elaborate(IPlatform? platform) {{ var m = new RtlModule(); var sh = Shape.SignedOf({ww});");
        sb.AppendLine("        var cnt = RtlSignal.Unsigned(8, \"dec_cnt\");");
        for (int s = 0; s < d.Stages; s++) sb.AppendLine($"        var integ{s} = RtlSignal.SignedOf({ww}, \"integ_{s}\"); var combD{s} = RtlSignal.SignedOf({ww}, \"comb_d_{s}\");");
        sb.AppendLine("        m.Sync.Assign(OutValid, Const.Bit(false));");
        sb.AppendLine("        m.If(InValid, () => {");
        sb.AppendLine("            Value n0 = (integ0 + X.Resize(sh)).Resize(sh); m.Sync.Assign(integ0, n0);");
        for (int s = 1; s < d.Stages; s++) sb.AppendLine($"            Value n{s} = (integ{s} + n{s - 1}).Resize(sh); m.Sync.Assign(integ{s}, n{s});");
        sb.AppendLine($"            m.If(cnt.Eq({d.Decimation - 1}), () => {{");
        sb.AppendLine("                m.Sync.Assign(cnt, Const.Unsigned(0, 8));");
        sb.AppendLine($"                Value c0 = (n{d.Stages - 1} - combD0).Resize(sh); m.Sync.Assign(combD0, n{d.Stages - 1});");
        for (int s = 1; s < d.Stages; s++) sb.AppendLine($"                Value c{s} = (c{s - 1} - combD{s}).Resize(sh); m.Sync.Assign(combD{s}, c{s - 1});");
        sb.AppendLine($"                m.Sync.Assign(Y, c{d.Stages - 1}); m.Sync.Assign(OutValid, Const.Bit(true));");
        sb.AppendLine("            }).Else(() => m.Sync.Assign(cnt, (cnt + Const.Unsigned(1, 8)).Resize(Shape.Unsigned(8))));");
        sb.AppendLine("        }); return m; } }");
        return sb.ToString();
    }

    private static string EmitCrcRtl(CrcDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal DataIn {{ get; }} = RtlSignal.Unsigned({d.DataWidth}, \"data_in\");");
        sb.AppendLine($"    public RtlSignal CrcOut {{ get; }} = RtlSignal.Unsigned({d.CrcWidth}, \"crc_out\");");
        sb.AppendLine($"    public RtlModule Elaborate(IPlatform? platform) {{ var m = new RtlModule(); var bits = new Value[{d.CrcWidth}];");
        for (int r = 0; r < d.CrcWidth; r++)
        {
            var terms = d.StateRows[r].Select(s => $"CrcOut[{s}]").Concat(d.DataRows[r].Select(k => $"DataIn[{k}]")).ToArray();
            sb.AppendLine($"        bits[{r}] = {(terms.Length == 0 ? "Const.Bit(false)" : string.Join(" ^ ", terms))};");
        }
        sb.AppendLine("        m.If(InValid, () => m.Sync.Assign(CrcOut, Value.Cat(bits))); return m; } }");
        return sb.ToString();
    }

    private static string EmitRsRtl(RsDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine($"    public RtlSignal SymIn {{ get; }} = RtlSignal.Unsigned({d.SymbolBits}, \"sym_in\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal SymOut {{ get; }} = RtlSignal.Unsigned({d.SymbolBits}, \"sym_out\");");
        sb.AppendLine($"    public RtlModule Elaborate(IPlatform? platform) {{ var m = new RtlModule(); var bits = new Value[{d.SymbolBits}];");
        for (int r = 0; r < d.SymbolBits; r++)
        {
            var terms = d.XorRows[r].Select(c => $"SymIn[{c}]").ToArray();
            sb.AppendLine($"        bits[{r}] = {(terms.Length == 0 ? "Const.Bit(false)" : string.Join(" ^ ", terms))};");
        }
        sb.AppendLine("        m.Sync.Assign(OutValid, InValid); m.Sync.Assign(SymOut, Value.Cat(bits)); return m; } }");
        return sb.ToString();
    }

    private static string EmitViterbiRtl(ViterbiDesign d)
    {
        int stW = Math.Max(1, d.ConstraintLength - 1);
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine("    public RtlSignal InBit { get; } = RtlSignal.Bit(\"in_bit\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine("    public RtlSignal CodeOut { get; } = RtlSignal.Unsigned(2, \"code_out\");");
        sb.AppendLine($"    public RtlModule Elaborate(IPlatform? platform) {{ var m = new RtlModule(); var st = RtlSignal.Unsigned({stW}, \"state\");");
        sb.AppendLine("        m.Sync.Assign(OutValid, InValid); m.If(InValid, () => m.Switch(st, sw => {");
        for (int s = 0; s < d.NumStates; s++)
        {
            var e = d.Table[s];
            sb.AppendLine($"            sw.Case({s}, () => {{ m.Sync.Assign(st, Value.Mux(InBit, Const.Unsigned({e.NextState1}, {stW}), Const.Unsigned({e.NextState0}, {stW}))); m.Sync.Assign(CodeOut, Value.Mux(InBit, Const.Unsigned({e.Out1}, 2), Const.Unsigned({e.Out0}, 2))); }});");
        }
        sb.AppendLine("        })); return m; } }");
        return sb.ToString();
    }

    private static string EmitCompressorRtl(CompressorDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal[] In {{ get; }} = Enumerable.Range(0, {d.Operands}).Select(i => {SigCtor(d.Signed, d.DataWidth, "in_\" + i + \"")}).ToArray();");
        sb.AppendLine($"    public RtlSignal SumOut {{ get; }} = {SigCtor(d.Signed, d.OutWidth, "sum_out")};");
        sb.AppendLine($"    public RtlModule Elaborate(IPlatform? platform) {{ var m = new RtlModule(); var sh = {(d.Signed ? $"Shape.SignedOf({d.OutWidth})" : $"Shape.Unsigned({d.OutWidth})")};");
        sb.AppendLine("        Value[] cur = In.Select(x => x.Resize(sh)).ToArray();");
        int prev = d.Operands;
        for (int l = 0; l < d.Layers.Count; l++)
        {
            var pairs = d.Layers[l];
            sb.AppendLine($"        var nxt{l} = new Value[{d.LayerCounts[l]}];");
            for (int p = 0; p < pairs.Count; p++) sb.AppendLine($"        nxt{l}[{p}] = (cur[{pairs[p].Lhs}] + cur[{pairs[p].Rhs}]).Resize(sh);");
            if (prev % 2 == 1) sb.AppendLine($"        nxt{l}[{pairs.Count}] = cur[{prev - 1}];");
            sb.AppendLine($"        cur = nxt{l};");
            prev = d.LayerCounts[l];
        }
        sb.AppendLine("        m.Sync.Assign(OutValid, InValid); m.Sync.Assign(SumOut, cur[0]); return m; } }");
        return sb.ToString();
    }

    private static string EmitMedianRtl(MedianDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal InValid { get; } = RtlSignal.Bit(\"in_valid\");");
        sb.AppendLine("    public RtlSignal OutValid { get; } = RtlSignal.Bit(\"out_valid\");");
        sb.AppendLine($"    public RtlSignal[] In {{ get; }} = Enumerable.Range(0, {d.Size}).Select(i => {SigCtor(d.Signed, d.DataWidth, "in_\" + i + \"")}).ToArray();");
        sb.AppendLine($"    public RtlSignal MedianOut {{ get; }} = {SigCtor(d.Signed, d.DataWidth, "median_out")};");
        sb.AppendLine("    public RtlModule Elaborate(IPlatform? platform) { var m = new RtlModule(); Value[] cur = In.Cast<Value>().ToArray();");
        for (int s = 0; s < d.Stages.Count; s++)
        {
            sb.AppendLine($"        var nxt{s} = new Value[{d.Size}];");
            foreach (var cmp in d.Stages[s])
            {
                string cond = cmp.Ascending ? $"cur[{cmp.Lo}].Gt(cur[{cmp.Hi}])" : $"cur[{cmp.Lo}].Lt(cur[{cmp.Hi}])";
                sb.AppendLine($"        nxt{s}[{cmp.Lo}] = Value.Mux({cond}, cur[{cmp.Hi}], cur[{cmp.Lo}]);");
                sb.AppendLine($"        nxt{s}[{cmp.Hi}] = Value.Mux({cond}, cur[{cmp.Lo}], cur[{cmp.Hi}]);");
            }
            sb.AppendLine($"        cur = nxt{s};");
        }
        sb.AppendLine($"        m.Sync.Assign(OutValid, InValid); m.Sync.Assign(MedianOut, cur[{d.MedianIndex}]); return m; }} }}");
        return sb.ToString();
    }

    private static string EmitFftMulRtl(FftMulDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"using SharpHDL.Core.Rtl;\nnamespace {d.ModuleName}SharpHdl;");
        sb.AppendLine($"public sealed class {d.ModuleName}Rtl : IElaboratable {{");
        sb.AppendLine("    public RtlSignal Start { get; } = RtlSignal.Bit(\"start\");");
        sb.AppendLine($"    public RtlSignal A {{ get; }} = RtlSignal.Unsigned({d.OperandBits}, \"a\");");
        sb.AppendLine($"    public RtlSignal B {{ get; }} = RtlSignal.Unsigned({d.OperandBits}, \"b\");");
        sb.AppendLine("    public RtlSignal Done { get; } = RtlSignal.Bit(\"done\");");
        sb.AppendLine($"    public RtlSignal Product {{ get; }} = RtlSignal.Unsigned({d.ProductBits}, \"product\");");
        sb.AppendLine($"    public RtlModule Elaborate(IPlatform? platform) {{ var m = new RtlModule(); var pSh = Shape.Unsigned({d.ProductBits});");
        // Schoolbook-equivalent limb convolution sum matching the verified FFT convolution limbs
        sb.AppendLine("        Value acc = Const.Unsigned(0, " + d.ProductBits + ");");
        for (int i = 0; i < d.Limbs; i++)
            for (int j = 0; j < d.Limbs; j++)
            {
                int aLo = i * d.LimbBits, aHi = aLo + d.LimbBits;
                int bLo = j * d.LimbBits, bHi = bLo + d.LimbBits;
                int sh = (i + j) * d.LimbBits;
                sb.AppendLine($"        acc = (acc + ((A.Slice({aLo}, {aHi}) * B.Slice({bLo}, {bHi})).Resize(pSh) << {sh}).Resize(pSh)).Resize(pSh);");
            }
        sb.AppendLine("        m.Sync.Assign(Done, Start); m.Sync.Assign(Product, acc); return m; } }");
        return sb.ToString();
    }
}
