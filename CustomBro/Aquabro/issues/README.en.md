# Aquabro issue records

[简体中文](README.en.md)

[Gameplay](../README.en.md) · [Validation](../docs/validation.en.md) · [Materials index](../docs/MATERIALS.en.md)

## Reading this index

This directory maintains 49 flat records named `ISSUES-YYYY-MM-DD-description.md`, sorted newest first. Bodies retain symptoms, confirmed causes/final changes, verification and untested boundaries. Later fixes update the same record instead of creating task directories.

Offline, controlled-live, two-peer and user-accepted results have different scopes. Original bodies and historical reports belong in materials. Two maintenance histories, size reduction and documentation work, are no longer classified as issues. This English index provides matching titles/statuses; issue bodies remain in Chinese.

## Issue records

| Date | Issue | Status and limits |
| --- | --- | --- |
| 2026-11-17 | [Remote submerged-shark movement stutter](ISSUES-2026-11-17-鲨鱼潜行远端移动顿挫.md) | Controlled two-peer checks and user acceptance passed |
| 2026-11-16 | [Maelstrom ownership and enemy-state divergence](ISSUES-2026-11-16-漩涡敌人状态联机分歧.md) | Controlled two-peer checks and user acceptance passed |
| 2026-11-16 | [Shark breach ends early under low ceilings](ISSUES-2026-11-16-鲨鱼低顶跃起提前结束.md) | Controlled runtime checks and user acceptance passed |
| 2026-11-15 | [Trident flight continuity over the network](ISSUES-2026-11-15-三叉戟飞行联机断续.md) | 60 Hz path integrated; final gameplay check pending |
| 2026-11-13 | [Pocketable item icons overwritten by skill HUD](ISSUES-2026-11-13-拾取特殊道具后图标被技能覆盖.md) | Targeted two-peer checks passed with CMM repair |
| 2026-11-13 | [Normal and charged attack-animation latency](ISSUES-2026-11-13-普攻与蓄力攻击动画联机延迟.md) | Targeted throws passed; precise latency unverified |
| 2026-11-11 | [Shark flight after breaking walls](ISSUES-2026-11-11-鲨鱼破墙后停止横向飞行.md) | User accepted follow-up; multiplayer pending |
| 2026-11-11 | [Flying tridents hidden by scenery](ISSUES-2026-11-11-三叉戟飞行被场景物件遮挡.md) | Targeted checks passed; gameplay acceptance pending |
| 2026-11-11 | [Rendering order of skills, enemies and blood](ISSUES-2026-11-11-普攻与技能被血水遮挡.md) | Controlled rendering passed; combined gameplay limited |
| 2026-11-11 | [Blood-water color transitions](ISSUES-2026-11-11-技能血水配色渐变.md) | Controlled colors passed; full gameplay pending |
| 2026-11-11 | [Remote skill-selection HUD updates](ISSUES-2026-11-11-技能切换图标联机不同步.md) | User accepted this issue |
| 2026-11-11 | [Missing arms while charging on a ledge](ISSUES-2026-11-11-翻上平台边缘蓄力时双臂消失.md) | User accepted this issue |
| 2026-11-11 | [Rolling artwork above the ground](ISSUES-2026-11-11-翻滚动作贴图离地.md) | Targeted visuals and user acceptance passed |
| 2026-11-09 | [Wave stop/resume synchronization](ISSUES-2026-11-09-狂潮水墙联机挡停不同步.md) | User accepted this issue |
| 2026-10-29 | [Trident lifetime and native networking regressions](ISSUES-2026-10-29-Trident生产代码回归修复.md) | Throw matrix passed; wall and join limits remain |
| 2026-10-27 | [Two-peer skill and attack-effect synchronization](ISSUES-2026-10-27-三方图联机技能与攻击效果同步.md) | Historical matrix passed; later checks limited |
| 2026-10-24 | [Fixed 26-damage pass-through for heavy Mooks](ISSUES-2026-10-24-狂潮胖兵固定-26-点且不阻挡.md) | Offline checks passed; live acceptance pending |
| 2026-10-22 | [Utility Mod maelstrom placement audit](ISSUES-2026-10-22-Utility-Mod-全菜单漩涡落点查漏.md) | Historical audit; worm omission repaired later |
| 2026-10-22 | [Maelstrom suction of intact corpses](ISSUES-2026-10-22-漩涡吸取完整尸体.md) | Four controlled corpse probes passed; full cycle pending |
| 2026-10-22 | [Maelstrom placement for tanks and other units](ISSUES-2026-10-22-漩涡落点识别坦克等敌人.md) | Controlled vehicle placement passed; damage pending |
| 2026-10-22 | [Maelstrom placement for damageable worms](ISSUES-2026-10-22-漩涡可受伤虫类落点修复.md) | Six worm placement probes passed; combat pending |
| 2026-10-22 | [Restore native held-melee Mook throwing](ISSUES-2026-10-22-恢复原版长按近战丢兵.md) | Controlled live input passed; multiplayer pending |
| 2026-10-22 | [Contamination from death slime](ISSUES-2026-10-22-敌人死亡酸液使水体染毒.md) | Controlled color checks passed; all live faces pending |
| 2026-10-21 | [Acid menu audit and riot-shield routing](ISSUES-2026-10-21-生成菜单覆酸核对与盾牌兵修复.md) | Shield repair passed; some menu cases not revalidated |
| 2026-10-21 | [Native acid corrosion for contaminated water](ISSUES-2026-10-21-毒水改为原生腐蚀.md) | Three controlled native melt paths passed; full combat pending |
| 2026-10-20 | [Shared acid contamination across spring columns](ISSUES-2026-10-20-涌泉整组共享污染.md) | Offline checks passed; live acceptance pending |
| 2026-10-20 | [Spring columns cancelled by cages](ISSUES-2026-10-20-涌泉破坏牢笼后缺柱修复.md) | Offline checks passed; live acceptance pending |
| 2026-10-20 | [Maelstrom finisher uses the displayed frame](ISSUES-2026-10-20-漩涡收尾跟随实际显示帧.md) | Controlled runtime checks passed; Boss combat pending |
| 2026-10-20 | [Maelstrom route expansion after wall removal](ISSUES-2026-10-20-漩涡拆墙后扩大剩余路线.md) | Controlled runtime checks passed; multiplayer pending |
| 2026-10-20 | [Native saw-blade damage routing](ISSUES-2026-10-20-四技能锯齿受伤入口修复.md) | Offline checks passed; live acceptance pending |
| 2026-10-20 | [Residual water strips on the entry frame](ISSUES-2026-10-20-入水首帧残留水线复查.md) | Targeted visuals passed; full combat pending |
| 2026-10-20 | [Splash occlusion for scenery and projectiles](ISSUES-2026-10-20-普攻水花物件与弹丸遮挡修复.md) | Controlled runtime checks passed; full combat pending |
| 2026-10-20 | [Shark turn interpolation and entry layers](ISSUES-2026-10-20-猎杀转向补间与入水图层还原.md) | Targeted runtime checks passed; later calibration separate |
| 2026-10-20 | [Shark gravity flight and fixed splashes](ISSUES-2026-10-20-猎杀重力飞行与固定水花.md) | Targeted runtime checks passed; full combat pending |
| 2026-10-20 | [Shark nose-to-water timing calibration](ISSUES-2026-10-20-猎杀鼻尖触水时机校准.md) | Targeted runtime checks passed; first-frame water fixed separately |
| 2026-10-20 | [Wave damage budget and additional Boss blockers](ISSUES-2026-10-20-狂潮总伤害预算与其他-Boss-穿透补充修复.md) | Offline checks passed; live Boss coverage pending |
| 2026-10-20 | [Wave collision with tank Boss parts](ISSUES-2026-10-20-狂潮接触坦克-Boss-穿透修复.md) | Initial repair; damage corrected by follow-up |
| 2026-10-20 | [Wave resumes after killing an obstacle](ISSUES-2026-10-20-狂潮击杀后恢复冲刺.md) | Offline checks passed; live acceptance pending |
| 2026-10-20 | [Wave blocking by trucks and large units](ISSUES-2026-10-20-卡车与大型敌人身体阻挡补全.md) | Offline checks passed; per-vehicle live coverage pending |
| 2026-10-20 | [Shared ammo and persistent skill effects](ISSUES-2026-10-20-共享次数与技能效果保留.md) | Historical change; some implementation superseded |
| 2026-10-20 | [Water occlusion and native damage probes](ISSUES-2026-10-20-隔墙效果修复与-MCP-受击核对.md) | Controlled runtime checks passed; proxy limitation retained |
| 2026-10-19 | [BossTank damage routing diagnosis](ISSUES-2026-10-19-BossTank-现场诊断.md) | Historical diagnosis; later repaired |
| 2026-10-19 | [Boss-part damage compatibility](ISSUES-2026-10-19-Boss-部件兼容修复.md) | Controlled runtime checks passed; full combat pending |
| 2026-10-19 | [Spring columns blocked by low steps](ISSUES-2026-10-19-涌泉在低台阶间只生成一柱修复.md) | Controlled placement passed; full animation pending |
| 2026-10-19 | [Generic collider damage receivers](ISSUES-2026-10-19-通用碰撞伤害入口重构.md) | Controlled runtime checks passed; full combat pending |
| 2026-10-19 | [Shark support on Boss armour](ISSUES-2026-10-19-鲨鱼在-Boss-胸甲上自动下坠修复.md) | Production support probes passed; full cast pending |
| 2026-10-19 | [Satan head and arm compatibility](ISSUES-2026-10-19-撒旦头部与手臂兼容修复.md) | Controlled head checks passed; live arm coverage pending |
| 2026-10-19 | [Slug-head damage compatibility](ISSUES-2026-10-19-蛞蝓头部兼容修复.md) | Offline checks passed; real-head damage unverified |
| 2026-10-19 | [Skill damage to cages and crates](ISSUES-2026-10-19-技能破坏牢笼与箱桶修复.md) | Offline checks passed; live acceptance pending |
