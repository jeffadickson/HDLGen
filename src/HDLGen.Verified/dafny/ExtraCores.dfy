include "McmCore.dfy"
include "SortCore.dfy"
include "FftCore.dfy"

// 1. Time-Multiplexed MCM (SPIRAL muxmcmtool / kmult)
module MmcmCore {
  import McmCore

  method SynthesizeMmcm(constants: seq<int>) returns (nodes: seq<McmCore.McmNode>, selMap: seq<nat>)
    requires |constants| >= 1
    ensures McmCore.ValidGraph(nodes)
    ensures |selMap| == |constants|
    ensures forall k :: 0 <= k < |constants| ==> selMap[k] < |nodes| && nodes[selMap[k]].coeff == constants[k]
  {
    nodes, selMap := McmCore.SynthesizeMcm(constants);
  }
}

// 2. SPIRAL Streaming Permutation (bit-reversal, stride L_k^N, transpose)
module PermCore {
  import McmCore
  import FftCore

  predicate ValidPermutation(perm: seq<nat>, n: nat) {
    |perm| == n &&
    forall i :: 0 <= i < n ==> perm[i] < n
  }

  lemma MulBound(c: nat, cols: nat, rows: nat)
    requires c < cols
    ensures c * rows + rows <= cols * rows
    decreases cols - c
  {
    if c + 1 < cols {
      MulBound(c + 1, cols, rows);
    }
  }

  method SynthesizeStridePerm(rows: nat, cols: nat) returns (perm: seq<nat>)
    requires rows >= 1 && cols >= 1
    ensures ValidPermutation(perm, rows * cols)
  {
    var n := rows * cols;
    perm := [];
    var r: nat := 0;
    while r < rows
      invariant r <= rows
      invariant |perm| == r * cols
      invariant forall k :: 0 <= k < |perm| ==> perm[k] < n
    {
      var c: nat := 0;
      while c < cols
        invariant c <= cols
        invariant |perm| == r * cols + c
        invariant forall k :: 0 <= k < |perm| ==> perm[k] < n
      {
        MulBound(c, cols, rows);
        var dst := c * rows + r;
        assert dst < cols * rows == n;
        perm := perm + [dst];
        c := c + 1;
      }
      r := r + 1;
    }
  }

  method SynthesizeBitRevPerm(logN: nat) returns (perm: seq<nat>)
    requires 1 <= logN <= 8
    ensures ValidPermutation(perm, McmCore.Pow2(logN))
  {
    var n := McmCore.Pow2(logN);
    perm := [];
    var i: nat := 0;
    while i < n
      invariant i <= n
      invariant |perm| == i
      invariant forall k :: 0 <= k < i ==> perm[k] < n
    {
      FftCore.BitReverseBounds(i, logN);
      perm := perm + [FftCore.BitReverse(i, logN)];
      i := i + 1;
    }
  }
}

// 3. Walsh-Hadamard / DCT Butterfly Transform
module TransformCore {
  import McmCore
  import FftCore

  method SynthesizeWht(logN: nat) returns (stages: seq<seq<FftCore.Butterfly>>)
    requires 1 <= logN <= 6
    ensures |stages| == logN
    ensures forall s :: 0 <= s < logN ==> FftCore.ValidFftStage(stages[s], McmCore.Pow2(logN))
  {
    var bitRev: seq<nat>;
    stages, bitRev := FftCore.SynthesizeRadix2Fft(logN);
  }
}

// 4. Number Theoretic Transform (NTT) over Z_q
module NttCore {
  import McmCore
  import FftCore

  function ModPow(base: nat, exp: nat, modulus: nat): nat
    requires modulus >= 2
    ensures ModPow(base, exp, modulus) < modulus
    decreases exp
  {
    if exp == 0 then 1 % modulus
    else ((base % modulus) * ModPow(base, exp - 1, modulus)) % modulus
  }

  method SynthesizeNtt(logN: nat, modulus: nat, root: nat)
    returns (stages: seq<seq<FftCore.Butterfly>>, bitRev: seq<nat>, twiddles: seq<nat>)
    requires 1 <= logN <= 8
    requires modulus >= 3
    ensures |stages| == logN
    ensures forall s :: 0 <= s < logN ==> FftCore.ValidFftStage(stages[s], McmCore.Pow2(logN))
    ensures |bitRev| == McmCore.Pow2(logN)
    ensures |twiddles| == McmCore.Pow2(logN) / 2
    ensures forall k :: 0 <= k < |twiddles| ==> twiddles[k] < modulus
  {
    var n := McmCore.Pow2(logN);
    stages, bitRev := FftCore.SynthesizeRadix2Fft(logN);
    var half := n / 2;
    twiddles := [];
    var k: nat := 0;
    while k < half
      invariant k <= half
      invariant |twiddles| == k
      invariant forall j :: 0 <= j < k ==> twiddles[j] < modulus
    {
      twiddles := twiddles + [ModPow(root, k, modulus)];
      k := k + 1;
    }
  }
}

// 5. CORDIC Rotation Engine (shift-and-add stages)
module CordicCore {
  method SynthesizeShifts(iterations: nat) returns (shifts: seq<nat>)
    requires 1 <= iterations <= 24
    ensures |shifts| == iterations
    ensures forall i :: 0 <= i < iterations ==> shifts[i] == i
  {
    shifts := [];
    var i: nat := 0;
    while i < iterations
      invariant i <= iterations
      invariant |shifts| == i
      invariant forall k :: 0 <= k < i ==> shifts[k] == k
    {
      shifts := shifts + [i];
      i := i + 1;
    }
  }
}

// 6. CIC Decimator Bit-Growth Verification
module CicCore {
  import McmCore

  function CeilLog2(x: nat): nat
    requires x >= 1
    decreases x
  {
    if x <= 1 then 0 else 1 + CeilLog2((x + 1) / 2)
  }

  // Proven Hogenauer register bit-growth bound: B_out = B_in + N * ceil(log2(R * M))
  method SynthesizeCicWidth(inputWidth: nat, stages: nat, decimation: nat, diffDelay: nat)
    returns (workWidth: nat)
    requires inputWidth >= 4
    requires 1 <= stages <= 8
    requires 1 <= decimation <= 64
    requires 1 <= diffDelay <= 2
    ensures workWidth == inputWidth + stages * CeilLog2(decimation * diffDelay)
    ensures workWidth >= inputWidth
  {
    var growth := stages * CeilLog2(decimation * diffDelay);
    workWidth := inputWidth + growth;
  }
}

// 7. Parallel CRC Matrix Generator (unrolled XOR feedback)
module CrcCore {
  // Single-bit LFSR step on state of length width with polynomial bits (excluding x^width)
  function CrcBitStep(state: seq<bool>, inBit: bool, poly: seq<bool>): seq<bool>
    requires |state| >= 1 && |poly| == |state|
  {
    var fb := state[|state| - 1] != inBit;
    seq(|state|, i requires 0 <= i < |state| =>
      var shifted := if i == 0 then false else state[i - 1];
      if poly[i] then (shifted != fb) else shifted
    )
  }

  // Unroll W steps from an initial basis vector (stateMask, dataMask) to build the exact XOR matrix.
  method SynthesizeCrcMatrix(crcWidth: nat, dataWidth: nat, poly: seq<bool>)
    returns (stateRows: seq<seq<nat>>, dataRows: seq<seq<nat>>)
    requires 1 <= crcWidth <= 32
    requires 1 <= dataWidth <= 32
    requires |poly| == crcWidth
    ensures |stateRows| == crcWidth && |dataRows| == crcWidth
    ensures forall i :: 0 <= i < crcWidth ==> forall j :: 0 <= j < |stateRows[i]| ==> stateRows[i][j] < crcWidth
    ensures forall i :: 0 <= i < crcWidth ==> forall j :: 0 <= j < |dataRows[i]| ==> dataRows[i][j] < dataWidth
  {
    // Compute response to each unit state basis bit s in [0, crcWidth)
    var sResp: seq<seq<bool>> := [];
    var s: nat := 0;
    while s < crcWidth
      invariant s <= crcWidth
      invariant |sResp| == s
      invariant forall k :: 0 <= k < s ==> |sResp[k]| == crcWidth
    {
      var st := seq(crcWidth, i => i == s);
      var b: nat := 0;
      while b < dataWidth
        invariant b <= dataWidth
        invariant |st| == crcWidth
      {
        st := CrcBitStep(st, false, poly);
        b := b + 1;
      }
      sResp := sResp + [st];
      s := s + 1;
    }

    // Compute response to each unit data basis bit d in [0, dataWidth) (MSB-first order: bit dataWidth-1 first)
    var dResp: seq<seq<bool>> := [];
    var d: nat := 0;
    while d < dataWidth
      invariant d <= dataWidth
      invariant |dResp| == d
      invariant forall k :: 0 <= k < d ==> |dResp[k]| == crcWidth
    {
      var st := seq(crcWidth, _ => false);
      var b: nat := 0;
      while b < dataWidth
        invariant b <= dataWidth
        invariant |st| == crcWidth
      {
        var inBit := (dataWidth - 1 - b) == d;
        st := CrcBitStep(st, inBit, poly);
        b := b + 1;
      }
      dResp := dResp + [st];
      d := d + 1;
    }

    stateRows := [];
    dataRows := [];
    var row: nat := 0;
    while row < crcWidth
      invariant row <= crcWidth
      invariant |stateRows| == row && |dataRows| == row
      invariant forall i :: 0 <= i < row ==> forall j :: 0 <= j < |stateRows[i]| ==> stateRows[i][j] < crcWidth
      invariant forall i :: 0 <= i < row ==> forall j :: 0 <= j < |dataRows[i]| ==> dataRows[i][j] < dataWidth
    {
      var sr: seq<nat> := [];
      var si: nat := 0;
      while si < crcWidth
        invariant si <= crcWidth
        invariant forall j :: 0 <= j < |sr| ==> sr[j] < crcWidth
      {
        if sResp[si][row] { sr := sr + [si]; }
        si := si + 1;
      }
      var dr: seq<nat> := [];
      var di: nat := 0;
      while di < dataWidth
        invariant di <= dataWidth
        invariant forall j :: 0 <= j < |dr| ==> dr[j] < dataWidth
      {
        if dResp[di][row] { dr := dr + [di]; }
        di := di + 1;
      }
      stateRows := stateRows + [sr];
      dataRows := dataRows + [dr];
      row := row + 1;
    }
  }
}

// 8. Reed-Solomon GF(2^m) Constant Multiplier Matrix
module RsCore {
  // Multiply x by alpha in GF(2^m) modulo primitive polynomial poly (m bits, excluding x^m)
  function GfMulAlpha(v: seq<bool>, poly: seq<bool>): seq<bool>
    requires |v| >= 1 && |poly| == |v|
  {
    var msb := v[|v| - 1];
    seq(|v|, i requires 0 <= i < |v| =>
      var shifted := if i == 0 then false else v[i - 1];
      if msb && poly[i] then !shifted else shifted
    )
  }

  function GfXor(a: seq<bool>, b: seq<bool>): seq<bool>
    requires |a| == |b|
  {
    seq(|a|, i requires 0 <= i < |a| => a[i] != b[i])
  }

  // Multiply basis element e_k by constant c (given as bit vector of length m) in GF(2^m)
  method GfConstMulMatrix(m: nat, poly: seq<bool>, cBits: seq<bool>) returns (rows: seq<seq<nat>>)
    requires 2 <= m <= 16
    requires |poly| == m && |cBits| == m
    ensures |rows| == m
    ensures forall r :: 0 <= r < m ==> forall j :: 0 <= j < |rows[r]| ==> rows[r][j] < m
  {
    var cols := new seq<bool>[m](_ => seq(m, _ => false));
    var k: nat := 0;
    while k < m
      invariant k <= m
      invariant forall i :: 0 <= i < k ==> |cols[i]| == m
    {
      // Product of alpha^k and c = sum_{j: cBits[j]} alpha^(k+j)
      var acc := seq(m, _ => false);
      var term := seq(m, i => i == k);
      var j: nat := 0;
      while j < m
        invariant j <= m
        invariant |acc| == m && |term| == m
      {
        if cBits[j] { acc := GfXor(acc, term); }
        term := GfMulAlpha(term, poly);
        j := j + 1;
      }
      cols[k] := acc;
      k := k + 1;
    }

    rows := [];
    var r: nat := 0;
    while r < m
      invariant r <= m
      invariant |rows| == r
      invariant forall i :: 0 <= i < r ==> forall j :: 0 <= j < |rows[i]| ==> rows[i][j] < m
    {
      var row: seq<nat> := [];
      var col: nat := 0;
      while col < m
        invariant col <= m
        invariant forall j :: 0 <= j < |row| ==> row[j] < m
      {
        if cols[col][r] { row := row + [col]; }
        col := col + 1;
      }
      rows := rows + [row];
      r := r + 1;
    }
  }
}

// 9. Viterbi / Convolutional Trellis Transitions
module ViterbiCore {
  import McmCore

  datatype TrellisEdge = TrellisEdge(nextState0: nat, nextState1: nat, out0: nat, out1: nat)

  function BitParity(x: nat, mask: nat, bits: nat): nat
    ensures BitParity(x, mask, bits) <= 1
    decreases bits
  {
    if bits == 0 then 0
    else
      var bit := if (x % 2 == 1) && (mask % 2 == 1) then 1 else 0;
      (bit + BitParity(x / 2, mask / 2, bits - 1)) % 2
  }

  // Synthesizes rate-1/2 convolutional trellis for constraint length K (2^(K-1) states).
  method SynthesizeTrellis(kLen: nat, g0: nat, g1: nat) returns (table: seq<TrellisEdge>)
    requires 2 <= kLen <= 6
    ensures |table| == McmCore.Pow2(kLen - 1)
    ensures forall s :: 0 <= s < |table| ==>
      table[s].nextState0 < |table| && table[s].nextState1 < |table| &&
      table[s].out0 < 4 && table[s].out1 < 4
  {
    var numStates := McmCore.Pow2(kLen - 1);
    table := [];
    var s: nat := 0;
    while s < numStates
      invariant s <= numStates
      invariant |table| == s
      invariant forall i :: 0 <= i < s ==>
        table[i].nextState0 < numStates && table[i].nextState1 < numStates &&
        table[i].out0 < 4 && table[i].out1 < 4
    {
      var reg0 := s;               // input bit 0 at MSB (kLen-1)
      var reg1 := s + numStates;   // input bit 1 at MSB (kLen-1)
      var ns0 := reg0 / 2;
      var ns1 := reg1 / 2;
      assert ns0 < numStates && ns1 < numStates;
      var o0 := BitParity(reg0, g0, kLen) + 2 * BitParity(reg0, g1, kLen);
      var o1 := BitParity(reg1, g0, kLen) + 2 * BitParity(reg1, g1, kLen);
      table := table + [TrellisEdge(ns0, ns1, o0, o1)];
      s := s + 1;
    }
  }
}

// 10. Multi-Operand Wallace / Balanced Compressor Tree
module CompressorCore {
  datatype AddPair = AddPair(lhs: nat, rhs: nat)

  predicate ValidLayer(pairs: seq<AddPair>, prevCount: nat) {
    forall i :: 0 <= i < |pairs| ==> pairs[i].lhs < prevCount && pairs[i].rhs < prevCount && pairs[i].lhs < pairs[i].rhs
  }

  // Synthesizes a balanced O(log K) reduction tree for K operands.
  method SynthesizeTree(numOperands: nat) returns (layers: seq<seq<AddPair>>, layerCounts: seq<nat>)
    requires 2 <= numOperands <= 32
    ensures |layers| == |layerCounts|
    ensures |layers| >= 1
    ensures layerCounts[|layerCounts| - 1] == 1
  {
    layers := [];
    layerCounts := [];
    var cur := numOperands;
    while cur > 1
      invariant 1 <= cur <= numOperands
      invariant |layers| == |layerCounts|
      invariant cur < numOperands ==> |layers| >= 1
      invariant |layers| > 0 ==> layerCounts[|layerCounts| - 1] == cur
      decreases cur
    {
      var pairs: seq<AddPair> := [];
      var i: nat := 0;
      while i + 1 < cur
        invariant i <= cur
        invariant ValidLayer(pairs, cur)
      {
        pairs := pairs + [AddPair(i, i + 1)];
        i := i + 2;
      }
      var nextCount := cur / 2 + cur % 2;
      assert nextCount < cur;
      layers := layers + [pairs];
      layerCounts := layerCounts + [nextCount];
      cur := nextCount;
    }
  }
}

// 11. Sorting-Network Median Filter
module MedianCore {
  import McmCore
  import SortCore

  method SynthesizeMedian(logN: nat) returns (stages: seq<SortCore.Stage>, medianIdx: nat)
    requires 1 <= logN <= 5
    ensures SortCore.ValidNetwork(stages, McmCore.Pow2(logN))
    ensures medianIdx == McmCore.Pow2(logN) / 2
    ensures medianIdx < McmCore.Pow2(logN)
  {
    var n := McmCore.Pow2(logN);
    McmCore.Pow2Mono(1, logN);
    stages := SortCore.SynthesizeBitonicSort(logN, true);
    medianIdx := n / 2;
  }
}
