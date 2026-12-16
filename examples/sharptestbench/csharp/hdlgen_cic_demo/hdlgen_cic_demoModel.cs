namespace hdlgen_cic_demoBench;
public sealed class hdlgen_cic_demoModel
{
    private readonly long[] _integ = new long[3], _comb = new long[3];
    private int _cnt;
    public long? Step(long x)
    {
        long v = x;
        for (int s = 0; s < _integ.Length; s++) { _integ[s] += v; v = _integ[s]; }
        if (++_cnt < 4) return null;
        _cnt = 0;
        for (int s = 0; s < _comb.Length; s++) { long diff = v - _comb[s]; _comb[s] = v; v = diff; }
        return v;
    }
}