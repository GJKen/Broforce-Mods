# Jotaro 开发指南

[项目入口](../README.md) · [美术源稿](../aseprite-source/Readme.md) · [迭代记录](history.md)

## 构建与打包

在项目目录将 `LocalBroforcePath.props.example` 复制为 `LocalBroforcePath.props`，填写游戏 Managed、UMM、BroMaker 和 RocketLib 的本机路径；该配置不提交。

需要 .NET Framework 3.5 编译器及 Aseprite。构建默认调用 `D:\Program\Aseprite\Aseprite.exe`：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1
```

流程为导出现有正式源稿、按 `Jotaro.csproj` 的 `Compile` 清单编译、打包。输出 `_Mod/Jotaro.dll` 与 `Release/Jotaro.zip`，脚本自身不部署或控制游戏。单独导出可使用：

```powershell
.\tools\Export-Art.ps1 -AsepritePath '你的Aseprite.exe路径'
```

部署前确认 Broforce 已退出，再直接复制整个 `_Mod/` 到当前游戏配置的 `UMM/BroMaker_Storage/GJKen-Jotaro/`。安装包内的22个运行文件见[安装清单](../Release/README.md#安装包内容)。只改说明时，同步 ZIP 内的发布说明即可。

## 源码与资源入口

角色继承 `NebroM`，保留尼奥的移动与动作框架。25个正式 C# 文件按下表组织，实际编译范围以工程清单为准。

| 目录 | 职责 |
| --- | --- |
| `src/Character/` | 角色入口、动画接入、技能与 RPC、共用音频操作、时停中的爆炸击退处理 |
| `src/Combat/` | 本体与替身共用的碰撞伤害、代理解析、遮挡和命中去重 |
| `src/Animation/` | 身体与手臂配对、图集及出拳隐藏遮罩合成 |
| `src/Stand/` | 长按计时、追敌、连打、受击转交、显隐与语音 |
| `src/TimeStop/` | 行动许可、世界与粒子冻结、伤害帧维护、延后过关触发及材质时钟 |
| `src/TimeStop/Visuals/` | 白圈、变形、调色、角色保色、倒计时与回收演出 |

伤害与姿态由角色拥有端提交；替身受击区域不使用独立网络身份，转交真实角色的原版伤害入口。联机效果仍须实机验证。

身体使用 `sprite-patch.png` 与 `sprite-parts.txt`；映射每行依次为原槽位、共用姿势槽位、完整身体变体槽位和128字节十六进制出拳隐藏遮罩。变体槽位为 `-1` 时复用普通姿势，遮罩按每帧从左到右、从上到下、每字节低位优先读取。独立手臂由 `gun-patch.png` 合成，替身使用单独的512×128图集。

运行音频统一放在 `sounds/`，使用 PCM WAV；时停音频为48 kHz双声道，欧拉及登场语音保留44.1 kHz单声道。BroMaker 音频加载不使用 MP3，普通构建不依赖外部原始参考素材。

`shaders/` 中三个资源包提供可冻结的世界时钟，普通构建直接打包它们。需要重新生成时，安装 `UnityPy==1.25.4`，运行：

```powershell
python .\tools\Build-WorldShaders.py '<游戏StreamingAssets目录>'
```

生成器修改输出资源的时钟绑定，不修改原游戏文件。美术制作脚本中的 `prepare_*`、`create_*`、`repair_*` 等是一次性工具，普通构建只导出已保存的正式源稿。

## 静态检查

在项目目录按改动选择脚本，例如：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tests\Test-StandDamage.ps1
```

| 脚本（位于 `tests/`） | 验证内容 |
| --- | --- |
| `Test-Animation.ps1` | 身体与独立手臂选帧、动作边界 |
| `Test-Combat.ps1` | 原版代理、Boss部件、锯片、护甲、遮挡及去重 |
| `Test-Knockback.ps1` | 时停各阶段的爆炸击退与原版伤害规则 |
| `Test-Stand.ps1` | 长按、攻击范围、命中节奏、显隐及语音淡出 |
| `Test-StandDamage.ps1` | 伤害转交、酸液池、无敌、独立死亡渐隐及清理 |
| `Test-State.ps1` | 时停计时与行动权限 |
| `Test-World.ps1` | 世界分类、旧版粒子、时钟及延后过关 |
| `Test-FrozenDamage.ps1` | 冻结中的跨帧受伤、同帧去重与恢复 |
| `Test-Visual.ps1` | 多视口白圈边界、变形范围与完整回收 |

这些检查已在对应改动中通过；部分使用离线原生接口模型，不代替实机验证。普通文档整理无需重复编译或启动游戏。

## 实机验证范围

0.1.85 已在本机受控场景用原版子弹、手雷爆炸、旋转锯齿、酸液弹、酸液池及火焰逐项命中替身。本体与命中位置隔开52单位，各样本均触发本体死亡；替身随即移除受击区域，约0.8秒独立渐隐后无残留，暂停后可继续。酸液沿原版沾酸与融化流程死亡；池体使用符合原版接触条件的池面状态，未替换伤害判定。

两轮精简还验证了长短按、召唤与闲置隐藏、连打语音淡出及重启；142次实时更新中每步只刷新一次受击区域且坐标正确。正常特殊键可发动时停，语音随暂停停止并恢复，原版子弹冻结后继续移动，画面调色、角色保色与回收清理正常。真实物理碰撞验证墙体、触发器、自身子碰撞体和独立 Boss 接收器的过滤差异；原版爆炸产生的6个尸块在本体销毁后保留材质，寿命结束回收后3份材质释放。最终有效样本未记录运行异常；多人联机未实测。

此前还做过原版材质与独立时钟的 GPU 对照、运行时冻结与恢复检查；具体版本及当时的验收限制见[迭代记录](history.md)。这些记录不等于全部场景、Boss 或多人联机通过验收。第三方协程、自定义更新与原生碰撞触发仍需针对现场检查。

普通修改默认静态验证；用户明确要求时再启动游戏。实测结束清理临时对象及补丁，默认关闭游戏，不额外保留截图、日志或证据目录。
