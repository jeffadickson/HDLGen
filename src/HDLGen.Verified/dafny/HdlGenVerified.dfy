include "McmCore.dfy"
include "FilterCore.dfy"
include "SortCore.dfy"
include "FftCore.dfy"
include "LdpcCore.dfy"
include "OfdmCore.dfy"
include "ExtraCores.dfy"
include "FftMulCore.dfy"

module HdlGenVerified {
  import McmCore
  import FilterCore
  import SortCore
  import FftCore
  import LdpcCore
  import OfdmCore
  import MmcmCore
  import PermCore
  import TransformCore
  import NttCore
  import CordicCore
  import CicCore
  import CrcCore
  import RsCore
  import ViterbiCore
  import CompressorCore
  import MedianCore
  import FftMulCore

  method RunMcm(targets: seq<int>) returns (nodes: seq<McmCore.McmNode>, outputs: seq<nat>)
    ensures McmCore.ValidGraph(nodes)
    ensures |outputs| == |targets|
    ensures forall k :: 0 <= k < |targets| ==> outputs[k] < |nodes| && nodes[outputs[k]].coeff == targets[k]
  {
    nodes, outputs := McmCore.SynthesizeMcm(targets);
  }

  method RunFir(coeffs: seq<int>) returns (plan: FilterCore.FirPlan)
    requires |coeffs| >= 1
    ensures McmCore.ValidGraph(plan.mcmNodes)
    ensures |plan.tapNodeIdx| == |coeffs|
  {
    plan := FilterCore.SynthesizeFir(coeffs);
  }

  method RunIirTdf2(bCoeffs: seq<int>, aCoeffs: seq<int>) returns (plan: FilterCore.IirTdf2Plan)
    requires |bCoeffs| >= 1
    requires |aCoeffs| >= 1
    requires aCoeffs[0] == 1
    ensures McmCore.ValidGraph(plan.bNodes)
    ensures McmCore.ValidGraph(plan.aNodes)
  {
    plan := FilterCore.SynthesizeIirTdf2(bCoeffs, aCoeffs);
  }

  method RunBitonicSort(logN: nat, ascending: bool) returns (stages: seq<SortCore.Stage>)
    requires 1 <= logN <= 6
    ensures SortCore.ValidNetwork(stages, McmCore.Pow2(logN))
  {
    stages := SortCore.SynthesizeBitonicSort(logN, ascending);
  }

  method RunRadix2Fft(logN: nat) returns (stages: seq<seq<FftCore.Butterfly>>, bitRev: seq<nat>)
    requires 1 <= logN <= 10
    ensures |stages| == logN
    ensures forall s :: 0 <= s < logN ==> FftCore.ValidFftStage(stages[s], McmCore.Pow2(logN))
    ensures |bitRev| == McmCore.Pow2(logN)
  {
    stages, bitRev := FftCore.SynthesizeRadix2Fft(logN);
  }

  method RunCpaLdpc(shifts: seq<seq<int>>, nc: nat, nb: nat, p: nat) returns (checks: seq<seq<nat>>)
    requires nc >= 1 && nb >= 1 && p >= 1
    requires LdpcCore.ValidShiftMatrix(shifts, nc, nb, p)
    ensures LdpcCore.ValidChecks(checks, nc * p, nb * p)
  {
    checks := LdpcCore.SynthesizeCpaLdpc(shifts, nc, nb, p);
  }

  method RunOfdm(logN: nat, cpLen: nat) returns (stages: seq<seq<FftCore.Butterfly>>, bitRev: seq<nat>, cpMap: seq<nat>)
    requires 1 <= logN <= 10
    requires cpLen < McmCore.Pow2(logN)
    ensures |stages| == logN
    ensures |bitRev| == McmCore.Pow2(logN)
    ensures OfdmCore.ValidCpMap(cpMap, McmCore.Pow2(logN), cpLen)
  {
    stages, bitRev, cpMap := OfdmCore.SynthesizeOfdm(logN, cpLen);
  }

  method RunMmcm(constants: seq<int>) returns (nodes: seq<McmCore.McmNode>, selMap: seq<nat>)
    requires |constants| >= 1
    ensures McmCore.ValidGraph(nodes) && |selMap| == |constants|
  {
    nodes, selMap := MmcmCore.SynthesizeMmcm(constants);
  }

  method RunStridePerm(rows: nat, cols: nat) returns (perm: seq<nat>)
    requires rows >= 1 && cols >= 1
    ensures PermCore.ValidPermutation(perm, rows * cols)
  {
    perm := PermCore.SynthesizeStridePerm(rows, cols);
  }

  method RunBitRevPerm(logN: nat) returns (perm: seq<nat>)
    requires 1 <= logN <= 8
    ensures PermCore.ValidPermutation(perm, McmCore.Pow2(logN))
  {
    perm := PermCore.SynthesizeBitRevPerm(logN);
  }

  method RunWht(logN: nat) returns (stages: seq<seq<FftCore.Butterfly>>)
    requires 1 <= logN <= 6
    ensures |stages| == logN
  {
    stages := TransformCore.SynthesizeWht(logN);
  }

  method RunNtt(logN: nat, modulus: nat, root: nat)
    returns (stages: seq<seq<FftCore.Butterfly>>, bitRev: seq<nat>, twiddles: seq<nat>)
    requires 1 <= logN <= 8 && modulus >= 3
    ensures |stages| == logN && |bitRev| == McmCore.Pow2(logN)
  {
    stages, bitRev, twiddles := NttCore.SynthesizeNtt(logN, modulus, root);
  }

  method RunCordic(iterations: nat) returns (shifts: seq<nat>)
    requires 1 <= iterations <= 24
    ensures |shifts| == iterations
  {
    shifts := CordicCore.SynthesizeShifts(iterations);
  }

  method RunCic(inputWidth: nat, stages: nat, decimation: nat, diffDelay: nat) returns (workWidth: nat)
    requires inputWidth >= 4 && 1 <= stages <= 8 && 1 <= decimation <= 64 && 1 <= diffDelay <= 2
    ensures workWidth >= inputWidth
  {
    workWidth := CicCore.SynthesizeCicWidth(inputWidth, stages, decimation, diffDelay);
  }

  method RunCrc(crcWidth: nat, dataWidth: nat, poly: seq<bool>)
    returns (stateRows: seq<seq<nat>>, dataRows: seq<seq<nat>>)
    requires 1 <= crcWidth <= 32 && 1 <= dataWidth <= 32 && |poly| == crcWidth
    ensures |stateRows| == crcWidth && |dataRows| == crcWidth
  {
    stateRows, dataRows := CrcCore.SynthesizeCrcMatrix(crcWidth, dataWidth, poly);
  }

  method RunRsMul(m: nat, poly: seq<bool>, cBits: seq<bool>) returns (rows: seq<seq<nat>>)
    requires 2 <= m <= 16 && |poly| == m && |cBits| == m
    ensures |rows| == m
  {
    rows := RsCore.GfConstMulMatrix(m, poly, cBits);
  }

  method RunViterbi(kLen: nat, g0: nat, g1: nat) returns (table: seq<ViterbiCore.TrellisEdge>)
    requires 2 <= kLen <= 6
    ensures |table| == McmCore.Pow2(kLen - 1)
  {
    table := ViterbiCore.SynthesizeTrellis(kLen, g0, g1);
  }

  method RunCompressor(numOperands: nat) returns (layers: seq<seq<CompressorCore.AddPair>>, layerCounts: seq<nat>)
    requires 2 <= numOperands <= 32
    ensures |layers| == |layerCounts| && |layers| >= 1
  {
    layers, layerCounts := CompressorCore.SynthesizeTree(numOperands);
  }

  method RunMedian(logN: nat) returns (stages: seq<SortCore.Stage>, medianIdx: nat)
    requires 1 <= logN <= 5
    ensures SortCore.ValidNetwork(stages, McmCore.Pow2(logN))
  {
    stages, medianIdx := MedianCore.SynthesizeMedian(logN);
  }

  method RunFftMul(logN: nat, limbBits: nat, modulus: nat, root: nat, invRoot: nat, invN: nat)
    returns (plan: FftMulCore.FftMulPlan)
    requires FftMulCore.ValidFftMulParams(logN, limbBits, modulus, root, invRoot, invN)
    ensures |plan.stages| == logN
    ensures |plan.bitRev| == McmCore.Pow2(logN)
  {
    plan := FftMulCore.SynthesizeFftMul(logN, limbBits, modulus, root, invRoot, invN);
  }
}
