include "McmCore.dfy"
include "FftCore.dfy"

module OfdmCore {
  import McmCore
  import FftCore

  predicate ValidCpMap(cpMap: seq<nat>, n: nat, cpLen: nat) {
    |cpMap| == n + cpLen &&
    (forall i :: 0 <= i < |cpMap| ==> cpMap[i] < n) &&
    (forall i :: 0 <= i < cpLen ==> cpMap[i] == n - cpLen + i) &&
    (forall i :: cpLen <= i < n + cpLen ==> cpMap[i] == i - cpLen)
  }

  // Synthesizes a verified OFDM frame schedule: N-point IFFT stages + cyclic prefix index map.
  method SynthesizeOfdm(logN: nat, cpLen: nat)
    returns (stages: seq<seq<FftCore.Butterfly>>, bitRev: seq<nat>, cpMap: seq<nat>)
    requires 1 <= logN <= 10
    requires cpLen < McmCore.Pow2(logN)
    ensures |stages| == logN
    ensures forall s :: 0 <= s < logN ==> FftCore.ValidFftStage(stages[s], McmCore.Pow2(logN))
    ensures |bitRev| == McmCore.Pow2(logN)
    ensures ValidCpMap(cpMap, McmCore.Pow2(logN), cpLen)
  {
    var n := McmCore.Pow2(logN);
    stages, bitRev := FftCore.SynthesizeRadix2Fft(logN);
    cpMap := [];
    var i: nat := 0;
    while i < n + cpLen
      invariant i <= n + cpLen
      invariant |cpMap| == i
      invariant forall k :: 0 <= k < i ==> cpMap[k] < n
      invariant forall k :: 0 <= k < i && k < cpLen ==> cpMap[k] == n - cpLen + k
      invariant forall k :: cpLen <= k < i ==> cpMap[k] == k - cpLen
    {
      var src: nat := if i < cpLen then n - cpLen + i else i - cpLen;
      cpMap := cpMap + [src];
      i := i + 1;
    }
  }
}
