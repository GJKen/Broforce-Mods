# Jotaro（承太郎）

版本 **0.1.85**。依赖 **BroMaker 2.6.2、RocketLib、Harmony**，使用独立角色配置。

## 安装与更新

1. 关闭 Broforce。
2. 解压 `Jotaro.zip`，将其中 `UMM/BroMaker_Storage/GJKen-Jotaro` 整个文件夹复制到当前游戏配置的 `UMM/BroMaker_Storage/`。
3. 从旧版更新时，移除角色目录根部遗留的 `sprite-punch-patch.png`、`time-stop.wav` 和 `time-resume.wav`；现用音频位于 `sounds/`。
4. 启动游戏，在 BroMaker 中选择 `Jotaro` 并切换角色。

请完整复制文件夹，尤其是 `sounds/` 和 `shaders/`。无需覆盖尼奥或 Aquabro。

## 操作与技能

| 操作 | 效果 |
| --- | --- |
| 短按攻击 | 本体拳击；原近战键保留小刀近战 |
| 长按攻击满0.25秒 | 召唤白金之星，0.1秒渐入后开始连打 |
| 松开攻击 | 立即停止替身伤害；闲置5秒后渐隐0.8秒 |
| 特殊攻击键 | 消耗1次时停，初始3次；松键不提前结束 |

替身追击本体半径57.6单位内最近的可攻击目标，优先活敌，保留墙体遮挡；无目标时朝前连打并破坏范围内地形。每击基础伤害2点。替身显现期间受伤会反馈本体，沿用本体无敌保护；本体死亡后停止攻击，替身在原处独立渐隐，即使尸体被销毁也会播完。隐藏的替身不受击。

时停默认为 **1秒发动演出 → 5秒施术者行动 → 1秒回收演出**。发动与回收期间所有玩家及世界冻结；发动语音与音效独立播放，不延长1秒发动演出。HUD 技能图标下方的白线显示剩余行动时间，暂停时同步暂停。

其他 Jotaro 或 TimeBro 需要在可响应阶段重新按特殊键、消耗自己的次数才能行动：Jotaro 完成发动后获得独立5秒，TimeBro 获得2.3秒；普通队友继续冻结。最后一名 Jotaro 的时停结束并完成回收后，世界恢复。

可在 `Jotaro.json` 的 `beforeAwake.releaseEffectSpeed` 调整回收画面速度，默认 `1`，范围 `0.25`～`4`；音频仍按原速播放。

## 安装包内容

角色文件夹共 **22个运行文件**：

| 位置 | 必需文件 |
| --- | --- |
| 根目录：程序与配置（3） | `Jotaro.dll`、`Jotaro.json`、`gz.jotaro.mod.json` |
| 根目录：图像（5） | `avatar.png`、`sprite-patch.png`、`gun-patch.png`、`special-time-stop.png`、`star-platinum.png` |
| 根目录：映射（2） | `sprite-slots.txt`、`sprite-parts.txt` |
| `sounds/`：时停（4） | `time-stop-cast-1.wav`、`time-stop-cast-2.wav`、`time-stop.wav`、`time-resume.wav` |
| `sounds/`：角色语音（5） | `ora-hit-1.wav`、`ora-barrage.wav`、`spawn-1.wav`、`spawn-2.wav`、`spawn-3.wav` |
| `shaders/`（3） | `ScrollingTendrils2.assetbundle`、`CloudTendrils.assetbundle`、`Laserbeam.assetbundle` |

## 已验证与待验证

0.1.85 已在本机实测子弹、手雷爆炸、旋转锯齿、酸液弹、酸液池和火焰命中替身：均触发本体死亡并完成渐隐清理。两轮精简的攻击与召唤、语音、时停及暂停恢复、遮挡过滤和尸块材质释放检查通过，编译与9组静态回归通过。多人联机、全部 Boss 与其他自定义角色的组合尚未完整验证。
