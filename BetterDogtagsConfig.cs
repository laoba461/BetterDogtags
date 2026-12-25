namespace BetterDogtags;

/// <summary>
/// Contents of config.json in the mod folder. Missing properties keep these defaults.
/// </summary>
public sealed class BetterDogtagsConfig
{
    /// <summary>When false, no item weights are changed.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Reduction amount in kilograms. The resulting item weight is set to -WeightReductionKg.
    /// Default 10.0 → -10 kg per matched dogtag. Set 0 for a 0 kg dogtag; use Enabled=false for vanilla weights.
    /// </summary>
    public double WeightReductionKg { get; set; } = 10.0;

    /// <summary>Apply to BEAR dogtag items (names containing "_bear").</summary>
    public bool ApplyToBear { get; set; } = true;

    /// <summary>Apply to USEC dogtag items (names containing "_usec").</summary>
    public bool ApplyToUsec { get; set; } = true;

    /// <summary>Apply to special/event dogtag items without a BEAR/USEC name marker (e.g. Black Division).</summary>
    public bool ApplyToSpecialVariants { get; set; } = true;
}
