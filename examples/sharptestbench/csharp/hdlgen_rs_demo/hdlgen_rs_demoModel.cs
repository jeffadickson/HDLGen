namespace hdlgen_rs_demoBench;
public sealed class hdlgen_rs_demoModel
{
    private static readonly int[][] Rows = [[0, 5, 7], [0, 1, 6], [1, 2, 5], [0, 2, 3, 5, 6, 7], [1, 3, 4, 5, 6], [2, 4, 5, 6, 7], [3, 5, 6, 7], [4, 6, 7]];
    public int Multiply(int sym)
    {
        int res = 0;
        for (int r = 0; r < Rows.Length; r++) { int b = 0; foreach (int c in Rows[r]) b ^= (sym >> c) & 1; res |= b << r; }
        return res;
    }
}