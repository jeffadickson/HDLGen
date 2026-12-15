include "McmCore.dfy"

module FftCore {
  import McmCore

  datatype Butterfly = Butterfly(top: nat, bot: nat, twiddleIdx: nat)

  predicate ValidButterfly(b: Butterfly, n: nat) {
    b.top < b.bot && b.bot < n && b.twiddleIdx < n / 2
  }

  predicate DisjointButterfly(a: Butterfly, b: Butterfly) {
    a.top != b.top && a.top != b.bot && a.bot != b.top && a.bot != b.bot
  }

  predicate ValidFftStage(stage: seq<Butterfly>, n: nat) {
    |stage| == n / 2 &&
    (forall i :: 0 <= i < |stage| ==> ValidButterfly(stage[i], n)) &&
    (forall i, j :: 0 <= i < j < |stage| ==> DisjointButterfly(stage[i], stage[j]))
  }

  function BitReverseAcc(x: nat, bits: nat, acc: nat): nat
    decreases bits
  {
    if bits == 0 then acc
    else BitReverseAcc(x / 2, bits - 1, acc * 2 + (x % 2))
  }

  function BitReverse(x: nat, bits: nat): nat {
    BitReverseAcc(x, bits, 0)
  }

  lemma BitReverseAccBounds(x: nat, bits: nat, acc: nat)
    ensures BitReverseAcc(x, bits, acc) < (acc + 1) * McmCore.Pow2(bits)
    decreases bits
  {
    if bits > 0 {
      BitReverseAccBounds(x / 2, bits - 1, acc * 2 + (x % 2));
      assert (acc * 2 + (x % 2) + 1) <= 2 * (acc + 1);
      McmCore.Pow2Pos(bits - 1);
    }
  }

  lemma BitReverseBounds(x: nat, bits: nat)
    ensures BitReverse(x, bits) < McmCore.Pow2(bits)
  {
    BitReverseAccBounds(x, bits, 0);
  }

  // Build one Radix-2 DIT FFT stage s in [0, logN):
  // half = 2^s, step = 2^(s+1), twiddleStep = N / step = 2^(logN - s - 1).
  method BuildFftStage(logN: nat, s: nat) returns (stage: seq<Butterfly>)
    requires 1 <= logN <= 10
    requires s < logN
    ensures ValidFftStage(stage, McmCore.Pow2(logN))
  {
    var n := McmCore.Pow2(logN);
    var half := McmCore.Pow2(s);
    var step := 2 * half;
    assert step == McmCore.Pow2(s + 1);
    var numGroups := McmCore.Pow2(logN - s - 1);
    McmCore.Pow2Add(logN - s - 1, s + 1);
    assert numGroups * step == n;
    assert numGroups * half == n / 2;
    var twiddleStep := numGroups;

    stage := [];
    var g: nat := 0;
    while g < numGroups
      invariant g <= numGroups
      invariant |stage| == g * half
      invariant forall i :: 0 <= i < |stage| ==> ValidButterfly(stage[i], n)
      invariant forall i, j :: 0 <= i < j < |stage| ==> DisjointButterfly(stage[i], stage[j])
      invariant forall i :: 0 <= i < |stage| ==> stage[i].bot < g * step
    {
      var groupStart := g * step;
      var offset: nat := 0;
      while offset < half
        invariant offset <= half
        invariant |stage| == g * half + offset
        invariant forall i :: 0 <= i < |stage| ==> ValidButterfly(stage[i], n)
        invariant forall i, j :: 0 <= i < j < |stage| ==> DisjointButterfly(stage[i], stage[j])
        invariant forall i :: 0 <= i < g * half ==> stage[i].bot < groupStart
        invariant forall i :: g * half <= i < |stage| ==>
          stage[i].top == groupStart + (i - g * half) &&
          stage[i].bot == groupStart + (i - g * half) + half
      {
        var top := groupStart + offset;
        var bot := top + half;
        assert bot < groupStart + step == (g + 1) * step <= n;
        var tw := offset * twiddleStep;
        assert tw < half * twiddleStep == n / 2;
        var bf := Butterfly(top, bot, tw);
        stage := stage + [bf];
        offset := offset + 1;
      }
      g := g + 1;
    }
    assert |stage| == numGroups * half == n / 2;
  }

  method SynthesizeRadix2Fft(logN: nat) returns (stages: seq<seq<Butterfly>>, bitRev: seq<nat>)
    requires 1 <= logN <= 10
    ensures |stages| == logN
    ensures forall s :: 0 <= s < logN ==> ValidFftStage(stages[s], McmCore.Pow2(logN))
    ensures |bitRev| == McmCore.Pow2(logN)
    ensures forall i :: 0 <= i < |bitRev| ==> bitRev[i] < McmCore.Pow2(logN)
  {
    var n := McmCore.Pow2(logN);
    stages := [];
    var s: nat := 0;
    while s < logN
      invariant 0 <= s <= logN
      invariant |stages| == s
      invariant forall k :: 0 <= k < s ==> ValidFftStage(stages[k], n)
    {
      var st := BuildFftStage(logN, s);
      stages := stages + [st];
      s := s + 1;
    }
    bitRev := [];
    var i: nat := 0;
    while i < n
      invariant 0 <= i <= n
      invariant |bitRev| == i
      invariant forall k :: 0 <= k < i ==> bitRev[k] < n
    {
      BitReverseBounds(i, logN);
      bitRev := bitRev + [BitReverse(i, logN)];
      i := i + 1;
    }
  }
}
