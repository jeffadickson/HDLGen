using System.Text.Json.Serialization;
using Cameo;

namespace HDLGen.Core.Config;

public sealed record HdlGenConfig
{
    [JsonPropertyName("kind")]
    public required string Kind { get; init; }

    [JsonPropertyName("moduleName")]
    public required string ModuleName { get; init; }

    [JsonPropertyName("dataWidth")]
    public int DataWidth { get; init; } = 16;

    [JsonPropertyName("signed")]
    public bool Signed { get; init; } = true;

    [JsonPropertyName("targets")]
    public string[] Targets { get; init; } = ["verilog", "csharp"];

    [JsonPropertyName("generateTestbench")]
    public bool GenerateTestbench { get; init; } = true;

    [JsonPropertyName("mcm")]
    public McmOptions? Mcm { get; init; }

    [JsonPropertyName("fir")]
    public FirOptions? Fir { get; init; }

    [JsonPropertyName("iir")]
    public IirOptions? Iir { get; init; }

    [JsonPropertyName("sort")]
    public SortOptions? Sort { get; init; }

    [JsonPropertyName("fft")]
    public FftOptions? Fft { get; init; }

    [JsonPropertyName("ldpc")]
    public LdpcOptions? Ldpc { get; init; }

    [JsonPropertyName("ofdm")]
    public OfdmOptions? Ofdm { get; init; }

    [JsonPropertyName("mmcm")]
    public MmcmOptions? Mmcm { get; init; }

    [JsonPropertyName("perm")]
    public PermOptions? Perm { get; init; }

    [JsonPropertyName("wht")]
    public WhtOptions? Wht { get; init; }

    [JsonPropertyName("ntt")]
    public NttOptions? Ntt { get; init; }

    [JsonPropertyName("cordic")]
    public CordicOptions? Cordic { get; init; }

    [JsonPropertyName("cic")]
    public CicOptions? Cic { get; init; }

    [JsonPropertyName("crc")]
    public CrcOptions? Crc { get; init; }

    [JsonPropertyName("rs")]
    public RsOptions? Rs { get; init; }

    [JsonPropertyName("viterbi")]
    public ViterbiOptions? Viterbi { get; init; }

    [JsonPropertyName("compressor")]
    public CompressorOptions? Compressor { get; init; }

    [JsonPropertyName("median")]
    public MedianOptions? Median { get; init; }

    [JsonPropertyName("fftmul")]
    public FftMulOptions? FftMul { get; init; }
}

public sealed record McmOptions
{
    [JsonPropertyName("constants")]
    public required int[] Constants { get; init; }

    [JsonPropertyName("registered")]
    public bool Registered { get; init; } = true;
}

public sealed record FirOptions
{
    [JsonPropertyName("coefficients")]
    public required int[] Coefficients { get; init; }

    [JsonPropertyName("accumulatorWidth")]
    public int AccumulatorWidth { get; init; } = 32;
}

public sealed record IirOptions
{
    [JsonPropertyName("b")]
    public required int[] B { get; init; }

    [JsonPropertyName("a")]
    public required int[] A { get; init; }

    [JsonPropertyName("fractionalBits")]
    public int FractionalBits { get; init; } = 0;

    [JsonPropertyName("accumulatorWidth")]
    public int AccumulatorWidth { get; init; } = 32;
}

public sealed record SortOptions
{
    [JsonPropertyName("size")]
    public required int Size { get; init; }

    [JsonPropertyName("ascending")]
    public bool Ascending { get; init; } = true;

    [JsonPropertyName("pipelined")]
    public bool Pipelined { get; init; } = true;
}

public sealed record FftOptions
{
    [JsonPropertyName("size")]
    public required int Size { get; init; }

    [JsonPropertyName("inverse")]
    public bool Inverse { get; init; } = false;

    [JsonPropertyName("twiddleBits")]
    public int TwiddleBits { get; init; } = 12;

    [JsonPropertyName("scaled")]
    public bool Scaled { get; init; } = true;
}

public sealed record LdpcOptions
{
    [JsonPropertyName("circulantSize")]
    public required int CirculantSize { get; init; }

    [JsonPropertyName("shifts")]
    public required int[][] Shifts { get; init; }
}

public sealed record OfdmOptions
{
    [JsonPropertyName("size")]
    public required int Size { get; init; }

    [JsonPropertyName("cpLength")]
    public required int CpLength { get; init; }

    [JsonPropertyName("twiddleBits")]
    public int TwiddleBits { get; init; } = 12;

    [JsonPropertyName("scaled")]
    public bool Scaled { get; init; } = true;
}

public sealed record MmcmOptions { [JsonPropertyName("constants")] public required int[] Constants { get; init; } }
public sealed record PermOptions { [JsonPropertyName("mode")] public required string Mode { get; init; } [JsonPropertyName("size")] public required int Size { get; init; } [JsonPropertyName("rows")] public int Rows { get; init; } = 2; }
public sealed record WhtOptions { [JsonPropertyName("size")] public required int Size { get; init; } }
public sealed record NttOptions { [JsonPropertyName("size")] public required int Size { get; init; } [JsonPropertyName("modulus")] public required int Modulus { get; init; } [JsonPropertyName("root")] public required int Root { get; init; } }
public sealed record CordicOptions { [JsonPropertyName("iterations")] public required int Iterations { get; init; } }
public sealed record CicOptions { [JsonPropertyName("stages")] public required int Stages { get; init; } [JsonPropertyName("decimation")] public required int Decimation { get; init; } [JsonPropertyName("diffDelay")] public int DiffDelay { get; init; } = 1; }
public sealed record CrcOptions { [JsonPropertyName("crcWidth")] public required int CrcWidth { get; init; } [JsonPropertyName("polynomial")] public required int Polynomial { get; init; } }
public sealed record RsOptions { [JsonPropertyName("symbolBits")] public required int SymbolBits { get; init; } [JsonPropertyName("primitivePoly")] public required int PrimitivePoly { get; init; } [JsonPropertyName("constant")] public required int Constant { get; init; } }
public sealed record ViterbiOptions { [JsonPropertyName("constraintLength")] public required int ConstraintLength { get; init; } [JsonPropertyName("g0")] public required int G0 { get; init; } [JsonPropertyName("g1")] public required int G1 { get; init; } }
public sealed record CompressorOptions { [JsonPropertyName("operands")] public required int Operands { get; init; } }
public sealed record MedianOptions { [JsonPropertyName("size")] public required int Size { get; init; } }
public sealed record FftMulOptions
{
    [JsonPropertyName("size")] public required int Size { get; init; }
    [JsonPropertyName("limbBits")] public required int LimbBits { get; init; }
    [JsonPropertyName("modulus")] public required int Modulus { get; init; }
    [JsonPropertyName("root")] public required int Root { get; init; }
}

public static class HdlGenConfigLoader
{
    public static HdlGenConfig Load(string inputPath, string? schemaPath = null, params string[] cameoOptions)
    {
        string resolvedSchema = schemaPath ?? FindDefaultSchemaPath();
        CameoConfig snapshot = CameoConfig.Load(resolvedSchema, inputPath, cameoOptions);
        HdlGenConfig config = snapshot.Bind<HdlGenConfig>();
        ValidateSemanticRules(config);
        return config;
    }

    public static string FindDefaultSchemaPath()
    {
        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "schemas", "hdlgen.schema.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "schemas", "hdlgen.schema.json"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "schemas", "hdlgen.schema.json")),
            @"c:\dev\HDLGen\schemas\hdlgen.schema.json"
        ];
        foreach (string c in candidates)
        {
            if (File.Exists(c)) return c;
        }
        throw new FileNotFoundException("Could not locate schemas/hdlgen.schema.json");
    }

    private static void ValidateSemanticRules(HdlGenConfig cfg)
    {
        switch (cfg.Kind)
        {
            case "mcm":
                if (cfg.Mcm is null || cfg.Mcm.Constants.Length == 0)
                    throw new InvalidOperationException("kind='mcm' requires non-empty 'mcm.constants'.");
                break;
            case "fir":
                if (cfg.Fir is null || cfg.Fir.Coefficients.Length == 0)
                    throw new InvalidOperationException("kind='fir' requires non-empty 'fir.coefficients'.");
                break;
            case "iir":
                if (cfg.Iir is null || cfg.Iir.B.Length == 0 || cfg.Iir.A.Length == 0)
                    throw new InvalidOperationException("kind='iir' requires non-empty 'iir.b' and 'iir.a'.");
                if (cfg.Iir.A[0] != 1)
                    throw new InvalidOperationException("kind='iir' requires normalized denominator with a[0] == 1.");
                break;
            case "sort":
                if (cfg.Sort is null || cfg.Sort.Size < 2 || (cfg.Sort.Size & (cfg.Sort.Size - 1)) != 0)
                    throw new InvalidOperationException("kind='sort' requires power-of-2 'sort.size' >= 2.");
                break;
            case "fft":
                if (cfg.Fft is null || cfg.Fft.Size < 2 || (cfg.Fft.Size & (cfg.Fft.Size - 1)) != 0)
                    throw new InvalidOperationException("kind='fft' requires power-of-2 'fft.size' >= 2.");
                break;
            case "ldpc":
                if (cfg.Ldpc is null || cfg.Ldpc.CirculantSize < 2 || cfg.Ldpc.Shifts.Length == 0 || cfg.Ldpc.Shifts[0].Length == 0)
                    throw new InvalidOperationException("kind='ldpc' requires 'ldpc.circulantSize >= 2' and non-empty 'ldpc.shifts'.");
                int cols = cfg.Ldpc.Shifts[0].Length;
                foreach (var row in cfg.Ldpc.Shifts)
                {
                    if (row.Length != cols) throw new InvalidOperationException("All rows in 'ldpc.shifts' must have equal length.");
                    foreach (int sh in row)
                        if (sh < -1 || sh >= cfg.Ldpc.CirculantSize)
                            throw new InvalidOperationException($"LDPC shift {sh} out of range [-1, {cfg.Ldpc.CirculantSize - 1}].");
                }
                break;
            case "ofdm":
                if (cfg.Ofdm is null || cfg.Ofdm.Size < 4 || (cfg.Ofdm.Size & (cfg.Ofdm.Size - 1)) != 0)
                    throw new InvalidOperationException("kind='ofdm' requires power-of-2 'ofdm.size' >= 4.");
                if (cfg.Ofdm.CpLength < 1 || cfg.Ofdm.CpLength >= cfg.Ofdm.Size)
                    throw new InvalidOperationException("kind='ofdm' requires 1 <= 'ofdm.cpLength' < 'ofdm.size'.");
                break;
            case "mmcm":
                if (cfg.Mmcm is null || cfg.Mmcm.Constants.Length < 2) throw new InvalidOperationException("kind='mmcm' requires >= 2 constants.");
                break;
            case "perm":
                if (cfg.Perm is null || cfg.Perm.Size < 2) throw new InvalidOperationException("kind='perm' requires size >= 2.");
                break;
            case "wht":
                if (cfg.Wht is null || cfg.Wht.Size < 2 || (cfg.Wht.Size & (cfg.Wht.Size - 1)) != 0) throw new InvalidOperationException("kind='wht' requires power-of-2 size.");
                break;
            case "ntt":
                if (cfg.Ntt is null || cfg.Ntt.Size < 2 || (cfg.Ntt.Size & (cfg.Ntt.Size - 1)) != 0) throw new InvalidOperationException("kind='ntt' requires power-of-2 size.");
                break;
            case "cordic":
                if (cfg.Cordic is null || cfg.Cordic.Iterations < 4) throw new InvalidOperationException("kind='cordic' requires iterations >= 4.");
                break;
            case "cic":
                if (cfg.Cic is null || cfg.Cic.Stages < 1 || cfg.Cic.Decimation < 2) throw new InvalidOperationException("kind='cic' requires stages >= 1 and decimation >= 2.");
                break;
            case "crc":
                if (cfg.Crc is null || cfg.Crc.CrcWidth < 4) throw new InvalidOperationException("kind='crc' requires crcWidth >= 4.");
                break;
            case "rs":
                if (cfg.Rs is null || cfg.Rs.SymbolBits < 3) throw new InvalidOperationException("kind='rs' requires symbolBits >= 3.");
                break;
            case "viterbi":
                if (cfg.Viterbi is null || cfg.Viterbi.ConstraintLength < 2) throw new InvalidOperationException("kind='viterbi' requires constraintLength >= 2.");
                break;
            case "compressor":
                if (cfg.Compressor is null || cfg.Compressor.Operands < 2) throw new InvalidOperationException("kind='compressor' requires operands >= 2.");
                break;
            case "median":
                if (cfg.Median is null || cfg.Median.Size < 4 || (cfg.Median.Size & (cfg.Median.Size - 1)) != 0) throw new InvalidOperationException("kind='median' requires power-of-2 size >= 4.");
                break;
            case "fftmul":
                if (cfg.FftMul is null || cfg.FftMul.Size < 4 || (cfg.FftMul.Size & (cfg.FftMul.Size - 1)) != 0)
                    throw new InvalidOperationException("kind='fftmul' requires power-of-2 size >= 4.");
                break;
            default:
                throw new InvalidOperationException($"Unsupported generator kind '{cfg.Kind}'.");
        }
    }
}
