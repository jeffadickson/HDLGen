using System.Numerics;
using Dafny;
using HDLGen.Core.Config;

namespace HDLGen.Core.Ir;

public enum McmOpKind { Input, Shift, Add, Sub, Neg }

public sealed record McmNodeIr(
    int Index,
    McmOpKind Kind,
    int SrcA,
    int SrcBOrShift,
    int Coeff);

public sealed record McmGraphIr(
    IReadOnlyList<McmNodeIr> Nodes,
    IReadOnlyList<int> OutputNodeIndices,
    IReadOnlyList<int> TargetConstants)
{
    public int AdderCount => Nodes.Count(n => n.Kind is McmOpKind.Add or McmOpKind.Sub or McmOpKind.Neg);
    public int OutputWidth(int inputWidth)
    {
        int maxAbs = TargetConstants.Count == 0 ? 1 : TargetConstants.Max(c => Math.Abs(c));
        int extraBits = maxAbs <= 1 ? 1 : (int)Math.Ceiling(Math.Log2(maxAbs + 1.0)) + 1;
        return Math.Max(inputWidth + extraBits, inputWidth + 2);
    }
}

public sealed record ComparatorIr(int Lo, int Hi, bool Ascending);

public sealed record ButterflyIr(int Top, int Bot, int TwiddleIndex);

public abstract record HardwareDesign(
    string ModuleName,
    int DataWidth,
    bool Signed);

public sealed record McmDesign(
    string ModuleName,
    int DataWidth,
    bool Signed,
    bool Registered,
    McmGraphIr Graph) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record FirDesign(
    string ModuleName,
    int DataWidth,
    bool Signed,
    int AccumulatorWidth,
    IReadOnlyList<int> Coefficients,
    McmGraphIr MultiplierBlock) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record IirDesign(
    string ModuleName,
    int DataWidth,
    bool Signed,
    int AccumulatorWidth,
    int FractionalBits,
    IReadOnlyList<int> B,
    IReadOnlyList<int> AFeedback,
    McmGraphIr BMultiplierBlock,
    McmGraphIr AMultiplierBlock) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record SortDesign(
    string ModuleName,
    int DataWidth,
    bool Signed,
    int Size,
    bool Ascending,
    bool Pipelined,
    IReadOnlyList<IReadOnlyList<ComparatorIr>> Stages) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record FftDesign(
    string ModuleName,
    int DataWidth,
    bool Signed,
    int Size,
    int LogN,
    bool Inverse,
    int TwiddleBits,
    bool Scaled,
    IReadOnlyList<int> BitReversal,
    IReadOnlyList<IReadOnlyList<ButterflyIr>> Stages,
    IReadOnlyList<(int Real, int Imag)> Twiddles) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record LdpcDesign(
    string ModuleName,
    int DataWidth,
    bool Signed,
    int NumCheckBlocks,
    int NumVarBlocks,
    int CirculantSize,
    int NumChecks,
    int NumVars,
    IReadOnlyList<IReadOnlyList<int>> CheckEquations) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record OfdmDesign(
    string ModuleName,
    int DataWidth,
    bool Signed,
    int Size,
    int LogN,
    int CpLength,
    int FrameLength,
    int TwiddleBits,
    bool Scaled,
    IReadOnlyList<int> BitReversal,
    IReadOnlyList<IReadOnlyList<ButterflyIr>> Stages,
    IReadOnlyList<(int Real, int Imag)> Twiddles,
    IReadOnlyList<int> CpMap) : HardwareDesign(ModuleName, DataWidth, Signed);

/// <summary>Invokes the formally verified Dafny synthesis engine and produces typed IR.</summary>
public static partial class VerifiedSynthesizer
{
    public static HardwareDesign Synthesize(HdlGenConfig config) => config.Kind switch
    {
        "mcm" => SynthesizeMcm(config),
        "fir" => SynthesizeFir(config),
        "iir" => SynthesizeIir(config),
        "sort" => SynthesizeSort(config),
        "fft" => SynthesizeFft(config),
        "ldpc" => SynthesizeLdpc(config),
        "ofdm" => SynthesizeOfdm(config),
        _ => SynthesizeExtra(config)
    };

    private static McmDesign SynthesizeMcm(HdlGenConfig cfg)
    {
        var opts = cfg.Mcm!;
        var targets = Sequence<BigInteger>.FromArray(opts.Constants.Select(c => new BigInteger(c)).ToArray());
        HdlGenVerified.__default.RunMcm(targets, out var nodes, out var outputs);
        return new McmDesign(
            cfg.ModuleName,
            cfg.DataWidth,
            cfg.Signed,
            opts.Registered,
            ConvertMcmGraph(nodes, outputs, opts.Constants));
    }

    private static FirDesign SynthesizeFir(HdlGenConfig cfg)
    {
        var opts = cfg.Fir!;
        var coeffs = Sequence<BigInteger>.FromArray(opts.Coefficients.Select(c => new BigInteger(c)).ToArray());
        var plan = HdlGenVerified.__default.RunFir(coeffs);
        var graph = ConvertMcmGraph(plan.dtor_mcmNodes, plan.dtor_tapNodeIdx, opts.Coefficients);
        return new FirDesign(
            cfg.ModuleName,
            cfg.DataWidth,
            cfg.Signed,
            opts.AccumulatorWidth,
            opts.Coefficients,
            graph);
    }

    private static IirDesign SynthesizeIir(HdlGenConfig cfg)
    {
        var opts = cfg.Iir!;
        var bSeq = Sequence<BigInteger>.FromArray(opts.B.Select(c => new BigInteger(c)).ToArray());
        var aSeq = Sequence<BigInteger>.FromArray(opts.A.Select(c => new BigInteger(c)).ToArray());
        var plan = HdlGenVerified.__default.RunIirTdf2(bSeq, aSeq);
        int[] aFb = opts.A.Skip(1).ToArray();
        var bGraph = ConvertMcmGraph(plan.dtor_bNodes, plan.dtor_bTapNodeIdx, opts.B);
        var aGraph = ConvertMcmGraph(plan.dtor_aNodes, plan.dtor_aTapNodeIdx, aFb);
        return new IirDesign(
            cfg.ModuleName,
            cfg.DataWidth,
            cfg.Signed,
            opts.AccumulatorWidth,
            opts.FractionalBits,
            opts.B,
            aFb,
            bGraph,
            aGraph);
    }

    private static SortDesign SynthesizeSort(HdlGenConfig cfg)
    {
        var opts = cfg.Sort!;
        int logN = (int)Math.Log2(opts.Size);
        var dafnyStages = HdlGenVerified.__default.RunBitonicSort(new BigInteger(logN), opts.Ascending);
        var stages = new List<IReadOnlyList<ComparatorIr>>((int)dafnyStages.Count);
        foreach (var st in dafnyStages.CloneAsArray())
        {
            var list = new List<ComparatorIr>((int)st.Count);
            foreach (var cmp in st.CloneAsArray())
                list.Add(new ComparatorIr((int)cmp.dtor_lo, (int)cmp.dtor_hi, cmp.dtor_ascending));
            stages.Add(list);
        }
        return new SortDesign(
            cfg.ModuleName,
            cfg.DataWidth,
            cfg.Signed,
            opts.Size,
            opts.Ascending,
            opts.Pipelined,
            stages);
    }

    private static FftDesign SynthesizeFft(HdlGenConfig cfg)
    {
        var opts = cfg.Fft!;
        int logN = (int)Math.Log2(opts.Size);
        HdlGenVerified.__default.RunRadix2Fft(new BigInteger(logN), out var dafnyStages, out var dafnyBitRev);
        var stages = new List<IReadOnlyList<ButterflyIr>>((int)dafnyStages.Count);
        foreach (var st in dafnyStages.CloneAsArray())
        {
            var list = new List<ButterflyIr>((int)st.Count);
            foreach (var bf in st.CloneAsArray())
                list.Add(new ButterflyIr((int)bf.dtor_top, (int)bf.dtor_bot, (int)bf.dtor_twiddleIdx));
            stages.Add(list);
        }
        var bitRev = dafnyBitRev.CloneAsArray().Select(v => (int)v).ToArray();
        double scale = (1 << (opts.TwiddleBits - 1)) - 1;
        double sign = opts.Inverse ? 1.0 : -1.0;
        var twiddles = new (int Real, int Imag)[opts.Size / 2];
        for (int k = 0; k < twiddles.Length; k++)
        {
            double angle = sign * 2.0 * Math.PI * k / opts.Size;
            twiddles[k] = ((int)Math.Round(Math.Cos(angle) * scale), (int)Math.Round(Math.Sin(angle) * scale));
        }
        return new FftDesign(
            cfg.ModuleName,
            cfg.DataWidth,
            cfg.Signed,
            opts.Size,
            logN,
            opts.Inverse,
            opts.TwiddleBits,
            opts.Scaled,
            bitRev,
            stages,
            twiddles);
    }

    private static LdpcDesign SynthesizeLdpc(HdlGenConfig cfg)
    {
        var opts = cfg.Ldpc!;
        int nc = opts.Shifts.Length;
        int nb = opts.Shifts[0].Length;
        int p = opts.CirculantSize;
        var shiftSeq = Sequence<ISequence<BigInteger>>.FromArray(
            opts.Shifts.Select(row => (ISequence<BigInteger>)Sequence<BigInteger>.FromArray(
                row.Select(v => new BigInteger(v)).ToArray())).ToArray());
        var dafnyChecks = HdlGenVerified.__default.RunCpaLdpc(shiftSeq, new BigInteger(nc), new BigInteger(nb), new BigInteger(p));
        var checks = dafnyChecks.CloneAsArray()
            .Select(row => (IReadOnlyList<int>)row.CloneAsArray().Select(v => (int)v).ToArray())
            .ToArray();
        return new LdpcDesign(
            cfg.ModuleName,
            cfg.DataWidth,
            cfg.Signed,
            nc,
            nb,
            p,
            nc * p,
            nb * p,
            checks);
    }

    private static OfdmDesign SynthesizeOfdm(HdlGenConfig cfg)
    {
        var opts = cfg.Ofdm!;
        int logN = (int)Math.Log2(opts.Size);
        HdlGenVerified.__default.RunOfdm(new BigInteger(logN), new BigInteger(opts.CpLength),
            out var dafnyStages, out var dafnyBitRev, out var dafnyCpMap);
        var stages = dafnyStages.CloneAsArray()
            .Select(st => (IReadOnlyList<ButterflyIr>)st.CloneAsArray()
                .Select(bf => new ButterflyIr((int)bf.dtor_top, (int)bf.dtor_bot, (int)bf.dtor_twiddleIdx))
                .ToArray())
            .ToArray();
        var bitRev = dafnyBitRev.CloneAsArray().Select(v => (int)v).ToArray();
        var cpMap = dafnyCpMap.CloneAsArray().Select(v => (int)v).ToArray();
        double scale = (1 << (opts.TwiddleBits - 1)) - 1;
        // OFDM TX uses IFFT (+2*pi*k/N)
        var twiddles = new (int Real, int Imag)[opts.Size / 2];
        for (int k = 0; k < twiddles.Length; k++)
        {
            double angle = 2.0 * Math.PI * k / opts.Size;
            twiddles[k] = ((int)Math.Round(Math.Cos(angle) * scale), (int)Math.Round(Math.Sin(angle) * scale));
        }
        return new OfdmDesign(
            cfg.ModuleName,
            cfg.DataWidth,
            cfg.Signed,
            opts.Size,
            logN,
            opts.CpLength,
            opts.Size + opts.CpLength,
            opts.TwiddleBits,
            opts.Scaled,
            bitRev,
            stages,
            twiddles,
            cpMap);
    }

    private static McmGraphIr ConvertMcmGraph(
        ISequence<McmCore._IMcmNode> dafnyNodes,
        ISequence<BigInteger> dafnyOutputs,
        int[] targetConstants)
    {
        var nodes = new List<McmNodeIr>((int)dafnyNodes.Count);
        int i = 0;
        foreach (var n in dafnyNodes.CloneAsArray())
        {
            var op = n.dtor_op;
            McmNodeIr ir = op switch
            {
                McmCore.McmOp_Input => new McmNodeIr(i, McmOpKind.Input, 0, 0, (int)n.dtor_coeff),
                McmCore.McmOp_Shift sh => new McmNodeIr(i, McmOpKind.Shift, (int)sh.dtor_src, (int)sh.dtor_sh, (int)n.dtor_coeff),
                McmCore.McmOp_Add add => new McmNodeIr(i, McmOpKind.Add, (int)add.dtor_lhs, (int)add.dtor_rhs, (int)n.dtor_coeff),
                McmCore.McmOp_Sub sub => new McmNodeIr(i, McmOpKind.Sub, (int)sub.dtor_lhs, (int)sub.dtor_rhs, (int)n.dtor_coeff),
                McmCore.McmOp_Neg neg => new McmNodeIr(i, McmOpKind.Neg, (int)neg.dtor_src, 0, (int)n.dtor_coeff),
                _ => throw new InvalidOperationException($"Unknown Dafny McmOp: {op.GetType().Name}")
            };
            nodes.Add(ir);
            i++;
        }
        var outputs = dafnyOutputs.CloneAsArray().Select(o => (int)o).ToArray();
        return new McmGraphIr(nodes, outputs, targetConstants);
    }
}
