# Aquabro 测试与诊断工具

[English](Readme.en.md)

[角色玩法](../README.md) · [机制与开发](../docs/development.md) · [验证指南](../docs/validation.md) · [历史材料](../docs/MATERIALS.md)

本目录供开发检查，不参与角色运行，也不由 `BuildAssets.ps1` 自动执行或部署。离线通过只覆盖相应用例；实机、网络传输和用户观感分别验收。

## 常用自动回归测试

| 入口 | 检查内容 |
| --- | --- |
| [Test-Charge.ps1](Test-Charge.ps1) | 蓄力、投掷、冷却、打断、非拥有端过滤；长按丢兵、短按前刺、无目标／不可丢、暂停与多帧率交接 |
| [Test-WaterBlastZones.ps1](Test-WaterBlastZones.ps1) | 戟尖扫掠、可见水花、内外圈、遮挡、迟入目标与 Boss 去重 |
| [Test-Spring.ps1](Test-Spring.ps1) | 四技能综合回归：地形、操控、伤害、Boss、拦弹、污染、蒙版与 HUD |
| [Test-SpriteInitialization.ps1](Test-SpriteInitialization.ps1) | 生成和运输时的身体／武器贴图初始化 |
| [Test-FrameStep.ps1](Test-FrameStep.ps1) | 暂停、逐帧、移动平台与击掌加速的时间步 |
| [Test-MaskDeflate.ps1](Test-MaskDeflate.ps1) | 14 组确定性编码数据经历史 DecodeFrames／.NET 3.5 完整还原 |
| [Test-MaskRuns.ps1](Test-MaskRuns.ps1) | 历史位游程解码：11 组完整还原与 8 组损坏输入拒绝 |
| [Test-MaskContext.ps1](Test-MaskContext.ps1) | 当前 64 上下文编码：11 组完整还原、帧数组独立与 9 组错误拒绝 |
| [Test-TridentLifetime.ps1](Test-TridentLifetime.ps1) | 三叉戟寿命与停止／销毁路径的定向回归 |
| [Test-Wave.ps1](Test-Wave.ps1) | 使用现有 PNG／蒙版的狂潮运动同步及 Boss 水墙定向回归 |

旧 DEFLATE／游程解码器仅编入相应历史测试，不进入正式 DLL。它们的回归不能代替当前上下文编码或实际游戏完整蒙版检查。

## 如何运行

在 Aquabro 根目录使用 PowerShell，普通回归需要 .NET Framework 3.5 的 `csc.exe`：

```powershell
./tests/Test-Charge.ps1
./tests/Test-WaterBlastZones.ps1
./tests/Test-SpriteInitialization.ps1
./tests/Test-FrameStep.ps1
./tests/Test-MaskContext.ps1
```

水花测试读取配套的 `_Mod/water-rocket-explosion.png` 与 `src/ChargedWaterPixelMask.cs`。蒙版脚本使用本机配置；DEFLATE 脚本另需 Aseprite，可传 `-AsepritePath`。

四技能综合测试另需 Aseprite 和 `0Harmony.dll`。在 `LocalBuild.json` 配置 `AsepritePath`、`ReferenceDirectory`，或显式传参：

```powershell
./tests/Test-Spring.ps1 -AsepritePath 'aseprite' -ReferenceDirectory './.aquabro-buildrefs'
```

`ReferenceDirectory` 必须含 `0Harmony.dll`。依赖与首次配置见[开发指南](../docs/development.md#构建与部署)。普通脚本结束清理临时源码／程序；综合回归将预览保留在被忽略的临时目录，不部署、不覆盖正式源稿。

[Build-Wave.ps1](../tools/Build-Wave.ps1) 只编译已有生成源码，显式引用 .NET 2.0／3.5，输出和日志在 `bin/WaveNetwork`，不部署。可传 `-ManagedDirectory`、`-UmmDirectory`、`-CompilerPath`。默认游戏路径属于原开发环境，默认编译器来自本地 UnityInspectorMod Roslyn 工具，其它环境应传实际路径。Test-Wave 支持 `-HarmonyPath`、`-CompilerPath`，输出在 `bin/WaveNetwork/tests`。

## 综合测试文件与覆盖范围

| 文件 | 主要覆盖 |
| --- | --- |
| [SkillSpringTests.cs](SkillSpringTests.cs) | 综合入口、七柱展开与共享预算／污染、狂潮、次数、拦弹、HUD；Big Guy／Grenadier 一次 26 点且不挡浪 |
| [SkillSharkTests.cs](SkillSharkTests.cs) | 潜行、梯子／电梯／Boss 支撑、双向多帧率飞行、低顶／侧墙／深坑、破墙恢复、暂停、固定水花、59 格本体与入水 |
| [SkillMaelstromTests.cs](SkillMaelstromTests.cs) | 步兵／载具／露头虫类落点、分散吸附与完整尸体、重装控制、拆墙路线、收尾显示帧、独立所有权 |
| [SkillDamageTargetTests.cs](SkillDamageTargetTests.cs) | 单位／Boss／物件资格、两级污染、原生覆酸与普通伤害回退 |
| [SkillOcclusionTests.cs](SkillOcclusionTests.cs) | 墙后物件、三屏障拦弹／吸毒、薄墙、弹丸先撞墙与拆墙恢复 |
| [BossSkillDamageTests.cs](BossSkillDamageTests.cs) | 部件与代理、保护／去重／预算、狂潮挡停与击杀恢复、胖兵例外、锯齿 |
| [BossWaterDamageTests.cs](BossWaterDamageTests.cs) | 普通／蓄力扫掠、直击优先、场景去重、可见像素与部件边缘 |
| [BossDamageTestStubs.cs](BossDamageTestStubs.cs) | 不提供帧内去重的非 Unit Boss 模型，用于暴露重复请求 |
| [PixelMaskTests.cs](PixelMaskTests.cs) | 边缘／斜角、空帧、矩形方向、平移、镜像、缩放与水线裁剪 |

编译后的综合入口支持 `--shark-network`、`--maelstrom-network`、`--wave-network <skill-tidal-wave.png>` 和 `--shark-flight` 定向检查。保留双朝向、低／高帧率、延迟／丢包／旧状态、暂停、清理、实例隔离与正常寿命。网络桩通过不等于双端真实传输或用户观感验收。

关键边界包括：涌泉 28／漩涡 36／狂潮 26 的总预算；虫体未登记或主体远离头部时仍按露出部位选落点；拆墙只扩剩余路线；漩涡按显示帧 24／跳帧 26 收尾；鲨鱼槽 19 无水线、槽 20 起水花、不可破坏低顶不提前截断上升；污染 RGB 从正式 PNG 解码；死亡酸液保留并按来源去重；血池层级仅在显现且重叠时临时改变，最后释放恢复。模拟层级断言不能代替实机像素对照。

## 本地可选的现场诊断文件

现场脚本供 MCP 等游戏内环境使用，不是命令行回归。部分只在本地保留，不随发行包提供；先核对文件及当前方法签名。历史输出归[材料目录](../docs/MATERIALS.md)，不把旧通过当作本轮结果。

| 文件或类别 | 用途与限制 |
| --- | --- |
| `AcidAllocationLive.cs`、`WaterEffectAllocationLive.cs` | 生产集合初始化／引用复用、同组时钟、暂停；初始分配允许按版本变化，其余机制按基线比较 |
| `SizeTrimLive.cs`、`LogicOptimizationLive.cs` | 完整动画／506 项图集／技能周期，或毒水指纹、预算和 HUD；按候选选择，不能用一份探针覆盖所有修改 |
| `MaskStorageLive.cs` | 五组生产查询、边界、每组 100000 次稳定调用和数组引用；新进程首次访问前观察每组仅一次解码，finally 移除补丁 |
| `tools/auto-optimize/MaskSnapshotLive.cs`（项目根相对路径） | 受保护的完整导出；用 `output` 绝对路径参数保存全部字节，不能用指纹代替 |
| `Verify-MeleeThrowLive.cs`、`Verify-MaelstromCorpseLive.cs` | 正常速度检查丢兵，或原生致死后的普通／重装尸体双向吸附；后者不是完整伤害周期 |
| `Verify-UtilityMaelstromPlacement.cs`、`Verify-MaelstromVehiclePlacement.cs`、`Probe-MaelstromPlacement.cs` | 落点与遮挡；暂停样本不算扣血验收，见[验证指南](../docs/validation.md#utility-mod-逐种敌人核对) |
| `Probe-BossPieceDamage.cs`、`Probe-SatanPartRouting.cs` | 拦截请求，只证明路由 |
| `Probe-BossPieceHealth.cs`、`Probe-GenericCollisionDamage.cs` | 临时原生部件／未知接收者的实际扣血，不代表完整 Boss 战 |
| `Probe-SlugHeadHealth.cs`、`Probe-SatanDamageSmoke.cs` | 前者历史执行超时；后者临时开放头部保护且手臂计数为 0，没有六臂扣血覆盖 |
| 地形、遮挡与污染探针 | `Probe-MaelstromExpansion.cs`、`Probe-WaterOcclusionLive.cs`、`Probe-WaterBlastSceneOcclusion.cs`、`Probe-SlimeWaterLive.cs` 检查真实墙体、弹丸或酸源；先读参数与清理实现 |
| 鲨鱼探针与 [Preview-SharkBallistics.cs](Preview-SharkBallistics.cs) | 支撑／飞行／入水定格；支持 `x`、`y`、`facing`、`age`。`entry=true` 从落点上方 1px、下速 240px/s、横速 0、跃出计时 0.7 秒开始，age 为此后推进时间 |
| 原生参数、旧技能与伤害探针 | `Inspect-*`、`Probe-SkillAdjustments.cs`、`Verify-ProjectileDamage.cs` 等先核对当前路径；旧复制逻辑不能冒充生产方法 |

旧 Mono 不支持线程分配计数时明确记录 unsupported，不能用堆大小替代。预览结束调用 `PreviewSharkBallistics.Unload()`；多次编译遗留不同程序集静态实例时逐个清理。所有现场检查结束卸载脚本／补丁、清除临时对象、恢复设置并默认关闭游戏；部署前确认进程完全退出，重启须从确认退出起至少等待 4 秒。
