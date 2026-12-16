namespace hdlgen_ntt8_demoBench;
public sealed class hdlgen_ntt8_demoModel
{
    public const int Size = 8, Modulus = 257;
    public int[] Transform(int[] input)
    {
        int[] br = [0, 4, 2, 6, 1, 5, 3, 7];
        int[] tw = [1, 4, 16, 64];
        var buf = new int[Size];
        for (int i = 0; i < Size; i++) buf[i] = ((input[br[i]] % Modulus) + Modulus) % Modulus;
        for (int half = 1, twStep = Size / 2; half < Size; half <<= 1, twStep >>= 1)
            for (int g = 0; g < Size; g += half << 1)
                for (int i = 0; i < half; i++)
                {
                    long u = buf[g+i], v = ((long)buf[g+i+half] * tw[i * twStep]) % Modulus;
                    buf[g+i] = (int)((u + v) % Modulus); buf[g+i+half] = (int)((u + Modulus - v) % Modulus);
                }
        return buf;
    }
}