namespace hdlgen_sort8_demoBench;

/// <summary>Reference model for 8-element Bitonic Sorting Network.</summary>
public sealed class hdlgen_sort8_demoModel
{
    public const int Size = 8;
    public const int Latency = 6;
    public const bool Ascending = true;

    public int[] Sort(int[] input)
    {
        var copy = (int[])input.Clone();
        Array.Sort(copy);
        
        return copy;
    }
}