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

正式美术源稿见 [aseprite-source/Readme.md](../aseprite-source/Readme.md)。原始外部参考仍保留在 `../角色参考/sprites/`；迁移不修改该目录，也不修改 Jotabro。
