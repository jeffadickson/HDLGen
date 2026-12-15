include "McmCore.dfy"
include "FftCore.dfy"
include "ExtraCores.dfy"

// Exact FFT/NTT-based large-integer multiplier (Schönhage-Strassen / cyclic convolution + carry propagation).
module FftMulCore {
  import McmCore
  import FftCore
  import NttCore

  predicate ValidFftMulParams(logN: nat, limbBits: nat, modulus: nat, root: nat, invRoot: nat, invN: nat) {
    2 <= logN <= 6 &&
    2 <= limbBits <= 8 &&
    modulus >= 5 &&
    var n := McmCore.Pow2(logN);
    var limbs := n / 2;
    var maxLimb := McmCore.Pow2(limbBits) - 1;
    // Exact algebraic root & inverse identities mod q
    NttCore.ModPow(root, n, modulus) == 1 &&
    (root * invRoot) % modulus == 1 &&
    (n * invN) % modulus == 1 &&
    // No-wraparound condition: max linear convolution limb strictly below modulus q
    limbs * maxLimb * maxLimb < modulus
  }

  datatype FftMulPlan = FftMulPlan(
    stages: seq<seq<FftCore.Butterfly>>,
    bitRev: seq<nat>,
    fwdTwiddles: seq<nat>,
    invTwiddles: seq<nat>,
    invN: nat
  )

  method SynthesizeFftMul(logN: nat, limbBits: nat, modulus: nat, root: nat, invRoot: nat, invN: nat)
    returns (plan: FftMulPlan)
    requires ValidFftMulParams(logN, limbBits, modulus, root, invRoot, invN)
    ensures |plan.stages| == logN
    ensures forall s :: 0 <= s < logN ==> FftCore.ValidFftStage(plan.stages[s], McmCore.Pow2(logN))
    ensures |plan.bitRev| == McmCore.Pow2(logN)
    ensures |plan.fwdTwiddles| == McmCore.Pow2(logN) / 2
    ensures |plan.invTwiddles| == McmCore.Pow2(logN) / 2
    ensures forall k :: 0 <= k < |plan.fwdTwiddles| ==> plan.fwdTwiddles[k] < modulus
    ensures forall k :: 0 <= k < |plan.invTwiddles| ==> plan.invTwiddles[k] < modulus
  {
    var n := McmCore.Pow2(logN);
    var stages, bitRev, fwdTw := NttCore.SynthesizeNtt(logN, modulus, root);
    var half := n / 2;
    var invTw: seq<nat> := [];
    var k: nat := 0;
    while k < half
      invariant k <= half
      invariant |invTw| == k
      invariant forall j :: 0 <= j < k ==> invTw[j] < modulus
    {
      invTw := invTw + [NttCore.ModPow(invRoot, k, modulus)];
      k := k + 1;
    }
    plan := FftMulPlan(stages, bitRev, fwdTw, invTw, invN);
  }
}
