# Jotaro 承太郎安装包

角色版本 **1.0.0**，作者 **GJKen**。需要先安装 Unity Mod Manager、RocketLib、Harmony 和 BroMaker 2.6.2，并使用相互兼容的框架版本。

安装前关闭Broforce。解压 `Jotaro.zip`，将包内 `UMM/BroMaker_Storage/GJKen-Jotaro` 整个文件夹复制到当前游戏配置的 `UMM/BroMaker_Storage/` 下，覆盖已有角色目录。普通安装也可放入BroMaker实际使用的 `BroMaker_Storage/`。

最终应为：

```text
BroMaker_Storage/
└─ GJKen-Jotaro/
   ├─ Jotaro.dll
   ├─ Jotaro.json
   ├─ gz.jotaro.mod.json
   ├─ *.png
   ├─ sprite-parts.txt
   ├─ gun-parts.txt
   ├─ mook-pickup.txt
   ├─ sounds/
   │  └─ *.wav
   └─ shaders/
      └─ *.assetbundle
```

DLL、两份JSON、全部PNG、三份映射／时长文件、声音和着色器资源必须配套安装。无需覆盖原版尼奥或Aquabro。启动游戏后，在BroMaker菜单中选择 `Jotaro`。

从旧版更新时，删除角色目录根部遗留的 `sprite-punch-patch.png`、`mook-pickup.png`、`time-stop.wav` 和 `time-resume.wav`；现用音频统一位于 `sounds/`。不要删除当前使用的 `sprite-patch.png` 或 `mook-pickup.txt`。

## 安装包内容

角色文件夹共 **28个运行文件**：

| 位置 | 必需文件 |
| --- | --- |
| 程序与配置（3） | `Jotaro.dll`、`Jotaro.json`、`gz.jotaro.mod.json` |
| 图像（8） | `avatar.png`、`stand-avatar.png`、`intro-portrait.png`、`intro-stand.png`、`sprite-patch.png`、`gun-patch.png`、`special-time-stop.png`、`star-platinum.png` |
| 映射及时长（3） | `sprite-parts.txt`、`gun-parts.txt`、`mook-pickup.txt` |
| `sounds/`：时停（5） | `time-stop-cast-1.wav`、`time-stop-cast-2.wav`、`time-stop.wav`、`time-resume.wav`、`time-stop-cancel.wav` |
| `sounds/`：角色语音（5） | `ora-hit-1.wav`、`ora-barrage.wav`、`spawn-1.wav`、`spawn-2.wav`、`spawn-3.wav` |
| `shaders/`（4） | `ScrollingTendrils2.assetbundle`、`CloudTendrils.assetbundle`、`Laserbeam.assetbundle`、`PixelExplosion.assetbundle` |

`bin/`、`obj/` 是编译和测试目录，不用于安装；安装包不附带游戏程序集、框架依赖DLL、PDB或编译缓存。玩法、可调参数和验证范围由项目主README及其文档入口维护。
