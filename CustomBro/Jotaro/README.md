# Jotaro（承太郎）

`Jotaro` 取自空条承太郎的名字罗马音。项目结构参考 Aquabro，角色模板使用原版尼奥 `Nebro` 的 BroMaker 包装类 `NebroM`。

## 角色与技能

- 外观、头像、普通攻击、近战、跑跳及冲刺沿用尼奥，不修改原版尼奥。
- 原特殊攻击改为时停，每次 **5 秒**，初始 **3 次**；消耗 1 次，松键不提前结束，时停期间不能叠放。
- 发动短暂反色和空间扩散波纹，持续期间画面为灰紫色，并显示剩余时间；结束后调色淡出。
- 施术者继续行动；暂停原版单位、投射物、手雷、地图更新和常见世界特效的逐帧逻辑，同时暂停原生粒子、动画与刚体。伤害沿用尼奥，命中立即结算。
- 使用未缩放时间计时，菜单暂停和 TestMod 全局暂停不消耗持续时间。死亡、角色被替换及场景卸载时释放冻结资源。
- 不改全局 `Time.timeScale`，避免影响输入、镜头、UI 和 TestMod 的速度设置。

## 文件

| 路径 | 用途 |
| --- | --- |
| `src/Jotaro.cs` | 尼奥模板、特殊技能与网络发动入口 |
| `src/TimeStopController.cs` | 5 秒计时、世界逐帧冻结与恢复 |
| `src/TimeStopVisual.cs` | 原生空间波纹、运行时生成调色表、剩余时间显示 |
| `_Mod/` | 角色配置、mod 清单与编译后的 DLL |
| `tools/Build.ps1` | 只编译和打包，不部署，不操作游戏 |
| `Release/Jotaro.zip` | 安装包 |

## 构建

将 `LocalBroforcePath.props.example` 复制成 `LocalBroforcePath.props`，填写本机游戏 Managed、UMM、BroMaker 和 RocketLib 路径。本机配置不进入 Git。

在项目目录运行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1
```

使用 .NET Framework 3.5 编译器，输出 `_Mod/Jotaro.dll` 和 `Release/Jotaro.zip`；没有 Unity 编辑器或外部素材依赖。调色表在游戏运行时生成，波纹使用游戏自带特效，不分发游戏原始素材。

安装方法见 [发布说明](Release/README.md)。

## 验证状态

当前阶段只做静态编译、配置与打包检查，不启动、控制或部署游戏。实机测试由用户后续进行。

待验证：角色能否正常加载，发动与 5 秒结束效果，移动、冲刺与拳击，敌人及弹丸暂停与恢复，暂停菜单、死亡和换图清理。

已提供原版 RPC 发动入口，但联机、所有 Boss 和其他自定义角色尚未验证。冻结的是已覆盖组件的逐帧更新；独立协程、第三方自定义更新及原生碰撞触发仍需实机检查，不宣称整个引擎完全停止。
