using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;

namespace BetterDogtags;

public enum DogtagGroup
{
    Bear,
    Usec,
    Special
}

public readonly record struct DogtagEntry(TemplateItem Item, string Name, DogtagGroup Group);

internal static class DogtagCatalog
{
    /// <summary>
    /// In SPT 5.0.0 all PMC dogtag item variants are direct Item children of the "Dogtags"
    /// node (6aa0113024680d57d406b661) and their template names start with "item_barter_dogtags_".
    /// </summary>
    public const string DogtagsNodeId = "6aa0113024680d57d406b661";
    public const string DogtagNamePrefix = "item_barter_dogtags_";

    public static List<DogtagEntry> FindPmcDogtags(IEnumerable<KeyValuePair<MongoId, TemplateItem>> items)
    {
        var result = new List<DogtagEntry>();
        if (items is null)
        {
            return result;
        }

        foreach (var pair in items)
        {
            var item = pair.Value;
            if (item?.Properties is null)
            {
                continue;
            }

            if (!string.Equals(item.Type, "Item", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var name = item.Name ?? string.Empty;
            var matchesName = name.StartsWith(DogtagNamePrefix, StringComparison.OrdinalIgnoreCase);
            var matchesParent = string.Equals(item.Parent.ToString(), DogtagsNodeId, StringComparison.OrdinalIgnoreCase);

            if (!matchesName && !matchesParent)
            {
                continue;
            }

            // Guard: never touch dogtag cases/containers even if SPT later attaches them to the same node.
            if (name.IndexOf("container", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                continue;
            }

            result.Add(new DogtagEntry(item, name, GetGroup(name)));
        }

        return result;
    }

    public static DogtagGroup GetGroup(string name)
    {
        if (name.IndexOf("_bear", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return DogtagGroup.Bear;
        }

        if (name.IndexOf("_usec", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return DogtagGroup.Usec;
        }

        return DogtagGroup.Special;
    }

    public static bool IsGroupEnabled(DogtagGroup group, BetterDogtagsConfig config)
    {
        return group switch
        {
            DogtagGroup.Bear => config.ApplyToBear,
            DogtagGroup.Usec => config.ApplyToUsec,
            DogtagGroup.Special => config.ApplyToSpecialVariants,
            _ => false
        };
    }
}
