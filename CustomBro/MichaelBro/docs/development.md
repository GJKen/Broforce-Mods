# MichaelBro 机制与开发指南

[English](development.en.md)

[角色玩法](../README.md) · [安装说明](../Release/README.md) · [正式美术源稿](../aseprite-source/Readme.md) · [本地材料索引](MATERIALS.md)

本页维护构建入口、代码职责和验证边界；操作参数见角色玩法。目录沿用 Jotabro 的通用组织，角色专属能力独立放置。

## 目录与依赖

| 位置 | 用途 |
| --- | --- |
| `src/Character/` | 角色生命周期、尼奥模板配置、挥刀与重刺、抗击退 |
| `src/Animation/` | 身体与手臂配对、材质、挥刀时序与完整身体选帧 |
| `src/Combat/` | 墙体遮挡、受击代理、Boss 部位路由与每击去重 |
| `src/Slaughter/` | 杀戮强化发动、RPC、五秒计时和状态清理 |
| `src/Slaughter/Visuals/` | 头顶红色标记 |
| `aseprite-source/` | 按动作维护的正式 Aseprite 分层保存稿 |
| `_Mod/` | 完整运行目录，十一个文件 |
| `Release/` | 当前 ZIP、发行展开目录及中英文安装说明 |
| `tools/` | 五个正式构建、导出与版本工具 |
| `tests/`、`bin/`、`obj/`、`materials/` | 本地验证、生成文件与材料，不随角色发布 |

依赖 Windows PowerShell、.NET Framework 3.5 C# 编译器、Aseprite、BroMakerLib 2.6.2、RocketLib 与 Unity Mod Manager。游戏程序集从本机安装读取，不随角色发布。普通构建不依赖 Python 或 Pillow。

## 构建与部署

复制 `LocalBroforcePath.props.example` 为 `LocalBroforcePath.props`，填写游戏 Managed、UMM Core、BroMakerLib 与 RocketLib 路径。运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1
```

构建依次运行 `Update-AssemblyInfo.ps1` 与 `Export-Art.ps1`，按 `MichaelBro.csproj` 清单编译，再更新发行展开目录与 ZIP。素材导出只读取保存稿，不重新生成或覆盖源稿。单独导出时可指定 Aseprite：

```powershell
.\tools\Export-Art.ps1 -AsepritePath '你的Aseprite.exe路径'
```

`_Mod/gz.michaelbro.mod.json` 是版本来源，生成的 `bin/AssemblyInfo.g.cs` 仅本地保留。当前产品版本 `1.0.0`、程序集与文件版本 `1.0.0.0`。

部署前终止 Broforce 并确认退出，直接复制完整 `_Mod/` 到当前配置的 `UMM/BroMaker_Storage/GJKen-MichaelBro/`。构建脚本本身不部署或启动游戏。`GJKen-Jotabro/` 不参与复制。

## 代码入口

| 文件 | 职责 |
| --- | --- |
| `Character/MichaelBro.cs` | 初始化、原生移动配置、更新、死亡、进车与销毁清理 |
| `Character/MichaelBroCombat.cs` | 挥刀与重刺输入、命中窗口、每次攻击的目标记录 |
| `Character/MichaelBroKnockback.cs` | 强化期间缩小新增冲量，保留正常受伤规则 |
| `Animation/MichaelBroAnimation.cs` | 身体与刀臂选帧、梯子修正、重刺与强化起手 |
| `Animation/MichaelBroArtwork.cs` | 共享身体与刀臂图集加载、原生槽位重建和材质刷新 |
| `Animation/KnifeSwing.cs` | 单次 0.36 秒挥刀；抬刀、下劈、收刀与 0.12～0.23 秒接触区间同步 |
| `Combat/KnifeCombat.cs`、`CollisionDamageTarget.cs` | 墙体、物件、单位与 Boss 受击路由 |
| `Slaughter/MichaelBroSlaughter.cs`、`SlaughterState.cs` | 发动、次数、RPC、五秒持续时间及重复发动限制 |
| `Slaughter/Visuals/SlaughterVisual.cs` | 十三帧红色标记，随剩余时间消退 |

复用的 `NebroM` 属于 BroMaker 的尼奥底座，`CollisionDamageTarget` 是通用受击路由。工程不引用 Jotabro DLL，编译与运行文件中不包含白金之星、时停、时停搬运、双头像或欧拉语音。

## 素材与清理

正式源稿使用 `aseprite-source/01_动作主稿`、`02_攻击动作`、`03_死亡碎块`、`04_贴图`。`tools/art_actions.lua` 定义保存稿帧与槽位，`frames` 让多个逻辑槽共享同一个源帧；`export_art.lua` 按实际像素去重、按动作组排列。27 个源稿包含 220 个独立身体姿态和 12 个独立刀臂姿态；重复的移动重刺源稿已移出正式构建。

`sprite-patch.png` 为 768×320，251 个原生身体槽共享 220 个姿态；`gun-patch.png` 为 192×64，16 个刀臂槽共享 12 个姿态。长动作先排，短动作回填已有行的右侧空位，组间留一格分隔；身体共 10 行。`sprite-parts.txt`、`gun-parts.txt` 每行保存“运行槽,共享格”；共享格编号按 32 列逻辑行距换算，实际像素行距使用 PNG 宽度。`MichaelBroArtwork` 在内存重建 1024×512 身体和 1024×128 刀臂，不再发布稀疏的整幅运行图。

动作标签供编辑使用，不决定选帧。普通与绳索挥刀各有 6 个保存姿态，运行时以 `1,2,2,3,4,5,6,1` 播放，保留 0.36 秒动作及有效命中阶段。站立重刺的 7 个逻辑帧共享 6 个保存姿态；移动重刺复用原生移动近战源稿。近战选帧显式恢复身体材质并隐藏独立刀臂。

首版 PNG 源图和 Python 导出器已退出正式构建，原始文件保留于本地材料。迁移和源码路径映射见 [MATERIALS.md](MATERIALS.md)。

Jotabro 的拳击帧包含头部与上半身，通过像素遮罩替换原上身；迈克尔提供的武器帧只包含手臂与刀，不能复用该上身遮罩。迈克尔身体保留原头部、躯干和肩袖，待机与挥刀共用同一张身体图；`SyncArms` 在普通姿势叠加待机刀臂，在攻击时切换刀臂帧，身体不做矩形擦除。完整身体近战与攀爬姿势隐藏独立刀臂。重刺站立下身只取待机身体层，避免把待机刀尖拼到脚边。

## 验证边界

已完成编译打包、挥刀与强化状态测试，以及攻击选帧与命中窗口的对应检查。图集去重后按映射重建，核对 251 个身体槽、16 个刀臂槽及站立、蹲姿、移动的离线合成；49 个原分层身体姿势保留原躯干与袖口，没有矩形擦除造成的透明缺口。此前只读现场核对过身体与刀臂尺寸、原点及材质；新图集加载和动作过渡尚未在游戏中操作验收，完整关卡、Boss 和双端联机仍未验收。
