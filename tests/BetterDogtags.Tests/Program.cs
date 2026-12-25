using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using IOPath = System.IO.Path;

namespace BetterDogtags.Tests;

internal static class Program
{
    private const string DogtagsNodeId = "6aa0113024680d57d406b661";
    private static int _failures;

    private sealed record RawItem(string Id, string Name, string Parent, string Type, double Weight);

    private static int Main(string[] args)
    {
        var runtimeDir = args.Length > 0
            ? args[0]
            : Environment.GetEnvironmentVariable("SPT_RUNTIME_DIR") ?? @"C:\SPT\SPT_Runtime";
        var itemsPath = IOPath.Combine(runtimeDir, "SPT_Data", "database", "templates", "items.json");

        if (!File.Exists(itemsPath))
        {
            Console.Error.WriteLine($"items.json not found: {itemsPath}");
            Console.Error.WriteLine("Pass the SPT_Runtime directory as the first argument.");
            return 2;
        }

        var raw = LoadCandidates(itemsPath);
        Console.WriteLine($"SPT runtime: {runtimeDir}");
        Console.WriteLine($"Loaded {raw.Count} candidate items from items.json");

        TestCatalog(raw);
        TestDefaultApplication(raw);
        TestGroupToggles(raw);
        TestWeights(raw);
        TestConfigLoader();
        TestMetadata();

        Console.WriteLine();
        Console.WriteLine(_failures == 0 ? "ALL TESTS PASSED" : $"{_failures} TEST(S) FAILED");
        return _failures == 0 ? 0 : 1;
    }

    private static void TestCatalog(List<RawItem> raw)
    {
        var dict = BuildItems(raw, out _);
        var found = DogtagCatalog.FindPmcDogtags(dict);

        Check("finds all 61 SPT 5.0.0 PMC dogtag item variants", found.Count == 61);
        Check("BEAR variants = 29", found.Count(x => x.Group == DogtagGroup.Bear) == 29);
        Check("USEC variants = 29", found.Count(x => x.Group == DogtagGroup.Usec) == 29);
        Check("special variants (Black Division) = 3", found.Count(x => x.Group == DogtagGroup.Special) == 3);
        Check("excludes Dogtags node", found.All(x => x.Item.Type != "Node" && x.Name != "Dogtags"));
        Check("excludes dogtag cases", found.All(x => !x.Name.Contains("container", StringComparison.OrdinalIgnoreCase)));
        Check("includes base BEAR and USEC templates",
            found.Any(x => x.Name == "item_barter_dogtags_bear") && found.Any(x => x.Name == "item_barter_dogtags_usec"));
        Check("does not contain any hard-coded non-vanilla ids",
            found.All(x => x.Item.Id.ToString() is not ("ba8fc7e6e6bfe9a561372c79" or "9de06b1142a29d1e6304f410")));
    }

    private static void TestDefaultApplication(List<RawItem> raw)
    {
        var dict = BuildItems(raw, out var baseline);
        var found = DogtagCatalog.FindPmcDogtags(dict);
        var config = new BetterDogtagsConfig();
        var result = DogtagWeightApplier.Apply(found, -config.WeightReductionKg, config);

        Check("default config: applied = 61/61", result.Applied == 61 && result.Found == 61 && result.SkippedByConfig == 0);
        Check("default config: all 61 templates changed from vanilla weights", result.Changed == 61);
        Check("default config: target weight is -10 kg", Math.Abs(result.TargetWeight + 10.0) < 1e-9);
        Check("all matched dogtags now weigh -10 kg", found.All(x => Math.Abs(x.Item.Properties.Weight + 10.0) < 1e-9));
        Check("Dogtags node weight is untouched", Math.Abs(dict[new MongoId(DogtagsNodeId.AsSpan())].Properties.Weight - 1.0) < 1e-9);
        Check("dogtag case weights are untouched", CasesUnchanged(raw, dict, baseline));
        var matchedKeys = found.Select(x => x.Item.Id).ToHashSet();
        Check("non-dogtag items are untouched", dict.Where(kv => !matchedKeys.Contains(kv.Key)).All(kv => Math.Abs(kv.Value.Properties.Weight - baseline[kv.Key]) < 1e-9));

        var second = DogtagWeightApplier.Apply(found, -10.0, config);
        Check("re-applying same weight changes nothing", second.Changed == 0 && second.AlreadyAtTarget == 61);
    }

    private static void TestGroupToggles(List<RawItem> raw)
    {
        var dict = BuildItems(raw, out var baseline);
        var found = DogtagCatalog.FindPmcDogtags(dict);
        var config = new BetterDogtagsConfig { ApplyToSpecialVariants = false, ApplyToBear = true, ApplyToUsec = true };
        var result = DogtagWeightApplier.Apply(found, -10.0, config);
        Check("disabling special variants applies 58, skips 3", result.Applied == 58 && result.SkippedByConfig == 3);
        Check("BEAR and USEC become -10 when special disabled",
            found.Where(x => x.Group != DogtagGroup.Special).All(x => Math.Abs(x.Item.Properties.Weight + 10.0) < 1e-9));
        Check("special variants keep vanilla weight when disabled",
            found.Where(x => x.Group == DogtagGroup.Special).All(x => Math.Abs(x.Item.Properties.Weight - baseline[x.Item.Id]) < 1e-9));

        dict = BuildItems(raw, out _);
        found = DogtagCatalog.FindPmcDogtags(dict);
        config = new BetterDogtagsConfig { ApplyToBear = false };
        result = DogtagWeightApplier.Apply(found, -10.0, config);
        Check("disabling BEAR applies 32, skips 29", result.Applied == 32 && result.SkippedByConfig == 29);

        dict = BuildItems(raw, out _);
        found = DogtagCatalog.FindPmcDogtags(dict);
        config = new BetterDogtagsConfig { ApplyToBear = false, ApplyToUsec = false, ApplyToSpecialVariants = false };
        result = DogtagWeightApplier.Apply(found, -10.0, config);
        Check("all groups disabled changes nothing", result.Applied == 0 && result.Changed == 0 && result.SkippedByConfig == 61);
    }

    private static void TestWeights(List<RawItem> raw)
    {
        foreach (var (reduction, expected) in new[] { (0.0, 0.0), (5.0, -5.0), (12.5, -12.5), (100.0, -100.0) })
        {
            var dict = BuildItems(raw, out _);
            var found = DogtagCatalog.FindPmcDogtags(dict);
            var config = new BetterDogtagsConfig { WeightReductionKg = reduction };
            var result = DogtagWeightApplier.Apply(found, -reduction, config);
            Check($"weightReductionKg={reduction} -> weight {expected} kg on all results",
                found.All(x => Math.Abs(x.Item.Properties.Weight - expected) < 1e-9) && result.Applied == 61);
        }
    }

    private static void TestConfigLoader()
    {
        var dir = IOPath.Combine(Environment.CurrentDirectory, ".betterdogtags-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var missingPath = IOPath.Combine(dir, "missing.json");
            var missing = BetterDogtagsConfigLoader.Load(missingPath, out var warnMissing);
            Check("missing config falls back to defaults with warning",
                warnMissing is not null && missing.Enabled && Math.Abs(missing.WeightReductionKg - 10.0) < 1e-9 && missing.ApplyToBear && missing.ApplyToUsec && missing.ApplyToSpecialVariants);

            var invalidPath = IOPath.Combine(dir, "invalid.json");
            File.WriteAllText(invalidPath, "{ not valid json", Encoding.UTF8);
            var invalid = BetterDogtagsConfigLoader.Load(invalidPath, out var warnInvalid);
            Check("invalid config falls back to defaults with warning",
                warnInvalid is not null && invalid.Enabled && Math.Abs(invalid.WeightReductionKg - 10.0) < 1e-9);

            var partialPath = IOPath.Combine(dir, "partial.json");
            File.WriteAllText(partialPath, "{ \"weightReductionKg\": 3.5 }", Encoding.UTF8);
            var partial = BetterDogtagsConfigLoader.Load(partialPath, out var warnPartial);
            Check("partial config keeps defaults for omitted fields",
                warnPartial is null && Math.Abs(partial.WeightReductionKg - 3.5) < 1e-9 && partial.Enabled && partial.ApplyToBear && partial.ApplyToUsec && partial.ApplyToSpecialVariants);

            var relaxedPath = IOPath.Combine(dir, "relaxed.json");
            File.WriteAllText(relaxedPath, "{ // comment\n \"enabled\": true, \"weightReductionKg\": 7, \"applyToBear\": false, }", Encoding.UTF8);
            var relaxed = BetterDogtagsConfigLoader.Load(relaxedPath, out var warnRelaxed);
            Check("comments and trailing commas are accepted",
                warnRelaxed is null && Math.Abs(relaxed.WeightReductionKg - 7.0) < 1e-9 && !relaxed.ApplyToBear);

            var wrongTypePath = IOPath.Combine(dir, "wrong-type.json");
            File.WriteAllText(wrongTypePath, "{ \"weightReductionKg\": \"ten\" }", Encoding.UTF8);
            var wrongType = BetterDogtagsConfigLoader.Load(wrongTypePath, out var warnWrongType);
            Check("wrong value type falls back to defaults with warning",
                warnWrongType is not null && Math.Abs(wrongType.WeightReductionKg - 10.0) < 1e-9);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static void TestMetadata()
    {
        var metadata = new ModMetadata();
        Check("metadata name/author/version/GUID",
            metadata.Name == "BetterDogtags" && metadata.Author == "laoba" && metadata.Version.ToString() == "1.0.0"
            && metadata.ModGuid == "com.laoba.betterdogtags" && metadata.License == "MIT"
            && metadata.Url == "https://github.com/laoba461/BetterDogtags");
    }

    private static Dictionary<MongoId, TemplateItem> BuildItems(List<RawItem> raw, out Dictionary<MongoId, double> baseline)
    {
        var dict = new Dictionary<MongoId, TemplateItem>();
        baseline = new Dictionary<MongoId, double>();
        foreach (var r in raw)
        {
            var key = new MongoId(r.Id.AsSpan());
            var item = (TemplateItem)RuntimeHelpers.GetUninitializedObject(typeof(TemplateItem));
            var props = RuntimeHelpers.GetUninitializedObject(typeof(TemplateItemProperties));
            SetProp(item, "Id", key);
            SetProp(item, "Name", r.Name);
            SetProp(item, "Parent", new MongoId(r.Parent.AsSpan()));
            SetProp(item, "Type", r.Type);
            SetProp(props, "Weight", r.Weight);
            SetProp(item, "Properties", props);
            dict[key] = item;
            baseline[key] = r.Weight;
        }
        return dict;
    }

    private static bool CasesUnchanged(List<RawItem> raw, Dictionary<MongoId, TemplateItem> dict, Dictionary<MongoId, double> baseline)
    {
        foreach (var r in raw)
        {
            if (r.Name is "item_container_dogtag" or "item_container_dogtag_twitch")
            {
                var key = new MongoId(r.Id.AsSpan());
                if (Math.Abs(dict[key].Properties.Weight - baseline[key]) > 1e-9)
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static void SetProp(object target, string name, object? value)
    {
        var prop = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
            ?? throw new InvalidOperationException($"Property {name} not found on {target.GetType().FullName}");
        prop.SetValue(target, value);
    }

    private static List<RawItem> LoadCandidates(string itemsPath)
    {
        var result = new List<RawItem>();
        using var doc = JsonDocument.Parse(File.ReadAllBytes(itemsPath));
        var arbitrary = 0;
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (prop.Value.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var name = GetString(prop.Value, "_name") ?? string.Empty;
            var parent = GetString(prop.Value, "_parent") ?? string.Empty;
            var type = GetString(prop.Value, "_type") ?? string.Empty;
            var weight = 0.0;
            if (prop.Value.TryGetProperty("_props", out var props) && props.ValueKind == JsonValueKind.Object
                && props.TryGetProperty("Weight", out var w) && w.ValueKind == JsonValueKind.Number)
            {
                weight = w.GetDouble();
            }

            var isDogtag = name.StartsWith("item_barter_dogtags_", StringComparison.OrdinalIgnoreCase)
                || parent.Equals(DogtagsNodeId, StringComparison.OrdinalIgnoreCase)
                || name.Contains("container_dogtag", StringComparison.OrdinalIgnoreCase)
                || name.Equals("Dogtags", StringComparison.OrdinalIgnoreCase);
            var isArbitraryControl = false;
            if (!isDogtag && type == "Item" && arbitrary < 12)
            {
                arbitrary++;
                isArbitraryControl = true;
            }

            if (!isDogtag && !isArbitraryControl)
            {
                continue;
            }

            result.Add(new RawItem(prop.Name, name, parent, type, weight));
        }

        return result;
    }

    private static string? GetString(JsonElement obj, string property)
    {
        return obj.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static void Check(string name, bool condition)
    {
        if (!condition)
        {
            _failures++;
        }
        Console.WriteLine($"{(condition ? "[PASS]" : "[FAIL]")} {name}");
    }
}
