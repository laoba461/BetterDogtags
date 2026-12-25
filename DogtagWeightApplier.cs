namespace BetterDogtags;

public sealed record DogtagApplyResult(
    int Found,
    int Applied,
    int Changed,
    int AlreadyAtTarget,
    int SkippedByConfig,
    int Bear,
    int Usec,
    int Special,
    double TargetWeight);

internal static class DogtagWeightApplier
{
    public static DogtagApplyResult Apply(IReadOnlyList<DogtagEntry> dogtags, double targetWeight, BetterDogtagsConfig config)
    {
        var changed = 0;
        var alreadyAtTarget = 0;
        var skippedByConfig = 0;
        var bearCount = 0;
        var usecCount = 0;
        var specialCount = 0;

        foreach (var entry in dogtags)
        {
            if (!DogtagCatalog.IsGroupEnabled(entry.Group, config))
            {
                skippedByConfig++;
                continue;
            }

            var properties = entry.Item.Properties;

            if (Math.Abs(properties.Weight - targetWeight) > 1e-9)
            {
                properties.Weight = targetWeight;
                changed++;
            }
            else
            {
                alreadyAtTarget++;
            }

            switch (entry.Group)
            {
                case DogtagGroup.Bear:
                    bearCount++;
                    break;
                case DogtagGroup.Usec:
                    usecCount++;
                    break;
                case DogtagGroup.Special:
                    specialCount++;
                    break;
            }
        }

        return new DogtagApplyResult(
            Found: dogtags.Count,
            Applied: bearCount + usecCount + specialCount,
            Changed: changed,
            AlreadyAtTarget: alreadyAtTarget,
            SkippedByConfig: skippedByConfig,
            Bear: bearCount,
            Usec: usecCount,
            Special: specialCount,
            TargetWeight: targetWeight);
    }
}
