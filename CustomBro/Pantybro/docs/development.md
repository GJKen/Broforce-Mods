# Pantybro 开发与导出

[项目概况](../README.md) · [素材与分层](artwork.md) · [材料索引](MATERIALS.md)

## 角色构建与运行

使用 .NET Framework 3.5 和 Aseprite。按 `LocalBroforcePath.props.example` 配置本机的 `LocalBroforcePath.props`，在项目目录执行 `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\Build.ps1`，可用 `-AsepritePath` 指定程序位置。构建生成 `_Mod/`、`Release/UMM/BroMaker_Storage/GJKen-Pantybro/` 和 `Release/Pantybro.zip`，不会启动游戏。安装前确认游戏已退出，再将完整角色目录复制到当前配置的 `UMM/BroMaker_Storage/`。

- `src/Pantybro.cs` 通过 BroHard 预设加载角色。主武器每发 4 点伤害，按住射击间隔 0.18 秒，理论持续 DPS 为 `4 / 0.18 ≈ 22.22`。快速点按的最短触发间隔为 0.09 秒，理论上限约 44.44 DPS，实际受输入节奏与帧率影响。计算仅包含主武器，不计浮游枪、特殊技能和增益。伤害在弹体实例的 `Fire` 前设置，覆盖枪口贴脸命中，不改共享预设及浮游枪伤害。近战沿用原版目标选择，优先攻击存活单位；没有活体目标时，对尸体发送不碎尸的零伤害刀击，保留死亡猪的原生受刀反应。一次挥刀只结算一次有效命中，奖励统一由原生击杀回调发放。地面冲刺近战离地撞墙时结束该次近战，避免贴墙逻辑反复重置动画帧，恢复正常攀爬与下落。
- 主武器保持水平弹速 465，在弹体实例调用 `Fire` 前设置寿命为 0.33 秒，使其同步初始化 `fullLife`。无增益、无碰撞时，理论水平射程从继承 BroHard 的约 `465 × 0.22 = 102.3` 像素增加到 `465 × 0.33 = 153.45` 像素，从枪口起算，增加约 50%。浮游枪及技能调用仍使用各自预设的弹体寿命，不改共享弹体资源。
- `tools/export_art.lua` 按动作英文名读取保存稿，递归跳过所有 `archive/` 目录。待机、跑步、蹲姿、蹲行、跳跃、冲刺及四组射击分别导出身体和手臂武器层。身体保留源稿中位于手臂、武器下方的躯干和衣服像素。唯一的武器图片 `gun-patch.png` 直接合成源稿当前可见的手臂、双枪和火光图层，保留完整像素。导出器按原图层顺序计算身体遮挡、前景手臂与半透明火光的叠加，将所需的少量像素修正写入现有 `gun-parts.txt`，供 DLL 在内存中还原显示效果。同色像素始终按源图层保留，每个分层姿态都重新合成并逐像素核对源稿。爬墙、倒挂、滑索、近战等完整姿态不叠加独立武器。待机导出在内存中显示已有的 `右手的枪-正面` 层，源稿不改写。
- 击掌源稿第 1～2 帧用于抬手与保持，松开后第 3～6 帧转身并收手。`AnimateHighFiveHold` 保留原生计时、气泡和击掌判定，只将保持阶段的显示限制在槽 17～18，避免原生逻辑将槽 19 的转身姿势当作保持帧；击掌成功后仍保留原生收手选帧。此项完成编译与受控状态测试，实机表现由用户验证。
- 死亡碎块源稿仅保留 1 帧分体布局，`put(10,'death-gibs',1)` 只导出身体槽 10。附带的 4 帧完整姿态及对应标签已删除，不再填入槽 11～14；这些槽沿用未使用兼容槽的完整待机映射。
- 图集采用 MichaelBro 的紧凑布局及映射方式。`sprite-patch.png` 为 704×384，含 233 个身体姿态。`gun-patch.png` 为 512×192，107 个有效武器槽共享 75 个完整姿态，各槽的遮挡修正独立记录。动作组按长度排列，组内连续，组间留一格。两份 `*-parts.txt` 的前两列记录原生运行槽与共享姿态格，均按 32 列逻辑编号解释。`gun-parts.txt` 可选的第三列使用分号分隔像素修正项，格式为 `位置[:RRGGBBAA]`。位置按 32×32 单格从左到右、从下到上编号，范围为 0～1023。仅记录位置表示在运行内存图中隐藏该像素，附带颜色表示使用按源层序计算的 RGBA 值，以保留半透明叠加。未使用的身体兼容槽复用完整待机，不重复存储像素。
- `src/Artwork.cs` 在 Awake 和 Start 安装身体与武器材质，通过 GPU 回读加载 `sprite-patch.png` 和 `gun-patch.png`，按映射及像素修正在内存中恢复 1024×512 身体和 1024×320 武器图。磁盘武器图保留完整像素，遮挡只在加载后的内存副本中应用。`src/Animation.cs` 在本帧选帧结束后同步身体和武器格，按源稿同一原点摆放，武器变换偏移为 `(0,0,-1)`，继承身体的精灵偏移。站射占 256～265，跑射占 266～277，蹲射与蹲跳射击占 278～297，跳射占 298～317。站立和移动挥刀沿用原生槽 25～31、177～183，蹲姿和绳索挥刀另用 384～390、391～398。原生动作计时与源稿编辑帧长分别维护。
- 爬梯沿用 BroHard 默认的 `useNewLadderClimbingFrames=false`，关闭梯子转身过渡。与 Jotabro、MichaelBro 一样，将原生梯上移动的旧四格跑步路径替换为当前八格跑步槽 32～39，并同步对应手臂武器。没有读取或替换归档的双手背身爬梯、下滑、单手梯上及转身动作，也不再将爬墙持刀或滑索姿态填入这些槽位。
- 头像暂用本仓库原版资源中的 Rambro 完整头像图。登场配置省略 `spritePath`、`spriteSize` 和 `spriteRect`，使用 BroMaker 内置黑色剪影及默认尺寸。
- `src/Arsenal.cs` 维护武器类型、弹药和技能计时。击杀奖励统一从 `YouKilledMe` 回调登记，由角色拥有端发放并沿用原有 RPC 同步。主武器、近战、浮游枪和特殊技能击杀均可触发，敌人类型、两把上限及弹药规则保持不变。奖励在本帧武器更新结束后发放，避免浮游枪击杀时替换正在射击或扣弹的武器。死亡、进入驾驶及销毁时同时清空待发奖励。奖励浮游枪与特殊技能共用 `Aim` 自动索敌逻辑，搜索半径为 200 像素。普通浮游枪和加特林开火均使用索敌结果，`PointGun` 同步枪口朝向与弹道，没有目标时朝角色面向水平射击。奖励浮游枪仍由射击键触发。特殊技能单独管理，不占用奖励浮游枪名额。
- 浮游枪生成时直接使用对应武器贴图，保留 0.22 秒飞入轨迹与开火等待。生成、弹药耗尽及替换时均不显示弹药箱过渡。`src/Pantybro.cs` 在 `Time.timeScale` 或 `Time.deltaTime` 为零时跳过整段角色更新，防止 TestMod 跳过原生回调后，自定义浮游枪、技能、贯穿弹及特效继续使用缓存的 `t`。TestMod 放行单帧时，各项计时跟随该帧恢复。主武器射击计时在原生时间更新回调中读取本帧 `t`，包含击掌加速。
- `src/ArsenalArt.cs` 读取 `arsenal.png`。`tools/arsenal_art.lua` 从 `aseprite-source/04_贴图/` 中的 `arsenal_浮游武器与技能特效.aseprite` 和 `special-icon_技能图标.aseprite` 只读导出 13 格特效图及技能图标，构建不再使用硬编码字符图案绘制武器。分层和原版来源见[素材指南](artwork.md#浮游武器与弹体)。普通子弹生成后不再调用外观覆盖逻辑，完整保留原版预设的材质、UV、尺寸及动画。`src/LightBolt.cs` 保留重炮和终结弹原有的伤害、速度、射程、穿透与单次命中处理，仅将显示改为原版重型子弹和冲击波贴图，并按弹道旋转。

## 目录职责

| 位置 | 用途 |
| --- | --- |
| `aseprite-source/` | 当前可编辑的 `.aseprite` 源稿，递归只允许此类文件 |
| `docs/` | 长期素材、开发说明与材料索引 |
| `materials/art-build/previews/` | 按需导出的 PNG、GIF、透明帧横条、部位与角色对照 |
| `materials/art-build/atlases/` | 本地派生图集视图和早期总稿 |
| `materials/art-build/` 的其它专题 | 制作快照、中间文件、旧正文与一次性操作材料 |
| `src/`、`tools/` | 角色源码与正式构建、导出工具 |
| `_Mod/`、`Release/` | 运行配置与素材、当前安装包 |

## 编辑与预览

日常直接在 Aseprite 中编辑、保存目标 `.aseprite`。保存与初始建稿只产生源稿；需要预览时，显式导出到 `materials/art-build/previews/`，需要保留动作目录时复用 `01_动作主稿/` 等相对路径。

预览读取当前保存稿的可见层、顺序和帧长。比较不同角色时，先将 3 倍原图按最近邻还原到 32×32 单格，再保持相同画布、帧号、缩放倍率和脚底基线。通过并排画面核对腿、裙摆、手臂、头部与循环衔接。

当前默认参考为 BROCEWILLIS，文件见[素材指南](artwork.md#当前参考与对比)。持枪对照同时读取它的身体与配套枪臂图集，分别输出无手臂身体、纯武器、手臂＋武器、完整持枪视图。只读对照不改写 Panty 源稿，也不自动将新参考替换进旧稿的隐藏制作参考层。

PNG、GIF、JSON、制作脚本及派生图集均不写入 `aseprite-source/`。源目录外的历史材料与预览位置见[路径映射](MATERIALS.md#历史路径映射)。

## 当前工具与运行素材

以下是早期分层图集和动作制作记录。文中的 `sprites/`、版本后缀和旧脚本路径只用于历史定位，当前角色按本页开头的构建流程读取完整动作。

被吊起源稿为 `aseprite-source/01_动作主稿/strung-up_被吊起.aseprite`，32×32、1 帧、16 层，对应原生身体槽 15。单帧 100 ms 仅用于编辑定格。正式稿已通过 Aseprite 重开、合成及全部部位像素比对，11 个可编辑部位的编辑撤销和四份参考的隐藏锁定检查；既有 29 份源稿及四份输入参考的文件哈希保持一致。制作工具与候选复用 `materials/art-build/additional-actions/`，正式稿读取的同格对照位于预览目录，入口见材料索引。尚未导出到运行图集或实现运行时选帧。

本轮新增投掷、击掌、秀肌肉、死亡碎块、肘击下砸与落地五份正式源稿，共 50 帧；源稿位置和帧长见项目概况与素材指南。制作材料仅在 `materials/art-build/additional-actions/`，同格对照与正式稿重开预览在 `materials/art-build/previews/additional-actions/`。Aseprite 重开核对全部 50 帧的部位像素、有枪与无枪合成、动作标签、帧长及参考隐藏锁定状态；整臂与双腿编辑撤销通过，输入源稿文件校验一致。这些材料脚本只用于本轮五组初始制作，后续直接编辑保存稿，不用于覆盖用户修改。五组均尚未同步运行图集，也未进行游戏内验证。

倒挂与滑索横移当前源稿为 `aseprite-source/01_动作主稿/hang-and-zipline_倒挂与滑索横移.aseprite`，32×32、18 帧、20 层、每帧 66 ms；两个标签分别覆盖双手换握与转背 1～12 帧、单手滑索 13～18 帧。动作以 MichaelBro 当前绳索源稿为姿势底稿，外观沿用 Panty 当前待机、跑步及爬墙的部位像素与配色。后 6 帧右手抓绳，左臂取自跑步稿并位于红裙下方；手枪像素也直接取自跑步稿，以与整臂相同的原生偏移 `(-1,-2)` 放入独立的 `武器-背面`。该武器层位于红裙与裙摆之下，默认可见，仅第 13～18 帧有 cel，关闭后仍保留手掌与整臂；前 12 帧收枪。源稿中的两条手臂已按右手抓绳、左手持枪更正命名。MichaelBro、CherryBroling 及 BROCEWILLIS 隐藏锁定参考保留；后两者身体槽 107～124，BROCEWILLIS 枪臂槽 9 仅用于后 6 帧，枪臂手掌和纯枪械独立。Aseprite 保存重开后核对全部 18 帧持枪／无枪合成与预期一致；其它部位及参考 cel 像素、位置、透明度、帧长与标签保留。补枪前备份为 `materials/art-build/hang-and-zipline/before-panty-gun-and-arm-order.aseprite`，本地编辑入口为同目录 `equip_panty.py`，不重跑初始建稿工具。当前帧总览、Michael 对照、BROCEWILLIS 四列对照和两段动画已更新。尚未同步运行图集或接入游戏。

爬梯与下滑当前源稿为 `aseprite-source/01_动作主稿/ladder-climb-and-slide_爬梯与下滑.aseprite`，32×32、17 帧、18 层；转身 6 帧及下滑 3 帧各 66 ms，攀爬 8 帧各 80 ms。已用 Aseprite 重开工作稿和正式稿，逐帧核对可见 RGB、透明度及部位层，验证分组、标签、帧长和像素编辑撤销；原有 10 份源稿未改写。制作材料复用 `materials/art-build/ladder-climb-and-slide/`，对照与动画见材料索引。后续直接编辑保存稿，不用初始建稿脚本覆盖用户修改；未同步图集或实现运行时选帧。

翻墙翻身当前源稿为 `aseprite-source/01_动作主稿/wall-flip_翻墙翻身.aseprite`，32×32、12 帧、15 层。已用 Aseprite 重开核对全部帧合成及可编辑分层，并验证像素修改和撤销；编辑帧长为 66 ms，不代表已接入运行时播放。制作材料、源稿部位研究及被否决的首稿位于 `materials/art-build/wall-flip/`；新稿预览入口见材料索引。后续直接编辑当前保存稿，不用本地制作脚本覆盖用户修改。未更新运行图集。

两份新稿已按当前抓边稿的部位名称整理主层级，参考置顶隐藏锁定，左手、右手、左腿、右腿各自只有一个可编辑图层，整臂层包含手掌。直接整理当前保存稿并将每侧上臂、前臂和手掌合并，不重新建稿；逐帧核对 29 帧合成、整臂轮廓、其它部位 cel、帧长和标签一致，并验证整臂层编辑与撤销。整理及整臂合并前备份分别位于对应动作材料目录的 `before-layer-organization.aseprite`、`before-limb-merge.aseprite`，其余 9 份源稿未改写。

抓边与爬墙现以用户保存的无后缀 `ledge-grab-and-wall-climb_抓边与爬墙.aseprite` 为准；以下 v7 工具说明保留历史状态。

抓边与爬墙当前候选为 `aseprite-source/01_动作主稿/ledge-grab-and-wall-climb_抓边与爬墙_v7.aseprite`。v6 从用户 v5 按第 1 帧调整后续五个部位层；v7 从 v6 另存，只修正 `02_右手` 的 F02～F20 明暗，恢复 v5 对应帧的轮廓遮罩。Aseprite 重开核对 v7 第 1 帧和非右手层与 v6 相同，帧长、17 个图层及隐藏锁定参考保留。v6／v7 同格对照及 v7 右臂分层图位于 `materials/art-build/previews/`；制作材料复用 `materials/art-build/ledge-grab-and-wall-climb/`。源稿目录仍只有 `.aseprite` 文件，图集未更新，等待用户确认保存稿后再同步。

`draw_run.py`、`create_run.lua`、`pose_run_arms.py` 属于本地初始制作工具，读取 `materials/art-build/run/` 的制作快照；后续编辑以保存稿为准。

这些旧制作工具中固定的 Brocketeer 路径和帧序是历史输入，不是当前默认规则。当前 BROCEWILLIS 身体修正与对照工具在 `materials/art-build/basic-movement/`。`materials/art-build/run/retarget_broneyross_run_v2.py`、`verify_broneyross_run_v2.lua` 和旧 `create_run_v2.lua` 保留为 v2 制作历史，不用于导出或覆盖用户最新跑步稿。基础移动修正范围仍为跳跃、蹲姿与蹲跳、蹲行、地面冲刺、翻滚五组，对照不调用旧批量建稿或重画工具。

更新跑步图集使用 `python -X utf8 -u materials/art-build/run/update_saved_run_atlases.py`（从项目根运行）。只读 `run_跑步.aseprite`，替换 `sprites/body.png`、`sprites/gun.png` 和 `materials/art-build/atlases/` 两份分层总图中的槽 32～39，其它槽保留。身体保留上臂；前臂、手掌和双枪输出到枪臂图集，按源稿遮挡裁去不可见像素，合成偏移为 `(0,0)`。替换前由 `verify_saved_run_atlases.lua` 在 Aseprite 重开源稿及候选总图，逐帧核对合成、其它格和源稿未变；同时更新跑步横条及 GIF。此入口只支持当前跑步分层，不承担完整角色图集生成。

更新蹲行图集使用 `python -X utf8 -u materials/art-build/basic-movement/broneyross-crouch/update_saved_crouch_walk_atlases.py`（从项目根运行）。只读用户指定的 `crouch-walk_蹲行.aseprite`，替换同一组身体／枪臂 PNG 及两份分层总图的槽 40～47；采用当前保存稿的图层顺序，保留头部与前景手臂的遮挡，身体包含上臂，枪臂包含前臂、手掌和双枪，合成偏移为 `(0,0)`。Aseprite 重开源稿与候选总图后验证 8 帧合成一致、其它槽位及源稿未变，再更新蹲行透明横条和 GIF。此入口不读取独立 v2 候选。

更新蹲姿与蹲跳图集使用 `python -X utf8 -u materials/art-build/basic-movement/broneyross-crouch/update_saved_crouch_atlases.py`（从项目根运行）。读取无后缀的 `crouch_蹲姿与蹲跳.aseprite` 当前保存稿，只替换身体／枪臂 PNG 及两份分层总图的槽 6～9；沿用蹲行的身体与枪臂拆分及遮挡规则，合成偏移为 `(0,0)`。Aseprite 重开后验证全部 4 帧与源稿一致、其它槽位和源稿未变，再更新透明横条及 GIF。

更新跳跃图集使用 `python -X utf8 -u materials/art-build/basic-movement/update_saved_jump_atlases.py`（从项目根运行）。只读 `jump_跳跃.aseprite` 当前保存稿，替换身体／枪臂 PNG 及两份分层总图的槽 64～75；按当前图层顺序拆分上臂与前臂、手掌、双枪，保留遮挡，合成偏移为 `(0,0)`。枪臂图集追加第三行至 1024×96，原有两行及其它槽位像素保留。由 `verify_saved_jump_atlases.lua` 在 Aseprite 重开源稿及候选总图，核对全部 12 帧合成一致后替换图集并更新跳跃透明横条与 GIF。此入口不修改源稿，也不承担运行时选帧。

更新翻滚图集使用 `python -X utf8 -u materials/art-build/roll/update_saved_roll_atlas.py`（从项目根运行）。只读 `roll_翻滚.aseprite` 当前保存稿，替换 `sprites/body.png` 和身体分层总图的槽 51～63。翻滚不持枪，收拢的上臂、前臂、手掌全部随身体导出；枪臂 PNG 及分层总图保留原状。按保存稿图层顺序处理遮挡，导出时只在内存中隐藏参考层。由 `verify_saved_roll_atlas.lua` 在 Aseprite 重开源稿和身体候选总图，核对全部 13 帧合成一致、其它槽位及源稿未变后替换图集，并更新翻滚透明横条与 GIF。

基础移动制作快照与一次性建稿脚本位于 `materials/art-build/basic-movement/`。建稿脚本会拒绝覆盖已存在的源稿；继续调整时直接编辑当前 `.aseprite`，不重跑快照生成器。合并检查预览单独输出到 `materials/art-build/previews/`，不随每次保存生成同名图片。

早期 BroHard 全动作计划包含已删除的动作，不要用旧脚本恢复。源稿保存、图集导出与游戏内可触发分别验收。

## 文档与本地材料

长期指南清单见 [AGENTS.md](../AGENTS.md)。迁移更新 [MATERIALS.md](MATERIALS.md)，旧正文与原始材料留在本地 `materials/`，沿用仓库的目录忽略规则。

纯文档与目录整理不编译、不部署、不启动游戏。用户要求的动作对照只读源稿和指定参考图，并输出到材料目录。
