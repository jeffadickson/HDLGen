module McmCore {
  datatype McmOp =
    | Input
    | Shift(src: nat, sh: nat)
    | Add(lhs: nat, rhs: nat)
    | Sub(lhs: nat, rhs: nat)
    | Neg(src: nat)

  datatype McmNode = McmNode(op: McmOp, coeff: int)

  function Pow2(n: nat): nat
    ensures Pow2(n) >= 1
  {
    if n == 0 then 1 else 2 * Pow2(n - 1)
  }

  lemma Pow2Pos(n: nat)
    ensures Pow2(n) >= 1
  {
  }

  lemma Pow2Add(a: nat, b: nat)
    ensures Pow2(a + b) == Pow2(a) * Pow2(b)
    decreases a
  {
    if a > 0 {
      Pow2Add(a - 1, b);
    }
  }

  lemma Pow2Mono(a: nat, b: nat)
    requires a <= b
    ensures Pow2(a) <= Pow2(b)
    decreases b - a
  {
    if a < b {
      Pow2Mono(a, b - 1);
    }
  }

  lemma MulAssoc(a: int, b: int, c: int)
    ensures (a * b) * c == (a * c) * b
  {}

  lemma MulDistribAdd(a: int, b: int, x: int)
    ensures (a + b) * x == a * x + b * x
  {}

  lemma MulDistribSub(a: int, b: int, x: int)
    ensures (a - b) * x == a * x - b * x
  {}

  lemma MulNeg(a: int, x: int)
    ensures (-a) * x == -(a * x)
  {}

  predicate ValidOp(op: McmOp, idx: nat) {
    match op
    case Input => idx == 0
    case Shift(src, _) => src < idx
    case Add(lhs, rhs) => lhs < idx && rhs < idx
    case Sub(lhs, rhs) => lhs < idx && rhs < idx
    case Neg(src) => src < idx
  }

  function CoeffOf(nodes: seq<McmNode>, op: McmOp, idx: nat): int
    requires idx <= |nodes|
    requires ValidOp(op, idx)
  {
    match op
    case Input => 1
    case Shift(src, sh) => nodes[src].coeff * (Pow2(sh) as int)
    case Add(lhs, rhs) => nodes[lhs].coeff + nodes[rhs].coeff
    case Sub(lhs, rhs) => nodes[lhs].coeff - nodes[rhs].coeff
    case Neg(src) => -nodes[src].coeff
  }

  predicate ValidGraph(nodes: seq<McmNode>) {
    |nodes| >= 1 &&
    nodes[0] == McmNode(Input, 1) &&
    forall i :: 1 <= i < |nodes| ==>
      ValidOp(nodes[i].op, i) &&
      nodes[i].coeff == CoeffOf(nodes, nodes[i].op, i)
  }

  function EvalNode(nodes: seq<McmNode>, idx: nat, x: int): int
    requires ValidGraph(nodes)
    requires idx < |nodes|
    decreases idx
  {
    match nodes[idx].op
    case Input => x
    case Shift(src, sh) => EvalNode(nodes, src, x) * (Pow2(sh) as int)
    case Add(lhs, rhs) => EvalNode(nodes, lhs, x) + EvalNode(nodes, rhs, x)
    case Sub(lhs, rhs) => EvalNode(nodes, lhs, x) - EvalNode(nodes, rhs, x)
    case Neg(src) => -EvalNode(nodes, src, x)
  }

  lemma {:isolate_assertions} GraphSound(nodes: seq<McmNode>, idx: nat, x: int)
    requires ValidGraph(nodes)
    requires idx < |nodes|
    ensures EvalNode(nodes, idx, x) == nodes[idx].coeff * x
    decreases idx
  {
    if idx == 0 {
      assert nodes[0] == McmNode(Input, 1);
      return;
    }
    assert ValidOp(nodes[idx].op, idx);
    assert nodes[idx].coeff == CoeffOf(nodes, nodes[idx].op, idx);
    match nodes[idx].op
    case Input =>
    case Shift(src, sh) =>
      GraphSound(nodes, src, x);
      MulAssoc(nodes[src].coeff, x, Pow2(sh) as int);
    case Add(lhs, rhs) =>
      GraphSound(nodes, lhs, x);
      GraphSound(nodes, rhs, x);
      MulDistribAdd(nodes[lhs].coeff, nodes[rhs].coeff, x);
    case Sub(lhs, rhs) =>
      GraphSound(nodes, lhs, x);
      GraphSound(nodes, rhs, x);
      MulDistribSub(nodes[lhs].coeff, nodes[rhs].coeff, x);
    case Neg(src) =>
      GraphSound(nodes, src, x);
      MulNeg(nodes[src].coeff, x);
  }

  method FindCoeff(nodes: seq<McmNode>, target: int) returns (found: bool, idx: nat)
    ensures found ==> idx < |nodes| && nodes[idx].coeff == target
  {
    var i := 0;
    while i < |nodes|
      invariant 0 <= i <= |nodes|
    {
      if nodes[i].coeff == target {
        return true, i;
      }
      i := i + 1;
    }
    return false, 0;
  }

  method AppendNode(nodes: seq<McmNode>, op: McmOp, coeff: int) returns (next: seq<McmNode>, idx: nat)
    requires ValidGraph(nodes)
    requires ValidOp(op, |nodes|)
    requires coeff == CoeffOf(nodes, op, |nodes|)
    ensures ValidGraph(next)
    ensures |next| >= |nodes|
    ensures forall i :: 0 <= i < |nodes| ==> next[i] == nodes[i]
    ensures idx < |next| && next[idx].coeff == coeff
  {
    var found, existing := FindCoeff(nodes, coeff);
    if found {
      return nodes, existing;
    }
    var n := McmNode(op, coeff);
    next := nodes + [n];
    idx := |nodes|;
  }

  // SPIRAL Hcub / RAG-n Optimal Part (A-distance 1):
  // Try to synthesize target c in a single Add/Sub from any pair (u, v) already in the graph with shift s in [0..16].
  method TrySynthesizeDistanceOne(nodes: seq<McmNode>, c: int)
    returns (found: bool, next: seq<McmNode>, idx: nat)
    requires ValidGraph(nodes)
    ensures ValidGraph(next)
    ensures |next| >= |nodes|
    ensures forall i :: 0 <= i < |nodes| ==> next[i] == nodes[i]
    ensures found ==> idx < |next| && next[idx].coeff == c
  {
    var len := |nodes|;
    var i: nat := 0;
    while i < len
      invariant i <= len
    {
      var u := nodes[i].coeff;
      var sh: nat := 0;
      while sh <= 16
        invariant sh <= 17
      {
        var shifted := u * (Pow2(sh) as int);
        var j: nat := 0;
        while j < len
          invariant j <= len
        {
          var v := nodes[j].coeff;
          if shifted + v == c {
            var cur := nodes;
            var uIdx: nat := i;
            if sh > 0 {
              cur, uIdx := AppendNode(cur, Shift(i, sh), shifted);
            }
            next, idx := AppendNode(cur, Add(uIdx, j), c);
            return true, next, idx;
          }
          if shifted - v == c {
            var cur := nodes;
            var uIdx: nat := i;
            if sh > 0 {
              cur, uIdx := AppendNode(cur, Shift(i, sh), shifted);
            }
            next, idx := AppendNode(cur, Sub(uIdx, j), c);
            return true, next, idx;
          }
          if v - shifted == c {
            var cur := nodes;
            var uIdx: nat := i;
            if sh > 0 {
              cur, uIdx := AppendNode(cur, Shift(i, sh), shifted);
            }
            next, idx := AppendNode(cur, Sub(j, uIdx), c);
            return true, next, idx;
          }
          j := j + 1;
        }
        sh := sh + 1;
      }
      i := i + 1;
    }
    return false, nodes, 0;
  }

  // Synthesizes a positive integer constant using SPIRAL Hcub distance-1 sharing + NAF/CSD fallback.
  method SynthesizePositive(nodes: seq<McmNode>, c: nat) returns (next: seq<McmNode>, idx: nat)
    requires ValidGraph(nodes)
    requires c >= 1
    ensures ValidGraph(next)
    ensures |next| >= |nodes|
    ensures forall i :: 0 <= i < |nodes| ==> next[i] == nodes[i]
    ensures idx < |next| && next[idx].coeff == c as int
    decreases c
  {
    var found, existing := FindCoeff(nodes, c as int);
    if found {
      return nodes, existing;
    }
    if c == 1 {
      return nodes, 0;
    }
    var d1Found, d1Nodes, d1Idx := TrySynthesizeDistanceOne(nodes, c as int);
    if d1Found {
      return d1Nodes, d1Idx;
    }
    if c % 2 == 0 {
      var sh: nat := 0;
      var rem: nat := c;
      while rem % 2 == 0
        invariant rem >= 1
        invariant rem * Pow2(sh) == c
        decreases rem
      {
        var halfRem: nat := rem / 2;
        assert rem == 2 * halfRem;
        var p := Pow2(sh);
        assert Pow2(sh + 1) == 2 * p;
        assert halfRem * (2 * p) == (2 * halfRem) * p;
        rem := halfRem;
        sh := sh + 1;
      }
      var cur, baseIdx := SynthesizePositive(nodes, rem);
      assert cur[baseIdx].coeff * (Pow2(sh) as int) == c as int;
      next, idx := AppendNode(cur, Shift(baseIdx, sh), c as int);
      return;
    } else if c % 4 == 3 {
      // NAF / CSD: c = (c + 1) - 1, where (c + 1) is divisible by 4 -> (c + 1) / 2 < c for c >= 3
      var half: nat := (c + 1) / 2;
      assert 2 * half == c + 1;
      assert half < c;
      var cur1, halfIdx := SynthesizePositive(nodes, half);
      assert Pow2(1) == 2;
      var cur2, shiftedIdx := AppendNode(cur1, Shift(halfIdx, 1), (c + 1) as int);
      next, idx := AppendNode(cur2, Sub(shiftedIdx, 0), c as int);
      return;
    } else {
      // c % 4 == 1, c >= 5: c = (c - 1) + 1
      var half: nat := (c - 1) / 2;
      assert 2 * half == c - 1;
      assert half < c && half >= 1;
      var cur1, halfIdx := SynthesizePositive(nodes, half);
      assert Pow2(1) == 2;
      var cur2, shiftedIdx := AppendNode(cur1, Shift(halfIdx, 1), (c - 1) as int);
      next, idx := AppendNode(cur2, Add(shiftedIdx, 0), c as int);
      return;
    }
  }

  method SynthesizeOne(nodes: seq<McmNode>, c: int) returns (next: seq<McmNode>, idx: nat)
    requires ValidGraph(nodes)
    ensures ValidGraph(next)
    ensures |next| >= |nodes|
    ensures forall i :: 0 <= i < |nodes| ==> next[i] == nodes[i]
    ensures idx < |next| && next[idx].coeff == c
  {
    var found, existing := FindCoeff(nodes, c);
    if found {
      return nodes, existing;
    }
    if c == 0 {
      next, idx := AppendNode(nodes, Sub(0, 0), 0);
      return;
    } else if c > 0 {
      next, idx := SynthesizePositive(nodes, c as nat);
      return;
    } else {
      var cur, posIdx := SynthesizePositive(nodes, (-c) as nat);
      next, idx := AppendNode(cur, Neg(posIdx), c);
      return;
    }
  }

  method SynthesizeMcm(targets: seq<int>) returns (nodes: seq<McmNode>, outputs: seq<nat>)
    ensures ValidGraph(nodes)
    ensures |outputs| == |targets|
    ensures forall k :: 0 <= k < |targets| ==> outputs[k] < |nodes| && nodes[outputs[k]].coeff == targets[k]
  {
    nodes := [McmNode(Input, 1)];
    outputs := [];
    var k := 0;
    while k < |targets|
      invariant 0 <= k <= |targets|
      invariant ValidGraph(nodes)
      invariant |outputs| == k
      invariant forall j :: 0 <= j < k ==> outputs[j] < |nodes| && nodes[outputs[j]].coeff == targets[j]
    {
      var nextNodes, outIdx := SynthesizeOne(nodes, targets[k]);
      nodes := nextNodes;
      outputs := outputs + [outIdx];
      k := k + 1;
    }
  }
}
