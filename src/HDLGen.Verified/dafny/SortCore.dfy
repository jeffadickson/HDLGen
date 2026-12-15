include "McmCore.dfy"

module SortCore {
  import McmCore

  datatype Comparator = Comparator(lo: nat, hi: nat, ascending: bool)
  type Stage = seq<Comparator>

  predicate ValidComparator(c: Comparator, n: nat) {
    c.lo < c.hi && c.hi < n
  }

  predicate DisjointPair(a: Comparator, b: Comparator) {
    a.lo != b.lo && a.lo != b.hi && a.hi != b.lo && a.hi != b.hi
  }

  predicate DisjointStage(s: Stage) {
    forall i, j :: 0 <= i < j < |s| ==> DisjointPair(s[i], s[j])
  }

  predicate ValidStage(s: Stage, n: nat) {
    (forall i :: 0 <= i < |s| ==> ValidComparator(s[i], n)) &&
    DisjointStage(s)
  }

  predicate ValidNetwork(stages: seq<Stage>, n: nat) {
    forall s :: 0 <= s < |stages| ==> ValidStage(stages[s], n)
  }

  function ApplyComparator(a: seq<int>, c: Comparator): seq<int>
    requires ValidComparator(c, |a|)
  {
    var x := a[c.lo];
    var y := a[c.hi];
    var needSwap := if c.ascending then x > y else x < y;
    if needSwap then a[c.lo := y][c.hi := x] else a
  }

  lemma ApplyComparatorMultiset(a: seq<int>, c: Comparator)
    requires ValidComparator(c, |a|)
    ensures |ApplyComparator(a, c)| == |a|
    ensures multiset(ApplyComparator(a, c)) == multiset(a)
  {
    var x := a[c.lo];
    var y := a[c.hi];
    var needSwap := if c.ascending then x > y else x < y;
    if needSwap {
      var a1 := a[c.lo := y];
      var a2 := a1[c.hi := x];
      assert a1[c.hi] == y;
      assert multiset(a1) == multiset(a)[x := multiset(a)[x] - 1][y := multiset(a)[y] + 1];
      assert multiset(a2) == multiset(a1)[y := multiset(a1)[y] - 1][x := multiset(a1)[x] + 1];
      assert multiset(a2) == multiset(a);
    }
  }

  function ApplyStageSeq(a: seq<int>, s: Stage, idx: nat): seq<int>
    requires ValidStage(s, |a|)
    requires idx <= |s|
    ensures |ApplyStageSeq(a, s, idx)| == |a|
    decreases |s| - idx
  {
    if idx == |s| then a
    else
      var next := ApplyComparator(a, s[idx]);
      ApplyStageSeq(next, s, idx + 1)
  }

  lemma ApplyStageSeqMultiset(a: seq<int>, s: Stage, idx: nat)
    requires ValidStage(s, |a|)
    requires idx <= |s|
    ensures multiset(ApplyStageSeq(a, s, idx)) == multiset(a)
    decreases |s| - idx
  {
    if idx < |s| {
      ApplyComparatorMultiset(a, s[idx]);
      ApplyStageSeqMultiset(ApplyComparator(a, s[idx]), s, idx + 1);
    }
  }

  function ApplyNetwork(a: seq<int>, stages: seq<Stage>): seq<int>
    requires ValidNetwork(stages, |a|)
    ensures |ApplyNetwork(a, stages)| == |a|
    decreases |stages|
  {
    if |stages| == 0 then a
    else ApplyNetwork(ApplyStageSeq(a, stages[0], 0), stages[1..])
  }

  lemma ApplyNetworkPreservesMultiset(a: seq<int>, stages: seq<Stage>)
    requires ValidNetwork(stages, |a|)
    ensures multiset(ApplyNetwork(a, stages)) == multiset(a)
    decreases |stages|
  {
    if |stages| > 0 {
      ApplyStageSeqMultiset(a, stages[0], 0);
      ApplyNetworkPreservesMultiset(ApplyStageSeq(a, stages[0], 0), stages[1..]);
    }
  }

  // Build one parallel stage of a Bitonic sorting network:
  // block = 2^(k+1), stride = 2^j (with 0 <= j <= k < logN).
  // Partition [0, N) into groups of size 2*stride; inside each group, pair i with i + stride.
  method BuildBitonicStage(n: nat, block: nat, stride: nat, numGroups: nat, ascending: bool) returns (stage: Stage)
    requires n >= 2
    requires stride >= 1
    requires block >= 2 * stride
    requires numGroups * (2 * stride) == n
    ensures ValidStage(stage, n)
    ensures |stage| == n / 2
  {
    var step := 2 * stride;
    stage := [];
    var g: nat := 0;
    while g < numGroups
      invariant g <= numGroups
      invariant |stage| == g * stride
      invariant ValidStage(stage, n)
      invariant forall m :: 0 <= m < |stage| ==> stage[m].hi < g * step
    {
      var groupStart := g * step;
      var offset: nat := 0;
      while offset < stride
        invariant offset <= stride
        invariant |stage| == g * stride + offset
        invariant ValidStage(stage, n)
        invariant forall m :: 0 <= m < g * stride ==> stage[m].hi < groupStart
        invariant forall m :: g * stride <= m < |stage| ==>
          stage[m].lo == groupStart + (m - g * stride) &&
          stage[m].hi == groupStart + (m - g * stride) + stride
      {
        var lo := groupStart + offset;
        var hi := lo + stride;
        assert hi < groupStart + step == (g + 1) * step <= n;
        var blockParity := (lo / block) % 2 == 0;
        var dir := if ascending then blockParity else !blockParity;
        var cmp := Comparator(lo, hi, dir);
        stage := stage + [cmp];
        offset := offset + 1;
      }
      g := g + 1;
    }
    assert |stage| == numGroups * stride == n / 2;
  }

  method SynthesizeBitonicSort(logN: nat, ascending: bool) returns (stages: seq<Stage>)
    requires 1 <= logN <= 6
    ensures ValidNetwork(stages, McmCore.Pow2(logN))
    ensures |stages| == logN * (logN + 1) / 2
  {
    var n := McmCore.Pow2(logN);
    McmCore.Pow2Mono(1, logN);
    stages := [];
    var k: nat := 1;
    while k <= logN
      invariant 1 <= k <= logN + 1
      invariant ValidNetwork(stages, n)
      invariant |stages| == (k - 1) * k / 2
    {
      var block := McmCore.Pow2(k);
      var j: nat := k;
      while j >= 1
        invariant 0 <= j <= k
        invariant ValidNetwork(stages, n)
        invariant |stages| == (k - 1) * k / 2 + (k - j)
      {
        var stride := McmCore.Pow2(j - 1);
        assert 2 * stride == McmCore.Pow2(j);
        McmCore.Pow2Mono(j, k);
        var numGroups := McmCore.Pow2(logN - j);
        McmCore.Pow2Add(logN - j, j);
        assert numGroups * (2 * stride) == n;
        var st := BuildBitonicStage(n, block, stride, numGroups, ascending);
        stages := stages + [st];
        j := j - 1;
      }
      k := k + 1;
    }
  }
}
