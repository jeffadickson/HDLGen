namespace hdlgen_cordic_demoBench;
public sealed class hdlgen_cordic_demoModel
{
    public static readonly int[] Atan = [8192, 4836, 2555, 1297, 651, 326, 163, 81];
    public (int X, int Y, int Z) Rotate(int x, int y, int z)
    {
        for (int i = 0; i < Atan.Length; i++)
        {
            if (z >= 0) (x, y, z) = (x - (y >> i), y + (x >> i), z - Atan[i]);
            else (x, y, z) = (x + (y >> i), y - (x >> i), z + Atan[i]);
        }
        return (x, y, z);
    }
}