# 开发、构建与运行时调用

## 构建与打包

在仓库根目录执行：

```powershell
# 编译并打包，不部署
powershell -File .\TestMod\BuildAndDeploy.ps1 -SkipDeploy

# 编译、打包并部署到本机及脚本配置的远端
powershell -File .\TestMod\BuildAndDeploy.ps1

# 仅重打已有 DLL 与安装说明，不编译或部署
powershell -File .\TestMod\Package.ps1
```

构建脚本读取本地 `LocalBroforcePath.props` 的依赖路径，使用 .NET 3.5 编译器。项目构建也会调用 `Package.ps1` 生成同样的发布包。默认部署目标包括本机和脚本中配置的远端；只检查构建时使用 `-SkipDeploy`。

产物为 `Release/UMM/Mods/TestMod/` 和 `Release/TestMod.zip`，安装方法见[安装说明](../Release/README.md)。`obj/`、`bin/` 仅供构建和测试，不用于安装。

部署前关闭并确认游戏进程退出；更新 DLL 后需重新启动游戏，运行中的进程不会自动重载程序集。不要同时保留旧的 `ScreenEnemyKiller`，否则它可能继续执行旧的自动清敌逻辑。

## 运行时 API

各项 API 示例与功能说明放在[功能导航](../README.md#功能文档)对应的文档中，在游戏主线程调用。通过 MCP 操作时，需要游戏已启动、Unity Inspector Mod 已连接、TestMod 已启用。

本机使用 `mcp__unity_inspector__execute_code`；已配置远端使用 `mcp__unity_inspector_remote__execute_code`，C# 表达式相同。改变游戏状态的调用用于已授权的测试。

设置通常会通过 UMM 持久化，并记住上次打开的分类；作弊开关和暂停状态不保存。具体默认值、联机同步及恢复行为见各功能文档。

## 稳定标识

| 项目 | 标识 |
| --- | --- |
| Mod ID／常驻 GameObject | `TestMod` |
| 程序集 | `TestMod.dll` |
| 入口 | `TestMod.Plugin.Load` |
| 行为组件 | `TestMod.TestModBehaviour` |
| 安装目录 | 当前游戏配置的 `UMM/Mods/TestMod/` |

## 文档与问题记录

README 原“当前功能”“UMM 设置”和“AI / MCP 调用接口”的详细内容已按功能整理至独立指南；构建和运行时通用说明移至本文。历史版本的说明和验收结论可在 Git 历史中查阅。

维护使用方式时更新对应功能文档；问题的原因、最终修改及验证范围放在[问题记录](../issues/README.md)，不重复写进 README。
