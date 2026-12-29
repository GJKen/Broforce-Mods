# Custom Map Multiplayer：构建、部署与逆向

[返回开发文档索引](DEVELOPMENT.md)

## 构建与部署

构建或部署前必须读取项目根目录的 `LocalBroforcePath.props`：

1. `BroforceManagedPath` 是本机 Broforce `Broforce_beta_Data/Managed` 目录，其中必须含 `UnityEngine.TextRenderingModule.dll`、`UnityEngine.UI.dll`、`UnityEngine.PhysicsModule.dll` 和 `UnityEngine.AudioModule.dll`；聊天 viewport 和字数显示使用前两者，碰撞器使用 PhysicsModule，实际音频片段同步使用 AudioModule。上述 DLL 是游戏运行库，不复制到 UMM 插件目录或安装包。
2. `UnityModManagerPath` 是含 `UnityModManager.dll` 和 `0Harmony.dll` 的本机 UMM 核心目录。
3. `TestDeployModPath` 是本机测试机部署目录；值为空表示明确关闭额外测试部署。对于会变动 IP 的内网测试机，应在 UNC 路径中填写 Windows 主机名，不要填写固定 IP。
4. 该文件包含本机专用路径，只允许用于执行构建或部署，不得写入公开文件、提交信息、日志摘录或对外回复。
5. 使用兼容 .NET Framework 3.5 的 `csc.exe`；不要直接使用 v4 编译器。

唯一标准入口：

```powershell
powershell -ExecutionPolicy Bypass -File .\BuildAndDeploy.ps1
```

普通运行会在构建成功后自动查询本机及可达的 UNC 测试部署端，终止 `Broforce.exe` 和 `Broforce_beta.exe`，确认两端进程退出并等待至少 4 秒后再复制 DLL 和 `Info.json`，无需 AI、MCP 或手动关游戏；部署后保持关闭，不自动重启。本机使用 `Get-Process` / `Stop-Process`，远端使用 Windows 自带的 `tasklist` / `taskkill`，不依赖 WMI PowerShell 接口。远端机器名从 `TestDeployModPath` 的 UNC 路径读取，默认使用当前 Windows 账户；需要指定远端进程控制凭据时，可传入 `-TestDeployCredential $credential`。查询失败、响应为空或格式无效、终止失败或十秒内未退出时，脚本报错并停止部署，不能把失败查询当作零进程。

已有匹配当前源码、引用、配置和版本的 DLL 且只需部署时，可使用 `-Configuration Release -DeployOnly`。此模式重新计算构建标识并与 DLL 中的标识及程序集版本核对，不重新编译或打包；任一项不匹配时停止。ZIP 沿用先前构建产物，发布前仍须确认其中 DLL 与待部署 DLL 一致。远端可达性、进程退出复核、等待和复制检查均保留。

仅生成项目安装包而不复制到本机或内网 UMM 目录时，使用：

```powershell
powershell -ExecutionPolicy Bypass -File .\BuildAndDeploy.ps1 -Configuration Release -SkipDeploy
```

`-SkipDeploy` 同时跳过进程查询和终止，不影响正在运行的双端游戏。

有效输出位置：

```text
<项目根目录>\Release\UMM\Mods\CustomMapMultiplayer\CustomMapMultiplayer.dll
<本机 UMM_PROFILE_DIR>\Mods\GJKen-CustomMapMultiplayer\CustomMapMultiplayer.dll
```

脚本读取并保留 `Release\UMM\Mods\CustomMapMultiplayer\Info.json`，输出 `Release\CustomMapMultiplayer.zip` 并嵌入 `Build hash`，覆盖同一目录下的 DLL；项目安装包固定包含顶层 `manifest.json`、`README.md`、`icon.png`，以及 UMM 子目录中的 `Info.json`。部署目标的 `Info.json` 每次均从该构建元数据文件同步，DLL 程序集版本也从该文件的版本生成。对于 UNC 测试部署目标，脚本先按主机名检查 TCP 445；目标机器不通时只跳过该远端部署并继续完成构建和本机部署，目标机器可达但目录创建或复制失败时仍视为部署失败，不得继续双端测试。

`CustomMapMultiplayer.csproj` 的 `OutputPath` 也指向 `Release\UMM\Mods\CustomMapMultiplayer`；`bin\Debug` 旧文件不得用于测试。本机部署根由 `UnityModManagerPath` 的同级 `Mods\GJKen-CustomMapMultiplayer` 目录确定，DLL 与 `Info.json` 直接放在该目录下，不再额外套一层 `CustomMapMultiplayer`，避免重复 DLL。

IDE/MSBuild 的 `DeployCustomMapMultiplayer` 构建后目标读取同一本机 props，将目标 DLL 和包内 `Info.json` 复制到上述本机目录；它不执行标准脚本的停进程、远端部署或 ZIP 打包。发布打包及实机验收的构建/部署仍使用 `BuildAndDeploy.ps1`，不能只凭 IDE 构建成功认定双端已更新。

聊天功能依赖 `UnityEngine.UI.dll` 的 `UnityEngine.UI.Text`、`RectTransform` 和文本布局 API，碰撞器相关代码依赖 `UnityEngine.PhysicsModule.dll`，实际 `AudioClip` 的命中声音传播依赖 `UnityEngine.AudioModule.dll`。这些程序集必须同时出现在项目引用和标准构建脚本的必需文件、编译引用列表中；它们由 Broforce 从 `Broforce_beta_Data/Managed` 加载，不属于 Mod 安装包。缺失时应视为构建失败，不要使用缺少运行库的游戏安装或旧 DLL 进行验收。

Steam 房主查询缓存额外引用游戏自带的 `Assembly-CSharp-firstpass.dll`，用于 `Steamworks` 类型与回调泵；项目及脚本同步引用，不复制该游戏运行库。

游戏内通知依赖 RocketLib 2.4.4 或更高版本的 `RocketLib.UI.Notification`；构建引用由本机 props 的 `RocketLibPath` 提供，UMM 与安装包清单保持相同的最低依赖版本。

## 安装包结构

```text
Release\
  manifest.json
  icon.png
  README.md
  UMM\Mods\CustomMapMultiplayer\
    CustomMapMultiplayer.dll
    Info.json
```

ZIP 导入到 r2modman 后，插件 DLL 位于 `UMM\Mods\CustomMapMultiplayer`，安装后的外层目录名由包标识决定。程序集名保持 `CustomMapMultiplayer.dll`，程序集版本与 `Release\UMM\Mods\CustomMapMultiplayer\Info.json` 的版本同步（例如 `0.5.0.0`）。

## 逆向参考

使用 dnSpy、ILSpy 等工具读取：

```text
<BROFORCE_DIR>\Broforce_beta_Data\Managed\Assembly-CSharp.dll
```

- [Viewing Broforce's Code](https://github.com/alexneargarder/BroforceMods/wiki/Viewing-Broforce%27s-Code)
- [BroforceMods Wiki](https://github.com/alexneargarder/BroforceMods/wiki)
- [BroMaker Abilities Wiki](https://github.com/alexneargarder/Bro-Maker-Abilities-Wiki/wiki)

## 相关约定

- 当前发行版本为 0.5.18、世界协议 40；相关修复与验收边界见[问题索引](../issues/README.md)。[0.5.5–0.5.6 历史精简与回归](../issues/ISSUES-2026-11-22-特殊敌人与榴弹效果同步.md#历史精简与回归)只记录对应历史版本的定向结果，不代表当前构建重跑全部矩阵。

- `LocalBroforcePath.props` 包含机器专用路径，不应提交。
- 标准构建完成后只做基本结果确认。
