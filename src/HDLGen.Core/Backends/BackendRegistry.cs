using HDLGen.Core.Config;
using HDLGen.Core.Ir;

namespace HDLGen.Core.Backends;

public sealed class BackendRegistry
{
    private readonly Dictionary<string, IHdlBackend> _backends = new(StringComparer.OrdinalIgnoreCase);

    public BackendRegistry(
        string? sharpTestBenchCsprojPath = null,
        string? sharpHdlCoreCsproj = null,
        string? sharpHdlSimCsproj = null)
    {
        Register(new VerilogBackend());
        Register(new SharpTestBenchBackend(sharpTestBenchCsprojPath));
        Register(new SharpHdlBackend(sharpHdlCoreCsproj, sharpHdlSimCsproj));
        Register(new AmaranthBackend());
        Register(new SpinalHdlBackend());
    }

    public void Register(IHdlBackend backend) => _backends[backend.TargetName] = backend;

    public IHdlBackend Get(string targetName) =>
        _backends.TryGetValue(targetName, out var backend)
            ? backend
            : throw new ArgumentException($"Unknown target '{targetName}'. Available: {string.Join(", ", _backends.Keys)}");

    public IReadOnlyList<GeneratedFile> GenerateAll(
        HdlGenConfig config,
        HardwareDesign design,
        IEnumerable<string>? overrideTargets = null)
    {
        var targets = overrideTargets is not null ? overrideTargets.ToArray() : config.Targets;
        var results = new List<GeneratedFile>();
        foreach (string t in targets)
        {
            var backend = Get(t);
            results.AddRange(backend.Generate(design, config.GenerateTestbench));
        }
        return results;
    }
}
