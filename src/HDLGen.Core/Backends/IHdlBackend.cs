using HDLGen.Core.Ir;

namespace HDLGen.Core.Backends;

public sealed record GeneratedFile(string RelativePath, string Content);

public interface IHdlBackend
{
    string TargetName { get; }
    bool IsImplemented { get; }
    IReadOnlyList<GeneratedFile> Generate(HardwareDesign design, bool generateTestbench);
}

public sealed class PlannedBackendStub(string targetName, string description) : IHdlBackend
{
    public string TargetName { get; } = targetName;
    public bool IsImplemented => false;

    public IReadOnlyList<GeneratedFile> Generate(HardwareDesign design, bool generateTestbench) =>
        throw new NotSupportedException(
            $"Target '{TargetName}' ({description}) is scaffolded in HDLGen.Core but not yet implemented. " +
            "Currently active targets: verilog, csharp.");
}
