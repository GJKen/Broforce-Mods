# Performance Optimizer

> [English](README.en.md)

Broforce 的单机和联机性能优化插件。减少单位输入状态和连续战斗特效的临时内存分配，保留原版喷血请求、肢体和爆炸碎片数量。

## 安装与首次运行

安装或升级前先关闭游戏。从旧版升级时，请先移除原来的插件目录，避免重复加载。以下两种安装方式任选其一。

**通过 r2modman 导入（推荐）**

1. 在 r2modman 中选择 Broforce，创建或选择要使用的 profile，并在其中安装 UMM。首次使用时，先启动一次游戏确认 UMM 加载成功，再关闭游戏。
2. 下载本项目的 [PerformanceOptimizer.zip](Release/PerformanceOptimizer.zip)，在 r2modman > Settings > Profile > Import local mod 中直接导入 ZIP。包内已经包含 `UMM/Mods/PerformanceOptimizer` 下的 DLL 和 `Info.json`。
3. 通过 r2modman 的 **Start modded** 启动游戏，在 Unity Mod Manager 中启用 **Performance Optimizer**。

**手动复制**

解压同一个 `PerformanceOptimizer.zip`，将包内整个 `UMM/Mods/PerformanceOptimizer` 目录复制到当前配置的 `UMM/Mods` 下。使用 r2modman 时，目标是所选 Broforce profile 中的 `UMM/Mods`，并通过 **Start modded** 启动游戏。启动后在 Unity Mod Manager 中启用 **Performance Optimizer**。

在 Unity Mod Manager 中关闭该项即可恢复原版处理。

## 使用

打开插件设置，可选择跟随系统、简体中文或 English。五项优化默认全部启用，既可以用“启用全部优化”统一切换，也可以分别开关血滴与拖尾、落地血花、碎片碰撞、爆炸碎片速度修复和单位输入状态优化。修改立即生效并自动保存，已经生成的血花会播完。

联机建议房主和加入者都安装。血滴、拖尾、血花和碰撞查询在各自的机器上优化。爆炸碎片的速度由处理爆炸的一端修正，再通过游戏或 Custom Map Multiplayer 原有的同步消息传出。若只有接收端安装，收到的速度可能已经异常。双端实测使用 Custom Map Multiplayer 内网直连。

- 一次爆炸击中多名敌人时，原版会在遍历敌人的过程中反复放大向上冲力。普通敌人和异形的死亡碎片改为按各自与爆心的距离计算，保留爆心附近的单次加成。碎片轨迹和沿途生成的血滴会随之变化。角色本身的伤害和击退计算保持原样。
- 红血和绿血从第一颗开始复用粒子数组，优化两级拖尾。检测到粒子数量与缓存不符时，重新读取游戏中的粒子。蠕虫黏液和其他颜色的粒子仍由游戏处理。
- 红绿血合计达到 1,024 颗时，按原材质合并绘制六种落地血花。连续 0.1 秒低于 256 颗后停止合并，已绘制的血花会播完。
- 肢体与普通碎片每帧发起至少 32 次墙壁查询时，开始复用碰撞查询数组。单帧少于 16 次后退出。手雷和特殊投射物仍走游戏原逻辑。
- 这些数值只决定何时切换处理方式，不限制特效数量。血迹、伤害和死亡判定仍由游戏处理。

其他插件若依赖每朵血花都生成独立的 `Puff` 对象，合并绘制时可能无法观察到这些对象。游戏回收内存、切换场景或首次分配密集特效所需内存时仍可能短暂停顿。

单位输入状态优化用位运算读写 `InputBits` 的 11 个标志，减少每个单位逐帧创建的布尔数组和 `BitArray`，保持位序和 RocketLib 输入过滤补丁。此项独立在各端生效，不修改网络协议。

## 本地构建

仓库根目录执行 `powershell -File .\PerformanceOptimizer\BuildAndDeploy.ps1`。脚本读取本地 `CustomMapMultiplayer/LocalBroforcePath.props` 中的游戏和 UMM 路径，使用 .NET 3.5 编译，将安装包写入 `PerformanceOptimizer/Release` 并安装到本机。加 `-SkipDeploy` 可只生成安装包。
