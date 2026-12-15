using System.Globalization;
using System.Numerics;
using System.Text;
using HDLGen.Core.Backends;
using HDLGen.Core.Ir;

namespace HDLGen.Core.Reporting;

/// <summary>
/// Generates a standalone, zero-dependency interactive HTML/SVG visualization & plot dashboard
/// for any of the 18 Dafny-verified hardware designs.
/// </summary>
public static class ReportGenerator
{
    public static string GenerateHtml(HardwareDesign design)
    {
        var (subtitle, metrics, svgBody) = design switch
        {
            McmDesign d => ("Multiplierless Constant Multiplication (Hcub Distance-1 + CSD/CSE)",
                $"Constants: {d.Graph.TargetConstants.Count} | Nodes: {d.Graph.Nodes.Count} | Adders/Subs: {d.Graph.AdderCount} | Multipliers: 0",
                RenderMcmDagSvg(d.Graph)),
            MmcmDesign d => ("Time-Multiplexed MCM (shared adder/mux block)",
                $"Constants: {d.Graph.TargetConstants.Count} | SelBits: {d.SelWidth} | Adders/Subs: {d.Graph.AdderCount} | Multipliers: 0",
                RenderMcmDagSvg(d.Graph)),
            FirDesign d => ("Multiplierless Transposed Direct Form FIR Filter",
                $"Taps: {d.Coefficients.Count} | Accumulator: {d.AccumulatorWidth}b | MCM Adders: {d.MultiplierBlock.AdderCount} | Multipliers: 0",
                RenderFilterPlotsSvg(d.Coefficients.Select(c => (double)c).ToArray(), [1.0], d.ModuleName)),
            IirDesign d => ("Multiplierless Transposed Direct Form II IIR Filter",
                $"B Taps: {d.B.Count} | A Feedback: {d.AFeedback.Count} | FracBits: {d.FractionalBits} | Multipliers: 0",
                RenderFilterPlotsSvg(d.B.Select(c => (double)c).ToArray(), new[] { 1.0 }.Concat(d.AFeedback.Select(a => a / Math.Pow(2, d.FractionalBits))).ToArray(), d.ModuleName)),
            CicDesign d => ("Multiplierless Cascaded Integrator-Comb (CIC) Decimator",
                $"Stages: {d.Stages} | Decimation: {d.Decimation} | Hogenauer WorkWidth: {d.WorkWidth}b",
                RenderStemPlotSvg("CIC Decimated Step Response", VerilogBackend.RunCicGolden(d, Enumerable.Repeat(10, d.Decimation * 8).ToArray()).Select(v => (double)v).ToArray(), "#38bdf8")),
            SortDesign d => ("Bitonic Sorting Network",
                $"Size: {d.Size} | Stages: {d.Stages.Count} | Comparators: {d.Stages.Sum(s => s.Count)} | Pipelined: {d.Pipelined}",
                RenderSortNetworkSvg(d.Size, d.Stages)),
            MedianDesign d => ("Sorting-Network Median Filter",
                $"Window: {d.Size} | Stages: {d.Stages.Count} | Median Index: {d.MedianIndex}",
                RenderSortNetworkSvg(d.Size, d.Stages, d.MedianIndex)),
            PermDesign d => ($"Streaming Permutation ({d.Mode})",
                $"Size: {d.Size} | Bijection Verified in Dafny",
                RenderPermSvg(d.Map)),
            FftDesign d => ($"Radix-2 DIT {(d.Inverse ? "IFFT" : "FFT")} Core",
                $"N={d.Size} | Stages: {d.LogN} | TwiddleBits: {d.TwiddleBits} | Scaled: {d.Scaled}",
                RenderFftSpectrumSvg(d)),
            OfdmDesign d => ("Optical OFDM Transmitter (IFFT + Cyclic Prefix)",
                $"Subcarriers: {d.Size} | CP: {d.CpLength} | FrameLength: {d.FrameLength}",
                RenderOfdmFrameSvg(d)),
            WhtDesign d => ("Multiplierless Walsh-Hadamard Transform",
                $"N={d.Size} | Stages: {d.LogN} | Multipliers: 0",
                RenderStemPlotSvg("WHT Output for Ramp Input [1..N]", VerilogBackend.RunWhtGolden(d, Enumerable.Range(1, d.Size).ToArray()).Select(v => (double)v).ToArray(), "#a78bfa")),
            NttDesign d => ($"Number Theoretic Transform over Z_{d.Modulus}",
                $"N={d.Size} | Modulus q={d.Modulus} | Primitive Root={d.Root}",
                RenderStemPlotSvg($"NTT Bins (mod {d.Modulus})", VerilogBackend.RunNttGolden(d, Enumerable.Range(0, d.Size).Select(i => (i + 1) % d.Modulus).ToArray()).Select(v => (double)v).ToArray(), "#34d399")),
            CordicDesign d => ("Pipelined Shift-and-Add CORDIC Rotation Engine",
                $"Iterations: {d.Iterations} | DataWidth: {d.DataWidth}b | Multipliers: 0",
                RenderCordicTrajectorySvg(d)),
            LdpcDesign d => ("CPA-Structured LDPC Parity-Check Core",
                $"Blocks: {d.NumCheckBlocks}x{d.NumVarBlocks} | Circulant p={d.CirculantSize} | Checks: {d.NumChecks} | Vars: {d.NumVars}",
                RenderMatrixHeatmapSvg($"LDPC Parity-Check Matrix H ({d.NumChecks} x {d.NumVars})", d.NumChecks, d.NumVars, d.CheckEquations)),
            CrcDesign d => ("Parallel Unrolled CRC Matrix",
                $"CRC Width: {d.CrcWidth} | Data Width: {d.DataWidth} | Poly: 0x{d.Polynomial:X}",
                RenderMatrixHeatmapSvg($"CRC-Data XOR Matrix ({d.CrcWidth} x {d.DataWidth})", d.CrcWidth, d.DataWidth, d.DataRows)),
            RsDesign d => ($"Reed-Solomon GF(2^{d.SymbolBits}) Constant Multiplier",
                $"SymbolBits: {d.SymbolBits} | PrimPoly: 0x{d.PrimitivePoly:X} | Constant: 0x{d.Constant:X}",
                RenderMatrixHeatmapSvg($"GF(2^{d.SymbolBits}) XOR Matrix", d.SymbolBits, d.SymbolBits, d.XorRows)),
            ViterbiDesign d => ("Rate-1/2 Convolutional / Viterbi Trellis",
                $"Constraint K={d.ConstraintLength} | States: {d.NumStates} | G0={d.G0}, G1={d.G1}",
                RenderViterbiTrellisSvg(d)),
            CompressorDesign d => ("Multi-Operand Balanced Compressor Tree",
                $"Operands: {d.Operands} | Tree Depth: {d.Layers.Count} | OutWidth: {d.OutWidth}b",
                RenderCompressorTreeSvg(d)),
            FftMulDesign d => ("Exact FFT/NTT-Based Large-Integer Multiplier",
                $"{d.OperandBits}x{d.OperandBits} -> {d.ProductBits}b | N={d.Size} | Limbs={d.Limbs}x{d.LimbBits}b | Modulus q={d.Modulus} | Root={d.Root}",
                RenderStemPlotSvg($"Convolved Limbs for 0x1234 * 0x5678 (base 2^{d.LimbBits})",
                    Enumerable.Range(0, d.Size).Select(k =>
                    {
                        double sum = 0;
                        int mask = (1 << d.LimbBits) - 1;
                        for (int i = 0; i < d.Limbs; i++)
                        {
                            int j = k - i;
                            if (j >= 0 && j < d.Limbs)
                                sum += ((0x1234 >> (i * d.LimbBits)) & mask) * ((0x5678 >> (j * d.LimbBits)) & mask);
                        }
                        return sum;
                    }).ToArray(), "#34d399")),
            _ => ("Dafny-Verified Hardware Core", $"DataWidth: {design.DataWidth}b", "")
        };

        return $$"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
              <meta charset="utf-8" />
              <title>HDLGen Report — {{design.ModuleName}}</title>
              <style>
                body { font-family: system-ui, -apple-system, sans-serif; background: #0f172a; color: #e2e8f0; margin: 0; padding: 24px; }
                .card { background: #1e293b; border: 1px solid #334155; border-radius: 12px; padding: 20px; max-width: 1100px; margin: 0 auto 20px; box-shadow: 0 8px 24px rgba(0,0,0,0.3); }
                h1 { margin: 0 0 6px; font-size: 24px; color: #f8fafc; }
                .sub { color: #94a3b8; font-size: 14px; margin-bottom: 12px; }
                .badge { display: inline-block; background: #065f46; color: #a7f3d0; padding: 4px 10px; border-radius: 999px; font-size: 12px; font-weight: 600; margin-right: 8px; }
                .metrics { font-family: ui-monospace, monospace; background: #0f172a; padding: 10px 14px; border-radius: 8px; color: #38bdf8; font-size: 13px; margin-top: 10px; }
                svg { width: 100%; height: auto; display: block; background: #0b1220; border-radius: 8px; border: 1px solid #334155; }
              </style>
            </head>
            <body>
              <div class="card">
                <h1>{{design.ModuleName}}</h1>
                <div class="sub">{{subtitle}}</div>
                <span class="badge">Dafny 4.11 Formally Verified</span>
                <span class="badge">.NET 11 + CameoConfig</span>
                <span class="badge">Verilog · SharpTestBench · SharpHDL · Amaranth · SpinalHDL</span>
                <div class="metrics">{{metrics}}</div>
              </div>
              <div class="card">
                {{svgBody}}
              </div>
            </body>
            </html>
            """;
    }

    private static string F(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private static string RenderStemPlotSvg(string title, double[] values, string color)
    {
        int w = 960, h = 280, pad = 48;
        double maxAbs = values.Length == 0 ? 1 : Math.Max(1e-6, values.Max(Math.Abs));
        var sb = new StringBuilder();
        sb.AppendLine($"<svg viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine($"<text x='{pad}' y='24' fill='#f8fafc' font-size='14' font-weight='600'>{title}</text>");
        double midY = pad + (h - 2 * pad) / 2.0;
        sb.AppendLine($"<line x1='{pad}' y1='{F(midY)}' x2='{w - pad}' y2='{F(midY)}' stroke='#475569' stroke-dasharray='4,4'/>");
        double dx = (w - 2.0 * pad) / Math.Max(1, values.Length);
        for (int i = 0; i < values.Length; i++)
        {
            double x = pad + (i + 0.5) * dx;
            double y = midY - (values[i] / maxAbs) * ((h - 2 * pad) / 2.0 - 10);
            sb.AppendLine($"<line x1='{F(x)}' y1='{F(midY)}' x2='{F(x)}' y2='{F(y)}' stroke='{color}' stroke-width='2.5'/>");
            sb.AppendLine($"<circle cx='{F(x)}' cy='{F(y)}' r='4' fill='{color}'><title>[{i}] = {F(values[i])}</title></circle>");
        }
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string RenderFilterPlotsSvg(double[] b, double[] a, string name)
    {
        // Compute 32-sample impulse response + 64-bin magnitude response (dB)
        int nImp = 32;
        var h = new double[nImp];
        for (int n = 0; n < nImp; n++)
        {
            double acc = n < b.Length ? b[n] : 0;
            for (int k = 1; k < a.Length && k <= n; k++) acc -= a[k] * h[n - k];
            h[n] = acc / a[0];
        }
        int bins = 64;
        var magDb = new double[bins];
        for (int k = 0; k < bins; k++)
        {
            double omega = Math.PI * k / (bins - 1);
            Complex num = Complex.Zero, den = Complex.Zero;
            for (int i = 0; i < b.Length; i++) num += b[i] * Complex.Exp(new Complex(0, -omega * i));
            for (int i = 0; i < a.Length; i++) den += a[i] * Complex.Exp(new Complex(0, -omega * i));
            double mag = (num / den).Magnitude;
            magDb[k] = 20.0 * Math.Log10(Math.Max(mag, 1e-4));
        }
        var sb = new StringBuilder();
        sb.AppendLine(RenderStemPlotSvg($"{name} — Impulse Response h[n]", h, "#38bdf8"));
        sb.AppendLine("<div style='height:16px'></div>");
        sb.AppendLine(RenderLinePlotSvg($"{name} — Frequency Response |H(e^jω)| (dB, 0..π)", magDb, "#f472b6"));
        return sb.ToString();
    }

    private static string RenderLinePlotSvg(string title, double[] vals, string color)
    {
        int w = 960, h = 260, pad = 48;
        double minV = vals.Min(), maxV = Math.Max(minV + 1e-6, vals.Max());
        var pts = new StringBuilder();
        for (int i = 0; i < vals.Length; i++)
        {
            double x = pad + (w - 2.0 * pad) * i / Math.Max(1, vals.Length - 1);
            double y = h - pad - (h - 2.0 * pad) * (vals[i] - minV) / (maxV - minV);
            pts.Append($"{F(x)},{F(y)} ");
        }
        return $"""
            <svg viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg'>
              <text x='{pad}' y='24' fill='#f8fafc' font-size='14' font-weight='600'>{title}</text>
              <line x1='{pad}' y1='{h - pad}' x2='{w - pad}' y2='{h - pad}' stroke='#475569'/>
              <polyline fill='none' stroke='{color}' stroke-width='2.5' points='{pts}'/>
              <text x='{pad}' y='{pad + 4}' fill='#94a3b8' font-size='11'>{F(maxV)} dB</text>
              <text x='{pad}' y='{h - pad - 4}' fill='#94a3b8' font-size='11'>{F(minV)} dB</text>
            </svg>
            """;
    }

    private static string RenderMcmDagSvg(McmGraphIr graph)
    {
        int count = graph.Nodes.Count;
        int cols = Math.Min(count, 6);
        int rows = (count + cols - 1) / cols;
        int w = 960, h = Math.Max(220, rows * 95 + 60);
        var pos = new (double X, double Y)[count];
        for (int i = 0; i < count; i++)
            pos[i] = (80 + (i % cols) * 150, 65 + (i / cols) * 90);
        var sb = new StringBuilder();
        sb.AppendLine($"<svg viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine("<text x='24' y='24' fill='#f8fafc' font-size='14' font-weight='600'>Multiplierless Adder-Graph DAG (0 Multipliers)</text>");
        foreach (var n in graph.Nodes)
        {
            if (n.Kind == McmOpKind.Shift || n.Kind == McmOpKind.Neg)
                sb.AppendLine($"<line x1='{F(pos[n.SrcA].X)}' y1='{F(pos[n.SrcA].Y)}' x2='{F(pos[n.Index].X)}' y2='{F(pos[n.Index].Y)}' stroke='#64748b' stroke-width='1.5'/>");
            else if (n.Kind is McmOpKind.Add or McmOpKind.Sub)
            {
                sb.AppendLine($"<line x1='{F(pos[n.SrcA].X)}' y1='{F(pos[n.SrcA].Y)}' x2='{F(pos[n.Index].X)}' y2='{F(pos[n.Index].Y)}' stroke='#38bdf8' stroke-width='1.5'/>");
                sb.AppendLine($"<line x1='{F(pos[n.SrcBOrShift].X)}' y1='{F(pos[n.SrcBOrShift].Y)}' x2='{F(pos[n.Index].X)}' y2='{F(pos[n.Index].Y)}' stroke='#f59e0b' stroke-width='1.5'/>");
            }
        }
        var outSet = graph.OutputNodeIndices.ToHashSet();
        foreach (var n in graph.Nodes)
        {
            string fill = outSet.Contains(n.Index) ? "#065f46" : "#1e293b";
            string stroke = outSet.Contains(n.Index) ? "#34d399" : "#38bdf8";
            string label = n.Kind == McmOpKind.Shift ? $"&lt;&lt;{n.SrcBOrShift}" : n.Kind.ToString();
            sb.AppendLine($"<rect x='{F(pos[n.Index].X - 48)}' y='{F(pos[n.Index].Y - 20)}' width='96' height='40' rx='8' fill='{fill}' stroke='{stroke}' stroke-width='1.8'/>");
            sb.AppendLine($"<text x='{F(pos[n.Index].X)}' y='{F(pos[n.Index].Y - 2)}' text-anchor='middle' fill='#f8fafc' font-size='11' font-weight='600'>n{n.Index}: {label}</text>");
            sb.AppendLine($"<text x='{F(pos[n.Index].X)}' y='{F(pos[n.Index].Y + 13)}' text-anchor='middle' fill='#94a3b8' font-size='10'>{n.Coeff}x</text>");
        }
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string RenderSortNetworkSvg(int n, IReadOnlyList<IReadOnlyList<ComparatorIr>> stages, int? highlightWire = null)
    {
        int w = 960, h = Math.Max(220, n * 34 + 70);
        var sb = new StringBuilder();
        sb.AppendLine($"<svg viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine($"<text x='24' y='24' fill='#f8fafc' font-size='14' font-weight='600'>Knuth Comparator Network ({n} wires, {stages.Count} parallel stages)</text>");
        for (int i = 0; i < n; i++)
        {
            double y = 55 + i * 32;
            string col = highlightWire == i ? "#f59e0b" : "#475569";
            sb.AppendLine($"<line x1='50' y1='{F(y)}' x2='{w - 40}' y2='{F(y)}' stroke='{col}' stroke-width='{(highlightWire == i ? "2.5" : "1.5")}'/>");
            sb.AppendLine($"<text x='20' y='{F(y + 4)}' fill='#94a3b8' font-size='11'>w{i}</text>");
        }
        double stageDx = (w - 140.0) / Math.Max(1, stages.Count);
        for (int s = 0; s < stages.Count; s++)
        {
            var st = stages[s];
            for (int c = 0; c < st.Count; c++)
            {
                var cmp = st[c];
                double x = 80 + s * stageDx + (c * 14 % Math.Max(14, (int)(stageDx - 12)));
                double y1 = 55 + cmp.Lo * 32, y2 = 55 + cmp.Hi * 32;
                string col = cmp.Ascending ? "#38bdf8" : "#f472b6";
                sb.AppendLine($"<line x1='{F(x)}' y1='{F(y1)}' x2='{F(x)}' y2='{F(y2)}' stroke='{col}' stroke-width='2'/>");
                sb.AppendLine($"<circle cx='{F(x)}' cy='{F(y1)}' r='3.5' fill='{col}'/><circle cx='{F(x)}' cy='{F(y2)}' r='3.5' fill='{col}'/>");
            }
        }
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string RenderPermSvg(IReadOnlyList<int> map)
    {
        int n = map.Count, w = 960, h = Math.Max(220, n * 32 + 60);
        var sb = new StringBuilder();
        sb.AppendLine($"<svg viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine("<text x='24' y='24' fill='#f8fafc' font-size='14' font-weight='600'>Verified Permutation Wiring</text>");
        for (int i = 0; i < n; i++)
        {
            double y1 = 55 + i * 28, y2 = 55 + map[i] * 28;
            sb.AppendLine($"<line x1='120' y1='{F(y1)}' x2='840' y2='{F(y2)}' stroke='#38bdf8' stroke-width='2' opacity='0.85'/>");
            sb.AppendLine($"<text x='70' y='{F(y1 + 4)}' fill='#e2e8f0' font-size='12'>in_{i}</text>");
            sb.AppendLine($"<text x='855' y='{F(y2 + 4)}' fill='#34d399' font-size='12'>out_{map[i]}</text>");
        }
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string RenderFftSpectrumSvg(FftDesign d)
    {
        var inRe = new int[d.Size]; var inIm = new int[d.Size];
        for (int i = 0; i < d.Size; i++) inRe[i] = (int)Math.Round(128 * Math.Cos(2 * Math.PI * i / d.Size));
        var (outRe, outIm) = VerilogBackend.RunFftGolden(d, inRe, inIm);
        var mags = Enumerable.Range(0, d.Size).Select(i => Math.Sqrt((double)outRe[i] * outRe[i] + (double)outIm[i] * outIm[i])).ToArray();
        return RenderStemPlotSvg($"{d.ModuleName} — Output Magnitude Spectrum (Cosine Tone)", mags, "#34d399");
    }

    private static string RenderOfdmFrameSvg(OfdmDesign d)
    {
        var inRe = new int[d.Size]; var inIm = new int[d.Size];
        inRe[1] = 256;
        var (outRe, _) = VerilogBackend.RunOfdmGolden(d, inRe, inIm);
        return RenderStemPlotSvg($"{d.ModuleName} — Time-Domain OFDM Symbol (CP={d.CpLength} + N={d.Size})", outRe.Select(v => (double)v).ToArray(), "#fbbf24");
    }

    private static string RenderCordicTrajectorySvg(CordicDesign d)
    {
        int x = 1000, y = 0, z = d.AtanTable[0];
        var residuals = new double[d.Iterations + 1];
        residuals[0] = z;
        for (int i = 0; i < d.Iterations; i++)
        {
            if (z >= 0) (x, y, z) = (x - (y >> d.Shifts[i]), y + (x >> d.Shifts[i]), z - d.AtanTable[i]);
            else (x, y, z) = (x + (y >> d.Shifts[i]), y - (x >> d.Shifts[i]), z + d.AtanTable[i]);
            residuals[i + 1] = z;
        }
        return RenderStemPlotSvg($"{d.ModuleName} — Angle Residual z[i] Convergence ({d.Iterations} stages)", residuals, "#f472b6");
    }

    private static string RenderMatrixHeatmapSvg(string title, int rows, int cols, IReadOnlyList<IReadOnlyList<int>> ones)
    {
        int cell = Math.Min(28, Math.Max(10, 760 / Math.Max(1, cols)));
        int w = Math.Max(420, cols * cell + 80), h = rows * cell + 70;
        var sb = new StringBuilder();
        sb.AppendLine($"<svg viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine($"<text x='24' y='24' fill='#f8fafc' font-size='14' font-weight='600'>{title}</text>");
        for (int r = 0; r < rows; r++)
        {
            var set = ones[r].ToHashSet();
            for (int c = 0; c < cols; c++)
            {
                string fill = set.Contains(c) ? "#38bdf8" : "#1e293b";
                sb.AppendLine($"<rect x='{40 + c * cell}' y='{40 + r * cell}' width='{cell - 2}' height='{cell - 2}' rx='2' fill='{fill}'/>");
            }
        }
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string RenderViterbiTrellisSvg(ViterbiDesign d)
    {
        int w = 960, h = Math.Max(220, d.NumStates * 55 + 70);
        var sb = new StringBuilder();
        sb.AppendLine($"<svg viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine($"<text x='24' y='24' fill='#f8fafc' font-size='14' font-weight='600'>Convolutional Trellis (solid = in 0, dashed = in 1)</text>");
        for (int s = 0; s < d.NumStates; s++)
        {
            double y = 60 + s * 50;
            var e = d.Table[s];
            sb.AppendLine($"<line x1='220' y1='{F(y)}' x2='740' y2='{F(60 + e.NextState0 * 50)}' stroke='#38bdf8' stroke-width='2'/>");
            sb.AppendLine($"<line x1='220' y1='{F(y)}' x2='740' y2='{F(60 + e.NextState1 * 50)}' stroke='#f59e0b' stroke-width='2' stroke-dasharray='6,4'/>");
            sb.AppendLine($"<circle cx='220' cy='{F(y)}' r='16' fill='#1e293b' stroke='#38bdf8' stroke-width='2'/><text x='220' y='{F(y + 4)}' text-anchor='middle' fill='#f8fafc' font-size='11'>S{s}</text>");
            sb.AppendLine($"<circle cx='740' cy='{F(y)}' r='16' fill='#1e293b' stroke='#34d399' stroke-width='2'/><text x='740' y='{F(y + 4)}' text-anchor='middle' fill='#f8fafc' font-size='11'>S{s}</text>");
        }
        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static string RenderCompressorTreeSvg(CompressorDesign d)
    {
        int w = 960, h = (d.Layers.Count + 1) * 75 + 60;
        var sb = new StringBuilder();
        sb.AppendLine($"<svg viewBox='0 0 {w} {h}' xmlns='http://www.w3.org/2000/svg'>");
        sb.AppendLine($"<text x='24' y='24' fill='#f8fafc' font-size='14' font-weight='600'>Balanced Reduction Tree ({d.Operands} operands -> 1 sum in {d.Layers.Count} layers)</text>");
        int count = d.Operands;
        for (int l = 0; l <= d.Layers.Count; l++)
        {
            double y = 65 + l * 70;
            double dx = (w - 100.0) / Math.Max(1, count);
            for (int i = 0; i < count; i++)
            {
                double x = 50 + (i + 0.5) * dx;
                sb.AppendLine($"<rect x='{F(x - 26)}' y='{F(y - 14)}' width='52' height='28' rx='6' fill='#1e293b' stroke='#38bdf8'/>");
                sb.AppendLine($"<text x='{F(x)}' y='{F(y + 4)}' text-anchor='middle' fill='#f8fafc' font-size='11'>L{l}_{i}</text>");
            }
            if (l < d.Layers.Count) count = d.LayerCounts[l];
        }
        sb.AppendLine("</svg>");
        return sb.ToString();
    }
}
