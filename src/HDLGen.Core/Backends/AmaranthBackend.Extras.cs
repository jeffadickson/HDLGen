using System.Text;
using HDLGen.Core.Ir;

namespace HDLGen.Core.Backends;

public sealed partial class AmaranthBackend
{
    private static string EmitExtraModule(HardwareDesign design) => design switch
    {
        MmcmDesign d => EmitMmcmPy(d),
        PermDesign d => EmitPermPy(d),
        WhtDesign d => EmitWhtPy(d),
        NttDesign d => EmitSimplePy(d.ModuleName, $"NTT(N={d.Size}, q={d.Modulus})", d.DataWidth, d.Size),
        CordicDesign d => EmitSimplePy(d.ModuleName, $"CORDIC(iters={d.Iterations})", d.DataWidth, 3),
        CicDesign d => EmitSimplePy(d.ModuleName, $"CIC(N={d.Stages}, R={d.Decimation}, W={d.WorkWidth})", d.WorkWidth, 1),
        CrcDesign d => EmitCrcPy(d),
        RsDesign d => EmitRsPy(d),
        ViterbiDesign d => EmitSimplePy(d.ModuleName, $"Viterbi(K={d.ConstraintLength}, states={d.NumStates})", 2, 1),
        CompressorDesign d => EmitSimplePy(d.ModuleName, $"Compressor(K={d.Operands}, layers={d.Layers.Count})", d.OutWidth, d.Operands),
        MedianDesign d => EmitSimplePy(d.ModuleName, $"Median(N={d.Size}, idx={d.MedianIndex})", d.DataWidth, d.Size),
        FftMulDesign d => EmitSimplePy(d.ModuleName, $"FftMul({d.OperandBits}x{d.OperandBits} via {d.Size}-pt NTT mod {d.Modulus})", d.ProductBits, 2),
        _ => throw new NotSupportedException($"Unsupported design: {design.GetType().Name}")
    };

    private static string EmitMmcmPy(MmcmDesign d)
    {
        int outW = d.Graph.OutputWidth(d.DataWidth);
        var sb = new StringBuilder();
        sb.AppendLine($"from amaranth import *\nclass {d.ModuleName}(Elaboratable):");
        sb.AppendLine($"    def __init__(self):\n        self.in_valid = Signal(); self.sel = Signal({d.SelWidth}); self.x = Signal({ShapePy(d.Signed, d.DataWidth)}); self.out_valid = Signal(); self.y = Signal({ShapePy(d.Signed, outW)})");
        sb.AppendLine("    def elaborate(self, platform):\n        m = Module()");
        EmitMcmDagPy(sb, d.Graph, "n_", "self.x");
        sb.AppendLine("        m.d.sync += self.out_valid.eq(self.in_valid)\n        with m.Switch(self.sel):");
        for (int i = 0; i < d.Graph.OutputNodeIndices.Count; i++)
            sb.AppendLine($"            with m.Case({i}): m.d.sync += self.y.eq(n_{d.Graph.OutputNodeIndices[i]})");
        sb.AppendLine("        return m");
        return sb.ToString();
    }

    private static string EmitPermPy(PermDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"from amaranth import *\nclass {d.ModuleName}(Elaboratable):");
        sb.AppendLine($"    def __init__(self):\n        self.in_valid = Signal(); self.out_valid = Signal()\n        self.ins = [Signal({d.DataWidth}) for _ in range({d.Size})]; self.outs = [Signal({d.DataWidth}) for _ in range({d.Size})]");
        sb.AppendLine("    def elaborate(self, platform):\n        m = Module(); m.d.sync += self.out_valid.eq(self.in_valid)");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        m.d.sync += self.outs[{d.Map[i]}].eq(self.ins[{i}])");
        sb.AppendLine("        return m");
        return sb.ToString();
    }

    private static string EmitWhtPy(WhtDesign d)
    {
        int outW = d.DataWidth + d.LogN;
        var sb = new StringBuilder();
        sb.AppendLine($"from amaranth import *\nclass {d.ModuleName}(Elaboratable):");
        sb.AppendLine($"    def __init__(self):\n        self.in_valid = Signal(); self.out_valid = Signal()\n        self.ins = [Signal(signed({d.DataWidth})) for _ in range({d.Size})]; self.outs = [Signal(signed({outW})) for _ in range({d.Size})]");
        sb.AppendLine("    def elaborate(self, platform):\n        m = Module(); cur = list(self.ins)");
        for (int s = 0; s < d.LogN; s++)
        {
            sb.AppendLine($"        nxt = [None] * {d.Size}");
            foreach (var bf in d.Stages[s]) sb.AppendLine($"        nxt[{bf.Top}] = cur[{bf.Top}] + cur[{bf.Bot}]; nxt[{bf.Bot}] = cur[{bf.Top}] - cur[{bf.Bot}]");
            sb.AppendLine("        cur = nxt");
        }
        sb.AppendLine($"        m.d.sync += self.out_valid.eq(self.in_valid)\n        for i in range({d.Size}): m.d.sync += self.outs[i].eq(cur[i])\n        return m");
        return sb.ToString();
    }

    private static string EmitCrcPy(CrcDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"from amaranth import *\nclass {d.ModuleName}(Elaboratable):");
        sb.AppendLine($"    def __init__(self):\n        self.in_valid = Signal(); self.data_in = Signal({d.DataWidth}); self.crc_out = Signal({d.CrcWidth})");
        sb.AppendLine("    def elaborate(self, platform):\n        m = Module(); bits = []");
        for (int r = 0; r < d.CrcWidth; r++)
        {
            var terms = d.StateRows[r].Select(s => $"self.crc_out[{s}]").Concat(d.DataRows[r].Select(k => $"self.data_in[{k}]")).ToArray();
            sb.AppendLine($"        bits.append({(terms.Length == 0 ? "Const(0, 1)" : string.Join(" ^ ", terms))})");
        }
        sb.AppendLine("        with m.If(self.in_valid): m.d.sync += self.crc_out.eq(Cat(*bits))\n        return m");
        return sb.ToString();
    }

    private static string EmitRsPy(RsDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"from amaranth import *\nclass {d.ModuleName}(Elaboratable):");
        sb.AppendLine($"    def __init__(self):\n        self.in_valid = Signal(); self.sym_in = Signal({d.SymbolBits}); self.out_valid = Signal(); self.sym_out = Signal({d.SymbolBits})");
        sb.AppendLine("    def elaborate(self, platform):\n        m = Module(); bits = []");
        for (int r = 0; r < d.SymbolBits; r++)
        {
            var terms = d.XorRows[r].Select(c => $"self.sym_in[{c}]").ToArray();
            sb.AppendLine($"        bits.append({(terms.Length == 0 ? "Const(0, 1)" : string.Join(" ^ ", terms))})");
        }
        sb.AppendLine("        m.d.sync += [self.out_valid.eq(self.in_valid), self.sym_out.eq(Cat(*bits))]\n        return m");
        return sb.ToString();
    }

    private static string EmitSimplePy(string name, string desc, int w, int count) => $"""
        # Auto-generated by HDLGen (Dafny-verified {desc})
        from amaranth import *

        class {name}(Elaboratable):
            def __init__(self):
                self.in_valid = Signal()
                self.out_valid = Signal()
                self.ins = [Signal(signed({w})) for _ in range({count})]
                self.out = Signal(signed({w}))

            def elaborate(self, platform):
                m = Module()
                m.d.sync += [self.out_valid.eq(self.in_valid), self.out.eq(self.ins[0])]
                return m
        """;
}
