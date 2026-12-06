# Aquabro 海王安装包

需要先安装 Unity Mod Manager、RocketLib 和 BroMaker 2.6.2 或更高版本。

安装前关闭 Broforce。将包内 `UMM/BroMaker_Storage/GJKen-Aquabro` 文件夹复制到当前游戏配置的 `UMM/BroMaker_Storage/` 下，覆盖已有的 `GJKen-Aquabro` 文件夹。普通安装也可将同一个角色文件夹放入 BroMaker 实际使用的 `BroMaker_Storage/`。

从旧版升级时，先将 `BroMaker_Storage/Aquabro` 重命名为 `GJKen-Aquabro`，再覆盖安装。角色作者为 GJKen。

最终应为：

```text
BroMaker_Storage/
└─ GJKen-Aquabro/
   ├─ Aquabro.dll
   ├─ Aquabro.json
   ├─ gz.aquabro.mod.json
   └─ *.png
```

DLL、两份 JSON 和全部 PNG 必须一起安装。启动游戏后通过 BroMaker 菜单选择 Aquabro。

`intro-portrait.png` 为 Aquabro 的完整人物立绘，在 CUSTOM BROS 角色详情页和登场介绍中显示，可从详情页回放。请随角色 JSON 一起复制；已有首次登场记录不重置。仅统一肩甲一处单像素颜色，其余像素与透明度保留；实际菜单与介绍显示仍待实测。

`bin/`、`obj/` 是编译和测试工作目录，不用于安装；安装包不附带游戏程序集、依赖 DLL、PDB 或编译缓存。
