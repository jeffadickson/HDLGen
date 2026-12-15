using HDLGen.Core.Backends;
using HDLGen.Core.Config;
using HDLGen.Core.Ir;
using HDLGen.Core.Reporting;

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    PrintUsage();
    return 0;
}

string? inputPath = null;
string? schemaPath = null;
string outDir = Path.Combine(Directory.GetCurrentDirectory(), "generated");
string[]? overrideTargets = null;
string? stbPath = null;
bool emitReport = true;
var cameoOptions = new List<string>();

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--out" or "-o":
            outDir = RequireArg(args, ref i, "--out");
            break;
        case "--schema":
            schemaPath = RequireArg(args, ref i, "--schema");
            break;
        case "--targets" or "-t":
            overrideTargets = RequireArg(args, ref i, "--targets")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            break;
        case "--sharptestbench":
            stbPath = RequireArg(args, ref i, "--sharptestbench");
            break;
        case "--no-report":
            emitReport = false;
            break;
        case "--with" or "--override" or "--policy":
            cameoOptions.Add(args[i]);
            cameoOptions.Add(RequireArg(args, ref i, args[i]));
            break;
        default:
            if (args[i].StartsWith('-'))
                throw new ArgumentException($"Unknown option: {args[i]}");
            inputPath ??= args[i];
            break;
    }
}

if (string.IsNullOrWhiteSpace(inputPath))
{
    Console.Error.WriteLine("Error: missing input cameo-config path.");
    PrintUsage();
    return 1;
}

try
{
    var config = HdlGenConfigLoader.Load(inputPath, schemaPath, cameoOptions.ToArray());
    var design = VerifiedSynthesizer.Synthesize(config);
    var registry = new BackendRegistry(stbPath);
    var generated = registry.GenerateAll(config, design, overrideTargets);

    Directory.CreateDirectory(outDir);
    foreach (var file in generated)
    {
        string fullPath = Path.Combine(outDir, file.RelativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, file.Content);
        Console.WriteLine($"  wrote {fullPath}");
    }

    if (emitReport)
    {
        string reportPath = Path.Combine(outDir, $"{config.ModuleName}_report.html");
        File.WriteAllText(reportPath, ReportGenerator.GenerateHtml(design));
        Console.WriteLine($"  wrote {reportPath}");
    }

    Console.WriteLine($"Generated {generated.Count} file(s) for '{config.ModuleName}' (kind={config.Kind}) using Dafny-verified synthesis.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 1;
}

static string RequireArg(string[] a, ref int idx, string name)
{
    if (idx + 1 >= a.Length) throw new ArgumentException($"Option {name} requires a value.");
    return a[++idx];
}

static void PrintUsage()
{
    Console.WriteLine("""
        HDLGen — Dafny-verified SPIRAL Hardware Generator (.NET 11 + CameoConfig)

        Usage:
          hdlgen <config.(cameo|json|yaml|toml)> [options]

        Options:
          -o, --out <dir>              Output directory (default: ./generated)
          -t, --targets <list>         Comma-separated targets: verilog,csharp (planned: amaranth,spinalhdl,sharphdl)
          --schema <path>              Custom JSON schema (default: schemas/hdlgen.schema.json)
          --with <path>                Add CameoConfig merge layer
          --override <path>            Add CameoConfig override layer
          --policy <path>              Add CameoConfig policy schema
          --sharptestbench <csproj>    Path to SharpTestBench.csproj for generated C# testbenches
        """);
}
