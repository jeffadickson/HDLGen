# HDLGen

A **.NET 11** hardware IP generator powered by **Dafny 4.11** (formally verified synthesis cores compiled to C#, **245+ verified, 0 errors**) and **CameoConfig**, implementing **19** parameterized hardware generators across **5** HDL/verification targets (**95 verified combinations**).

## Supported Generators (19 Dafny-Verified Cores)

### Core DSP, Transform & Coding Suite
| Kind | Generator | Verified Dafny Core |
| :---: | :--- | :--- |
| `mcm` | Multiplierless Constant Multiplication (CSD/NAF + CSE, 0 `*` ops) | `McmCore.dfy` |
| `fir` | Multiplierless Transposed Direct Form FIR Filter | `FilterCore.dfy` |
| `iir` | Multiplierless Transposed Direct Form II IIR Filter | `FilterCore.dfy` |
| `sort` | Bitonic Sorting Network (combinational or pipelined) | `SortCore.dfy` |
| `fft` | Radix-2 DIT Fixed-Point FFT / IFFT | `FftCore.dfy` |
| `ldpc` | CPA-Structured LDPC Parity-Check / Syndrome Core | `LdpcCore.dfy` |
| `ofdm` | Optical OFDM Transmitter (IFFT + Cyclic Prefix) | `OfdmCore.dfy` |

### Extended DSP, Coding & Datapath Generators (11)
| Kind | Generator | Verified Dafny Core |
| :---: | :--- | :--- |
| `mmcm` | Time-Multiplexed MCM (`kmult`-style shared adder/mux block) | `ExtraCores.dfy` (`MmcmCore`) |
| `perm` | Streaming Permutation (stride / bit-reversal) | `ExtraCores.dfy` (`PermCore`) |
| `wht` | Walsh-Hadamard Butterfly Transform (multiplierless) | `ExtraCores.dfy` (`TransformCore`) |
| `ntt` | Number Theoretic Transform over $\mathbb{Z}_q$ | `ExtraCores.dfy` (`NttCore`) |
| `cordic` | Pipelined Shift-and-Add CORDIC Rotation Engine | `ExtraCores.dfy` (`CordicCore`) |
| `cic` | Multiplierless CIC Decimator (Hogenauer bit-growth bound) | `ExtraCores.dfy` (`CicCore`) |
| `crc` | Parallel Unrolled CRC Matrix Generator | `ExtraCores.dfy` (`CrcCore`) |
| `rs` | Reed-Solomon GF($2^m$) Constant Multiplier | `ExtraCores.dfy` (`RsCore`) |
| `viterbi` | Rate-1/2 Convolutional / Viterbi Trellis Encoder | `ExtraCores.dfy` (`ViterbiCore`) |
| `compressor` | Multi-Operand Balanced Adder / Compressor Tree | `ExtraCores.dfy` (`CompressorCore`) |
| `median` | Sorting-Network Median Filter | `ExtraCores.dfy` (`MedianCore`) |
| `fftmul` | Exact FFT/NTT-Based Large-Integer Multiplier | `FftMulCore.dfy` |

## Target Backends (All 5 with Testbenches)

- **`verilog`**: Synthesizable Verilog-2001/SystemVerilog RTL + self-checking `*_tb.v` (verified with Icarus Verilog `iverilog`/`vvp`).
- **`csharp`**: Cycle-accurate C# `.NET 11` golden model + `SharpTestBench` VPI verification project.
- **`sharphdl`**: `SharpHDL.Core.Rtl` (`IElaboratable`) C# RTL + runnable 64-bit JIT `AsyncRtlSimulator` testbench.
- **`amaranth`**: Amaranth Python `Elaboratable` module + `amaranth.sim.Simulator` testbench.
- **`spinalhdl`**: SpinalHDL Scala `Component` + `SpinalSim` testbench.

## Quick Start

```powershell
# Generate all 5 targets from a Cameo config
dotnet run --project src/HDLGen.Cli -c Release -- examples/fir_example.cameo -o generated

# Run full 19-test verification suite (18 generators x 5 targets)
dotnet test tests/HDLGen.Tests/HDLGen.Tests.csproj -c Release
```
