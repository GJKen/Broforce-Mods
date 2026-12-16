# MichaelBro 本地材料索引

本页只维护本地材料和路径迁移，不保存每轮测试流水。`materials/` 由仓库 `.git/info/exclude` 的统一目录规则忽略；相关文件不随公开源码或发行包发布。

| 旧路径 | 当前路径 | 内容 |
| --- | --- | --- |
| `art-source/*.png` | `materials/artwork/original-png/*.png` | 用户提供参考的首版副本，保留原始图集及编辑器元数据 |
| `tools/export_art.py` | `materials/artwork/export_art_initial.py` | 首版 PNG 合成导出器，已退出构建 |
| 首次 Aseprite 转换过程 | `materials/artwork/migrate_sources.lua` | 本地一次性迁移脚本，不在普通构建调用 |
| `aseprite-source/02_攻击动作/moving-heavy-stab_移动与空中重刺.aseprite` | `materials/artwork/moving-heavy-stab_移动与空中重刺.aseprite` | 重复源稿退出构建；移动重刺改为共享原生移动近战源帧 |
| 游戏安装目录的 `sprite.png`、`sprite-armless.png`、`gunSprite.png` | `materials/artwork/retired-sprite.png`、`retired-sprite-armless.png`、`retired-gunSprite.png` | 原整幅运行图退出加载，保留安装前版本；新版使用共享图集与映射 |
| `src/Animation/SlaughterState.cs` | `src/Slaughter/SlaughterState.cs` | 强化状态代码归入专属机制 |
| `src/Animation/SlaughterVisual.cs` | `src/Slaughter/Visuals/SlaughterVisual.cs` | 强化标记归入专属视觉目录 |
| `src/AssemblyInfo.cs` | `bin/AssemblyInfo.g.cs` | 改为由运行清单自动生成，本地保留 |
| 根 `README.md` 的构建实现说明 | `docs/development.md` | 长期构建、结构与机制入口 |
| `aseprite-source/01_动作主稿/hang-and-zipline_倒挂与滑索横移.aseprite` | `aseprite-source/03_绳索动作/hang-and-zipline_倒挂与滑索横移.aseprite` | 绳索身体主稿独立分类，右手攻击继续共享攻击源稿 |
| `aseprite-source/02_攻击动作/zipline-*.aseprite` | `aseprite-source/03_绳索动作/01_旧版武器/zipline-*.aseprite` | 三份旧武器源稿保留参考，不参与当前导出 |
| `aseprite-source/02_攻击动作/绳索合成编辑/` | `aseprite-source/03_绳索动作/02_旧版合成编辑/` | 用户编辑稿及 GIF 原样保留 |
| `aseprite-source/03_死亡碎块/` | `aseprite-source/04_死亡碎块/` | 插入绳索分类后顺延编号 |
| `aseprite-source/04_贴图/` | `aseprite-source/05_贴图/` | 插入绳索分类后顺延编号 |
| 绳索分类前的保存版本 | `materials/artwork/hang-and-zipline_分类前保存稿.aseprite` | 旧路径出现较新的用户保存稿后，将新稿归入绳索分类，并保留此前版本 |
| `aseprite-source/03_绳索动作/rope-knife-throw_绳索右手投掷.aseprite` | `aseprite-source/03_绳索动作/03_完整动作编辑/rope-knife-throw-full_绳索小刀完整动作.aseprite` | 重复刀臂稿已删除；完整主稿直接导出身体、左手、右手和厨刀图层 |

正式美术源稿见 [aseprite-source/Readme.md](../aseprite-source/Readme.md)。原始外部参考仍保留在 `../角色参考/sprites/`；迁移不修改该目录，也不修改 Jotabro。
