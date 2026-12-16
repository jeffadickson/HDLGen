namespace hdlgen_mcm_demoBench;

/// <summary>Cycle-accurate reference model for multiplierless MCM block 'hdlgen_mcm_demo'.</summary>
public sealed class hdlgen_mcm_demoModel
{
    public static readonly int[] Constants = [5, 7, 13, 29, -45, 105];
    public long[] Evaluate(long x)
    {
        var res = new long[Constants.Length];
        for (int i = 0; i < Constants.Length; i++) res[i] = x * Constants[i];
        return res;
    }
}
