# BetterDogtags

**BetterDogtags (更好的狗牌)** is a small server-only SPT 5.0 mod that makes every vanilla PMC dogtag variant lighter. The weight is configurable per server and defaults to **-10 kg per dogtag**.

This is a clean standalone implementation of the original PMC dogtag weight feature for SPT 5.0.

Source repository: <https://github.com/laoba461/BetterDogtags>

[简体中文说明](README.zh-CN.md)

## Features

- Applies one configurable target weight to **all PMC dogtag item variants** found in the SPT 5.0.0 item database.
- Default: **-10 kg** per dogtag (`weightReductionKg: 10.0`), matching the original default of this feature.
- Free configuration through `config.json`:
  - enable/disable the whole mod;
  - choose any weight reduction from `0` to `1000` kg;
  - optionally toggle BEAR, USEC, and special/event variants separately.
- Server-side only: writes no SPT database files, keeps `checks.dat` valid, and needs no BepInEx/Unity client plugin.
- Works on the Unity 6 based EFT client used by SPT 5.0 because the item templates are changed on the server before they are sent to the client.
- Automatically discovers all 61 vanilla PMC dogtag templates in SPT 5.0.0: **29 BEAR + 29 USEC + 3 Black Division** variants.
- Excludes the `Dogtags` parent node and dogtag cases/containers.
- Safe config handling: missing, empty, malformed, or wrong-typed config falls back to built-in defaults and logs a warning instead of crashing the server.

## In-game verification

Verified in SPT 5.0.0 with EFT 1.3.5.1.48982 (Unity 6): the server loaded `BetterDogtags 1.0.0 (GUID: com.laoba.betterdogtags)`, reported `61/61` templates updated, and the flea-market tooltip for a BEAR dogtag displayed **-10.000 kg**.

![BEAR dogtag tooltip showing -10.000 kg](docs/screenshots/flea-bear-dogtag-tooltip-minus10kg.webp)

## How the weight value works

`weightReductionKg` is the amount of weight removed. The mod sets each matched dogtag's final item weight to the negative of that value:

```text
finalWeightKg = -weightReductionKg
```

| `weightReductionKg` | Final weight per dogtag | Meaning |
| --- | --- | --- |
| `10.0` (default) | `-10.0 kg` | Original default behavior |
| `5.0` | `-5.0 kg` | Half the default reduction |
| `0.0` | `0.0 kg` | Weightless |
| `12.5` | `-12.5 kg` | Fractional values are supported |

To keep vanilla weights, set `"enabled": false` (do not use a negative `weightReductionKg`; negative values are rejected and replaced with the default `10.0`).

## Supported dogtags

In SPT 5.0.0 / EFT 1.3.5.1, the item database contains 61 actual PMC dogtag items under the `Dogtags` node (`6aa0113024680d57d406b661`):

- 29 BEAR variants (including base, EOD, TUE, Twitch, Acolyte, Immortal, Melted, Double, Prestige, Story, Black Division BEAR variants)
- 29 USEC variants (same families)
- 3 Black Division special variants without a BEAR/USEC name marker

The mod finds them by their vanilla template-name prefix (`item_barter_dogtags_`) **and/or** by being direct `Item` children of the `Dogtags` node.

Not affected:

- the `Dogtags` tree node itself;
- `item_container_dogtag` and `item_container_dogtag_twitch` (dogtag cases/containers);
- any non-dogtag item;
- custom dogtags added by other mods, unless they reuse the vanilla `item_barter_dogtags_` prefix or are attached as `Item` children of the vanilla `Dogtags` node.

## Requirements

- **SPT 5.0.0** (metadata declares `SptVersion ~5.0.0`)
- EFT client **1.3.5.1.48982** (the client shipped with SPT 5.0.0; Unity 6 is fine)
- No additional dependencies
- Server mod only: players joining a dedicated-style setup do not need a separate client plugin. For normal SPT single-player, simply install it in your own SPT server.

## Installation

1. Close the game and the SPT server.
2. Extract `BetterDogtags-1.0.0.zip` into your **SPT root folder** (the folder that contains `SPT_Runtime`). The archive already has the correct layout:

   ```text
   SPT_Runtime\
     user\
       mods\
         BetterDogtags\
           BetterDogtags.dll
           config.json
           README.md
           README.zh-CN.md
           LICENSE
   ```

3. Start the server. Look for a line such as:

   ```text
   [BetterDogtags] Applied weight -10 kg to 61/61 PMC dogtag template(s) (BEAR 29, USEC 29, special 3); changed 61, already at target 0, skipped by config 0.
   ```

4. Start the game. Restart the client after changing the mod/config, because item templates are cached when the client connects.

## Configuration

File: `SPT_Runtime\user\mods\BetterDogtags\config.json`

```json
{
  "enabled": true,
  "weightReductionKg": 10.0,
  "applyToBear": true,
  "applyToUsec": true,
  "applyToSpecialVariants": true
}
```

| Setting | Type | Default | Description |
| --- | --- | --- | --- |
| `enabled` | bool | `true` | Master switch. `false` leaves every dogtag at its vanilla weight. |
| `weightReductionKg` | number | `10.0` | Reduction in kilograms; final weight = `-weightReductionKg`. Valid finite range: `0`–`1000`. |
| `applyToBear` | bool | `true` | Apply to dogtags whose template name contains `_bear`. |
| `applyToUsec` | bool | `true` | Apply to dogtags whose template name contains `_usec`. |
| `applyToSpecialVariants` | bool | `true` | Apply to special/event dogtags without a BEAR/USEC name marker (the 3 Black Division variants). |

Notes:

- JSON comments and trailing commas are accepted.
- Omitted fields keep their defaults.
- Invalid values fall back to defaults with a server-log warning.
- Changes take effect on the next server start.
- Setting every group to `false` or `enabled` to `false` produces no item-weight changes.

Examples:

```json
{
  "enabled": true,
  "weightReductionKg": 5.0,
  "applyToBear": true,
  "applyToUsec": true,
  "applyToSpecialVariants": false
}
```

Only BEAR and USEC dogtags become -5 kg; the three special variants stay at vanilla weight.

## Uninstall

Close the game and server, then delete `SPT_Runtime\user\mods\BetterDogtags`. All vanilla weights return on the next server start. No SPT data files were modified, so there is nothing else to restore.

## Compatibility notes

- Built against SPT **5.0.0** runtime assemblies (`SPTarkov.Server.Core.dll` file version 5.0.0).
- Load priority: `OnLoadOrder.PostLoad + 1`, so vanilla item tables are loaded first.
- Another mod that changes the same dogtag weights after BetterDogtags loads will overwrite these values; do not run two dogtag-weight mods together unless you want the later loader to win.
- If the server reports no PMC dogtag templates after a future EFT/SPT update, check the server log for `[BetterDogtags] No PMC dogtag templates were found` and open an issue with your SPT/EFT version. The selector already has both a name-prefix and a parent-node fallback.

## Build from source

Requirements:

- .NET **10 SDK**
- SPT 5.0.0 runtime directory containing `SPTarkov.Server.Core.dll`, `SPTarkov.DI.dll`, `SPTarkov.Common.dll`, `SemanticVersioning.dll` and `SPT_Data\database\templates\items.json`

```powershell
dotnet build .\BetterDogtags.csproj -c Release -p:SptRuntimeDir="C:\SPT\SPT_Runtime"
```

Optional deploy to a test server (`config.json` is only copied if missing, so existing settings are not overwritten):

```powershell
dotnet build .\BetterDogtags.csproj -c Release -p:SptRuntimeDir="C:\SPT\SPT_Runtime" -p:DeployOnBuild=true
```

Run the test suite against the SPT 5.0.0 item data:

```powershell
dotnet run --project .\tests\BetterDogtags.Tests\BetterDogtags.Tests.csproj -c Release -p:SptRuntimeDir="C:\SPT\SPT_Runtime" -- "C:\SPT\SPT_Runtime"
```

Package the release archive with PowerShell 7:

```powershell
pwsh .\build.ps1 -SptRuntimeDir "C:\SPT\SPT_Runtime"
```

Outputs:

- `bin\Release\net10.0\BetterDogtags.dll` — mod assembly
- `dist\BetterDogtags-1.0.0.zip` — SPT-root-ready archive (contains `SPT_Runtime\user\mods\BetterDogtags\...`)

## Project layout

```text
BetterDogtags/
├─ BetterDogtags.csproj
├─ BetterDogtagsPatch.cs          SPT IOnLoad entry point and config validation
├─ DogtagCatalog.cs               vanilla PMC dogtag discovery/classification
├─ DogtagWeightApplier.cs         weight application and result counters
├─ BetterDogtagsConfig.cs         config model
├─ BetterDogtagsConfigLoader.cs   tolerant JSON loader
├─ ModMetadata.cs                 SPT mod metadata
├─ config.json                    default configuration
├─ tests/BetterDogtags.Tests/     dependency-free console test runner
├─ build.ps1                      build + test + release packaging
├─ README.md / README.zh-CN.md
├─ CHANGELOG.md
└─ LICENSE
```

## Roadmap / feature ideas (not in 1.0.0)

These are intentionally left out of 1.0.0 to keep one behavior predictable and easy to audit:

- separate weights for BEAR, USEC, and special variants (currently separate on/off toggles only);
- per-template overrides (for example, making only Prestige or Story dogtags even lighter);
- optional dogtag-case weight control;
- an absolute-weight mode (set to a fixed positive/non-negative weight) as an alternative to the negative-weight mode;
- optional dogtag-case acceptance tweaks for the newer vanilla dogtag variants;
- an in-game/server-console reload command;
- a client-side UI for config editing (would require a separate BepInEx plugin and Unity 6 client tooling).

## Author and license

BetterDogtags is an original standalone mod. Feature design and implementation by **laoba**. Released under the **MIT License**; see [LICENSE](LICENSE).

Not affiliated with Battlestate Games, SPT/SP-Tushonka, or The Forge / sp-mod.com.
