module LdpcCore {
  predicate ValidShiftMatrix(shifts: seq<seq<int>>, nc: nat, nb: nat, p: nat) {
    p >= 1 &&
    |shifts| == nc &&
    forall r :: 0 <= r < nc ==>
      |shifts[r]| == nb &&
      forall c :: 0 <= c < nb ==> -1 <= shifts[r][c] < p as int
  }

  predicate StrictlyIncreasing(s: seq<nat>) {
    forall i, j :: 0 <= i < j < |s| ==> s[i] < s[j]
  }

  predicate ValidChecks(checks: seq<seq<nat>>, numChecks: nat, numVars: nat) {
    |checks| == numChecks &&
    forall i :: 0 <= i < numChecks ==>
      StrictlyIncreasing(checks[i]) &&
      forall j :: 0 <= j < |checks[i]| ==> checks[i][j] < numVars
  }

  // Synthesizes the Tanner graph check-node adjacency list for a CPA-structured LDPC code:
  // H is an nc x nb array of p x p circulant permutation matrices (or zero blocks when shift == -1).
  method SynthesizeCpaLdpc(shifts: seq<seq<int>>, nc: nat, nb: nat, p: nat)
    returns (checks: seq<seq<nat>>)
    requires nc >= 1 && nb >= 1 && p >= 1
    requires ValidShiftMatrix(shifts, nc, nb, p)
    ensures ValidChecks(checks, nc * p, nb * p)
  {
    checks := [];
    var r: nat := 0;
    while r < nc
      invariant r <= nc
      invariant |checks| == r * p
      invariant forall i :: 0 <= i < |checks| ==>
        StrictlyIncreasing(checks[i]) &&
        forall j :: 0 <= j < |checks[i]| ==> checks[i][j] < nb * p
    {
      var rowInBlock: nat := 0;
      while rowInBlock < p
        invariant rowInBlock <= p
        invariant |checks| == r * p + rowInBlock
        invariant forall i :: 0 <= i < |checks| ==>
          StrictlyIncreasing(checks[i]) &&
          forall j :: 0 <= j < |checks[i]| ==> checks[i][j] < nb * p
      {
        var adj: seq<nat> := [];
        var c: nat := 0;
        while c < nb
          invariant c <= nb
          invariant StrictlyIncreasing(adj)
          invariant forall j :: 0 <= j < |adj| ==> adj[j] < c * p
        {
          var sh := shifts[r][c];
          if sh >= 0 {
            var colInBlock: nat := (rowInBlock + (sh as nat)) % p;
            var varIdx: nat := c * p + colInBlock;
            assert varIdx < (c + 1) * p;
            adj := adj + [varIdx];
          }
          c := c + 1;
        }
        checks := checks + [adj];
        rowInBlock := rowInBlock + 1;
      }
      r := r + 1;
    }
  }
}
