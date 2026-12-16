# MichaelBro 项目约束

- 独立迈克尔·迈尔斯角色，基于 Jotabro 的尼奥底座和命中处理；不得修改或覆盖 Jotabro 项目及其游戏安装目录。
- 正式美术源稿位于 `aseprite-source/`，按动作分成 `01_动作主稿`、`02_攻击动作`、`03_绳索动作`、`04_死亡碎块`、`05_贴图`，目录编号保持连续。绳索身体源稿位于 `03_绳索动作` 根目录，旧版武器和合成编辑稿分别归入该目录的 `01_旧版武器`、`02_旧版合成编辑`；右手攻击复用 `02_攻击动作` 中的源稿。构建只读取保存的 Aseprite 文件，不从原始 PNG 重建源稿；禁止平滑缩放。
- 源稿只保存独立姿态，重复运行槽通过 `art_actions.lua` 的 `frames` 复用。身体和刀臂分别导出紧凑的 `*-patch.png` 与 `*-parts.txt`，运行时重建原生槽位；待机刀臂独立复用，不恢复双份完整身体图集。
- 绳索小刀投掷以 `03_绳索动作/03_完整动作编辑/rope-knife-throw-full_绳索小刀完整动作.aseprite` 为唯一动作主稿，构建直接选择身体／抓绳左手与右手／厨刀图层导出，不另行维护重复的独立刀臂源稿。
- 原始参考来自 `../角色参考/sprites/`。首版 `art-source/` 和 Python 导出器已迁入本地材料，路径映射见 `docs/MATERIALS.md`。
- 当前起始版本为 `1.0.0`。角色 ID、命名空间、DLL 和安装目录独立于 Jotabro。
- 默认静态验证，不自动启动或控制游戏。构建打包后先确认游戏进程退出，再直接复制完整 `_Mod/` 到当前配置的 `UMM/BroMaker_Storage/GJKen-MichaelBro/`。
- 通用目录、分部类与构建入口按 Jotabro 组织；角色专属机制维护在 `src/Slaughter/`。不得引入白金之星、时停、搬运和双头像代码或资源。
- `_Mod/gz.michaelbro.mod.json` 是版本来源；`tools/Update-AssemblyInfo.ps1` 生成本地 `bin/AssemblyInfo.g.cs`，不再手写一份版本信息。
- 正式工具限定为 `Build.ps1`、`Export-Art.ps1`、`Update-AssemblyInfo.ps1`、`art_actions.lua`、`export_art.lua`。测试、生成文件和一次性迁移脚本仅本地保留，通过 `.git/info/exclude` 排除。
- 长期指南限定为根目录 README 中英文、`docs/development.md` 与英文版、`docs/MATERIALS.md`、源稿目录 Readme 中英文及 Release 安装说明中英文；不新增逐轮报告。本地材料遵循仓库 `materials/` 规则。
