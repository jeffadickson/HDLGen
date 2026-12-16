namespace hdlgen_median8_demoBench;
public sealed class hdlgen_median8_demoModel { public int Median(int[] vals) => vals.OrderBy(v => v).ElementAt(4); }