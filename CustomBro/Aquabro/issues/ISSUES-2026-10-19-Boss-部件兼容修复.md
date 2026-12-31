# Boss 部件兼容修复

日期：2026-10-19。状态：受控实机通过，完整战斗待验。

[问题索引](README.md) · [验证指南](../docs/validation.md)

## 问题现象

非 Unit 的 BossPiece、BossBlockPiece 和 BossBlockWeapon 未统一进入技能与水花接触路径。

## 原因与修改

加入真实碰撞体与代理解析，按 connectedPieces 传播范围共用预算，独立弱点分别结算。四技能、普攻直击与范围共用命中记录，保留免疫、装甲、关闭碰撞及原生网络 Damage。后续统一入口见 CollisionDamageTarget。

## 验证与边界

技能、水爆和蓄力离线回归通过，含多帧率总预算。临时原生 BossPiece 实际扣血：狂潮26、猎杀28、漩涡脉冲3／收尾9、涌泉4，无敌组件不扣血。实际坦克完整战斗、阶段转换及联机未验收。
