-- Saved Aseprite frames -> native runtime cells. Tags are for artists only.
local function cells(first,last)
  local result={}
  for value=first,last do result[#result+1]=value end
  return result
end
return {
  body={
    {file='01_动作主稿/idle_待机.aseprite',frameCount=1,cells={0,3,24},frames={1,1,1}},
    {file='01_动作主稿/death_死亡.aseprite',cells=cells(4,5),duration=100},
    {file='03_死亡碎块/death-gibs_死亡碎块.aseprite',cells=cells(10,14),duration=100},
    {file='01_动作主稿/high-five_击掌.aseprite',cells=cells(17,22),duration=55},
    {file='02_攻击动作/special-start_强化起手与原生刀击.aseprite',cells=cells(25,31),duration=55},
    {file='01_动作主稿/run_跑步.aseprite',cells=cells(32,39),duration=66},
    {file='01_动作主稿/crouch-walk_蹲行.aseprite',cells=cells(40,47),duration=66},
    {file='01_动作主稿/roll_翻滚.aseprite',frameCount=13,
      cells={51,52,53,54,55,56,57,58,59,60,61,62,63,332,333,334,335,336,337,338,339},
      frames={1,2,3,4,5,6,7,8,9,10,11,12,13,3,4,5,6,7,8,9,10}},
    {file='01_动作主稿/jump_跳跃.aseprite',frameCount=4,cells=cells(64,75),
      frames={1,1,1,2,2,2,3,3,3,4,4,4}},
    {file='01_动作主稿/ledge-grab-and-wall-climb_抓边与爬墙.aseprite',cells=cells(76,95),duration=66},
    {file='01_动作主稿/ground-dash_地面冲刺.aseprite',cells=cells(96,103),duration=50},
    {file='01_动作主稿/hang-and-zipline_倒挂与滑索横移.aseprite',cells=cells(107,124),duration=66},
    {file='01_动作主稿/throw_投掷.aseprite',cells=cells(145,152),duration=33},
    {file='01_动作主稿/ladder-climb-and-slide_爬梯与下滑.aseprite',frameCount=9,
      cells=cells(160,170),frames={1,2,3,4,5,6,7,8,9,9,9}},
    {file='01_动作主稿/one-arm-ladder-hang_梯子单手悬挂.aseprite',frameCount=1,
      cells=cells(171,173),frames={1,1,1}},
    {file='02_攻击动作/native-moving-melee_原生移动近战.aseprite',frameCount=7,
      cells={177,178,179,180,181,182,183,296,297,298,299,300,301,302},
      frames={1,2,3,4,5,6,7,1,2,2,4,5,6,7}},
    {file='01_动作主稿/ledge-flip_翻墙翻身.aseprite',cells=cells(203,214),duration=33},
    {file='02_攻击动作/heavy-stab_站立重刺.aseprite',frameCount=6,cells=cells(288,294),
      frames={1,2,2,3,4,5,6}},
    {file='01_动作主稿/flex_秀肌肉.aseprite',frameCount=23,cells=cells(352,375),
      frames={1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,20,22,23}},
    {file='02_攻击动作/elbow-slam-and-land_肘击下砸与落地.aseprite',cells={434,435,436,437,466,467,468,469},duration=66},
    -- Supplied native compatibility poses; kept separate from confirmed active actions.
    {file='01_动作主稿/native-compatibility_原生兼容姿势.aseprite',frameCount=46,cells={
      1,2,6,7,8,9,15,128,129,130,131,132,133,134,135,
      235,236,237,238,239,240,241,242,281,282,283,284,285,286,287,
      330,331,340,341,342,376,377,378,379,402,403,404,405,406,16,23}},
  },
  gun={
    {file='02_攻击动作/slash_普通挥刀.aseprite',frameCount=6,cells=cells(0,7),
      frames={1,2,2,3,4,5,6,1}},
    {file='02_攻击动作/zipline-slash_绳索单手挥刀.aseprite',frameCount=6,cells=cells(96,103),
      frames={1,2,2,3,4,5,6,1}},
  },
  textures={
    {file='04_贴图/michaelbro_头像.aseprite',output='avatar.png',width=32,height=64,frames=4,duration=100},
    {file='04_贴图/michaelbro_杀戮强化次数图标.aseprite',output='special.png',width=16,height=16,frames=1,duration=100},
    {file='04_贴图/michaelbro_登场立绘.aseprite',output='cutscene.png',width=242,height=162,frames=1,duration=100},
    {file='04_贴图/slaughter-indicator_杀戮强化标记.aseprite',output='specialAnim.png',width=32,height=32,frames=13,duration=385},
  },
}
