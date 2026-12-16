namespace hdlgen_iir_demoBench;

/// <summary>Cycle-accurate Transposed Direct Form II IIR reference model.</summary>
public sealed class hdlgen_iir_demoModel
{
    public static readonly int[] B = [4, 8, 4];
    public static readonly int[] AFeedback = [-6, 3];
    public const int FractionalBits = 4;
    private readonly long[] _state = new long[Math.Max(B.Length, AFeedback.Length + 1) - 1];

    public void Reset() => Array.Clear(_state);

    public long Step(long x)
    {
        long yComb = B[0] * x + (_state.Length > 0 ? _state[0] : 0);
        long yFb = FractionalBits > 0 ? (yComb >> FractionalBits) : yComb;
        var next = new long[_state.Length];
        for (int i = 0; i < _state.Length; i++)
        {
            long v = 0;
            if (i + 1 < B.Length) v += B[i + 1] * x;
            if (i < AFeedback.Length) v -= AFeedback[i] * yFb;
            if (i + 1 < _state.Length) v += _state[i + 1];
            next[i] = v;
        }
        Array.Copy(next, _state, _state.Length);
        return yComb;
    }
}