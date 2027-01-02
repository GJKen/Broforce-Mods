# Pantybro 本地材料索引

[项目概况](../README.md) · [素材与分层](artwork.md) · [开发与导出](development.md)

本页只维护材料入口与路径映射。`materials/` 沿用仓库 `.git/info/exclude` 中的目录规则，仅本地保留，不自动提交或发布。

## 当前预览与动作对照

[浮游武器原版参考与补画对照](../materials/art-build/previews/arsenal/weapons-comparison.png)按原生 32×32 单格放大四倍，分别展示原版持枪图、补画前的残留袖口与枪身缺口，以及当前正式 Aseprite 保存稿的补全结果。[手枪换款对照](../materials/art-build/previews/arsenal/pistol-comparison.png)展示原手枪与参考 Desperabro 重画的银色左轮，继续省略扳机护圈。原版弹体补充参考、初始整理及逐像素补画脚本、补画前源稿和旧武器图复用 `materials/art-build/arsenal/`。源稿重开核对通过，换款只修改手枪及其参考，其余十二帧保留。正式可编辑源稿及各帧来源见[素材指南](artwork.md#浮游武器与弹体)。

五组 Michael 动作的 50 帧总览及死亡碎块对照保留初次制作状态，属于历史材料。当前死亡碎块源稿只保留 1 帧碎块布局，附带的 4 帧完整姿态已删除，五组当前共 46 帧；旧预览中的附带姿态不再导出。

[运行贴图的身体与武器分层对照](../materials/art-build/previews/pantybro-layer-layout.png)按原生 32×32 同格展示待机、跑步、蹲行、蹲姿、跳跃、站射和跑射的 F01，依次为源稿合成、身体、完整手臂武器和按源稿遮挡重新合成。完整手臂武器直接读取源稿对应图层，运行时使用现有映射文件中的像素修正，在内存中处理身体遮挡与半透明火光，同色手臂像素按源稿保留。待机按运行效果显示已有右手枪层，其余读取保存稿可见内容，源稿不改写。紧凑图集与爬梯选帧说明见[开发指南](development.md#角色构建与运行)。

[空中前空翻四分之一速对照](../materials/art-build/previews/additional-actions/front-somersault-comparison-4x-slow.gif) · [12 帧同格对照](../materials/art-build/previews/additional-actions/front-somersault-comparison.png)。[Pantybro 主稿](../aseprite-source/01_动作主稿/front-somersault_空中前空翻.aseprite)按原版身体槽 330～341 排列，源稿每帧 25 ms，慢放每帧 100 ms。MichaelBro 依次取原生兼容姿势第 24～25 帧、翻滚第 3～10 帧、原生兼容姿势第 26～27 帧。CherryBroling 直接取同组空中槽位。

[空中秀肌肉／腾空起手逐帧对照](../materials/art-build/previews/additional-actions/air-flex-comparison.png)按同一基线展示 [Pantybro 主稿](../aseprite-source/01_动作主稿/air-flex_空中秀肌肉与腾空起手.aseprite)第 1～5 帧、MichaelBro 原生兼容姿势第 33～37 帧和 CherryBroling 身体槽 402～406。帧长取自原版 `BroBase.AnimateAirFlexing`，按毫秒取整。第 4 帧对应起跳，第 5 帧之后的前空翻属于另一段动作。

被吊起：[Panty 与四个参考同格对照](../materials/art-build/previews/additional-actions/strung-up-comparison.png) · [Panty 12 倍透明预览](../materials/art-build/previews/additional-actions/strung-up-12x.png)。预览读取正式 `strung-up_被吊起.aseprite`，单帧 32×32，标出 F01、参考帧号、身体槽 15 与相同 y=32 基线；四份参考直接取自 BROCEWILLIS、CherryBroling 原版图集及 MichaelBro、Jotabro 保存稿。部位、参考 PNG、候选、清单与重开合成归 `materials/art-build/additional-actions/strung-up/`，绘制与保存入口为同专题的 `draw_strung_up.py`、`save_strung_up.lua`。已完成正式稿重开、合成与参考逐像素核对、11 个部位编辑撤销；旧源稿与参考未改写，尚未同步图集或接入游戏。

[跑动、蹲姿与跳跃射击慢放](../materials/art-build/previews/moving-fire.gif)按击发阶段同步三列。单独的 GIF 按源稿帧长播放，取整到 GIF 的 10 ms 时间单位。逐帧图从正式稿读取身体、纯武器、手臂与双枪、隐藏武器后的握姿和最终合成，与 BROCEWILLIS 同格同基线对照。F 为射击稿帧号，底稿为移动稿帧号，B、G 为参考身体与枪臂槽。

| 动作 | 动画 | 逐帧对照 |
| --- | --- | --- |
| 跑动射击 | [12 帧](../materials/art-build/previews/run-fire_跑动射击.gif) | [跑步与双枪](../materials/art-build/previews/run-fire_跑动射击-comparison.png) |
| 蹲姿射击 | [20 帧](../materials/art-build/previews/crouch-fire_蹲姿射击.gif) | [蹲姿与蹲跳](../materials/art-build/previews/crouch-fire_蹲姿射击-comparison.png) |
| 跳跃射击 | [20 帧](../materials/art-build/previews/jump-fire_跳跃射击.gif) | [前进与原地跳跃](../materials/art-build/previews/jump-fire_跳跃射击-comparison.png) |

双枪射击与梯子单手射击分别提供[双枪十帧动画](../materials/art-build/previews/dual-pistol-fire_双枪射击.gif)、[双枪与 BROCEWILLIS 逐帧对照](../materials/art-build/previews/dual-pistol-fire_双枪射击-comparison.png)、[梯子单手十帧动画](../materials/art-build/previews/one-arm-ladder-fire_梯子单手射击.gif)、[梯子射击与 BROCEWILLIS 逐帧对照](../materials/art-build/previews/one-arm-ladder-fire_梯子单手射击-comparison.png)。双枪固定 Panty 待机身体，先右手再左手开火，发梢按梯子单手稿的同一组帧逐步摆动；梯子稿复用单手悬挂身体，另一手射击，两份动画各以原生 32×32 画布呈现。源稿内 BROCEWILLIS 身体、枪臂及枪械参考逐帧按原版图集槽保存，默认隐藏锁定。Aseprite 重开已核对全部 20 帧的分层、合成、参考、帧长及标签；本次核对双枪头发 10 帧均与挂梯稿对应帧一致，枪臂、武器和火光共 82 次编辑撤销检查通过。源稿、待机、挂梯原稿和 BROCEWILLIS 图集未被修改或同步。

CherryBroling 的[绳索近战实测完整 GIF](../materials/art-build/previews/CherryBroling_绳索近战_实测完整.gif)使用当前安装环境的实际游戏画面。通过原生 `ZipLine` 模板创建临时测试绳索，让角色正常下落抓绳后发送近战键，实测进入 `FlipKick`，依次播放身体槽 274～285 的全部 12 个全身翻转刀踢姿态，攻击期间始终保持绳索连接。本次无目标空挥停留在逻辑第 13 帧、身体槽 285，近战状态持续未结束；追加方向下键离绳，正常落地后近战结束并恢复待机。GIF 包含抓绳待机、攻击、末姿势停留及另按下键后的恢复，标明输入时点；采集速度为 0.25 倍，末姿势的长停留已截短展示。临时绳索和采集对象已清理，时间倍率与生命值已恢复，游戏已关闭。本轮未测试命中目标的分支。

原始画面、逐帧状态及本地采集与生成脚本复用 `materials/art-build/hang-and-zipline/`，其中 `cherry-runtime/capture/` 保存抓绳近战，`cherry-runtime/release/` 保存离绳恢复。此前的[近战源码帧 GIF](../materials/art-build/previews/CherryBroling_绳索近战_源码选帧.gif)仍为每帧 100 ms 的素材总览，当前动作表现以上述实测为准；本轮未改写动作源稿或运行代码。

此前误作绳索近战交付的 GIF 已改名为[换握与滑索](../materials/art-build/previews/CherryBroling_换握与滑索.gif)，读取槽 107～124 的 18 个原版身体姿势。这份素材预览与前述源码帧 GIF 均保持原生 32×32 格位置，以最近邻放大 6 倍并标帧号及槽号；没有改写任何动作源稿。

梯子单手悬挂的[三帧循环](../materials/art-build/previews/one-arm-ladder-hang.gif)和[三角色同格对照](../materials/art-build/previews/one-arm-ladder-hang-comparison.png)均读取正式保存稿。对照按列显示参考槽 171～173，MichaelBro 三列均为第 1 帧，Panty 与 Jotabro 分别显示第 1～3 帧。

绳索近战的[八帧动画](../materials/art-build/previews/rope-melee.gif)和[MichaelBro 同阶段逐帧对照](../materials/art-build/previews/rope-melee-comparison.png)读取正式保存稿。Panty 每帧使用固定滑索身体、抓绳右手和对应攻击左手；MichaelBro 行由槽 119 身体与刀臂槽 96～103 合成，仅标记其原生参考槽，不表示 Panty 已有运行时槽映射。正式稿重开核对通过，18 层及全部 8 帧部位、合成、帧长与标签一致，攻击手和短刀各 8 次编辑撤销通过；原始动作源稿未改写，未同步图集。

站立与跳跃／移动近战的 MichaelBro 参考：[站立 7 帧对照](../materials/art-build/previews/standing-crouch-melee/standing-melee-michael-comparison.png) · [跳跃与移动 7 帧对照](../materials/art-build/previews/moving-melee/moving-melee-michael-comparison.png)。两份正式源稿各 16 层，新增的 MichaelBro 逐帧参考置顶、隐藏并锁定，分别来自其强化起手与原生刀击（槽 25～31）、原生移动近战（槽 177～183）保存稿；对照读取新增参考及 Panty 正式稿，保持原生格、基线并标帧号。Aseprite 正式稿重开核对通过，原有图层、Cherry 参考、cel 像素与位置、标签、帧长和可见合成均未变。添加前备份分别位于 `materials/art-build/standing-crouch-melee/standing-melee-before-michael-reference.aseprite`、`materials/art-build/moving-melee/moving-melee-before-michael-reference.aseprite`，本地添加工具与清单位于前一专题；未修改蹲姿近战、其它 Panty 源稿或 MichaelBro 输入源稿。

异形寄生死亡：[8 帧 Cherry 同格逐帧对照](../materials/art-build/previews/parasitic-death/parasitic-death-comparison.png) · [同步对照动画](../materials/art-build/previews/parasitic-death/parasitic-death-comparison.gif) · [Panty 帧总览](../materials/art-build/previews/parasitic-death/parasitic-death-frames.png)。正式稿为 `aseprite-source/01_动作主稿/parasitic-death_异形寄生死亡.aseprite`，32×32、8 帧、100 ms 编辑帧长、13 层。Cherry 原版槽 235～242 逐帧参考置顶隐藏锁定；预览读取正式稿，保持同格、同基线并标帧号及槽号。制作材料位于 `materials/art-build/parasitic-death/`，已完成正式稿重开、部位与合成核对及四肢编辑撤销，既有源稿与参考原图未改写，尚未同步图集。

跳跃与移动近战制作时的 Cherry 对照：[7 帧同格逐帧对照](../materials/art-build/previews/moving-melee/moving-melee-comparison.png) · [同步对照动画](../materials/art-build/previews/moving-melee/moving-melee-comparison.gif) · [Panty 帧总览](../materials/art-build/previews/moving-melee/moving-melee-frames.png)。正式稿为 `aseprite-source/02_攻击动作/moving-melee_跳跃与移动近战.aseprite`，32×32、7 帧、55 ms，添加 MichaelBro 参考后为 16 层。Cherry 原版槽 177～183 的逐帧参考保留；这些对照记录初次制作时的正式稿，标出帧号、槽号并保持原生格和基线，当前保存稿见上方 Michael 对照。制作材料位于 `materials/art-build/moving-melee/`，初次制作已完成正式稿重开、合成核对及四肢编辑撤销，尚未同步图集。

站立／蹲姿近战：[14 帧 Cherry 逐帧同格对照](../materials/art-build/previews/standing-crouch-melee/melee-comparison.png) · [站立动画](../materials/art-build/previews/standing-crouch-melee/standing-melee.gif) · [蹲姿动画](../materials/art-build/previews/standing-crouch-melee/crouch-melee.gif)。两份正式稿均为 32×32、7 帧、55 ms；参考层可逐帧切换，原版挥刀槽 25～31 与蹲姿适配分开标注，全部隐藏锁定。制作材料位于 `materials/art-build/standing-crouch-melee/`，预览读取正式目录经 Aseprite 重开的保存稿；四肢可独立编辑，既有源稿未改写，尚未同步运行图集。

新增五组 Michael 姿态源稿：[50 帧正式稿总览](../materials/art-build/previews/additional-actions/additional-actions-overview.png)；逐帧同格对照分别为[投掷物品](../materials/art-build/previews/additional-actions/throw-comparison.png)、[击掌](../materials/art-build/previews/additional-actions/high-five-comparison.png)、[秀肌肉](../materials/art-build/previews/additional-actions/flex-comparison.png)、[死亡碎块](../materials/art-build/previews/additional-actions/death-gibs-comparison.png)、[肘击下砸与落地](../materials/art-build/previews/additional-actions/elbow-slam-and-land-comparison.png)。每帧依次展示 Panty、Michael 与 Panty 无枪视图，保持原生 32×32 坐标和基线，标出帧号。五份正式源稿另含 CherryBroling 原版 1024×512 身体图集的隐藏锁定对照层，直接使用项目内原图并沿用原版 32×32 格坐标；投掷源稿的 8 帧改用第 5 行第 2 组连续槽 145～152，图集位置总览见[预览](../materials/art-build/previews/additional-actions/throw_投掷-cherry-atlas.png)，源稿中每帧均可切换参考层查看。死亡碎块第 1 帧为分体布局，后 4 帧为参考原稿附带的完整姿态。制作输入、候选和检查结果复用 `materials/art-build/additional-actions/`；本次替换参考 cel 后，五份源稿的其它 cel、图层和帧长均核对未变，未同步运行图集或进行游戏内验证。

| 内容 | 位置 |
| --- | --- |
| 倒挂与滑索横移当前稿 | [18 帧总览](../materials/art-build/previews/hang-and-zipline-frames.png) · [Panty 有枪／无枪逐帧对照](../materials/art-build/previews/zipline-panty-weapon-comparison.png) · [MichaelBro 同格对照](../materials/art-build/previews/hang-and-zipline-michael-comparison.png) · [双手换握动画](../materials/art-build/previews/hang-loop.gif) · [持枪滑索动画](../materials/art-build/previews/zipline-loop.gif) · [重开透明横条](../materials/art-build/previews/hang-and-zipline-reopened-strip.png)。正式源稿 `hang-and-zipline_倒挂与滑索横移.aseprite` 为 32×32、18 帧、20 层、每帧 66 ms；前 12 帧收枪，后 6 帧右手抓绳、左手持奶白青蓝手枪，左臂与 `武器-背面` 位于红裙及裙摆下方，可单独关闭武器。MichaelBro、CherryBroling、BROCEWILLIS 隐藏参考保留；Aseprite 重开核对全部持枪与无枪帧，其他部位及参考像素未改。补枪前备份为 `materials/art-build/hang-and-zipline/before-panty-gun-and-arm-order.aseprite`；添加 Cherry 前和 BROCEWILLIS 前的备份分别为同目录 `before-cherry-reference.aseprite`、`before-brocewillis-reference.aseprite`。尚未同步图集 |
| BROCEWILLIS 绳索隐藏参考与武器切换 | [Panty 无枪／持枪与 BROCEWILLIS 无枪／持枪四列对照](../materials/art-build/previews/hang-broce-weapon-comparison.png)。展开源稿中的 `BROCEWILLIS_隐藏参考_展开切换武器`，身体、枪臂与手掌、纯枪械分为三个子层；前 12 帧收枪，后 6 帧使用枪臂槽 9，可单独隐藏参考枪械并保留手臂。参考组默认隐藏锁定，与 Panty 自身的 `武器-背面` 独立；添加参考前的 16 层备份为 `materials/art-build/hang-and-zipline/before-brocewillis-reference.aseprite` |
| Panty 双枪登场立绘 | [3 倍像素预览](../materials/art-build/previews/intro-portrait-3x.png) · [原生透明 PNG](../materials/art-build/previews/intro-portrait.png) · [首稿、重画与原版立绘对照](../materials/art-build/previews/intro-portrait-comparison.png)。当前源稿为 `aseprite-source/04_贴图/intro-portrait_登场立绘.aseprite`，256×256、单帧，采用重新绘制的头肩关系、裁切构图与持枪透视，保留 13 个可编辑部位层和 1 个隐藏锁定姿势参考；Aseprite 重开合成与绘制结果一致。参考、制作脚本和工作稿位于 `materials/art-build/portrait/`；风格差异过大的全身首稿归同目录 `intro-portrait-full-body-v1.aseprite`。已有动作源稿未改写，尚未接入游戏 |
| 爬梯与下滑当前稿 | [17 帧总览](../materials/art-build/previews/ladder-climb-and-slide-frames.png) · [BROCEWILLIS 同格逐帧对照](../materials/art-build/previews/ladder-climb-and-slide-brocewillis.png) · [转身动画](../materials/art-build/previews/ladder-transition.gif) · [攀爬动画](../materials/art-build/previews/ladder-climb.gif) · [下滑动画](../materials/art-build/previews/ladder-slide.gif) · [Aseprite 重开透明横条](../materials/art-build/previews/ladder-saved-reopened-strip.png)。源稿为当前 `ladder-climb-and-slide_爬梯与下滑.aseprite`，32×32、17 帧、18 层，参考槽 192～197、160～170；保留部位分层与武器空层，原有 10 份源稿未改写。制作材料归 `materials/art-build/ladder-climb-and-slide/`，尚未同步图集 |
| 翻墙翻身与 BROCEWILLIS 当前保存稿对照 | [12 帧同格、同基线对照](../materials/art-build/previews/wall-flip-brocewillis-aligned.png)。每对左为 Panty、右为 BROCEWILLIS，保持原生 32×32 帧内坐标，以最近邻放大 6 倍；青线为原生 y=31 行下边界，标注 F01～F12 及身体槽 203～214，不逐帧居中或移动脚底，源稿未改写 |
| 翻墙翻身当前重画稿 | [12 帧总览](../materials/art-build/previews/wall-flip-saved-style-frames.png) · [逐帧参考对照](../materials/art-build/previews/wall-flip-saved-style-comparison.png) · [动画](../materials/art-build/previews/wall-flip_翻墙翻身.gif) · [Aseprite 重开透明横条](../materials/art-build/previews/wall-flip-reopened-strip.png)。源稿为当前 `wall-flip_翻墙翻身.aseprite`，32×32、12 帧、15 层；原有 9 份源稿只读。制作材料及被否决的首稿归 `materials/art-build/wall-flip/`，运行图集未更新 |
| 抓边与爬墙 v6／v7 右臂修正 | [20 帧逐帧对照](../materials/art-build/previews/climb-v6-v7-arm-comparison.png)，左 v6、右 v7，32×32 同格同基线并标记帧号及身体槽号；[v7 右臂分层检查](../materials/art-build/previews/climb-v7-right-arm-layer.png)含被其它图层遮挡的像素。v7 保留 v6 第 1 帧及其它图层，只为右臂沿用 v5 各帧轮廓并调整肤色明暗；候选 [v7 源稿](../aseprite-source/01_动作主稿/ledge-grab-and-wall-climb_抓边与爬墙_v7.aseprite)，图集未更新 |
| 抓边与爬墙 v5／v6 像素与配色调整 | [20 帧逐帧对照](../materials/art-build/previews/climb-v5-v6-frame01-style-comparison.png)，左 v5、右 v6，32×32 同格同基线并标记帧号与身体槽号；[v6 合成逐帧检查](../materials/art-build/previews/climb-v6-draft-grid.png) · [v6 保存稿透明横条](../materials/art-build/previews/climb-v6-reopened-strip.png)。用户 v5 第 1 帧保留；F02～F20 调整脸、右手、头发、前后景腿鞋。分层检查图为 `climb-v6-layer-0-review.png`、`climb-v6-layer-1-review.png`、`climb-v6-layer-5-review.png`、`climb-v6-layer-8-review.png`、`climb-v6-layer-15-review.png`；制作材料复用 `materials/art-build/ledge-grab-and-wall-climb/`。候选 [v6 源稿](../aseprite-source/01_动作主稿/ledge-grab-and-wall-climb_抓边与爬墙_v6.aseprite)，图集未更新 |
| 历史抓边与爬墙 v4／v5 后发对照 | [20 帧同格、同基线对照](../materials/art-build/previews/climb-v4-v5-backhair-comparison.png) · [v5 Aseprite 重开导出横条](../materials/art-build/previews/climb-v5-reopened-strip.png) · [v4 Aseprite 重开横条](../materials/art-build/previews/climb-v4-reopened-strip.png)。金色帧号为调整帧：F02、F13～F20；每格左为用户保存 v4，右为 v5。历史 [v5 源稿](../aseprite-source/01_动作主稿/ledge-grab-and-wall-climb_抓边与爬墙_v5.aseprite)只调整后发；制作材料复用 `materials/art-build/ledge-grab-and-wall-climb/` |
| 最新翻滚预览与透明横条 | [同步图集后的动画](../materials/art-build/previews/01_动作主稿/roll_翻滚.gif) · [13 帧透明横条](../materials/art-build/previews/01_动作主稿/roll_翻滚.png)，读取用户当前保存的无后缀翻滚稿；身体 PNG 及身体分层总图的槽 51～63 已同步，收拢双臂随身体导出，枪臂图集保留原状。CherryBroling 和 BROCEWILLIS 参考层不参与导出 |
| 翻滚重画时的 CherryBroling 对照 | [13 帧逐帧对照](../materials/art-build/previews/roll-cherry-redraw.png) · [同步动画](../materials/art-build/previews/roll-cherry-redraw.gif)，保留初次重画时的状态；用户后续编辑及图集同步以“最新翻滚预览与透明横条”为准。制作材料及修改前备份复用 `materials/art-build/roll/` |
| 最新跳跃预览与透明横条 | [同步图集后的动画](../materials/art-build/previews/01_动作主稿/jump_跳跃.gif) · [十二帧透明横条](../materials/art-build/previews/01_动作主稿/jump_跳跃.png)，读取用户确认的当前保存稿；第 1、4、7、10 帧腿鞋已完整覆盖各自后两帧。身体／枪臂 PNG 及分层总图的槽 64～75 已同步；枪臂图集扩为 1024×96，原有槽位保留 |
| 当前死亡重画 · 待机部位与 BroneyRoss 修复参考 | [两帧逐帧对照](../materials/art-build/previews/death-broneyross-redraw.png) · [同步动画](../materials/art-build/previews/death-broneyross-redraw.gif) · [透明横条](../materials/art-build/previews/01_动作主稿/death_死亡.png)，以重新打开的死亡源稿制作；32×32、2 帧、各 160 ms，按待机配色重画并保留部位分层。已隐藏倒地后的长后发，缩紧头部，并按参考像素修正双臂与遮挡；参考槽 4、5 隐藏锁定。尚未同步图集；制作材料复用 `materials/art-build/death/` |
| 当前地面冲刺重画 · BroneyRoss 修复参考 | [八帧逐帧对照](../materials/art-build/previews/ground-dash-broneyross-redraw.png) · [修改前／重画后／参考动画](../materials/art-build/previews/ground-dash-broneyross-redraw.gif)，以当前跑步稿整理头发、身体、双臂与腿鞋；源稿保留 8 帧、每帧 55 ms 和独立部位层，尚未同步图集。制作材料和修改前备份复用 `materials/art-build/basic-movement/` |
| 最新蹲姿与蹲跳预览与透明横条 | [同步图集后的动画](../materials/art-build/previews/01_动作主稿/crouch_蹲姿与蹲跳.gif) · [四帧透明横条](../materials/art-build/previews/01_动作主稿/crouch_蹲姿与蹲跳.png)，读取无后缀源稿当前保存状态，双臂与双枪已统一到第 2 帧，已同步身体／枪臂 PNG 及分层总图的槽 6～9 |
| 最新蹲行预览与透明横条 | [同步图集后的动画](../materials/art-build/previews/01_动作主稿/crouch-walk_蹲行.gif) · [八帧透明横条](../materials/art-build/previews/01_动作主稿/crouch-walk_蹲行.png)，读取用户指定的 `crouch-walk_蹲行.aseprite` 当前保存稿，已同步身体／枪臂 PNG 及分层总图的槽 40～47 |
| 蹲跳 v2 按当前蹲行调整 | [蹲姿与蹲跳 v2 源稿](../aseprite-source/01_动作主稿/crouch_蹲姿与蹲跳_v2.aseprite) · [逐帧对照](../materials/art-build/previews/crouch-v2-current-walk-sync.png) · [三列动画](../materials/art-build/previews/crouch-v2-current-walk-sync.gif)。同步当前蹲行的头部、前后发、红裙、双臂、手掌、双枪及遮挡顺序；保留蹲跳原有四帧腿部、红鞋、隐藏参考、100 ms 帧长和标签。蹲行、无后缀蹲姿原稿与图集未改写；[旧蹲姿手臂对照](../materials/art-build/previews/crouch-arms-v2.gif)、[旧蹲行手臂对照](../materials/art-build/previews/crouch-walk-arms-v2.gif)、[旧肘腕像素对照](../materials/art-build/previews/crouch-arms-v2-pixels.png)保留历史状态 |
| 当前蹲姿与蹲行重画 · BroneyRoss 修复参考 | [蹲姿与蹲跳逐帧对照](../materials/art-build/previews/crouch-broneyross-redraw.png) · [动画](../materials/art-build/previews/crouch-broneyross-redraw.gif)；[蹲行逐帧对照](../materials/art-build/previews/crouch-walk-broneyross-redraw.png) · [动画](../materials/art-build/previews/crouch-walk-broneyross-redraw.gif)，均读取保存后的源稿，已补全 BroneyRoss 独立枪臂；[身体／枪臂拆分图](../materials/art-build/previews/broneyross-crouch-arms-breakdown.png)；制作材料与修改前备份在 `materials/art-build/basic-movement/broneyross-crouch/` |
| 最新跑步预览与透明横条 | [同步图集后的动画](../materials/art-build/previews/01_动作主稿/run_跑步.gif) · [八帧透明横条](../materials/art-build/previews/01_动作主稿/run_跑步.png)，读取用户指定的最新 `run_跑步.aseprite` |
| 身体与枪臂分层总图 | `materials/art-build/atlases/body-atlas_身体图集.aseprite`、`gun-atlas_双枪手臂图集.aseprite`；蹲姿与蹲跳槽 6～9、跑步槽 32～39、蹲行槽 40～47、跳跃槽 64～75 已同步用户指定保存稿；身体另已同步翻滚槽 51～63 |
| 历史跑步 v2 与 BroneyRoss 摆臂对照 | [原稿／v2／参考同步动画](../materials/art-build/previews/run-v2-broneyross-arms.gif) · [持枪／不持枪八帧总览](../materials/art-build/previews/run-v2-broneyross-arms-frames.png) · [手臂像素放大](../materials/art-build/previews/run-v2-broneyross-arm-pixels.png) |
| RanBro 跑步参考与当前 Panty 对照 | `materials/art-build/previews/run-rambro-comparison.png` · `materials/art-build/run/retarget-rambro-contact.png` · `materials/art-build/run/retarget-rambro.gif` |
| 跑步独立手臂预览 | `materials/art-build/previews/run-independent-arms.gif` |
| 头部与双臂分部位预览 | `materials/art-build/previews/run-parts.gif` |
| 跑步帧总览与腿部参考 | `materials/art-build/previews/run-contact.png`、`run-legs-comparison.png` |
| Broc 与 Panty 跑步对照 | [逐帧对照](../materials/art-build/previews/run-broc-comparison.png) · [同步动画](../materials/art-build/previews/run-broc-comparison.gif) |
| BROCEWILLIS 当前持枪拆分对照 | [待机四视图](../materials/art-build/previews/brocewillis-held-weapon.png)，分别展示无手臂身体、纯武器、手臂＋武器、完整持枪；上为 Panty，下为 BROCEWILLIS |
| BROCEWILLIS 当前跑步持枪对照 | [八帧分层动画](../materials/art-build/previews/run-brocewillis-hand-comparison.gif) · [八帧分层网格图](../materials/art-build/previews/run-brocewillis-hand-comparison.png) · [完整持枪逐帧图](../materials/art-build/previews/run-brocewillis-comparison.png) |
| BROCEWILLIS 当前无手臂／持枪对照 | [六组动作合并动画](../materials/art-build/previews/basic-movement-brocewillis-pose.gif) · [静态总览](../materials/art-build/previews/basic-movement-brocewillis-pose.png)，跑步使用恢复后的用户原姿势，另五组使用身体修正稿；左侧两列为双方无手臂身体，右侧两列为双方完整持枪；翻滚收枪 |
| BROCEWILLIS 当前全部 53 帧 | [用户原稿跑步 8 帧](../materials/art-build/previews/run-brocewillis-pose-comparison.png) · [跳跃 12 帧](../materials/art-build/previews/jump-brocewillis-pose-comparison.png) · [蹲姿与蹲跳 4 帧](../materials/art-build/previews/crouch-brocewillis-pose-comparison.png) · [蹲行 8 帧](../materials/art-build/previews/crouch-walk-brocewillis-pose-comparison.png) · [地面冲刺 8 帧](../materials/art-build/previews/ground-dash-brocewillis-pose-comparison.png) · [翻滚 13 帧](../materials/art-build/previews/roll-brocewillis-pose-comparison.png)，每帧同时展示双方无手臂和完整持枪，标出原生网格、帧号及原版格号 |
| BROCEWILLIS 当前完整持枪动画 | [合并动画](../materials/art-build/previews/basic-movement-brocewillis.gif)，含待机及六组移动动作，按身体和独立枪臂帧合成；翻滚收枪 |
| BROCEWILLIS 当前逐帧像素对照 | [待机](../materials/art-build/previews/idle-brocewillis-comparison.png) · [跑步](../materials/art-build/previews/run-brocewillis-comparison.png) · [跳跃](../materials/art-build/previews/jump-brocewillis-comparison.png) · [蹲姿与蹲跳](../materials/art-build/previews/crouch-brocewillis-comparison.png) · [蹲行](../materials/art-build/previews/crouch-walk-brocewillis-comparison.png) · [地面冲刺](../materials/art-build/previews/ground-dash-brocewillis-comparison.png) · [翻滚](../materials/art-build/previews/roll-brocewillis-comparison.png)，每格标出帧号、身体原版格号、原生像素网格与脚底基线 |
| Brocketeer 旧稿对照 | [合并动画](../materials/art-build/previews/basic-movement-review.gif) · [跑步](../materials/art-build/previews/run-pixel-comparison.png) · [跳跃](../materials/art-build/previews/jump-pixel-comparison.png) · [蹲姿与蹲跳](../materials/art-build/previews/crouch-pixel-comparison.png) · [蹲行](../materials/art-build/previews/crouch-walk-pixel-comparison.png) · [地面冲刺](../materials/art-build/previews/ground-dash-pixel-comparison.png) · [翻滚](../materials/art-build/previews/roll-pixel-comparison.png)，保留旧参考及修改前后状态 |

当前蹲姿与蹲跳、蹲行以上表各自的“最新预览与透明横条”为准，图集槽 6～9、40～47 分别读取用户指定的无后缀源稿。蹲跳 v2、早期 BroneyRoss 重画及旧手臂对照保留各自制作时的状态。地面冲刺以上表“当前地面冲刺重画”为准，尚未同步图集。当前跑步以用户指定的 `run_跑步.aseprite` 保存稿为准，已同步身体／枪臂 PNG 及分层总图的槽 32～39。此前的 BroneyRoss v2、BROCEWILLIS、RanBro／Broc、Brocketeer 跑步对照均保留导出当时的状态，不代表最新跑步。BroneyRoss 历史局部网格展示参考可见臂像素及补齐遮挡缺口后的 v2 分层；不持枪视图只隐藏枪械，保留握枪手势。当前跳跃以上表“最新跳跃预览与透明横条”为准，已同步槽 64～75；翻滚保留此前身体修正结果。历史无手臂视图只隐藏／拆分手臂用于观察身体，原版被手臂遮住的区域不补画。

制作快照与中间稿位于 `materials/art-build/idle-grip/`、`materials/art-build/run/`、`materials/art-build/basic-movement/`；旧图集总稿位于 `materials/art-build/atlases/`。翻墙翻身与爬梯按抓边稿整理图层前的备份分别位于 `materials/art-build/wall-flip/before-layer-organization.aseprite` 和 `materials/art-build/ladder-climb-and-slide/before-layer-organization.aseprite`，整臂合并前备份为对应动作目录下的 `before-limb-merge.aseprite`。左手、右手、左腿、右腿现各一层，合并前后 29 帧合成与其它部位像素未改变。

## 历史路径映射

以下路径均相对于 Pantybro 项目根目录。

| 旧位置 | 当前入口或保留位置 |
| --- | --- |
| `Release/UMM/BroMaker_Storage/GJKen-Pantybro/intro-portrait.png` | `materials/art-build/portrait/intro-portrait-before-silhouette.png`；当前登场使用 BroMaker 内置剪影，该旧立绘不随安装包发布 |
| `aseprite-source/Readme.md` | 当前指南为 `docs/artwork.md`；旧正文保存在 `materials/art-build/documentation/artwork-before-source-only.md` |
| `aseprite-source/04_贴图/Readme.md` | 当前范围并入 `docs/artwork.md`；旧正文保存在 `materials/art-build/documentation/textures-before-source-only.md` |
| 旧 `README.md` 的全动作首稿说明 | 当前概况见项目 README；旧正文在 `materials/art-build/documentation/README-before-source-only.md` |
| `aseprite-source/01_动作主稿/run_跑步.png`、`.gif` | `materials/art-build/previews/01_动作主稿/` 下的同名文件 |
| `aseprite-source/previews/` | `materials/art-build/previews/`，文件名保持不变 |
| `aseprite-source/05_图集总稿/` | `materials/art-build/atlases/`，两份旧总稿文件名保持不变 |

旧文档中的全动作数量、BroHard 覆盖清单及旧路径用于历史定位，不代表当前存在这些源稿。搬空的旧目录随迁移移除。
