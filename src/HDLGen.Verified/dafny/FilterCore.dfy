include "McmCore.dfy"

module FilterCore {
  import McmCore

  function FirDirect(coeffs: seq<int>, inputs: seq<int>, n: nat, k: nat): int
    requires n < |inputs|
    requires k <= |coeffs|
    decreases |coeffs| - k
  {
    if k == |coeffs| || k > n then 0
    else coeffs[k] * inputs[n - k] + FirDirect(coeffs, inputs, n, k + 1)
  }

  function FirTdfStep(coeffs: seq<int>, state: seq<int>, x: int): (int, seq<int>)
    requires |coeffs| >= 1
    requires |state| == |coeffs| - 1
  {
    var y := coeffs[0] * x + (if |state| > 0 then state[0] else 0);
    var nextState := seq(|state|, i requires 0 <= i < |state| =>
      coeffs[i + 1] * x + (if i + 1 < |state| then state[i + 1] else 0)
    );
    (y, nextState)
  }

  function ZeroState(len: nat): seq<int> {
    seq(len, _ => 0)
  }

  // Exact TDF state definition: state[i] = sum_{m=0}^{...} coeffs[i + 1 + m] * inputs[n - 1 - m]
  function TdfSum(coeffs: seq<int>, inputs: seq<int>, n: nat, tap: nat): int
    requires n <= |inputs|
    requires tap <= |coeffs|
    decreases |coeffs| - tap
  {
    if tap == |coeffs| || n == 0 then 0
    else coeffs[tap] * inputs[n - 1] + TdfSum(coeffs, inputs, n - 1, tap + 1)
  }

  lemma TdfSumEqualsFirDirect(coeffs: seq<int>, inputs: seq<int>, n: nat)
    requires |coeffs| >= 1
    requires n < |inputs|
    ensures coeffs[0] * inputs[n] + TdfSum(coeffs, inputs, n, 1) == FirDirect(coeffs, inputs, n, 0)
  {
    TdfSumMatchesDirectHelper(coeffs, inputs, n, 0);
  }

  lemma TdfSumMatchesDirectHelper(coeffs: seq<int>, inputs: seq<int>, n: nat, k: nat)
    requires n < |inputs|
    requires k <= |coeffs|
    ensures (if k == |coeffs| || k > n then 0 else coeffs[k] * inputs[n - k] + TdfSum(coeffs, inputs, n - k, k + 1))
            == FirDirect(coeffs, inputs, n, k)
    decreases |coeffs| - k
  {
    if k < |coeffs| && k <= n {
      TdfSumMatchesDirectHelper(coeffs, inputs, n, k + 1);
    }
  }

  lemma FirTdfCorrect(coeffs: seq<int>, inputs: seq<int>, n: nat, state: seq<int>)
    requires |coeffs| >= 1
    requires n < |inputs|
    requires |state| == |coeffs| - 1
    requires forall i :: 0 <= i < |state| ==> state[i] == TdfSum(coeffs, inputs, n, i + 1)
    ensures var (y, nextState) := FirTdfStep(coeffs, state, inputs[n]);
      y == FirDirect(coeffs, inputs, n, 0) &&
      |nextState| == |coeffs| - 1 &&
      forall i :: 0 <= i < |nextState| ==> nextState[i] == TdfSum(coeffs, inputs, n + 1, i + 1)
  {
    TdfSumEqualsFirDirect(coeffs, inputs, n);
    var (y, nextState) := FirTdfStep(coeffs, state, inputs[n]);
    forall i | 0 <= i < |nextState|
      ensures nextState[i] == TdfSum(coeffs, inputs, n + 1, i + 1)
    {
      if i + 1 < |state| {
        assert state[i + 1] == TdfSum(coeffs, inputs, n, i + 2);
      } else {
        assert i + 2 == |coeffs|;
        assert TdfSum(coeffs, inputs, n, i + 2) == 0;
      }
    }
  }

  datatype FirPlan = FirPlan(
    coeffs: seq<int>,
    mcmNodes: seq<McmCore.McmNode>,
    tapNodeIdx: seq<nat>
  )

  datatype IirTdf2Plan = IirTdf2Plan(
    bCoeffs: seq<int>,
    aFeedbackCoeffs: seq<int>,
    bNodes: seq<McmCore.McmNode>,
    bTapNodeIdx: seq<nat>,
    aNodes: seq<McmCore.McmNode>,
    aTapNodeIdx: seq<nat>
  )

  method SynthesizeFir(coeffs: seq<int>) returns (plan: FirPlan)
    requires |coeffs| >= 1
    ensures McmCore.ValidGraph(plan.mcmNodes)
    ensures |plan.tapNodeIdx| == |coeffs|
    ensures forall k :: 0 <= k < |coeffs| ==>
      plan.tapNodeIdx[k] < |plan.mcmNodes| && plan.mcmNodes[plan.tapNodeIdx[k]].coeff == coeffs[k]
  {
    var nodes, outs := McmCore.SynthesizeMcm(coeffs);
    plan := FirPlan(coeffs, nodes, outs);
  }

  method SynthesizeIirTdf2(bCoeffs: seq<int>, aCoeffs: seq<int>) returns (plan: IirTdf2Plan)
    requires |bCoeffs| >= 1
    requires |aCoeffs| >= 1
    requires aCoeffs[0] == 1
    ensures McmCore.ValidGraph(plan.bNodes)
    ensures McmCore.ValidGraph(plan.aNodes)
    ensures |plan.bTapNodeIdx| == |bCoeffs|
    ensures |plan.aTapNodeIdx| == |aCoeffs| - 1
    ensures forall k :: 0 <= k < |bCoeffs| ==>
      plan.bTapNodeIdx[k] < |plan.bNodes| && plan.bNodes[plan.bTapNodeIdx[k]].coeff == bCoeffs[k]
    ensures forall k :: 0 <= k < |aCoeffs| - 1 ==>
      plan.aTapNodeIdx[k] < |plan.aNodes| && plan.aNodes[plan.aTapNodeIdx[k]].coeff == aCoeffs[k + 1]
  {
    var bNodes, bOuts := McmCore.SynthesizeMcm(bCoeffs);
    var aFb := aCoeffs[1..];
    var aNodes, aOuts := McmCore.SynthesizeMcm(aFb);
    plan := IirTdf2Plan(bCoeffs, aFb, bNodes, bOuts, aNodes, aOuts);
  }
}
