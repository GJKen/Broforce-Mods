-- Source frame order -> runtime atlas cells. User-facing tags are independent.
local function cells(first,last)
  local result={}
  for value=first,last do result[#result+1]=value end
  return result
end
return {
  body={
    {file='01_动作主稿/jotaro_待机与兼容跳跃.aseprite',cells=cells(0,2),tags={
      {'待机',1,1},{'旧版跳跃_上升',2,2},{'旧版跳跃_下落',3,3}}},
    {file='01_动作主稿/jotaro_死亡.aseprite',cells=cells(4,5),tags={
      {'空中死亡',1,1},{'倒地死亡',2,2}}},
    {file='01_动作主稿/jotaro_蹲姿与蹲跳.aseprite',cells=cells(6,9),tags={
      {'旧版蹲行循环',1,4},{'蹲姿待机',1,1},{'蹲跳_上升',3,3},{'蹲跳_下落',4,4}}},
    {file='04_死亡碎块/jotaro_死亡碎块.aseprite',cells=cells(10,10),tags={
      {'死亡碎块_槽位10',1,1}}},
    {file='01_动作主稿/jotaro_被吊起.aseprite',cells={15},tags={
      {'被吊起_定格',1,1}}},
    {file='01_动作主稿/jotaro_技能起手与击掌.aseprite',cells=cells(16,20),tags={
      {'击掌_旧版完整5帧',1,5},{'击掌抬手_后4帧',2,5}}},
    {file='01_动作主稿/jotaro_站立近战.aseprite',cells=cells(25,31),tags={
      {'站立近战_完整7帧',1,7}}},
    {file='01_动作主稿/jotaro_跑步.aseprite',cells=cells(32,39),tags={{'跑步循环',1,8}}},
    {file='01_动作主稿/jotaro_蹲行.aseprite',cells=cells(40,47),tags={{'蹲行循环',1,8}}},
    {file='01_动作主稿/jotaro_翻滚.aseprite',cells=cells(51,63),tags={
      {'翻滚_完整13帧',1,13},{'下蹲与收身',1,3},{'抱团翻滚',4,9},{'起身收势',10,13}}},
    {file='01_动作主稿/jotaro_跳跃.aseprite',cells=cells(64,75),tags={
      {'前进跳跃_上升',1,3},{'前进跳跃_下落',4,6},
      {'原地跳跃_上升',7,9},{'原地跳跃_下落',10,12}}},
    {file='01_动作主稿/jotaro_抓边与爬墙.aseprite',cells=cells(76,95),tags={
      {'抓边攀上_完整14格',1,14},{'爬墙_单手前段',1,5},
      {'爬墙_单手上移',5,10},{'爬墙_换手前段',11,15},{'爬墙_换手上移',15,20}}},
    {file='01_动作主稿/jotaro_地面冲刺.aseprite',cells=cells(96,103),tags={{'地面冲刺循环',1,8}}},
    {file='01_动作主稿/jotaro_倒挂与滑索横移.aseprite',cells=cells(107,124),tags={
      {'倒挂与滑索横移_完整12帧',1,12},{'静止悬挂与滑行_过渡6帧',13,18}}},
    {file='01_动作主稿/jotaro_投掷.aseprite',cells=cells(145,152),tags={
      {'投掷物件或敌人_完整8帧',1,8},{'时停起手_完整8帧',1,8},
      {'蓄力抬手',1,4},{'抛出与收势',5,8}}},
    {file='01_动作主稿/jotaro_爬梯.aseprite',cells=cells(160,167),tags={{'爬梯循环',1,8}}},
    {file='01_动作主稿/jotaro_梯子下滑.aseprite',cells=cells(168,170),tags={{'梯子下滑循环',1,3}}},
    {file='01_动作主稿/jotaro_梯子单手悬挂.aseprite',cells=cells(171,173),tags={{'梯子单手悬挂循环',1,3}}},
    {file='01_动作主稿/jotaro_备用姿态_槽位174.aseprite',cells={174},tags={
      {'备用姿态_槽位174_当前用途未确认',1,1}}},
    {file='01_动作主稿/jotaro_跳跃与移动近战.aseprite',cells=cells(177,183),tags={
      {'跳跃与移动近战_完整7帧',1,7},{'起手',1,3},{'命中与收势',4,7}}},
    {file='01_动作主稿/jotaro_翻墙翻身.aseprite',cells=cells(203,214),tags={
      {'翻墙翻身_完整12帧',1,12},{'收腿起翻',1,4},{'倒立翻身',5,9},{'落地收势',10,12}}},
    {file='01_动作主稿/jotaro_异形寄生死亡.aseprite',cells=cells(248,255),tags={
      {'异形寄生死亡_完整8帧',1,8},{'倒地与初期鼓起',1,3},{'腹部持续鼓起',4,8}}},
    {file='01_动作主稿/jotaro_秀肌肉.aseprite',cells=cells(352,375),tags={
      {'秀肌肉_完整24帧',1,24},{'抬臂与正面展示',1,8},{'转身展示',9,14},{'回正与收势',15,24}}},
  },
  gun={file='02_攻击动作/jotaro_普通出拳.aseprite',cells=cells(1,20),tags={
    {'站立出拳_第一拳',1,5},{'站立出拳_第二拳',6,10},
    {'蹲姿出拳_第一拳',11,15},{'蹲姿出拳_第二拳',16,20}}},
  avatar={file='05_贴图/jotaro_头像.aseprite',tags={
    {'普通',1,1},{'微笑',2,2},{'喊叫',3,3},{'死亡',4,4}}},
  icon={file='05_贴图/jotaro_时停次数图标.aseprite',tags={{'时停次数图标',1,1}}},
  -- Historical one-time tools only; drafts are absent from the build inputs.
  draft={file='../archive/aseprite-source_图层整理前/03_动作草稿/jotaro_翻滚_13帧草稿.aseprite',tags={
    {'翻滚_完整13帧草稿',1,13},{'下蹲与收身',1,3},
    {'抱团翻滚',4,9},{'起身收势',10,13}}},
  crouchDraft={file='../archive/aseprite-source_图层整理前/03_动作草稿/jotaro_蹲行_8帧草稿.aseprite',tags={
    {'蹲行循环',1,8},{'蹲行_前半周期',1,4},
    {'蹲行_后半周期',5,8}}},
}
