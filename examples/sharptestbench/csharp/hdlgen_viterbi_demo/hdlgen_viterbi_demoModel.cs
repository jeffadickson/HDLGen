namespace hdlgen_viterbi_demoBench;
public sealed class hdlgen_viterbi_demoModel
{
    private static readonly (int Ns0, int Ns1, int O0, int O1)[] Table = [(0,2,0,3), (0,2,3,0), (1,3,1,2), (1,3,2,1)];
    private int _state;
    public int Step(int bit) { var e = Table[_state]; _state = bit != 0 ? e.Ns1 : e.Ns0; return bit != 0 ? e.O1 : e.O0; }
}