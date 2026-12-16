namespace hdlgen_fir_demoBench;

/// <summary>Cycle-accurate Transposed Direct Form FIR reference model.</summary>
public sealed class hdlgen_fir_demoModel
{
    public static readonly int[] Coefficients = [-3, 7, 15, 23, 15, 7, -3];
    private readonly long[] _state = new long[Math.Max(0, Coefficients.Length - 1)];

    public void Reset() => Array.Clear(_state);

    public long Step(long x)
    {
        long y = Coefficients[0] * x + (_state.Length > 0 ? _state[0] : 0);
        for (int i = 0; i < _state.Length; i++)
        {
            long next = Coefficients[i + 1] * x + (i + 1 < _state.Length ? _state[i + 1] : 0);
            _state[i] = next;
        }
        return y;
    }
}