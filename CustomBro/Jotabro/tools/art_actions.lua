-- Source frame order -> runtime atlas cells. User-facing tags are independent.
local function cells(first,last)
  local result={}
  for value=first,last do result[#result+1]=value end
  return result
end
local zipline='02_攻击动作/zipline-right-punch-full_绳索右手攻击.aseprite'
return {
  body={
    {file='01_动作主稿/idle_待机.aseprite',cells={0},atlasRow=5,tags={{'待机',1,1}}},
    {file='01_动作主稿/death_死亡.aseprite',cells=cells(4,5),atlasRow=4,tags={
      {'空中死亡',1,1},{'倒地死亡',2,2}}},
    {file='03_死亡碎块/death-gibs_死亡碎块.aseprite',cells=cells(10,10),atlasRow=5,tags={
      {'死亡碎块_槽位10',1,1}}},
    {file='01_动作主稿/ledge-grab-and-wall-climb_抓边与爬墙.aseprite',frameCount=21,frames={21},atlasAfter=76,cells={15},tags={
      {'被吊起_定格',21,21}}},
    {file='01_动作主稿/special-start-and-high-five_技能起手与击掌.aseprite',cells=cells(17,22),tags={
      {'击掌_完整6帧',1,6},{'击掌抬手与收势_后5帧',2,6}}},
    {file='02_攻击动作/standing-melee_站立近战.aseprite',cells=cells(25,31),tags={
      {'站立近战_完整7帧',1,7}}},
    {file='01_动作主稿/run_跑步.aseprite',cells=cells(32,39),tags={{'跑步循环',1,8}}},
    {file='01_动作主稿/crouch-walk_蹲行.aseprite',cells=cells(40,47),tags={{'蹲行循环',1,8}}},
    {file='01_动作主稿/roll_翻滚.aseprite',cells=cells(51,63),tags={
      {'翻滚_完整13帧',1,13},{'下蹲与收身',1,3},{'抱团翻滚',4,9},{'起身收势',10,13}}},
    {file='01_动作主稿/jump_跳跃.aseprite',cells=cells(64,75),tags={
      {'前进跳跃_上升',1,3},{'前进跳跃_下落',4,6},
      {'原地跳跃_上升',7,9},{'原地跳跃_下落',10,12}}},
    {file='01_动作主稿/ledge-grab-and-wall-climb_抓边与爬墙.aseprite',frameCount=21,cells=cells(76,95),tags={
      {'抓边攀上_完整14格',1,14},{'爬墙_单手前段',1,5},
      {'爬墙_单手上移',5,10},{'爬墙_换手前段',11,15},{'爬墙_换手上移',15,20}}},
    {file='01_动作主稿/ground-dash_地面冲刺.aseprite',cells=cells(96,103),tags={{'地面冲刺循环',1,8}}},
    {file='01_动作主稿/hang-and-zipline_倒挂与滑索横移.aseprite',frameCount=18,cells=cells(107,118),tags={
      {'倒挂与滑索横移_完整12帧',1,12}}},
    {file=zipline,frameCount=7,bodyGroup='完整动作_身体与双臂',atlasRow=3,
      frames={1,1,1,1,1,1,2,3,4,5,6,7},cells={119,120,121,122,123,124,256,257,258,259,260,261}},
    {file='01_动作主稿/throw_投掷.aseprite',cells=cells(145,152),tags={
      {'投掷物件或敌人_完整8帧',1,8},{'时停起手_完整8帧',1,8},
      {'蓄力抬手',1,4},{'抛出与收势',5,8}}},
    {file='01_动作主稿/ladder-climb-and-slide_爬梯与下滑.aseprite',cells=cells(160,170),atlasSortLength=8,tags={
      {'爬梯循环',1,8},{'梯子下滑循环',9,11}}},
    {file='01_动作主稿/one-arm-ladder-hang_梯子单手悬挂.aseprite',cells=cells(171,173),atlasRow=4,tags={{'梯子单手悬挂循环',1,3}}},
    {file='02_攻击动作/moving-melee_跳跃与移动近战.aseprite',cells=cells(177,183),tags={
      {'跳跃与移动近战_完整7帧',1,7},{'起手',1,3},{'命中与收势',4,7}}},
    {file='01_动作主稿/ledge-flip_翻墙翻身.aseprite',cells=cells(203,214),tags={
      {'翻墙翻身_完整12帧',1,12},{'收腿起翻',1,4},{'倒立翻身',5,9},{'落地收势',10,12}}},
    {file='01_动作主稿/parasitic-death_异形寄生死亡.aseprite',cells=cells(248,255),tags={
      {'异形寄生死亡_完整8帧',1,8},{'倒地与初期鼓起',1,3},{'腹部持续鼓起',4,8}}},
    {file='02_攻击动作/elbow-slam-and-land_肘击下砸与落地.aseprite',cells={434,435,436,437,466,467,468,469},tags={
      {'肘击下砸_蓄势到下落',1,4},{'肘击落地_压低与收势',5,8}}},
    {file='01_动作主稿/flex_秀肌肉.aseprite',cells=cells(352,375),tags={
      {'秀肌肉_完整24帧',1,24},{'抬臂与正面展示',1,8},{'转身展示',9,14},{'回正与收势',15,24}}},
    -- Compatibility slots share existing key poses; they own no separate artwork.
    {file='01_动作主稿/jump_跳跃.aseprite',frameCount=12,frames={1,4},cells={1,2}},
    {file='01_动作主稿/crouch-walk_蹲行.aseprite',frameCount=8,frames={8,8,3,3},cells=cells(6,9)},
    -- Append knife poses without moving the existing atlas groups or B21.
    {file='02_攻击动作/rope-melee_绳索近战.aseprite',cells=cells(262,268),atlasSortLength=0,tags={
      {'绳索近战_固定身体',1,7}}},
  },
  carry={
    {file='01_动作主稿/carry-mook-ladder_搬运小兵爬梯.aseprite',cells=cells(472,479),
      armCells={76,77,78,79,92,93,94,95},bodyGroup='完整身体',width=32,height=32,cropY=0},
    {file='01_动作主稿/mook-pickup_搬运小兵起手预览.aseprite',cells=cells(480,486),armFirst=96,bodyCells={0,152},
      bodyGroup='承太郎_动作过程',width=64,height=48,cropY=16,pickup=true},
    {file='01_动作主稿/carry-mook-dash_搬运小兵地面冲刺.aseprite',cells=cells(488,495),armFirst=104,bodyCells=cells(96,103),
      bodyGroup='完整身体',width=32,height=32,cropY=0},
    {file='01_动作主稿/carry-mook-crouch-walk_搬运小兵蹲行.aseprite',cells=cells(496,503),armFirst=22,bodyCells=cells(40,47),
      bodyGroup='完整身体',width=32,height=32,cropY=0},
    {file='01_动作主稿/carry-mook-run_搬运小兵跑步.aseprite',cells=cells(504,511),armFirst=56,
      bodyGroup='承太郎_托举跑步',width=32,height=32,cropY=0},
  },
  gun={file='02_攻击动作/punch_普通出拳.aseprite',cells=cells(1,20),tags={
    {'站立出拳_第一拳',1,5},{'站立出拳_第二拳',6,10},
    {'蹲姿出拳_第一拳',11,15},{'蹲姿出拳_第二拳',16,20}}},
  avatar={file='04_贴图/jotabro_头像.aseprite',tags={
    {'普通',1,1},{'微笑',2,2},{'喊叫',3,3},{'死亡',4,4}}},
  standAvatar={file='04_贴图/白金之星_头像.aseprite',tags={{'正常',1,1},{'攻击',2,2}}},
  icon={file='04_贴图/jotabro_时停次数图标.aseprite',tags={{'时停次数图标',1,1}}},
}
