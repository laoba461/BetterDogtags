# BetterDogtags（更好的狗牌）

**BetterDogtags** 是一个独立原创的 SPT 5.0 服务端 Mod，实现可配置的 PMC 狗牌减重功能。它让所有原版 PMC 狗牌变体都变轻，**默认每块狗牌 -10 kg**，并可在配置文件里自由调整。

源码仓库：<https://github.com/laoba461/BetterDogtags>

[English README](README.md)

## 功能

- 给 SPT 5.0.0 物品数据库里**所有 PMC 狗牌物品变体**设置统一的可配置重量。
- 默认：**每块狗牌 -10 kg**（`weightReductionKg: 10.0`），对应本功能的原始默认值。
- 通过 `config.json` 配置：
  - 整个 Mod 启用/停用；
  - 减重数值可在 `0`–`1000` kg 范围自由设置；
  - 可分别开关 BEAR、USEC、特殊/活动变体。
- 纯服务端 Mod：不改写任何 SPT 数据库文件，不破坏 `checks.dat`，不需要 BepInEx/Unity 客户端插件。
- 对 Unity 6 版 EFT 客户端同样有效：物品模板是服务端在发给客户端之前修改的。
- 自动识别 SPT 5.0.0 原版的 61 个 PMC 狗牌模板：**29 个 BEAR + 29 个 USEC + 3 个 Black Division** 变体。
- 不会改动 `Dogtags` 父节点或狗牌盒/容器。
- 配置缺失、空文件、格式错误或类型错误时会回退默认值并写日志，不会弄崩服务端。

## 实机验证

已在 SPT 5.0.0 + EFT 1.3.5.1.48982（Unity 6）实机确认：服务端成功加载 `BetterDogtags 1.0.0 (GUID: com.laoba.betterdogtags)`，日志显示 `61/61` 个模板已修改；跳蚤市场中把鼠标放到一块 BEAR 狗牌上，物品详情右上角显示 **-10.000 kg**。

![BEAR 狗牌详情显示 -10.000 kg](docs/screenshots/flea-bear-dogtag-tooltip-minus10kg.webp)

## 重量怎么计算

`weightReductionKg` 表示减掉多少 kg。Mod 会把匹配到的狗牌最终重量设为该值的负数：

```text
最终重量 kg = -weightReductionKg
```

| `weightReductionKg` | 每块狗牌最终重量 | 含义 |
| --- | --- | --- |
| `10.0`（默认） | `-10.0 kg` | 原来的默认效果 |
| `5.0` | `-5.0 kg` | 默认减半 |
| `0.0` | `0.0 kg` | 零重量 |
| `12.5` | `-12.5 kg` | 支持小数 |

想恢复原版重量，请设 `"enabled": false`，不要用负的 `weightReductionKg`；负数会被拒绝并回退默认 `10.0`。

## 支持哪些狗牌

SPT 5.0.0 / EFT 1.3.5.1 的物品库中，`Dogtags` 节点（`6aa0113024680d57d406b661`）下有 61 个真正的 PMC 狗牌物品：

- 29 个 BEAR 变体（基础版、EOD、TUE、Twitch、Acolyte、Immortal、Melted、Double、Prestige、Story、Black Division 的 BEAR 变体等）
- 29 个 USEC 变体（同类家族）
- 3 个名字里不带 BEAR/USEC 标记的 Black Division 特殊变体

识别方式：模板名以原版前缀 `item_barter_dogtags_` 开头，**或**属于 `Dogtags` 节点的直接 `Item` 子项。

不会被修改：

- `Dogtags` 节点本身；
- `item_container_dogtag` 和 `item_container_dogtag_twitch`（狗牌盒/容器）；
- 任何非狗牌物品；
- 其它 Mod 添加的自定义狗牌（除非它复用 `item_barter_dogtags_` 前缀或挂在原版 `Dogtags` 节点下）。

## 环境要求

- **SPT 5.0.0**（元数据为 `~5.0.0`）
- EFT 客户端 **1.3.5.1.48982**（Unity 6 不影响本 Mod）
- 无额外依赖
- 纯服务端 Mod，不需要客户端插件

## 安装

1. 关闭游戏和 SPT 服务端。
2. 把 `BetterDogtags-1.0.0.zip` 解压到 **SPT 根目录**（包含 `SPT_Runtime` 的那一层）。压缩包内已经是安装后的目录结构：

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

3. 启动服务端，日志里应出现类似：

   ```text
   [BetterDogtags] Applied weight -10 kg to 61/61 PMC dogtag template(s) (BEAR 29, USEC 29, special 3); changed 61, already at target 0, skipped by config 0.
   ```

4. 启动游戏。修改 Mod 或配置后需要重启服务端和客户端，因为客户端会在连接时缓存物品模板。

## 配置

文件：`SPT_Runtime\user\mods\BetterDogtags\config.json`

```json
{
  "enabled": true,
  "weightReductionKg": 10.0,
  "applyToBear": true,
  "applyToUsec": true,
  "applyToSpecialVariants": true
}
```

| 字段 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `enabled` | 布尔 | `true` | 总开关。`false` 时不改动任何狗牌重量。 |
| `weightReductionKg` | 数字 | `10.0` | 减重公斤数，最终重量为 `-weightReductionKg`；有效范围 `0`–`1000`。 |
| `applyToBear` | 布尔 | `true` | 是否作用于模板名含 `_bear` 的 BEAR 狗牌。 |
| `applyToUsec` | 布尔 | `true` | 是否作用于模板名含 `_usec` 的 USEC 狗牌。 |
| `applyToSpecialVariants` | 布尔 | `true` | 是否作用于名字不带 BEAR/USEC 的特殊变体（3 个 Black Division）。 |

说明：

- 允许 JSON 注释和尾随逗号。
- 省略的字段使用默认值。
- 配置值非法时回退默认值并在服务端日志写警告。
- 下次启动服务端时生效。
- 所有分组都为 `false` 或 `enabled=false` 时不会修改任何重量。

## 卸载

关闭游戏和服务端，删除 `SPT_Runtime\user\mods\BetterDogtags` 文件夹。下次启动服务端时所有重量恢复原版；本 Mod 不改任何磁盘数据文件，无需其它恢复步骤。

## 兼容性

- 基于 SPT **5.0.0** 运行时程序集编译。
- 加载顺序为 `OnLoadOrder.PostLoad + 1`，原版物品表已先加载。
- 如果另一个 Mod 在 BetterDogtags 之后也修改相同狗牌重量，后者会覆盖这里的值。不要同时启用两个狗牌减重 Mod，除非你清楚加载顺序。
- 如果以后 SPT/EFT 更新导致找不到狗牌，服务端日志会显示 `[BetterDogtags] No PMC dogtag templates were found`；带上 SPT/EFT 版本反馈即可。目前已有“名称前缀 + 父节点”双重识别。

## 从源码构建

需要：

- .NET **10 SDK**
- 一个 SPT 5.0.0 运行时目录，包含 `SPTarkov.Server.Core.dll`、`SPTarkov.DI.dll`、`SPTarkov.Common.dll`、`SemanticVersioning.dll` 和 `SPT_Data\database\templates\items.json`

```powershell
dotnet build .\BetterDogtags.csproj -c Release -p:SptRuntimeDir="C:\SPT\SPT_Runtime"
```

可选部署到测试服务端（`config.json` 只在不存在时复制，不会覆盖已有设置）：

```powershell
dotnet build .\BetterDogtags.csproj -c Release -p:SptRuntimeDir="C:\SPT\SPT_Runtime" -p:DeployOnBuild=true
```

运行测试：

```powershell
dotnet run --project .\tests\BetterDogtags.Tests\BetterDogtags.Tests.csproj -c Release -p:SptRuntimeDir="C:\SPT\SPT_Runtime" -- "C:\SPT\SPT_Runtime"
```

打包发布压缩包（PowerShell 7）：

```powershell
pwsh .\build.ps1 -SptRuntimeDir "C:\SPT\SPT_Runtime"
```

产物：

- `bin\Release\net10.0\BetterDogtags.dll`
- `dist\BetterDogtags-1.0.0.zip`（内含 `SPT_Runtime\user\mods\BetterDogtags\...`，可直接解压到 SPT 根目录）

## 后续功能想法（1.0.0 暂未包含）

- BEAR / USEC / 特殊变体分别设置不同减重值（当前只支持分别开关）；
- 按单个模板覆盖重量（例如只让 Prestige 或 Story 狗牌更轻）；
- 可选控制狗牌盒重量；
- “绝对重量模式”（设成某个固定正数/零重量），作为负重量模式的替代；
- 让新版原版狗牌变体都能放进狗牌盒的兼容性选项；
- 服务端控制台重载命令；
- 客户端图形化配置界面（需要单独的 BepInEx 插件和 Unity 6 客户端工具）。

## 版权与许可

BetterDogtags 是独立原创模组；功能设计与实现来自 **laoba**。本 Mod 采用 **MIT License**，见 [LICENSE](LICENSE)。

与 Battlestate Games、SPT/SP-Tushonka、The Forge / sp-mod.com 均无关联。
