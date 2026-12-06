# MichaelBro 1.0.0 安装说明

[English](README.en.md)

需要 BroMaker 2.6.2 及其依赖。退出游戏后，将压缩包中的 `UMM/` 合并到当前模组配置根目录。角色文件应位于 `UMM/BroMaker_Storage/GJKen-MichaelBro/`。原有 `GJKen-Jotabro/` 保留不动。

在 **CUSTOM BROS** 选择 **MichaelBro**，角色默认解锁。

更新旧版时，删除本角色目录中的旧 `sprite.png`、`sprite-armless.png`、`gunSprite.png`；新版使用去重的 `sprite-patch.png`、`gun-patch.png` 及对应 `*-parts.txt` 映射。

- 按住攻击：连续挥刀，基础伤害 8。
- 近战／小刀：重刺，基础伤害 16。
- 特殊攻击：消耗 1 次，进入 5 秒杀戮强化，普通刀击与重刺伤害翻倍并减轻击退。头顶红色标记表示剩余状态，强化期间再次按键不会刷新或扣次数。
- 默认特殊技能容量为 3 次，实际出生次数与补充遵守游戏模式规则。强化保留正常受伤，不提供额外生命或无敌。

当前包已通过编译打包、贴图与动作槽位检查、挥刀时序和强化状态测试；实际游戏画面、完整关卡、Boss 和双端联机仍待实测。
