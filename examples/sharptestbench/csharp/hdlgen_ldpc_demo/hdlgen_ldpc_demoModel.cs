namespace hdlgen_ldpc_demoBench;

public sealed class hdlgen_ldpc_demoModel
{
    private static readonly int[][] Checks = [
        [0, 5, 10],
        [1, 6, 11],
        [2, 7, 8],
        [3, 4, 9],
        [1, 8, 15],
        [2, 9, 12],
        [3, 10, 13],
        [0, 11, 14],
    ];
    public ulong ComputeSyndrome(ulong codeword)
    {
        ulong syn = 0;
        for (int c = 0; c < Checks.Length; c++)
        {
            ulong parity = 0;
            foreach (int v in Checks[c]) parity ^= (codeword >> v) & 1UL;
            syn |= parity << c;
        }
        return syn;
    }
}
