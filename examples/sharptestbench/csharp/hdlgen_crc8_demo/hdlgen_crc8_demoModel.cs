namespace hdlgen_crc8_demoBench;
public sealed class hdlgen_crc8_demoModel
{
    public uint Step(uint state, uint data)
    {
        uint mask = (1U << 8) - 1U, st = state & mask;
        for (int b = 7; b >= 0; b--)
        {
            uint fb = ((st >> 7) ^ ((data >> b) & 1U)) & 1U;
            st = ((st << 1) & mask) ^ (fb != 0 ? 7U & mask : 0U);
        }
        return st;
    }
}