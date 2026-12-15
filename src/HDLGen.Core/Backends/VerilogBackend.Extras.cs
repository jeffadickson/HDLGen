using System.Text;
using HDLGen.Core.Ir;

namespace HDLGen.Core.Backends;

public sealed partial class VerilogBackend
{
    private static void GenerateExtra(HardwareDesign design, bool generateTestbench, List<GeneratedFile> files)
    {
        (string rtl, string tb) = design switch
        {
            MmcmDesign d => (EmitMmcm(d), EmitMmcmTb(d)),
            PermDesign d => (EmitPerm(d), EmitPermTb(d)),
            WhtDesign d => (EmitWht(d), EmitWhtTb(d)),
            NttDesign d => (EmitNtt(d), EmitNttTb(d)),
            CordicDesign d => (EmitCordic(d), EmitCordicTb(d)),
            CicDesign d => (EmitCic(d), EmitCicTb(d)),
            CrcDesign d => (EmitCrc(d), EmitCrcTb(d)),
            RsDesign d => (EmitRs(d), EmitRsTb(d)),
            ViterbiDesign d => (EmitViterbi(d), EmitViterbiTb(d)),
            CompressorDesign d => (EmitCompressor(d), EmitCompressorTb(d)),
            MedianDesign d => (EmitMedian(d), EmitMedianTb(d)),
            FftMulDesign d => (EmitFftMul(d), EmitFftMulTb(d)),
            _ => throw new NotSupportedException($"Unsupported design type: {design.GetType().Name}")
        };
        files.Add(new GeneratedFile($"verilog/{design.ModuleName}.v", rtl));
        if (generateTestbench)
            files.Add(new GeneratedFile($"verilog/{design.ModuleName}_tb.v", tb));
    }

    // 1. MMCM (Time-Multiplexed MCM)
    private static string EmitMmcm(MmcmDesign d)
    {
        int outW = d.Graph.OutputWidth(d.DataWidth);
        string sk = SignKw(d.Signed);
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        sb.AppendLine($"    input wire [{d.SelWidth - 1}:0] sel, input wire {sk}[{d.DataWidth - 1}:0] x,");
        sb.AppendLine($"    output reg out_valid, output reg {sk}[{outW - 1}:0] y);");
        string xExt = d.Signed ? $"{{{{{outW - d.DataWidth}{{x[{d.DataWidth - 1}]}}}}, x}}" : $"{{{{{outW - d.DataWidth}{{1'b0}}}}, x}}";
        EmitMcmDagWires(sb, d.Graph, "n_", xExt, outW, d.Signed);
        sb.AppendLine($"    reg {sk}[{outW - 1}:0] mux_out;");
        sb.AppendLine("    always @(*) begin");
        sb.AppendLine("        case (sel)");
        for (int i = 0; i < d.Graph.OutputNodeIndices.Count; i++)
            sb.AppendLine($"            {d.SelWidth}'d{i}: mux_out = n_{d.Graph.OutputNodeIndices[i]};");
        sb.AppendLine($"            default: mux_out = {outW}'d0;");
        sb.AppendLine("        endcase");
        sb.AppendLine("    end");
        sb.AppendLine("    always @(posedge clk) begin");
        sb.AppendLine($"        if (rst) begin out_valid <= 1'b0; y <= {outW}'d0; end");
        sb.AppendLine("        else begin out_valid <= in_valid; y <= mux_out; end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitMmcmTb(MmcmDesign d)
    {
        int outW = d.Graph.OutputWidth(d.DataWidth);
        string sk = SignKw(d.Signed);
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine($"    reg clk=0, rst=1, in_valid=0; reg [{d.SelWidth - 1}:0] sel=0; reg {sk}[{d.DataWidth - 1}:0] x=0;");
        sb.AppendLine($"    wire out_valid; wire {sk}[{outW - 1}:0] y;");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.sel(sel),.x(x),.out_valid(out_valid),.y(y));");
        sb.AppendLine("    integer errors = 0;");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0;");
        for (int i = 0; i < d.Graph.TargetConstants.Count; i++)
        {
            int c = d.Graph.TargetConstants[i];
            sb.AppendLine($"        @(negedge clk); in_valid=1; sel={i}; x=13; @(posedge clk); #1;");
            sb.AppendLine($"        if (!out_valid || $signed(y) !== (13 * {c})) errors = errors + 1;");
        }
        sb.AppendLine($"        if (errors == 0) $display(\"PASS: {d.ModuleName}\"); else $fatal(1); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    // 2. Streaming Permutation
    private static string EmitPerm(PermDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    input wire [{d.DataWidth - 1}:0] in_{i},");
        sb.AppendLine("    output reg out_valid,");
        for (int i = 0; i < d.Size; i++)
            sb.AppendLine($"    output reg [{d.DataWidth - 1}:0] out_{i}{(i + 1 < d.Size ? "," : "")}");
        sb.AppendLine(");");
        sb.AppendLine("    always @(posedge clk) begin");
        sb.AppendLine("        if (rst) begin out_valid <= 1'b0;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"            out_{i} <= {d.DataWidth}'d0;");
        sb.AppendLine("        end else begin out_valid <= in_valid;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"            out_{d.Map[i]} <= in_{i};");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitPermTb(PermDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine("    reg clk=0, rst=1, in_valid=0; wire out_valid;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    reg [{d.DataWidth - 1}:0] in_{i}=0; wire [{d.DataWidth - 1}:0] out_{i};");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.out_valid(out_valid)");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        ,.in_{i}(in_{i}),.out_{i}(out_{i})");
        sb.AppendLine("    );");
        sb.AppendLine("    integer errors = 0;");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); in_valid = 1;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        in_{i} = {10 + i};");
        sb.AppendLine("        @(posedge clk); #1;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        if (out_{d.Map[i]} !== {10 + i}) errors = errors + 1;");
        sb.AppendLine($"        if (errors == 0) $display(\"PASS: {d.ModuleName}\"); else $fatal(1); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    // 3. WHT (Multiplierless Butterfly Transform)
    private static string EmitWht(WhtDesign d)
    {
        int outW = d.DataWidth + d.LogN;
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    input wire signed [{d.DataWidth - 1}:0] in_{i},");
        sb.AppendLine("    output reg out_valid,");
        for (int i = 0; i < d.Size; i++)
            sb.AppendLine($"    output reg signed [{outW - 1}:0] out_{i}{(i + 1 < d.Size ? "," : "")}");
        sb.AppendLine(");");
        for (int i = 0; i < d.Size; i++)
            sb.AppendLine($"    wire signed [{outW - 1}:0] s0_{i} = {{{{{outW - d.DataWidth}{{in_{i}[{d.DataWidth - 1}]}}}}, in_{i}}};");
        for (int s = 0; s < d.LogN; s++)
        {
            foreach (var bf in d.Stages[s])
            {
                sb.AppendLine($"    wire signed [{outW - 1}:0] s{s + 1}_{bf.Top} = s{s}_{bf.Top} + s{s}_{bf.Bot};");
                sb.AppendLine($"    wire signed [{outW - 1}:0] s{s + 1}_{bf.Bot} = s{s}_{bf.Top} - s{s}_{bf.Bot};");
            }
        }
        sb.AppendLine("    always @(posedge clk) begin");
        sb.AppendLine("        if (rst) begin out_valid <= 1'b0;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"            out_{i} <= {outW}'sd0;");
        sb.AppendLine("        end else begin out_valid <= in_valid;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"            out_{i} <= s{d.LogN}_{i};");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    internal static int[] RunWhtGolden(WhtDesign d, int[] input)
    {
        var cur = (int[])input.Clone();
        foreach (var st in d.Stages)
        {
            var nxt = new int[d.Size];
            foreach (var bf in st) { nxt[bf.Top] = cur[bf.Top] + cur[bf.Bot]; nxt[bf.Bot] = cur[bf.Top] - cur[bf.Bot]; }
            cur = nxt;
        }
        return cur;
    }

    private static string EmitWhtTb(WhtDesign d)
    {
        int outW = d.DataWidth + d.LogN;
        var vec = Enumerable.Range(0, d.Size).Select(i => i + 1).ToArray();
        var exp = RunWhtGolden(d, vec);
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine("    reg clk=0, rst=1, in_valid=0; wire out_valid;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    reg signed [{d.DataWidth - 1}:0] in_{i}=0; wire signed [{outW - 1}:0] out_{i};");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.out_valid(out_valid)");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        ,.in_{i}(in_{i}),.out_{i}(out_{i})");
        sb.AppendLine("    );");
        sb.AppendLine("    integer errors = 0;");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); in_valid = 1;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        in_{i} = {vec[i]};");
        sb.AppendLine("        @(posedge clk); #1;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        if (out_{i} !== {exp[i]}) errors = errors + 1;");
        sb.AppendLine($"        if (errors == 0) $display(\"PASS: {d.ModuleName}\"); else $fatal(1); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    // 4. NTT over Z_q
    internal static int[] RunNttGolden(NttDesign d, int[] input)
    {
        var buf = new int[d.Size];
        for (int i = 0; i < d.Size; i++) buf[i] = ((input[d.BitReversal[i]] % d.Modulus) + d.Modulus) % d.Modulus;
        foreach (var st in d.Stages)
        {
            var nxt = (int[])buf.Clone();
            foreach (var bf in st)
            {
                long u = buf[bf.Top];
                long v = ((long)buf[bf.Bot] * d.Twiddles[bf.TwiddleIndex]) % d.Modulus;
                nxt[bf.Top] = (int)((u + v) % d.Modulus);
                nxt[bf.Bot] = (int)((u + d.Modulus - v) % d.Modulus);
            }
            buf = nxt;
        }
        return buf;
    }

    private static string EmitNtt(NttDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire start,");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    input wire [{d.DataWidth - 1}:0] in_{i},");
        sb.AppendLine("    output reg done,");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    output wire [{d.DataWidth - 1}:0] out_{i}{(i + 1 < d.Size ? "," : "")}");
        sb.AppendLine(");");
        sb.AppendLine($"    reg [{d.DataWidth - 1}:0] buf_mem [0:{d.Size - 1}]; reg busy; reg [3:0] stage;");
        sb.AppendLine("    reg [31:0] u_v, t_v; integer idx;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    assign out_{i} = buf_mem[{i}];");
        sb.AppendLine("    always @(posedge clk) begin");
        sb.AppendLine($"        if (rst) begin done <= 0; busy <= 0; stage <= 0; for (idx=0; idx<{d.Size}; idx=idx+1) buf_mem[idx] <= 0; end");
        sb.AppendLine("        else begin done <= 0;");
        sb.AppendLine("            if (!busy && start) begin");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"                buf_mem[{i}] <= in_{d.BitReversal[i]} % {d.Modulus};");
        sb.AppendLine("                busy <= 1; stage <= 0;");
        sb.AppendLine("            end else if (busy) begin case (stage)");
        for (int s = 0; s < d.LogN; s++)
        {
            sb.AppendLine($"                4'd{s}: begin");
            foreach (var bf in d.Stages[s])
            {
                int w = d.Twiddles[bf.TwiddleIndex];
                sb.AppendLine($"                    u_v = buf_mem[{bf.Top}]; t_v = (buf_mem[{bf.Bot}] * {w}) % {d.Modulus};");
                sb.AppendLine($"                    buf_mem[{bf.Top}] <= (u_v + t_v) % {d.Modulus};");
                sb.AppendLine($"                    buf_mem[{bf.Bot}] <= (u_v + {d.Modulus} - t_v) % {d.Modulus};");
            }
            sb.AppendLine(s + 1 == d.LogN ? "                    busy <= 0; done <= 1;" : $"                    stage <= 4'd{s + 1};");
            sb.AppendLine("                end");
        }
        sb.AppendLine("                default: busy <= 0; endcase end");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitNttTb(NttDesign d)
    {
        var vec = Enumerable.Range(0, d.Size).Select(i => (i + 1) % d.Modulus).ToArray();
        var exp = RunNttGolden(d, vec);
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine("    reg clk=0, rst=1, start=0; wire done;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    reg [{d.DataWidth - 1}:0] in_{i}=0; wire [{d.DataWidth - 1}:0] out_{i};");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.start(start),.done(done)");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        ,.in_{i}(in_{i}),.out_{i}(out_{i})");
        sb.AppendLine("    );");
        sb.AppendLine("    integer errors = 0;");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); start = 1;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        in_{i} = {vec[i]};");
        sb.AppendLine($"        @(posedge clk); @(negedge clk); start = 0; repeat({d.LogN}) @(posedge clk); #1;");
        sb.AppendLine("        if (!done) errors = errors + 1;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        if (out_{i} !== {exp[i]}) errors = errors + 1;");
        sb.AppendLine($"        if (errors == 0) $display(\"PASS: {d.ModuleName}\"); else $fatal(1); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    // 5. CORDIC Rotation Engine
    internal static (int X, int Y, int Z) RunCordicGolden(CordicDesign d, int x0, int y0, int z0)
    {
        int x = x0, y = y0, z = z0;
        for (int i = 0; i < d.Iterations; i++)
        {
            int sh = d.Shifts[i];
            int nx, ny, nz;
            if (z >= 0) { nx = x - (y >> sh); ny = y + (x >> sh); nz = z - d.AtanTable[i]; }
            else { nx = x + (y >> sh); ny = y - (x >> sh); nz = z + d.AtanTable[i]; }
            x = nx; y = ny; z = nz;
        }
        return (x, y, z);
    }

    private static string EmitCordic(CordicDesign d)
    {
        int w = d.DataWidth;
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        sb.AppendLine($"    input wire signed [{w - 1}:0] x_in, input wire signed [{w - 1}:0] y_in, input wire signed [{w - 1}:0] z_in,");
        sb.AppendLine($"    output wire out_valid, output wire signed [{w - 1}:0] x_out, output wire signed [{w - 1}:0] y_out, output wire signed [{w - 1}:0] z_out);");
        sb.AppendLine($"    wire v_0 = in_valid; wire signed [{w - 1}:0] x_0 = x_in, y_0 = y_in, z_0 = z_in;");
        for (int i = 0; i < d.Iterations; i++)
        {
            int sh = d.Shifts[i];
            sb.AppendLine($"    reg v_{i + 1}; reg signed [{w - 1}:0] x_{i + 1}, y_{i + 1}, z_{i + 1};");
            sb.AppendLine("    always @(posedge clk) begin");
            sb.AppendLine($"        if (rst) begin v_{i + 1} <= 0; x_{i + 1} <= 0; y_{i + 1} <= 0; z_{i + 1} <= 0; end");
            sb.AppendLine($"        else begin v_{i + 1} <= v_{i};");
            sb.AppendLine($"            if (z_{i} >= 0) begin x_{i + 1} <= x_{i} - (y_{i} >>> {sh}); y_{i + 1} <= y_{i} + (x_{i} >>> {sh}); z_{i + 1} <= z_{i} - {w}'sd{d.AtanTable[i]}; end");
            sb.AppendLine($"            else begin x_{i + 1} <= x_{i} + (y_{i} >>> {sh}); y_{i + 1} <= y_{i} - (x_{i} >>> {sh}); z_{i + 1} <= z_{i} + {w}'sd{d.AtanTable[i]}; end");
            sb.AppendLine("        end");
            sb.AppendLine("    end");
        }
        sb.AppendLine($"    assign out_valid = v_{d.Iterations}; assign x_out = x_{d.Iterations}; assign y_out = y_{d.Iterations}; assign z_out = z_{d.Iterations};");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitCordicTb(CordicDesign d)
    {
        var (ex, ey, ez) = RunCordicGolden(d, 1000, 0, d.AtanTable[0]);
        return $$"""
            `timescale 1ns/1ps
            module {{d.ModuleName}}_tb;
                reg clk=0, rst=1, in_valid=0;
                reg signed [{{d.DataWidth - 1}}:0] x_in=0, y_in=0, z_in=0;
                wire out_valid; wire signed [{{d.DataWidth - 1}}:0] x_out, y_out, z_out;
                always #5 clk = ~clk;
                {{d.ModuleName}} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.x_in(x_in),.y_in(y_in),.z_in(z_in),.out_valid(out_valid),.x_out(x_out),.y_out(y_out),.z_out(z_out));
                initial begin
                    repeat(2) @(posedge clk); rst = 0;
                    @(negedge clk); in_valid = 1; x_in = 1000; y_in = 0; z_in = {{d.AtanTable[0]}};
                    @(posedge clk); @(negedge clk); in_valid = 0;
                    repeat({{d.Iterations - 1}}) @(posedge clk); #1;
                    if (!out_valid || x_out !== {{ex}} || y_out !== {{ey}} || z_out !== {{ez}}) begin
                        $display("FAIL: got (%0d,%0d,%0d) exp ({{ex}},{{ey}},{{ez}})", x_out, y_out, z_out); $fatal(1);
                    end
                    $display("PASS: {{d.ModuleName}}"); $finish;
                end
            endmodule
            """;
    }

    // 6. CIC Decimator
    internal static List<long> RunCicGolden(CicDesign d, int[] samples)
    {
        var integ = new long[d.Stages];
        var combPrev = new long[d.Stages];
        var outputs = new List<long>();
        int cnt = 0;
        foreach (int x in samples)
        {
            long v = x;
            for (int s = 0; s < d.Stages; s++) { integ[s] += v; v = integ[s]; }
            if (cnt == d.Decimation - 1)
            {
                cnt = 0;
                long c = v;
                for (int s = 0; s < d.Stages; s++) { long diff = c - combPrev[s]; combPrev[s] = c; c = diff; }
                outputs.Add(c);
            }
            else cnt++;
        }
        return outputs;
    }

    private static string EmitCic(CicDesign d)
    {
        int w = d.DataWidth, ww = d.WorkWidth;
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        sb.AppendLine($"    input wire signed [{w - 1}:0] x, output reg out_valid, output reg signed [{ww - 1}:0] y);");
        for (int s = 0; s < d.Stages; s++)
        {
            sb.AppendLine($"    reg signed [{ww - 1}:0] integ_{s}; reg signed [{ww - 1}:0] comb_d_{s};");
            sb.AppendLine($"    reg signed [{ww - 1}:0] integ_n_{s}; reg signed [{ww - 1}:0] comb_v_{s};");
        }
        sb.AppendLine("    reg [7:0] dec_cnt;");
        sb.AppendLine("    always @(posedge clk) begin");
        sb.AppendLine("        if (rst) begin out_valid <= 0; y <= 0; dec_cnt <= 0;");
        for (int s = 0; s < d.Stages; s++) sb.AppendLine($"            integ_{s} <= 0; comb_d_{s} <= 0;");
        sb.AppendLine("        end else begin out_valid <= 0;");
        sb.AppendLine("            if (in_valid) begin");
        sb.AppendLine($"                integ_n_0 = integ_0 + {{{{{ww - w}{{x[{w - 1}]}}}}, x}};");
        for (int s = 1; s < d.Stages; s++) sb.AppendLine($"                integ_n_{s} = integ_{s} + integ_n_{s - 1};");
        for (int s = 0; s < d.Stages; s++) sb.AppendLine($"                integ_{s} <= integ_n_{s};");
        sb.AppendLine($"                if (dec_cnt == 8'd{d.Decimation - 1}) begin");
        sb.AppendLine("                    dec_cnt <= 0;");
        sb.AppendLine($"                    comb_v_0 = integ_n_{d.Stages - 1} - comb_d_0; comb_d_0 <= integ_n_{d.Stages - 1};");
        for (int s = 1; s < d.Stages; s++)
            sb.AppendLine($"                    comb_v_{s} = comb_v_{s - 1} - comb_d_{s}; comb_d_{s} <= comb_v_{s - 1};");
        sb.AppendLine($"                    y <= comb_v_{d.Stages - 1}; out_valid <= 1'b1;");
        sb.AppendLine("                end else dec_cnt <= dec_cnt + 1;");
        sb.AppendLine("            end");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitCicTb(CicDesign d)
    {
        var samples = Enumerable.Repeat(10, d.Decimation * 3).ToArray();
        var exp = RunCicGolden(d, samples);
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine($"    reg clk=0, rst=1, in_valid=0; reg signed [{d.DataWidth - 1}:0] x=0; wire out_valid; wire signed [{d.WorkWidth - 1}:0] y;");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.x(x),.out_valid(out_valid),.y(y));");
        sb.AppendLine("    integer errors = 0, out_idx = 0;");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0;");
        int oi = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            sb.AppendLine($"        @(negedge clk); in_valid = 1; x = {samples[i]}; @(posedge clk); #1;");
            if ((i + 1) % d.Decimation == 0)
                sb.AppendLine($"        if (!out_valid || y !== {exp[oi++]}) errors = errors + 1;");
        }
        sb.AppendLine($"        if (errors == 0) $display(\"PASS: {d.ModuleName}\"); else $fatal(1); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    // 7. Parallel CRC
    internal static uint RunCrcGolden(CrcDesign d, uint state, uint data)
    {
        uint mask = (1U << d.CrcWidth) - 1U;
        uint st = state & mask;
        for (int b = d.DataWidth - 1; b >= 0; b--)
        {
            uint fb = ((st >> (d.CrcWidth - 1)) ^ ((data >> b) & 1U)) & 1U;
            st = ((st << 1) & mask) ^ (fb != 0 ? (uint)d.Polynomial & mask : 0U);
        }
        return st;
    }

    private static string EmitCrc(CrcDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        sb.AppendLine($"    input wire [{d.DataWidth - 1}:0] data_in, output reg [{d.CrcWidth - 1}:0] crc_out);");
        sb.AppendLine($"    wire [{d.CrcWidth - 1}:0] crc_next;");
        for (int r = 0; r < d.CrcWidth; r++)
        {
            var terms = d.StateRows[r].Select(s => $"crc_out[{s}]").Concat(d.DataRows[r].Select(k => $"data_in[{k}]")).ToArray();
            sb.AppendLine($"    assign crc_next[{r}] = {(terms.Length == 0 ? "1'b0" : string.Join(" ^ ", terms))};");
        }
        sb.AppendLine($"    always @(posedge clk) begin if (rst) crc_out <= {d.CrcWidth}'d0; else if (in_valid) crc_out <= crc_next; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitCrcTb(CrcDesign d)
    {
        uint exp1 = RunCrcGolden(d, 0, 0xA5);
        uint exp2 = RunCrcGolden(d, exp1, 0x3C);
        return $$"""
            `timescale 1ns/1ps
            module {{d.ModuleName}}_tb;
                reg clk=0, rst=1, in_valid=0; reg [{{d.DataWidth - 1}}:0] data_in=0; wire [{{d.CrcWidth - 1}}:0] crc_out;
                always #5 clk = ~clk;
                {{d.ModuleName}} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.data_in(data_in),.crc_out(crc_out));
                initial begin
                    repeat(2) @(posedge clk); rst = 0;
                    @(negedge clk); in_valid = 1; data_in = {{d.DataWidth}}'hA5; @(posedge clk); #1;
                    if (crc_out !== {{d.CrcWidth}}'d{{exp1}}) $fatal(1);
                    @(negedge clk); data_in = {{d.DataWidth}}'h3C; @(posedge clk); #1;
                    if (crc_out !== {{d.CrcWidth}}'d{{exp2}}) $fatal(1);
                    $display("PASS: {{d.ModuleName}}"); $finish;
                end
            endmodule
            """;
    }

    // 8. Reed-Solomon GF(2^m) Constant Multiplier
    internal static int RunRsGolden(RsDesign d, int x)
    {
        int res = 0;
        for (int r = 0; r < d.SymbolBits; r++)
        {
            int bit = 0;
            foreach (int c in d.XorRows[r]) bit ^= (x >> c) & 1;
            res |= bit << r;
        }
        return res;
    }

    private static string EmitRs(RsDesign d)
    {
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        sb.AppendLine($"    input wire [{d.SymbolBits - 1}:0] sym_in, output reg out_valid, output reg [{d.SymbolBits - 1}:0] sym_out);");
        sb.AppendLine($"    wire [{d.SymbolBits - 1}:0] prod;");
        for (int r = 0; r < d.SymbolBits; r++)
        {
            var terms = d.XorRows[r].Select(c => $"sym_in[{c}]").ToArray();
            sb.AppendLine($"    assign prod[{r}] = {(terms.Length == 0 ? "1'b0" : string.Join(" ^ ", terms))};");
        }
        sb.AppendLine($"    always @(posedge clk) begin if (rst) begin out_valid <= 0; sym_out <= 0; end else begin out_valid <= in_valid; sym_out <= prod; end end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitRsTb(RsDesign d)
    {
        int exp = RunRsGolden(d, 0x15 & ((1 << d.SymbolBits) - 1));
        int inp = 0x15 & ((1 << d.SymbolBits) - 1);
        return $$"""
            `timescale 1ns/1ps
            module {{d.ModuleName}}_tb;
                reg clk=0, rst=1, in_valid=0; reg [{{d.SymbolBits - 1}}:0] sym_in=0; wire out_valid; wire [{{d.SymbolBits - 1}}:0] sym_out;
                always #5 clk = ~clk;
                {{d.ModuleName}} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.sym_in(sym_in),.out_valid(out_valid),.sym_out(sym_out));
                initial begin
                    repeat(2) @(posedge clk); rst = 0;
                    @(negedge clk); in_valid = 1; sym_in = {{d.SymbolBits}}'d{{inp}}; @(posedge clk); #1;
                    if (!out_valid || sym_out !== {{d.SymbolBits}}'d{{exp}}) $fatal(1);
                    $display("PASS: {{d.ModuleName}}"); $finish;
                end
            endmodule
            """;
    }

    // 9. Viterbi / Convolutional Encoder
    private static string EmitViterbi(ViterbiDesign d)
    {
        int stW = Math.Max(1, d.ConstraintLength - 1);
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        sb.AppendLine("    input wire in_bit, output reg out_valid, output reg [1:0] code_out);");
        sb.AppendLine($"    reg [{stW - 1}:0] state;");
        sb.AppendLine("    always @(posedge clk) begin");
        sb.AppendLine($"        if (rst) begin state <= 0; out_valid <= 0; code_out <= 0; end");
        sb.AppendLine("        else begin out_valid <= in_valid; if (in_valid) begin case (state)");
        for (int s = 0; s < d.NumStates; s++)
        {
            var e = d.Table[s];
            sb.AppendLine($"            {stW}'d{s}: begin state <= in_bit ? {stW}'d{e.NextState1} : {stW}'d{e.NextState0}; code_out <= in_bit ? 2'd{e.Out1} : 2'd{e.Out0}; end");
        }
        sb.AppendLine("            default: begin state <= 0; code_out <= 0; end");
        sb.AppendLine("        endcase end end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitViterbiTb(ViterbiDesign d)
    {
        int[] bits = [1, 0, 1, 1, 0, 0];
        var exp = new int[bits.Length];
        int st = 0;
        for (int i = 0; i < bits.Length; i++)
        {
            var e = d.Table[st];
            exp[i] = bits[i] == 1 ? e.Out1 : e.Out0;
            st = bits[i] == 1 ? e.NextState1 : e.NextState0;
        }
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine("    reg clk=0, rst=1, in_valid=0, in_bit=0; wire out_valid; wire [1:0] code_out;");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.in_bit(in_bit),.out_valid(out_valid),.code_out(code_out));");
        sb.AppendLine("    integer errors = 0;");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0;");
        for (int i = 0; i < bits.Length; i++)
            sb.AppendLine($"        @(negedge clk); in_valid=1; in_bit={bits[i]}; @(posedge clk); #1; if (!out_valid || code_out !== 2'd{exp[i]}) errors = errors + 1;");
        sb.AppendLine($"        if (errors == 0) $display(\"PASS: {d.ModuleName}\"); else $fatal(1); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    // 10. Multi-Operand Balanced Compressor Tree
    private static string EmitCompressor(CompressorDesign d)
    {
        string sk = SignKw(d.Signed);
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        for (int i = 0; i < d.Operands; i++) sb.AppendLine($"    input wire {sk}[{d.DataWidth - 1}:0] in_{i},");
        sb.AppendLine($"    output reg out_valid, output reg {sk}[{d.OutWidth - 1}:0] sum_out);");
        for (int i = 0; i < d.Operands; i++)
        {
            string ext = d.Signed ? $"{{{{{d.OutWidth - d.DataWidth}{{in_{i}[{d.DataWidth - 1}]}}}}, in_{i}}}" : $"{{{{{d.OutWidth - d.DataWidth}{{1'b0}}}}, in_{i}}}";
            sb.AppendLine($"    wire {sk}[{d.OutWidth - 1}:0] l0_{i} = {ext};");
        }
        int prevCount = d.Operands;
        for (int l = 0; l < d.Layers.Count; l++)
        {
            var pairs = d.Layers[l];
            for (int p = 0; p < pairs.Count; p++)
                sb.AppendLine($"    wire {sk}[{d.OutWidth - 1}:0] l{l + 1}_{p} = l{l}_{pairs[p].Lhs} + l{l}_{pairs[p].Rhs};");
            if (prevCount % 2 == 1)
                sb.AppendLine($"    wire {sk}[{d.OutWidth - 1}:0] l{l + 1}_{pairs.Count} = l{l}_{prevCount - 1};");
            prevCount = d.LayerCounts[l];
        }
        sb.AppendLine($"    always @(posedge clk) begin if (rst) begin out_valid <= 0; sum_out <= 0; end else begin out_valid <= in_valid; sum_out <= l{d.Layers.Count}_0; end end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitCompressorTb(CompressorDesign d)
    {
        string sk = SignKw(d.Signed);
        var vals = Enumerable.Range(0, d.Operands).Select(i => d.Signed ? (i % 2 == 0 ? i + 5 : -(i + 2)) : i + 3).ToArray();
        int exp = vals.Sum();
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine("    reg clk=0, rst=1, in_valid=0; wire out_valid;");
        for (int i = 0; i < d.Operands; i++) sb.AppendLine($"    reg {sk}[{d.DataWidth - 1}:0] in_{i}=0;");
        sb.AppendLine($"    wire {sk}[{d.OutWidth - 1}:0] sum_out;");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.out_valid(out_valid),.sum_out(sum_out)");
        for (int i = 0; i < d.Operands; i++) sb.AppendLine($"        ,.in_{i}(in_{i})");
        sb.AppendLine("    );");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); in_valid = 1;");
        for (int i = 0; i < d.Operands; i++) sb.AppendLine($"        in_{i} = {vals[i]};");
        sb.AppendLine($"        @(posedge clk); #1; if (!out_valid || $signed(sum_out) !== {exp}) $fatal(1);");
        sb.AppendLine($"        $display(\"PASS: {d.ModuleName}\"); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    // 11. Sorting-Network Median Filter
    private static string EmitMedian(MedianDesign d)
    {
        string sk = SignKw(d.Signed);
        int w = d.DataWidth;
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire in_valid,");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    input wire {sk}[{w - 1}:0] in_{i},");
        sb.AppendLine($"    output reg out_valid, output reg {sk}[{w - 1}:0] median_out);");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    wire {sk}[{w - 1}:0] s0_{i} = in_{i};");
        for (int s = 0; s < d.Stages.Count; s++)
        {
            foreach (var cmp in d.Stages[s])
            {
                string cond = cmp.Ascending ? $"s{s}_{cmp.Lo} > s{s}_{cmp.Hi}" : $"s{s}_{cmp.Lo} < s{s}_{cmp.Hi}";
                sb.AppendLine($"    wire {sk}[{w - 1}:0] s{s + 1}_{cmp.Lo} = ({cond}) ? s{s}_{cmp.Hi} : s{s}_{cmp.Lo};");
                sb.AppendLine($"    wire {sk}[{w - 1}:0] s{s + 1}_{cmp.Hi} = ({cond}) ? s{s}_{cmp.Lo} : s{s}_{cmp.Hi};");
            }
        }
        sb.AppendLine($"    always @(posedge clk) begin if (rst) begin out_valid <= 0; median_out <= 0; end else begin out_valid <= in_valid; median_out <= s{d.Stages.Count}_{d.MedianIndex}; end end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitMedianTb(MedianDesign d)
    {
        string sk = SignKw(d.Signed);
        var vals = Enumerable.Range(0, d.Size).Select(i => (i * 7 + 3) % 29).ToArray();
        int exp = vals.OrderBy(v => v).ElementAt(d.MedianIndex);
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine($"    reg clk=0, rst=1, in_valid=0; wire out_valid; wire {sk}[{d.DataWidth - 1}:0] median_out;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"    reg {sk}[{d.DataWidth - 1}:0] in_{i}=0;");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.in_valid(in_valid),.out_valid(out_valid),.median_out(median_out)");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        ,.in_{i}(in_{i})");
        sb.AppendLine("    );");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0; @(negedge clk); in_valid = 1;");
        for (int i = 0; i < d.Size; i++) sb.AppendLine($"        in_{i} = {vals[i]};");
        sb.AppendLine($"        @(posedge clk); #1; if (!out_valid || median_out !== {exp}) $fatal(1);");
        sb.AppendLine($"        $display(\"PASS: {d.ModuleName}\"); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    // 12. Exact FFT/NTT-Based Large-Integer Multiplier
    private static string EmitFftMul(FftMulDesign d)
    {
        int q = d.Modulus;
        var sb = new StringBuilder();
        sb.AppendLine($"// Auto-generated by HDLGen (Dafny-verified Exact FFT/NTT Integer Multiplier)");
        sb.AppendLine($"// {d.OperandBits}x{d.OperandBits} -> {d.ProductBits} bits via {d.Size}-point NTT mod {q} ({d.Limbs} limbs of {d.LimbBits}b)");
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName} (input wire clk, input wire rst, input wire start,");
        sb.AppendLine($"    input wire [{d.OperandBits - 1}:0] a, input wire [{d.OperandBits - 1}:0] b,");
        sb.AppendLine($"    output reg done, output reg [{d.ProductBits - 1}:0] product);");
        sb.AppendLine($"    reg [31:0] buf_a [0:{d.Size - 1}];");
        sb.AppendLine($"    reg [31:0] buf_b [0:{d.Size - 1}];");
        sb.AppendLine($"    reg [31:0] buf_c [0:{d.Size - 1}];");
        sb.AppendLine("    reg busy; reg [1:0] phase; reg [3:0] stage;");
        sb.AppendLine("    reg [63:0] ua, va, ub, vb, uc, vc, acc, limb_v; integer idx;");
        sb.AppendLine("    always @(posedge clk) begin");
        sb.AppendLine($"        if (rst) begin done <= 0; busy <= 0; phase <= 0; stage <= 0; product <= 0;");
        sb.AppendLine($"            for (idx=0; idx<{d.Size}; idx=idx+1) begin buf_a[idx] <= 0; buf_b[idx] <= 0; buf_c[idx] <= 0; end");
        sb.AppendLine("        end else begin done <= 0;");
        sb.AppendLine("            if (!busy && start) begin");
        for (int i = 0; i < d.Size; i++)
        {
            int br = d.BitReversal[i];
            if (br < d.Limbs)
            {
                int lo = br * d.LimbBits;
                int hi = lo + d.LimbBits - 1;
                sb.AppendLine($"                buf_a[{i}] <= a[{hi}:{lo}]; buf_b[{i}] <= b[{hi}:{lo}];");
            }
            else
            {
                sb.AppendLine($"                buf_a[{i}] <= 32'd0; buf_b[{i}] <= 32'd0;");
            }
        }
        sb.AppendLine("                busy <= 1; phase <= 2'd0; stage <= 4'd0;");
        sb.AppendLine("            end else if (busy) begin case (phase)");
        // Phase 0: Forward NTT on A and B
        sb.AppendLine("                2'd0: begin case (stage)");
        for (int s = 0; s < d.LogN; s++)
        {
            sb.AppendLine($"                    4'd{s}: begin");
            foreach (var bf in d.Stages[s])
            {
                int w = d.FwdTwiddles[bf.TwiddleIndex];
                sb.AppendLine($"                        ua = buf_a[{bf.Top}]; va = (buf_a[{bf.Bot}] * 64'd{w}) % 64'd{q};");
                sb.AppendLine($"                        buf_a[{bf.Top}] <= (ua + va) % 64'd{q}; buf_a[{bf.Bot}] <= (ua + 64'd{q} - va) % 64'd{q};");
                sb.AppendLine($"                        ub = buf_b[{bf.Top}]; vb = (buf_b[{bf.Bot}] * 64'd{w}) % 64'd{q};");
                sb.AppendLine($"                        buf_b[{bf.Top}] <= (ub + vb) % 64'd{q}; buf_b[{bf.Bot}] <= (ub + 64'd{q} - vb) % 64'd{q};");
            }
            sb.AppendLine(s + 1 == d.LogN ? "                        phase <= 2'd1; stage <= 4'd0;" : $"                        stage <= 4'd{s + 1};");
            sb.AppendLine("                    end");
        }
        sb.AppendLine("                    default: phase <= 2'd1; endcase end");
        // Phase 1: Pointwise multiply + bit-reversed load for INTT
        sb.AppendLine("                2'd1: begin");
        for (int i = 0; i < d.Size; i++)
        {
            int br = d.BitReversal[i];
            sb.AppendLine($"                    buf_c[{i}] <= (buf_a[{br}] * 64'd1 * buf_b[{br}]) % 64'd{q};");
        }
        sb.AppendLine("                    phase <= 2'd2; stage <= 4'd0; end");
        // Phase 2: Inverse NTT on C
        sb.AppendLine("                2'd2: begin case (stage)");
        for (int s = 0; s < d.LogN; s++)
        {
            sb.AppendLine($"                    4'd{s}: begin");
            foreach (var bf in d.Stages[s])
            {
                int w = d.InvTwiddles[bf.TwiddleIndex];
                sb.AppendLine($"                        uc = buf_c[{bf.Top}]; vc = (buf_c[{bf.Bot}] * 64'd{w}) % 64'd{q};");
                sb.AppendLine($"                        buf_c[{bf.Top}] <= (uc + vc) % 64'd{q}; buf_c[{bf.Bot}] <= (uc + 64'd{q} - vc) % 64'd{q};");
            }
            sb.AppendLine(s + 1 == d.LogN ? "                        phase <= 2'd3; stage <= 4'd0;" : $"                        stage <= 4'd{s + 1};");
            sb.AppendLine("                    end");
        }
        sb.AppendLine("                    default: phase <= 2'd3; endcase end");
        // Phase 3: InvN scaling + base-2^limbBits carry propagation
        sb.AppendLine("                2'd3: begin acc = 64'd0;");
        for (int k = 0; k < d.Size; k++)
            sb.AppendLine($"                    limb_v = (buf_c[{k}] * 64'd{d.InvN}) % 64'd{q}; acc = acc + (limb_v << {k * d.LimbBits});");
        sb.AppendLine($"                    product <= acc[{d.ProductBits - 1}:0]; done <= 1'b1; busy <= 1'b0; end");
        sb.AppendLine("                endcase end");
        sb.AppendLine("        end");
        sb.AppendLine("    end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }

    private static string EmitFftMulTb(FftMulDesign d)
    {
        int latency = 2 * d.LogN + 2;
        uint mask = (1U << d.OperandBits) - 1U;
        (uint A, uint B)[] cases = [(0, 0), (1, 1), (13, 29), (255, 255), (0x1234U & mask, 0x5678U & mask), (mask, mask)];
        var sb = new StringBuilder();
        sb.AppendLine("`timescale 1ns/1ps");
        sb.AppendLine($"module {d.ModuleName}_tb;");
        sb.AppendLine($"    reg clk=0, rst=1, start=0; reg [{d.OperandBits - 1}:0] a=0, b=0;");
        sb.AppendLine($"    wire done; wire [{d.ProductBits - 1}:0] product;");
        sb.AppendLine("    always #5 clk = ~clk;");
        sb.AppendLine($"    {d.ModuleName} dut(.clk(clk),.rst(rst),.start(start),.a(a),.b(b),.done(done),.product(product));");
        sb.AppendLine("    integer errors = 0;");
        sb.AppendLine("    initial begin repeat(2) @(posedge clk); rst = 0;");
        foreach (var (av, bv) in cases)
        {
            ulong exp = (ulong)av * bv;
            sb.AppendLine($"        @(negedge clk); start = 1; a = {d.OperandBits}'d{av}; b = {d.OperandBits}'d{bv};");
            sb.AppendLine($"        @(posedge clk); @(negedge clk); start = 0; repeat({latency}) @(posedge clk); #1;");
            sb.AppendLine($"        if (!done || product !== {d.ProductBits}'d{exp}) begin $display(\"FAIL: %0d*%0d got %0d exp {exp} done=%0d\", a, b, product, done); errors = errors + 1; end");
        }
        sb.AppendLine($"        if (errors == 0) $display(\"PASS: {d.ModuleName} ({cases.Length} products)\"); else $fatal(1); $finish; end");
        sb.AppendLine("endmodule");
        return sb.ToString();
    }
}
