namespace hdlgen_mmcm_demoBench;
public sealed class hdlgen_mmcm_demoModel
{
    public static readonly int[] Constants = [5, 13, 29, -45];
    public long Evaluate(int sel, long x) => sel >= 0 && sel < Constants.Length ? x * Constants[sel] : 0;
}