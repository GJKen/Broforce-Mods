# Broforce Bug Fix

> [English](README.en.md)

这是一个面向 Steam 版 Broforce 的 Unity Mod Manager + Harmony 修复插件。项目只收纳已经通过日志和原版源码确认的游戏缺陷；每个修复都应保持独立、可验证，并尽量不改变正常玩法。

## 当前修复

当前安装包版本为 `0.9.2`，包含九个修复：

- 阻止同一个 `DoodadCrate` 在尚未完成 `ActuallyCollapse` 时递归进入该方法，修复相邻爆炸弹药箱互相触发后无限递归、爆炸特效暴增、严重掉帧及 `StackOverflowException`。
- 从主菜单加入新房间时，清除上次未完成地图加载遗留的暂停 RPC 流和旧消息，避免加入官方房后卡在主菜单、身份消息无法执行。此修复不依赖 CustomMapMultiplayer。
- 修复蛇/抱脸虫脱离空目标时的原版空引用，避免中断敌兵清理后逐帧重复死亡与出血。离线 A/B 和 FRP 双端受控验证通过；最初目标引用丢失的触发原因仍未确认，详见[问题记录](issues/ISSUES-2026-11-14-蛇脱离空目标导致反复出血.md)。
- 修复换关时异形卵与 AlienEggListener 在 Map 集合清空后移除登记的空引用，保留卵的基类销毁和 Listener 登记标志清理；其它野生物及非空集合维持原行为。修复边界与分版本验收见[问题记录](issues/ISSUES-2026-11-18-AlienEgg换关清理空引用.md)。
- 修复切图时沙尘暴在地图数据暂缺期间过早初始化的空引用；等待数据就绪后执行完整原版逻辑，保留正常风暴和无风暴地图行为。根因、联机影响与验收见[问题记录](issues/ISSUES-2026-11-21-沙尘暴切图初始化空引用.md)。
- 修复 Bro Caesar 技能后漏掉停声条件、枪管转动声持续循环的问题，使用原生收尾声结束；离线及联机待用户验证，见[问题记录](issues/ISSUES-2026-11-30-BroCaesar技能后枪管循环声残留.md)。
- 修复缓存重载时新建地形块在首帧初始化前被重置，导致背景血量错误、前景生成空引用及大片地形装饰缺失；离线受控对照与 FRP 双端缓存缺项重载通过，见[问题记录](issues/ISSUES-2026-12-05-地图缓存重载后地形初始化中断.md)。
- 修复 LeeBroxmas 等缺少语音的角色翻滚落地时发生空引用、中断当帧角色更新的问题；跳过缺失的语音并保留冷却更新。已部署本机，正式版真实Update中的受控滚动帧验证通过，见[问题记录](issues/ISSUES-2026-12-12-翻滚落地语音空引用.md)。

- 修复共用投掷动画及原生 Lee Broxmas、Brochete 飞刀动画和 Colonel James Broddock 集束手雷动画在出手帧按下键后重复出手的问题；保留动画重绘、角色技能覆写和正常多段连射。验证范围见[问题记录](issues/ISSUES-2026-12-31-投掷出手帧按下键重复生成投掷物.md)。

| 项目 | 当前值 |
| --- | --- |
| 安装包版本 | `0.9.2` |
| 静态构建 | 已通过 |
| 游戏内复测 | 游戏窗口可见，Brochete 四帧及受控六帧、Colonel 集束手雷的开关对照通过；两人口袋投掷、Lee Broxmas 和 Rambro 回归通过，联机待验；旧修复范围见[验证汇总](docs/DEVELOPMENT.md#验证范围与复测要求) |

第一次坍塌仍执行完整的原版逻辑，包括爆炸、周围伤害、正常连锁反应、掉落物和网络 RPC。补丁只跳过同一实例尚未退出时发生的嵌套重入。

## 修复开关

设置界面自动跟随系统语言：中文系统显示中文，其它语言显示英文，无需手动选择语言。

UMM 的 Mod 启用状态是最外层开关。插件面板内还有两级持久化设置：

- `启用全部修复`：批量启用或关闭下方全部独立修复。单独更改单项时，此开关会同步显示是否所有修复都已开启。
- `防止爆炸弹药箱递归坍塌`：爆炸弹药箱递归修复的独立开关。
- `加入房间时清理上次残留的网络消息`：加入新房间时清理残留暂停消息流的独立开关。
- `修复蛇/抱脸虫脱离错误及反复出血`：蛇/抱脸虫脱离空目标修复的独立开关。
- `修复换关时异形卵清理错误`：异形卵换关清理修复的独立开关。
- `沙尘暴初始化等待地图数据就绪`：沙尘暴切图初始化修复的独立开关。
- `修复 Bro Caesar 技能后枪管循环声残留`：Bro Caesar 技能后枪管循环声修复的独立开关。
- `修复地图缓存重载后地形显示异常`：地图缓存初始化修复的独立开关。
- `修复角色翻滚落地时缺少语音导致的错误`：翻滚落地语音修复的独立开关。
- `修复投掷出手帧按下键重复投掷`：共用投掷动画重复出手修复的独立开关。

插件内开关首次安装时均默认开启。UMM 开启且对应独立开关开启时，该项修复才会生效。设置变化会立即应用，不要求重启游戏。

## 安装

先关闭 Broforce 并确认游戏进程退出，再将项目内安装包 `BroforceBugFix` 目录中的 `BroforceBugFix.dll` 和 `Info.json` 放入：

```text
<UMM>\Mods\GJKen-BroforceBugFix\
```

重启游戏，在 UMM 中确认 `Broforce Bug Fix 0.9.2` 已启用。加入房间修复只需要安装在出现残留暂停的加入端；其它修复在联机时建议所有参与端安装相同版本。翻滚语音和投掷补丁处理各端本地的角色更新，不新增 RPC。

## 构建

项目面向 .NET Framework 3.5。复制 `LocalBroforcePath.props.example` 为 `LocalBroforcePath.props`，填写 Broforce `Managed` 和 UMM `Core` 目录。`TestDeployModPath` 是可选的额外测试部署目录，留空时只部署到本机 UMM；该本机配置文件已被 Git 忽略，不应提交。

执行前关闭本机及额外部署目标的 Broforce，并确认进程退出。脚本会直接部署，不会自动结束游戏进程。在本项目目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\BuildAndDeploy.ps1
```

脚本会更新项目内可复制安装包并部署到本机 UMM；仅在本机配置了 `TestDeployModPath` 时才会额外部署到该测试目录。

需要游戏内验证时重新启动，确认版本与修复开关；验证及临时对象清理完成后关闭游戏。仅修改文档无需构建或部署。

## 项目结构与文档

```text
src/                         Mod 源码
src/BugFixSettings.cs        主开关和各修复的持久化开关
BroforceBugFix.csproj        C# 工程文件
BuildAndDeploy.ps1           .NET 3.5 构建和部署脚本
BroforceBugFix/              可复制的 UMM 安装包（DLL + Info.json）
README.en.md                 英文项目说明
readme.md                    默认中文项目说明
modinfo.json                 UMM 清单模板
LocalBroforcePath.props.example
                             本机路径配置示例
docs/DEVELOPMENT.md          开发、逆向、测试和维护约束
issues/                      问题记录、修复说明和验收入口
```

- [开发与测试文档](docs/DEVELOPMENT.md)
- [问题记录索引](issues/README.md)
- [爆炸弹药箱递归栈溢出](issues/ISSUES-2026-08-27-DoodadCrate爆炸递归栈溢出.md)
