namespace hdlgen_perm_demoBench;
public sealed class hdlgen_perm_demoModel
{
    public static readonly int[] Map = [0, 2, 4, 6, 1, 3, 5, 7];
    public int[] Permute(int[] input) { var o = new int[Map.Length]; for (int i = 0; i < Map.Length; i++) o[Map[i]] = input[i]; return o; }
}