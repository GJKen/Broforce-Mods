# Pantybro

BroMaker 自定义角色，使用双枪和短刀。将 [发行包](Release/Pantybro.zip) 中的 `UMM` 合并到当前游戏配置目录，在 BroMaker 中选择 `Pantybro`。角色默认解锁。

[素材与分层](docs/artwork.md) · [开发与导出](docs/development.md) · [本地材料索引](docs/MATERIALS.md)

## 玩法

- **射击**　双枪交替开火，每发 4 点伤害。按住射击间隔 0.18 秒，理论持续 DPS 约 22.22。快速点按的理论上限约 44.44 DPS。主武器弹速为 465，子弹寿命为 0.33 秒，无增益且未碰撞时，从枪口起算的理论水平射程约 153 像素。移动中可以继续开火。
- **击杀奖励**　由 Pantybro 击杀符合下表的人形敌人后，战利品飞到身后变成浮游枪，自动瞄准附近敌人，跟随射击键开火。枪口与弹道方向一致，没有目标时朝角色面向水平射击。主武器、近战、浮游枪和特殊技能击杀均可触发。最多两把，第三把会替换最早取得的那把。每把枪独立消耗弹药。
- **特殊技能 · 天堂军火库**　初始 3 次。每次从附近敌人召出最多 8 把武器，不足 4 把时用天使手枪补齐。自动射击 4 秒，最后合成贯穿冲击波。期间可以跑动、开枪和近战，技能结束前不会重复消耗次数。

| 击杀目标 | 浮游枪 | 弹药 |
| --- | --- | ---: |
| 普通士兵、侦察兵、将军 | 天使手枪 | 18 |
| 精英或装甲大块头 | 加特林 | 36 |
| 火箭兵、喷气火箭兵 | 小型火箭 | 4 |
| 自爆兵、掷弹兵 | 触爆榴弹 | 5 |
| 盾牌兵 | 贯穿重炮 | 6 |
| 普通大块头 | 五发霰弹枪 | 8 |

普通子弹直接保留原版弹体外观。六种浮游武器从原版枪图整理，去掉持枪手臂并补全握把，保留原版轮廓和配色；重炮弹与终结冲击波使用原版弹体贴图。可编辑分层源稿位于 [浮游武器与技能特效](aseprite-source/04_贴图/arsenal_浮游武器与技能特效.aseprite)，[技能图标](aseprite-source/04_贴图/special-icon_技能图标.aseprite)也保留源稿。来源与帧序见[素材指南](docs/artwork.md#浮游武器与弹体)。

头像暂用 Rambro 原版头像，登场立绘使用 BroMaker 内置的黑色剪影。身体与武器手臂按动作分别导出紧凑图集，待机显示双枪。导出跳过 `archive/`，爬梯沿用 BroHard 默认模式并使用有效跑步帧，与 Jotabro、MichaelBro 的处理一致。运行配置以[开发指南](docs/development.md#角色构建与运行)为准，下方制作表保留历史制作状态。

## 美术源稿

下表保留各动作制作时的说明和历史同步状态。现行图集由 [构建工具](tools/Build.ps1) 从实际保存稿生成，运行时对应关系见[开发指南](docs/development.md#角色构建与运行)。

| 源稿 | 状态 |
| --- | --- |
| [被吊起](aseprite-source/01_动作主稿/strung-up_被吊起.aseprite) | 32×32、1 帧、100 ms 编辑帧长、16 层；一臂下垂、另一臂抬枪、双腿屈曲悬空，对应原生身体槽 15。沿用当前待机造型与配色，左右整臂、双腿、红裙、头部、头发和手枪分层；保留 BROCEWILLIS、CherryBroling、MichaelBro 与 Jotabro 四层隐藏锁定参考，尚未同步图集或接入游戏 |
| [异形寄生死亡](aseprite-source/01_动作主稿/parasitic-death_异形寄生死亡.aseprite) | 32×32、8 帧、每帧 100 ms，13 层；按 CherryBroling 槽 235～242 绘制仰躺、腹部鼓起与拱身，原版逐帧参考置顶隐藏锁定，整臂、双腿、红裙、裙摆及头部分层，尚未同步图集 |
| [跳跃与移动近战](aseprite-source/02_攻击动作/moving-melee_跳跃与移动近战.aseprite) | 32×32、7 帧、每帧 55 ms，14 层；按 CherryBroling 图集槽 177～183 绘制收刀、挥斩、伸臂与收势，保留 Cherry 参考，另含 MichaelBro 原生移动近战逐帧隐藏锁定参考；整臂、双腿、短刀与刀光独立，尚未同步图集 |
| [站立近战](aseprite-source/02_攻击动作/standing-melee_站立近战.aseprite) | 32×32、7 帧、每帧 55 ms，15 层；参考 CherryBroling 普通挥刀槽 25～31，保留 Cherry 参考，另含 MichaelBro 强化起手与原生刀击逐帧隐藏锁定参考；整臂、双腿、短刀与刀光分层，尚未同步图集 |
| [蹲姿近战](aseprite-source/02_攻击动作/crouch-melee_蹲姿近战.aseprite) | 32×32、7 帧、每帧 55 ms，14 层；沿用当前蹲姿 v3 的低重心与蹲腿，按同组挥刀节奏适配；分别保留 Cherry 原版挥刀、原版蹲姿与蹲姿适配对照隐藏锁定层，尚未同步图集 |
| [双枪射击](aseprite-source/02_攻击动作/dual-pistol-fire_双枪射击.aseprite) | 32×32、10 帧、20 层；两把奶白青蓝手枪交替开火，发梢按梯子单手稿逐帧摆动；含枪口火光、后坐、跟进与回位；按 BROCEWILLIS 双枪槽绘制，参考隐藏锁定，尚未同步图集 |
| [跑动射击](aseprite-source/02_攻击动作/run-fire_跑动射击.aseprite) | 32×32、12 帧、21 层。保留 8 个步态和 560 ms 跑步周期，左右枪交替开火，尚未同步图集 |
| [蹲姿射击](aseprite-source/02_攻击动作/crouch-fire_蹲姿射击.aseprite) | 32×32、20 帧、21 层。地面蹲射和蹲跳射击各 10 帧，分标签播放，尚未同步图集 |
| [跳跃射击](aseprite-source/02_攻击动作/jump-fire_跳跃射击.aseprite) | 32×32、20 帧、21 层。前进和原地跳跃分别保留起跳、下落两段，尚未同步图集 |
| [梯子单手射击](aseprite-source/02_攻击动作/one-arm-ladder-fire_梯子单手射击.aseprite) | 32×32、10 帧、19 层；保持右手抓梯，左手按 BROCEWILLIS 槽 9、15～13 射击并收回，含独立枪口火光，参考隐藏锁定，尚未同步图集 |
| [绳索近战](aseprite-source/02_攻击动作/rope-melee_绳索近战.aseprite) | 32×32、8 帧、19 层；固定滑索身体与抓绳右手，仅左手挥短刀；按 MichaelBro 绳索攻击的 1、2、2、3、4、5、6、1 阶段顺序绘制，参考隐藏锁定，尚未同步图集 |
| [投掷物品](aseprite-source/01_动作主稿/throw_投掷.aseprite) | 32×32、8 帧、每帧 33 ms，14 层；裙摆已并入红裙，Michael 姿态与可独立关闭的奶白青蓝手枪，尚未同步图集 |
| [击掌](aseprite-source/01_动作主稿/high-five_击掌.aseprite) | 32×32、6 帧、每帧 55 ms，15 层；抬手、转身、击掌与收手，尚未同步图集 |
| [秀肌肉](aseprite-source/01_动作主稿/flex_秀肌肉.aseprite) | 32×32、23 帧、15 层；每帧 66 ms，第 20 帧 132 ms，保留正背面展示与收势，尚未同步图集 |
| [空中秀肌肉／腾空起手](aseprite-source/01_动作主稿/air-flex_空中秀肌肉与腾空起手.aseprite) | 32×32、5 帧、13 层。依次为屈臂预备、抬肘蓄力、收拳腾空，帧长为 33、67、67、33、33 ms。内含 MichaelBro 与 CherryBroling 的隐藏锁定参考，见[逐帧对照](docs/MATERIALS.md#当前预览与动作对照)。尚未同步图集或接入游戏 |
| [空中前空翻](aseprite-source/01_动作主稿/front-somersault_空中前空翻.aseprite) | 32×32、12 帧、13 层。接腾空起手，屈膝收身、倒转过顶、展腿回环。每帧 25 ms，一圈 300 ms。内含 MichaelBro 与 CherryBroling 两层隐藏锁定参考，见[慢放与逐帧对照](docs/MATERIALS.md#当前预览与动作对照)。尚未同步图集或接入游戏 |
| [死亡碎块](aseprite-source/03_死亡碎块/death-gibs_死亡碎块.aseprite) | 32×32、1 帧、100 ms，15 层；仅保留碎块布局，导出到原生身体槽 10 |
| [肘击下砸与落地](aseprite-source/02_攻击动作/elbow-slam-and-land_肘击下砸与落地.aseprite) | 32×32、8 帧、每帧 66 ms，12 层；空中肘击、触地、落地压低，尚未同步图集 |
| [待机](aseprite-source/01_动作主稿/idle_待机.aseprite) | 用户修正的角色造型基准，32×32、1 帧 |
| [跑步](aseprite-source/01_动作主稿/run_跑步.aseprite) | 用户指定的最新跑步稿，32×32、8 帧、每帧 70 ms；已同步图集跑步槽 32～39 |
| [跳跃](aseprite-source/01_动作主稿/jump_跳跃.aseprite) | 当前保存稿，12 帧、每帧 80 ms；腿部按各组三帧统一，已同步身体／枪臂图集及分层总图的槽 64～75 |
| [蹲姿与蹲跳](aseprite-source/01_动作主稿/crouch_蹲姿与蹲跳.aseprite) | 当前保存稿，4 帧、每帧 100 ms；双臂与双枪已统一到第 2 帧，已同步图集槽 6～9 |
| [蹲行](aseprite-source/01_动作主稿/crouch-walk_蹲行.aseprite) | 用户指定的当前保存稿，8 帧、每帧 90 ms；已同步图集槽 40～47 |
| [地面冲刺](aseprite-source/01_动作主稿/ground-dash_地面冲刺.aseprite) | 以当前跑步稿和 BroneyRoss 修复参考重画，8 帧、每帧 55 ms；保留身体与双臂分层，尚未同步图集 |
| [翻滚](aseprite-source/01_动作主稿/roll_翻滚.aseprite) | 当前保存稿，13 帧、每帧 60 ms；已同步身体 PNG 及身体分层总图的槽 51～63，收拢双臂随身体导出 |
| [死亡](aseprite-source/01_动作主稿/death_死亡.aseprite) | 按最新待机配色与 BroneyRoss 修复参考槽 4、5 重画，32×32、2 帧、每帧 160 ms；保留部位分层，尚未同步图集 |
| [抓边与爬墙](aseprite-source/01_动作主稿/ledge-grab-and-wall-climb_抓边与爬墙.aseprite) | 用户当前无后缀保存稿，32×32、20 帧；包含转背长发、短刀及用户调整后的部位层 |
| [翻墙翻身](aseprite-source/01_动作主稿/wall-flip_翻墙翻身.aseprite) | 32×32、12 帧、每帧 66 ms，15 层；按当前爬墙与翻滚的造型、配色和遮挡重画，动作参考 BROCEWILLIS 槽 203～214；尚未同步图集 |
| [爬梯与下滑（归档）](aseprite-source/01_动作主稿/archive/ladder-climb-and-slide_爬梯与下滑) | 32×32、17 帧、17 层；转身 6 帧、攀爬 8 帧、下滑 3 帧，参考 BROCEWILLIS 槽 192～197、160～170；尚未同步图集 |
| [梯子单手悬挂（归档）](aseprite-source/01_动作主稿/archive/one-arm-ladder-hang_梯子单手悬挂.aseprite) | 32×32、3 帧、每帧 66 ms、19 层。右手抓梯，左臂收在腰前，一腿屈膝、一腿垂下。发梢与裙边轻摆，内含 MichaelBro 和 Jotabro 两层隐藏锁定参考，尚未同步图集 |
| [倒挂与滑索横移](aseprite-source/01_动作主稿/hang-and-zipline_倒挂与滑索横移.aseprite) | 32×32、18 帧、每帧 66 ms、20 层；以 MichaelBro 当前绳索动作逐帧换成 Panty 的部位与配色，双手换握 12 帧、单手滑索 6 帧；后 6 帧右手抓绳、左手持当前跑步稿的奶白青蓝手枪，左臂和背面武器位于红裙下方，纯武器可单独切换；另含 CherryBroling 及 BROCEWILLIS 的隐藏锁定参考；BROCEWILLIS 的身体、枪臂与手掌、纯武器分层，第 13～18 帧可单独切换枪械，尚未同步图集 |

新增 [登场立绘](aseprite-source/04_贴图/intro-portrait_登场立绘.aseprite)：参照 Jotabro 建立 `04_贴图/`，保存 256×256、单帧的分层像素源稿。保留金发粉色发梢、红裙与双枪，采用原版女性立绘的头肩关系、腰腿部裁切和持枪透视重画；包含 13 个可编辑部位层和 1 个隐藏锁定参考层，尚未接入游戏。先前卡通全身比例稿仅保留在制作材料中。

`aseprite-source/` 只保存当前编辑用的 `.aseprite` 源稿。预览、动作对照、派生图集和旧材料统一归入本地 `materials/`；说明文档位于本页和 `docs/`。

当前实际保存动作共 31 组、299 帧（按动作名去重，包含归档中无扩展名的 17 帧爬梯源稿和梯子单手动作，不重复计算版本副本）。

异形寄生死亡新增 8 帧，以 CherryBroling 原版槽 235～242 为逐帧姿势参考，保留 Panty 当前倒地造型、金发、耳环、红裙、裸腿红鞋及待机配色；只绘制该帧段的鼓起与拱身。正式源稿已用 Aseprite 重开，核对全部帧合成、100 ms 编辑帧长、部位分层及原版参考隐藏锁定状态，四肢编辑撤销通过；已有动作源稿及参考原图未改写。同格、同基线并标帧号的[逐帧对照](materials/art-build/previews/parasitic-death/parasitic-death-comparison.png)读取正式保存稿。尚未同步图集或接入游戏。

站立与蹲姿近战各 7 帧，分别保留 Cherry 原版挥刀与蹲姿适配参考。两份源稿已完成 Aseprite 重开及四肢编辑撤销检查，[近战预览](materials/art-build/previews/standing-crouch-melee/melee-comparison.png)保留对应制作时的保存稿状态；本次跳跃与移动近战制作未改写它们。

此前补充的投掷物品 8 帧、击掌 6 帧、秀肌肉 23 帧、死亡碎块 1 帧、肘击下砸与落地 8 帧，当前共 46 帧，姿态读取 MichaelBro 保存稿，外观与配色读取待机，奶白青蓝手枪取自跑步稿。Michael 与 CherryBroling 参考保留为隐藏锁定层；投掷参考槽 145～152 的预览见[Cherry 图集对照](materials/art-build/previews/additional-actions/throw_投掷-cherry-atlas.png)。死亡碎块仅保留分体布局，已删除附带完整姿态；运行图集以当前构建输出为准。

此前图集同步状态保留在[开发说明](docs/development.md#当前工具与运行素材)。当前预览及历史动作对照见[材料索引](docs/MATERIALS.md#当前预览与动作对照)，制作来源见[素材指南](docs/artwork.md)。

翻墙翻身和爬梯与下滑现参照抓边与爬墙稿整理图层名称与层级：头发-正面／背面、左手、右手、左腿、右腿、红裙、头部及正背面武器空层分别归属，左手、右手、左腿、右腿各自只有一个图层，手臂包含手掌，参考置顶隐藏锁定。整理仅改变组织方式，29 帧合成、整臂轮廓、其它部位像素及帧长和标签均保持合并前保存稿状态；其余 9 份源稿未改写。
