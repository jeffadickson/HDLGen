using System.Diagnostics;
using HDLGen.Core.Backends;
using HDLGen.Core.Config;
using HDLGen.Core.Ir;
using HDLGen.Core.Reporting;
using Xunit;

namespace HDLGen.Tests;

public sealed class EndToEndGeneratorTests
{
    private static readonly string RepoRoot = @"c:\dev\HDLGen";
    private static readonly string IverilogExe = @"C:\dev\tools\msys64\ucrt64\bin\iverilog.exe";
    private static readonly string VvpExe = @"C:\dev\tools\msys64\ucrt64\bin\vvp.exe";

    [Theory]
    [InlineData("mcm_example.cameo", "hdlgen_mcm_demo")]
    [InlineData("fir_example.cameo", "hdlgen_fir_demo")]
    [InlineData("iir_example.cameo", "hdlgen_iir_demo")]
    [InlineData("sort_example.cameo", "hdlgen_sort8_demo")]
    [InlineData("fft_example.cameo", "hdlgen_fft8_demo")]
    [InlineData("ldpc_example.cameo", "hdlgen_ldpc_demo")]
    [InlineData("ofdm_example.cameo", "hdlgen_ofdm8_demo")]
    [InlineData("mmcm_example.cameo", "hdlgen_mmcm_demo")]
    [InlineData("perm_example.cameo", "hdlgen_perm_demo")]
    [InlineData("wht_example.cameo", "hdlgen_wht8_demo")]
    [InlineData("ntt_example.cameo", "hdlgen_ntt8_demo")]
    [InlineData("cordic_example.cameo", "hdlgen_cordic_demo")]
    [InlineData("cic_example.cameo", "hdlgen_cic_demo")]
    [InlineData("crc_example.cameo", "hdlgen_crc8_demo")]
    [InlineData("rs_example.cameo", "hdlgen_rs_demo")]
    [InlineData("viterbi_example.cameo", "hdlgen_viterbi_demo")]
    [InlineData("compressor_example.cameo", "hdlgen_compressor_demo")]
    [InlineData("median_example.cameo", "hdlgen_median8_demo")]
    [InlineData("fftmul_example.cameo", "hdlgen_fftmul_demo")]
    public void CameoConfig_Generates_All5Targets_And_Passes_Simulations(string cameoFile, string moduleName)
    {
        string inputPath = Path.Combine(RepoRoot, "examples", cameoFile);
        string schemaPath = Path.Combine(RepoRoot, "schemas", "hdlgen.schema.json");
        string outDir = Path.Combine(RepoRoot, "out_test", moduleName);
        if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);

        HdlGenConfig config = HdlGenConfigLoader.Load(inputPath, schemaPath);
        Assert.Equal(moduleName, config.ModuleName);

        HardwareDesign design = VerifiedSynthesizer.Synthesize(config);
        var registry = new BackendRegistry();
        var files = registry.GenerateAll(config, design);

        // Verilog (2) + SharpTestBench C# (3) + SharpHDL (3) + Amaranth (2) + SpinalHDL (2) = 12 files
        Assert.Equal(12, files.Count);
        foreach (var f in files)
        {
            string dest = Path.Combine(outDir, f.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.WriteAllText(dest, f.Content);
        }

        // Verify MCM / FIR / IIR generated Verilog uses ZERO '*' multiply operators in RTL
        string rtlPath = Path.Combine(outDir, "verilog", $"{moduleName}.v");
        string rtlText = File.ReadAllText(rtlPath);
        if (config.Kind is "mcm" or "fir" or "iir")
        {
            var codeLines = rtlText.Split('\n').Where(l => !l.TrimStart().StartsWith("//") && !l.Contains("@(*)"));
            Assert.DoesNotContain(codeLines, l => l.Contains(" * "));
        }

        // 1. Verilog: Compile and simulate with Icarus Verilog
        if (File.Exists(IverilogExe) && File.Exists(VvpExe))
        {
            string tbPath = Path.Combine(outDir, "verilog", $"{moduleName}_tb.v");
            string simOut = Path.Combine(outDir, "verilog", $"{moduleName}.vvp");
            RunProcess(IverilogExe, $"-g2012 -o \"{simOut}\" \"{rtlPath}\" \"{tbPath}\"");
            string vvpOutput = RunProcess(VvpExe, $"\"{simOut}\"");
            Assert.Contains($"PASS: {moduleName}", vvpOutput);
        }

        // 2. C# SharpTestBench: Build generated verification project on .NET 11
        string stbCsproj = Path.Combine(outDir, "csharp", moduleName, $"{moduleName}.csproj");
        RunProcess("dotnet", $"build \"{stbCsproj}\" -c Release --disable-build-servers --nologo");

        // 3. SharpHDL: Build AND RUN live AsyncRtlSimulator testbench on .NET 11
        string shdlCsproj = Path.Combine(outDir, "sharphdl", moduleName, $"{moduleName}.SharpHdl.csproj");
        string shdlOut = RunProcess("dotnet", $"run --project \"{shdlCsproj}\" -c Release --disable-build-servers");
        Assert.Contains($"PASS: {moduleName} (SharpHDL AsyncRtlSimulator)", shdlOut);

        // 4. Amaranth & 5. SpinalHDL: Verify generated module & testbench files exist and are non-empty
        Assert.True(new FileInfo(Path.Combine(outDir, "amaranth", $"{moduleName}.py")).Length > 100);
        Assert.True(new FileInfo(Path.Combine(outDir, "amaranth", $"test_{moduleName}.py")).Length > 100);
        Assert.True(new FileInfo(Path.Combine(outDir, "spinalhdl", $"{moduleName}.scala")).Length > 100);
        Assert.True(new FileInfo(Path.Combine(outDir, "spinalhdl", $"{moduleName}Sim.scala")).Length > 100);

        // 6. Interactive HTML/SVG Report Dashboard
        string html = ReportGenerator.GenerateHtml(design);
        Assert.Contains("<svg", html);
        Assert.Contains(moduleName, html);
        File.WriteAllText(Path.Combine(outDir, $"{moduleName}_report.html"), html);
    }

    [Fact]
    public void AllFiveBackends_AreImplemented()
    {
        var registry = new BackendRegistry();
        foreach (string target in new[] { "verilog", "csharp", "sharphdl", "amaranth", "spinalhdl" })
        {
            var backend = registry.Get(target);
            Assert.True(backend.IsImplemented, $"Expected backend '{target}' to be implemented.");
        }
    }

    private static string RunProcess(string exe, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        string? exeDir = Path.GetDirectoryName(exe);
        if (!string.IsNullOrEmpty(exeDir))
        {
            string curPath = Environment.GetEnvironmentVariable("PATH") ?? "";
            psi.Environment["PATH"] = $"{exeDir};{curPath}";
        }
        using var proc = new Process { StartInfo = psi };
        proc.Start();
        string stdout = proc.StandardOutput.ReadToEnd();
        string stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit(120_000);
        Assert.True(proc.ExitCode == 0, $"{exe} {arguments} failed (exit {proc.ExitCode}):\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");
        return stdout;
    }
}
