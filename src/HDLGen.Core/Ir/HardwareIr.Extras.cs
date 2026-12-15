using System.Numerics;
using Dafny;
using HDLGen.Core.Config;

namespace HDLGen.Core.Ir;

public sealed record MmcmDesign(
    string ModuleName, int DataWidth, bool Signed, int SelWidth, McmGraphIr Graph) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record PermDesign(
    string ModuleName, int DataWidth, bool Signed, string Mode, int Size, IReadOnlyList<int> Map) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record WhtDesign(
    string ModuleName, int DataWidth, bool Signed, int Size, int LogN, IReadOnlyList<IReadOnlyList<ButterflyIr>> Stages) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record NttDesign(
    string ModuleName, int DataWidth, bool Signed, int Size, int LogN, int Modulus, int Root,
    IReadOnlyList<int> BitReversal, IReadOnlyList<IReadOnlyList<ButterflyIr>> Stages, IReadOnlyList<int> Twiddles) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record CordicDesign(
    string ModuleName, int DataWidth, bool Signed, int Iterations, IReadOnlyList<int> Shifts, IReadOnlyList<int> AtanTable) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record CicDesign(
    string ModuleName, int DataWidth, bool Signed, int Stages, int Decimation, int DiffDelay, int WorkWidth) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record CrcDesign(
    string ModuleName, int DataWidth, bool Signed, int CrcWidth, int Polynomial,
    IReadOnlyList<IReadOnlyList<int>> StateRows, IReadOnlyList<IReadOnlyList<int>> DataRows) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record RsDesign(
    string ModuleName, int DataWidth, bool Signed, int SymbolBits, int PrimitivePoly, int Constant,
    IReadOnlyList<IReadOnlyList<int>> XorRows) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record TrellisEdgeIr(int NextState0, int NextState1, int Out0, int Out1);

public sealed record ViterbiDesign(
    string ModuleName, int DataWidth, bool Signed, int ConstraintLength, int G0, int G1, int NumStates,
    IReadOnlyList<TrellisEdgeIr> Table) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record CompressorDesign(
    string ModuleName, int DataWidth, bool Signed, int Operands, int OutWidth,
    IReadOnlyList<IReadOnlyList<(int Lhs, int Rhs)>> Layers, IReadOnlyList<int> LayerCounts) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record MedianDesign(
    string ModuleName, int DataWidth, bool Signed, int Size, int MedianIndex,
    IReadOnlyList<IReadOnlyList<ComparatorIr>> Stages) : HardwareDesign(ModuleName, DataWidth, Signed);

public sealed record FftMulDesign(
    string ModuleName, int DataWidth, bool Signed, int Size, int LogN, int Limbs, int LimbBits,
    int OperandBits, int ProductBits, int Modulus, int Root, int InvRoot, int InvN,
    IReadOnlyList<int> BitReversal, IReadOnlyList<IReadOnlyList<ButterflyIr>> Stages,
    IReadOnlyList<int> FwdTwiddles, IReadOnlyList<int> InvTwiddles) : HardwareDesign(ModuleName, DataWidth, Signed);

public static partial class VerifiedSynthesizer
{
    private static bool[] ToBoolBits(int value, int width)
    {
        var bits = new bool[width];
        for (int i = 0; i < width; i++) bits[i] = ((value >> i) & 1) != 0;
        return bits;
    }

    private static HardwareDesign SynthesizeExtra(HdlGenConfig cfg) => cfg.Kind switch
    {
        "mmcm" => SynthesizeMmcm(cfg),
        "perm" => SynthesizePerm(cfg),
        "wht" => SynthesizeWht(cfg),
        "ntt" => SynthesizeNtt(cfg),
        "cordic" => SynthesizeCordic(cfg),
        "cic" => SynthesizeCic(cfg),
        "crc" => SynthesizeCrc(cfg),
        "rs" => SynthesizeRs(cfg),
        "viterbi" => SynthesizeViterbi(cfg),
        "compressor" => SynthesizeCompressor(cfg),
        "median" => SynthesizeMedian(cfg),
        "fftmul" => SynthesizeFftMul(cfg),
        _ => throw new InvalidOperationException($"Unknown generator kind '{cfg.Kind}'")
    };

    private static MmcmDesign SynthesizeMmcm(HdlGenConfig cfg)
    {
        var opts = cfg.Mmcm!;
        var targets = Sequence<BigInteger>.FromArray(opts.Constants.Select(c => new BigInteger(c)).ToArray());
        HdlGenVerified.__default.RunMmcm(targets, out var nodes, out var selMap);
        int selW = Math.Max(1, (int)Math.Ceiling(Math.Log2(opts.Constants.Length)));
        return new MmcmDesign(cfg.ModuleName, cfg.DataWidth, cfg.Signed, selW, ConvertMcmGraph(nodes, selMap, opts.Constants));
    }

    private static PermDesign SynthesizePerm(HdlGenConfig cfg)
    {
        var opts = cfg.Perm!;
        ISequence<BigInteger> dafnyPerm = opts.Mode == "bitrev"
            ? HdlGenVerified.__default.RunBitRevPerm(new BigInteger((int)Math.Log2(opts.Size)))
            : HdlGenVerified.__default.RunStridePerm(new BigInteger(opts.Rows), new BigInteger(opts.Size / opts.Rows));
        var map = dafnyPerm.CloneAsArray().Select(v => (int)v).ToArray();
        return new PermDesign(cfg.ModuleName, cfg.DataWidth, cfg.Signed, opts.Mode, map.Length, map);
    }

    private static WhtDesign SynthesizeWht(HdlGenConfig cfg)
    {
        var opts = cfg.Wht!;
        int logN = (int)Math.Log2(opts.Size);
        var dafnyStages = HdlGenVerified.__default.RunWht(new BigInteger(logN));
        var stages = dafnyStages.CloneAsArray()
            .Select(st => (IReadOnlyList<ButterflyIr>)st.CloneAsArray()
                .Select(bf => new ButterflyIr((int)bf.dtor_top, (int)bf.dtor_bot, (int)bf.dtor_twiddleIdx)).ToArray())
            .ToArray();
        return new WhtDesign(cfg.ModuleName, cfg.DataWidth, cfg.Signed, opts.Size, logN, stages);
    }

    private static NttDesign SynthesizeNtt(HdlGenConfig cfg)
    {
        var opts = cfg.Ntt!;
        int logN = (int)Math.Log2(opts.Size);
        HdlGenVerified.__default.RunNtt(new BigInteger(logN), new BigInteger(opts.Modulus), new BigInteger(opts.Root),
            out var dafnyStages, out var dafnyBitRev, out var dafnyTw);
        var stages = dafnyStages.CloneAsArray()
            .Select(st => (IReadOnlyList<ButterflyIr>)st.CloneAsArray()
                .Select(bf => new ButterflyIr((int)bf.dtor_top, (int)bf.dtor_bot, (int)bf.dtor_twiddleIdx)).ToArray())
            .ToArray();
        return new NttDesign(cfg.ModuleName, cfg.DataWidth, false, opts.Size, logN, opts.Modulus, opts.Root,
            dafnyBitRev.CloneAsArray().Select(v => (int)v).ToArray(),
            stages,
            dafnyTw.CloneAsArray().Select(v => (int)v).ToArray());
    }

    private static CordicDesign SynthesizeCordic(HdlGenConfig cfg)
    {
        var opts = cfg.Cordic!;
        var dafnyShifts = HdlGenVerified.__default.RunCordic(new BigInteger(opts.Iterations));
        var shifts = dafnyShifts.CloneAsArray().Select(v => (int)v).ToArray();
        double angleScale = (1L << (cfg.DataWidth - 2)) / (Math.PI / 2.0);
        var atan = shifts.Select(i => (int)Math.Round(Math.Atan(Math.Pow(2.0, -i)) * angleScale)).ToArray();
        return new CordicDesign(cfg.ModuleName, cfg.DataWidth, true, opts.Iterations, shifts, atan);
    }

    private static CicDesign SynthesizeCic(HdlGenConfig cfg)
    {
        var opts = cfg.Cic!;
        int workW = (int)HdlGenVerified.__default.RunCic(
            new BigInteger(cfg.DataWidth), new BigInteger(opts.Stages),
            new BigInteger(opts.Decimation), new BigInteger(opts.DiffDelay));
        return new CicDesign(cfg.ModuleName, cfg.DataWidth, true, opts.Stages, opts.Decimation, opts.DiffDelay, workW);
    }

    private static CrcDesign SynthesizeCrc(HdlGenConfig cfg)
    {
        var opts = cfg.Crc!;
        var polyBits = Sequence<bool>.FromArray(ToBoolBits(opts.Polynomial, opts.CrcWidth));
        HdlGenVerified.__default.RunCrc(new BigInteger(opts.CrcWidth), new BigInteger(cfg.DataWidth), polyBits,
            out var sRows, out var dRows);
        return new CrcDesign(cfg.ModuleName, cfg.DataWidth, false, opts.CrcWidth, opts.Polynomial,
            sRows.CloneAsArray().Select(r => (IReadOnlyList<int>)r.CloneAsArray().Select(v => (int)v).ToArray()).ToArray(),
            dRows.CloneAsArray().Select(r => (IReadOnlyList<int>)r.CloneAsArray().Select(v => (int)v).ToArray()).ToArray());
    }

    private static RsDesign SynthesizeRs(HdlGenConfig cfg)
    {
        var opts = cfg.Rs!;
        var polyBits = Sequence<bool>.FromArray(ToBoolBits(opts.PrimitivePoly, opts.SymbolBits));
        var cBits = Sequence<bool>.FromArray(ToBoolBits(opts.Constant, opts.SymbolBits));
        var rows = HdlGenVerified.__default.RunRsMul(new BigInteger(opts.SymbolBits), polyBits, cBits);
        return new RsDesign(cfg.ModuleName, opts.SymbolBits, false, opts.SymbolBits, opts.PrimitivePoly, opts.Constant,
            rows.CloneAsArray().Select(r => (IReadOnlyList<int>)r.CloneAsArray().Select(v => (int)v).ToArray()).ToArray());
    }

    private static ViterbiDesign SynthesizeViterbi(HdlGenConfig cfg)
    {
        var opts = cfg.Viterbi!;
        var dafnyTable = HdlGenVerified.__default.RunViterbi(
            new BigInteger(opts.ConstraintLength), new BigInteger(opts.G0), new BigInteger(opts.G1));
        var table = dafnyTable.CloneAsArray()
            .Select(e => new TrellisEdgeIr((int)e.dtor_nextState0, (int)e.dtor_nextState1, (int)e.dtor_out0, (int)e.dtor_out1))
            .ToArray();
        return new ViterbiDesign(cfg.ModuleName, 1, false, opts.ConstraintLength, opts.G0, opts.G1, table.Length, table);
    }

    private static CompressorDesign SynthesizeCompressor(HdlGenConfig cfg)
    {
        var opts = cfg.Compressor!;
        HdlGenVerified.__default.RunCompressor(new BigInteger(opts.Operands), out var dafnyLayers, out var dafnyCounts);
        var layers = dafnyLayers.CloneAsArray()
            .Select(l => (IReadOnlyList<(int Lhs, int Rhs)>)l.CloneAsArray()
                .Select(p => ((int)p.dtor_lhs, (int)p.dtor_rhs)).ToArray())
            .ToArray();
        var counts = dafnyCounts.CloneAsArray().Select(v => (int)v).ToArray();
        int outW = cfg.DataWidth + (int)Math.Ceiling(Math.Log2(opts.Operands)) + 1;
        return new CompressorDesign(cfg.ModuleName, cfg.DataWidth, cfg.Signed, opts.Operands, outW, layers, counts);
    }

    private static MedianDesign SynthesizeMedian(HdlGenConfig cfg)
    {
        var opts = cfg.Median!;
        int logN = (int)Math.Log2(opts.Size);
        HdlGenVerified.__default.RunMedian(new BigInteger(logN), out var dafnyStages, out var medIdx);
        var stages = dafnyStages.CloneAsArray()
            .Select(st => (IReadOnlyList<ComparatorIr>)st.CloneAsArray()
                .Select(c => new ComparatorIr((int)c.dtor_lo, (int)c.dtor_hi, c.dtor_ascending)).ToArray())
            .ToArray();
        return new MedianDesign(cfg.ModuleName, cfg.DataWidth, cfg.Signed, opts.Size, (int)medIdx, stages);
    }

    private static int ModInverse(int a, int m)
    {
        int t = 0, newT = 1, r = m, newR = ((a % m) + m) % m;
        while (newR != 0)
        {
            int q = r / newR;
            (t, newT) = (newT, t - q * newT);
            (r, newR) = (newR, r - q * newR);
        }
        if (r != 1) throw new InvalidOperationException($"{a} is not invertible mod {m}.");
        return t < 0 ? t + m : t;
    }

    private static FftMulDesign SynthesizeFftMul(HdlGenConfig cfg)
    {
        var opts = cfg.FftMul!;
        int logN = (int)Math.Log2(opts.Size);
        int invRoot = ModInverse(opts.Root, opts.Modulus);
        int invN = ModInverse(opts.Size, opts.Modulus);
        var plan = HdlGenVerified.__default.RunFftMul(
            new BigInteger(logN), new BigInteger(opts.LimbBits), new BigInteger(opts.Modulus),
            new BigInteger(opts.Root), new BigInteger(invRoot), new BigInteger(invN));
        var stages = plan.dtor_stages.CloneAsArray()
            .Select(st => (IReadOnlyList<ButterflyIr>)st.CloneAsArray()
                .Select(bf => new ButterflyIr((int)bf.dtor_top, (int)bf.dtor_bot, (int)bf.dtor_twiddleIdx)).ToArray())
            .ToArray();
        int limbs = opts.Size / 2;
        int opBits = limbs * opts.LimbBits;
        return new FftMulDesign(
            cfg.ModuleName, opBits, false, opts.Size, logN, limbs, opts.LimbBits,
            opBits, opBits * 2, opts.Modulus, opts.Root, invRoot, invN,
            plan.dtor_bitRev.CloneAsArray().Select(v => (int)v).ToArray(),
            stages,
            plan.dtor_fwdTwiddles.CloneAsArray().Select(v => (int)v).ToArray(),
            plan.dtor_invTwiddles.CloneAsArray().Select(v => (int)v).ToArray());
    }
}
