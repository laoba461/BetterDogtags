using SPTarkov.Server.Core.Models.Spt.Mod;
using SemVer = SemanticVersioning.Version;
using SemVerRange = SemanticVersioning.Range;

namespace BetterDogtags;

/// <summary>
/// Metadata read by the SPT 5.x server mod loader.
/// Keep Name and Author limited to letters and numbers, as required by mod listings.
/// </summary>
public sealed record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.laoba.betterdogtags";

    public string Name { get; init; } = "BetterDogtags";

    public string Author { get; init; } = "laoba";

    public List<string>? Contributors { get; init; }

    public SemVer Version { get; init; } = new("1.0.0", false);

    public SemVerRange SptVersion { get; init; } = new("~5.0.0", false);

    public bool HasPrepatcher { get; init; }

    public List<string>? Incompatibilities { get; init; }

    public Dictionary<string, SemVerRange>? ModDependencies { get; init; }

    public string? Url { get; init; } = "https://github.com/laoba461/BetterDogtags";

    public string License { get; init; } = "MIT";
}
