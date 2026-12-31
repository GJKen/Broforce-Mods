# Aquabro 自动精简指南

[English](auto-optimize.en.md)

[角色玩法](../README.md) · [机制与开发](development.md) · [验证指南](validation.md) · [材料索引](MATERIALS.md)

自动任务用于保持机制并减小最终Aquabro.dll实际字节数。用户可直接用自然语言要求维护代理检查、开始、继续或停止；实时状态以控制器状态及进程为准，静态指南与历史数字不代表任务正在运行。

## 目标与验收

每轮使用相同正式编译器／参数，最终DLL至少减少512字节。相同体积、变大、只减源码行数或计算次数不保留。不能外移内嵌数据、增加依赖、降低像素精度或删除功能，也不改变伤害、时序、所有权、输入或生命周期。

旧／新真实游戏进程导出的五类完整蒙版必须尺寸、帧数及全部字节一致；受影响机制前后对照、离线回归和实际部署检查按单轮约束执行。缺少可靠验收手段的候选不修改，不能以指纹采样代替完整字节。

## 操作入口

先读[自动任务接手说明](../tools/auto-optimize/HANDOFF.md)，确认已有进程、状态与会话。桌面启动／状态／停止入口和Start.ps1负责管理，运行时不得启动第二个控制器或同时手改Aquabro。

```powershell
./CustomBro/Aquabro/tools/auto-optimize/Start.ps1 -Action start
./CustomBro/Aquabro/tools/auto-optimize/Start.ps1 -Action status
./CustomBro/Aquabro/tools/auto-optimize/Start.ps1 -Action stop
```

命令从仓库根执行。控制器使用其Codeg CLI为每轮与重试显式请求effort max；运行参数和会话身份依接手说明核对。仓库通用会话接续要求优先，完整中文任务通过工作区UTF-8交接文件传递，不把旧版正文经stdin的示例作为新会话操作规范。

## 每轮执行与验收

1. 按实际字节备份当前工作区及部署，未提交修改同样属于基线。
2. 修改前记录真实加载模块、完整蒙版及受影响机制；选择一项有可测字节收益的候选。
3. 修改后跑必要离线回归，终止游戏并确认退出后构建部署；至少等待4秒再重启。
4. 新进程确认加载新模块，复测相同机制和边界，独立核对正式参数体积与完整蒙版。
5. 仅在达标后保留方案，将报告写入materials/optimization/，更新已有索引；不向docs/新增轮次报告。
6. 清理临时对象、探针、补丁及设置并关闭游戏。任务按控制器规则继续，连续两轮无合格候选可正常结束。

## 失败与恢复

每个候选最多尝试三种合理方案；失败先确认执行代理退出，再恢复本轮源码及部署，已验收轮次保留。不能用旧快照覆盖故障之后用户的新修改，也不能在代理仍写入时直接删锁或回退。

基础设施持续失败时保留已验收成果并说明具体阻碍，不能制造通过。不得放宽测试、绕过机制限制或反复执行已验收优化。

## 记录与维护边界

| 材料 | 位置 |
| --- | --- |
| 控制器与单轮约束 | tools/auto-optimize/controller.py、round.md、round.schema.json |
| 实时状态与历史 | archive/auto-optimize/status.json、history.json |
| 控制器自身快照／证据 | 原有archive/auto-optimize/运行目录，不在本次移动 |
| 人工可读历史报告 | materials/optimization/，由[MATERIALS.md](MATERIALS.md)索引 |
| 已验收体积节点 | [历史汇总](../materials/optimization/自动精简历史.md)，不得重复计入新收益 |

自动任务不提交或推送Git，不修改其它插件。本指南只维护操作与边界；控制器实现和受保护采样工具未因文档整理改写。
