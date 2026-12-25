using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace BetterDogtags;

/// <summary>
/// SPT 5.0 server-only mod. At PostLoad+1 it reads config.json from the mod folder and
/// applies a configurable weight to every vanilla PMC dogtag template in memory.
/// No on-disk SPT data files are modified, so checks.dat validation keeps passing.
/// </summary>
[Injectable(InjectionType.Singleton, int.MaxValue, TypePriority = OnLoadOrder.PostLoad + 1)]
public sealed class BetterDogtagsPatch(
    TemplateTable templateTable,
    ModHelper modHelper,
    ISptLogger<BetterDogtagsPatch> logger) : IOnLoad
{
    public const double DefaultWeightReductionKg = 10.0;
    public const double MaxWeightReductionKg = 1000.0;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var modFolder = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var configPath = Path.Combine(modFolder, BetterDogtagsConfigLoader.FileName);
        var config = BetterDogtagsConfigLoader.Load(configPath, out var warning);

        if (!string.IsNullOrWhiteSpace(warning))
        {
            logger.Warning($"[BetterDogtags] {warning}");
        }

        if (!config.Enabled)
        {
            logger.Info("[BetterDogtags] Disabled in config.json; vanilla dogtag weights were left unchanged.");
            return Task.CompletedTask;
        }

        var reductionKg = config.WeightReductionKg;
        if (double.IsNaN(reductionKg) || double.IsInfinity(reductionKg)
            || reductionKg < 0 || reductionKg > MaxWeightReductionKg)
        {
            logger.Warning($"[BetterDogtags] weightReductionKg={reductionKg} is invalid or outside 0..{MaxWeightReductionKg}; falling back to {DefaultWeightReductionKg} kg.");
            reductionKg = DefaultWeightReductionKg;
        }

        var targetWeight = -reductionKg;
        var dogtags = DogtagCatalog.FindPmcDogtags(templateTable.Items);

        if (dogtags.Count == 0)
        {
            logger.Warning("[BetterDogtags] No PMC dogtag templates were found in TemplateTable; no changes were applied.");
            return Task.CompletedTask;
        }

        var result = DogtagWeightApplier.Apply(dogtags, targetWeight, config);
        logger.Success(
            $"[BetterDogtags] Applied weight {targetWeight:0.###} kg to {result.Applied}/{result.Found} PMC dogtag template(s) "
            + $"(BEAR {result.Bear}, USEC {result.Usec}, special {result.Special}); "
            + $"changed {result.Changed}, already at target {result.AlreadyAtTarget}, skipped by config {result.SkippedByConfig}.");

        return Task.CompletedTask;
    }
}
