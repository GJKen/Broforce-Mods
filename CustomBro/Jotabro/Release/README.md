# Jotabro（承太郎）安装说明

[English](README.en.md)

素材来自 Discord 用户 **@tongli0800**。

角色版本 **1.0.7**，作者 **GJKen**。需要 Unity Mod Manager、RocketLib、Harmony 和 BroMaker 2.6.2，并使用相互兼容的框架版本。

## 安装与更新

1. 关闭 Broforce，并确认游戏进程已退出。
2. 解压 `Jotabro.zip`，把包内 `UMM/BroMaker_Storage/GJKen-Jotabro/` 整个文件夹复制到当前游戏配置的 `UMM/BroMaker_Storage/`，覆盖已有角色目录。普通安装也可使用 BroMaker 实际读取的 `BroMaker_Storage/`。
3. 从旧版更新时，移除角色目录根部遗留的 `sprite-punch-patch.png`、`mook-pickup.png`、`time-stop.wav` 和 `time-resume.wav`。当前音频位于 `sounds/`；保留现用的 `sprite-patch.png` 和 `mook-pickup.txt`。
4. 启动游戏，从主菜单进入 **CUSTOM BROS**，选择 `Jotabro`，点击 **PLAY UNLOCK LEVEL** 游玩附带的三关战役 **Jotabro's Vengeance**。完整通关第三关后解锁承太郎，随后可在正常游戏中使用；解锁后仍可重玩地图。

从原先直接可用的旧版 Jotabro 更新时，BroMaker 会因解锁方式变化重新锁定角色，需要通关附带战役。本次将地图解锁路径改为 `Jotabro's Vengeance.bfc`，此前完成的解锁记录不会迁移，需通关新地图解锁；后续版本在解锁方式和地图路径不变时保留已完成的解锁记录。

从旧名 Jotaro 升级：先将已有的 `GJKen-Jotaro` 目录改为 `GJKen-Jotabro`，再覆盖完整新包，并移除旧的 `Jotaro.dll`、`Jotaro.json` 和 `gz.jotaro.mod.json`，避免新旧角色重复加载。角色 ID 已改变，旧角色的解锁记录与选角设置不会自动迁移；安装后按上述流程解锁 Jotabro。

最终目录应为：

```text
BroMaker_Storage/
└─ GJKen-Jotabro/
   ├─ Jotabro.dll
   ├─ Jotabro.json
   ├─ gz.jotabro.mod.json
   ├─ Jotabro's Vengeance.bfc
   ├─ *.png
   ├─ sprite-parts.txt
   ├─ gun-parts.txt
   ├─ mook-pickup.txt
   ├─ sounds/
   │  └─ *.wav
   └─ shaders/
      └─ *.assetbundle
```

DLL、两份 JSON、地图、全部图像、映射／时长文件、声音和着色器必须配套复制。地图署名 **Airmongsity**，已随角色包提供，无需另行复制到游戏 `Levels/`。无需覆盖原版尼奥或 Aquabro。

## 安装包内容

持续按住小刀键超过 **1.5 秒**可收回／释放替身，每次按住仅切换一次，松开后可再次触发。继续按住由原版计时进入击掌，修复继承 Neo 的长按逻辑导致反复出刀的问题。原有攻击召唤与闲置 5 秒收回保留；小刀＋秀肌肉及搬运期间不计时。切换时若正按住攻击，需松开后重新长按才能连打。已完成编译和受控状态测试，实机表现待验证。

角色文件夹共 **29 个运行文件**：

| 位置 | 必需文件 |
| --- | --- |
| 程序与配置（3） | `Jotabro.dll`、`Jotabro.json`、`gz.jotabro.mod.json` |
| 专属战役（1） | `Jotabro's Vengeance.bfc`，共三关 |
| 图像（8） | `avatar.png`、`stand-avatar.png`、`intro-portrait.png`、`intro-stand.png`、`sprite-patch.png`、`gun-patch.png`、`special-time-stop.png`、`star-platinum.png` |
| 映射及时长（3） | `sprite-parts.txt`、`gun-parts.txt`、`mook-pickup.txt` |
| `sounds/`：时停（5） | `time-stop-cast-1.wav`、`time-stop-cast-2.wav`、`time-stop.wav`、`time-resume.wav`、`time-stop-cancel.wav` |
| `sounds/`：角色语音（5） | `ora-hit-1.wav`、`ora-barrage.wav`、`spawn-1.wav`、`spawn-2.wav`、`spawn-3.wav` |
| `shaders/`（4） | `ScrollingTendrils2.assetbundle`、`CloudTendrils.assetbundle`、`Laserbeam.assetbundle`、`PixelExplosion.assetbundle` |

`bin/`、`obj/` 为编译和测试目录，不用于安装。安装包不附带游戏程序集、框架依赖 DLL、PDB 或编译缓存。

## 验证范围与已知问题

专属地图与菜单立绘已完成编译打包和静态核对，实际菜单显示、选角、切关、通关解锁、重玩及升级流程仍需实测。玩法、可调参数与详细验证范围由仓库根目录 README 及其文档入口维护。

本体拳击和小刀命中的短促欧拉语音保留 45% 触发概率，同一角色两次开始播放至少间隔 **0.1 秒**，按实际时间计时。此项已完成编译与静态核对，实机试听仍待验证。

近战切换到秀肌肉等手势时会先结束近战，修复小刀后持续按秀肌肉可能滞空的问题。此修复仅完成编译与静态核对，实机表现仍待验证。

时停补丁改在 BroMaker 加载角色包时批量安装，移出本次游戏启动后首次随机选角或 Swap Bros 切换的初始化流程。此项已编译与静态核对，首次切换的实机帧耗时仍待验证。
