namespace hdlgen_wht8_demoBench;
public sealed class hdlgen_wht8_demoModel
{
    public const int Size = 8;
    public int[] Transform(int[] x)
    {
        var cur = (int[])x.Clone();
        for (int half = 1; half < Size; half <<= 1)
            for (int g = 0; g < Size; g += half << 1)
                for (int i = 0; i < half; i++) { int a = cur[g+i], b = cur[g+i+half]; cur[g+i] = a+b; cur[g+i+half] = a-b; }
        return cur;
    }
}