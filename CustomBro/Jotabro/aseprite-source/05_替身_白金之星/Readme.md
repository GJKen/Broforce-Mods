# 白金之星正式源稿

[English](Readme.en.md)

[本体源稿](../Readme.md) · [开发指南](../../docs/development.md) · [角色玩法](../../README.md#白金之星召唤追击与连打)

当前构建读取下表6份32×32 RGBA动作源稿，共66帧，统一朝右并按同一画布对齐。替身头像单独保存在 [04_贴图/白金之星_头像.aseprite](../04_贴图/白金之星_头像.aseprite)。

## 源稿与图集

| 文件 | 帧数／编辑帧长 | 运行用途 |
| --- | --- | --- |
| [idle_全身待机.aseprite](idle_全身待机.aseprite) | 6／100毫秒 | 图集0～5格，待机读取 |
| [advance_前进.aseprite](advance_前进.aseprite) | 6／100毫秒 | 图集19～24格，实际位移且未出拳时循环 |
| [barrage-upper-body_出拳上半身.aseprite](barrage-upper-body_出拳上半身.aseprite) | 13／40毫秒 | 与下半身首帧合成，图集6～18格；连打读取源稿第3～13帧 |
| [barrage-lower-body_出拳下半身.aseprite](barrage-lower-body_出拳下半身.aseprite) | 9／100毫秒 | 第1帧用于组合出拳，其余帧保持源稿结构 |
| [fade-in_渐入.aseprite](fade-in_渐入.aseprite) | 16／首末100毫秒，其余50毫秒 | 图集32～47格，运行时总长0.1秒 |
| [fade-out_渐隐.aseprite](fade-out_渐隐.aseprite) | 16／首末100毫秒，其余50毫秒 | 图集48～63格，完整渐隐0.8秒；死亡和载具退场沿用当时的显隐进度 |

输出 `_Mod/star-platinum.png` 为512×128，包含57个动作格，25～31格留空。编辑帧长用于素材编辑，游戏显示和命中节奏由 `StandAttackState`、`StandVisibilityState` 与 `StarPlatinumVisual` 决定。

本地目录还留有 `star-finger_伸指.aseprite`、`appear_显现.aseprite` 和 `purple-effects_独立紫色特效.aseprite` 三份未接入的备用稿，不计入上述66帧。它们未被当前导出器读取，没有导出到替身图集，也没有对应的独立技能触发路径；仅本地保留，不参与构建或发布。当前召唤使用的是 `fade-in_渐入.aseprite`。

## 运行节奏

连打循环源稿第3～13帧，运行时每帧20毫秒，第3、6、9、12帧各结算2点基础伤害。连打受每轮语音的连续有效采样区间控制，音节间的短暂静音不单独停拳，掉帧不补发跳过的多次命中。搜敌、伤害提交和同步入口见[开发指南](../../docs/development.md#替身追击伤害与载具)。

前进按角色实际横向或纵向位移判断，按键顶墙时保持待机。每次进入前进从第1帧开始，渐入、渐隐和出拳优先；本地与远端各按自身角色位置判断。

## 编辑约定

渐隐保留“上升残影、替身实体、消散粒子”分层，自下向上消散，末帧完全透明。渐入使用独立的倒序源稿，首帧透明、末帧与待机首帧一致。编辑时保持身体与半透明拳影分层、紫金配色及脚底基线，普通构建只读取保存稿。
