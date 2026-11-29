-- Export existing artist-editable sources; never regenerate them on build.
local root=assert(app.params['root'])
local output=assert(app.params['output'])
local source=app.fs.joinPath(root,'aseprite-source')
local plan=dofile(app.fs.joinPath(root,'tools','art_actions.lua'))
local body=Image(1024,512,ColorMode.RGB)
local hidden=Image(1024,512,ColorMode.RGB)
local slots={}
local used={}
for _,item in ipairs(plan.body) do
  local sprite=assert(app.open(app.fs.joinPath(source,item.file)))
  assert(sprite.width==32 and sprite.height==32,'Expected native 32x32 cells')
  assert(#sprite.frames==#item.cells,'Frame count differs from action mapping: '..item.file)
  local full,maskLayer
  for _,layer in ipairs(sprite.layers) do
    if layer.name=='完整身体' then full=layer end
    if layer.name=='出拳隐藏遮罩' then maskLayer=layer end
  end
  assert(full,'Missing full body group in '..item.file)
  for index,cell in ipairs(item.cells) do
    assert(not used[cell] and cell>=0 and cell<512,'Duplicate/out-of-bounds cell')
    used[cell]=true
    slots[#slots+1]=cell
    local point=Point((cell%32)*32,math.floor(cell/32)*32)
    full.isVisible=true
    if maskLayer then maskLayer.isVisible=false end
    local frame=Image(32,32,ColorMode.RGB)
    frame:drawSprite(sprite,index)
    body:drawImage(frame,point)
    if maskLayer then
      full.isVisible=false
      maskLayer.isVisible=true
      frame:clear()
      frame:drawSprite(sprite,index)
      hidden:drawImage(frame,point)
    end
  end
  sprite:close()
end
assert(#slots==184,'Expected 184 supplied body cells')
table.sort(slots)
-- Punch mode shares the normal pose and hides its original upper body.
-- Keep the normal collar colors instead of storing near-identical variants.
local frames,draws,normalByPixels={},{},{}
local actionRows,rowCount={},0
for _,cell in ipairs(slots) do
 local row=math.floor(cell/32)
 if actionRows[row]==nil then actionRows[row]=rowCount;rowCount=rowCount+1 end
end
for _,item in ipairs(plan.body) do
 for _,cell in ipairs(item.cells) do
  local normal=Image(32,32,ColorMode.RGB)
  local ox,oy=(cell%32)*32,math.floor(cell/32)*32
  local mask,maskByte={},0
  for index=0,1023 do
   local x,y=index%32,math.floor(index/32)
   local a=body:getPixel(ox+x,oy+y)
   -- Invisible RGB does not belong to the artwork or the sharing key.
   if app.pixelColor.rgbaA(a)==0 then a=0 end
   normal:drawPixel(x,y,a)
   if app.pixelColor.rgbaA(hidden:getPixel(ox+x,oy+y))>0 then maskByte=maskByte+2^(index%8) end
   if index%8==7 then mask[#mask+1]=string.format('%02x',maskByte);maskByte=0 end
  end
  local normalCell=normalByPixels[normal.bytes]
  if not normalCell then
   normalCell=actionRows[math.floor(cell/32)]*32+cell%32
   normalByPixels[normal.bytes]=normalCell
   draws[#draws+1]={cell=normalCell,image=normal}
  end
  frames[#frames+1]={cell,normalCell,-1,table.concat(mask)}
 end
end
local atlas=Image(1024,rowCount*32,ColorMode.RGB)
for _,draw in ipairs(draws) do
 atlas:drawImage(draw.image,Point(draw.cell%32*32,math.floor(draw.cell/32)*32))
end
atlas:saveAs(app.fs.joinPath(output,'sprite-patch.png'))
local parts=assert(io.open(app.fs.joinPath(output,'sprite-parts.txt'),'w'))
for _,frame in ipairs(frames) do
 parts:write(table.concat(frame,','),'\n')
end
parts:close()
print('GRID '..#draws..' whole body poses in '..atlas.width..'x'..atlas.height..' body atlas')
local file=assert(io.open(app.fs.joinPath(output,'sprite-slots.txt'),'w'))
file:write(table.concat(slots,','),'\n')
file:close()
local gunSprite=assert(app.open(app.fs.joinPath(source,plan.gun.file)))
assert(gunSprite.width==32 and gunSprite.height==32 and #gunSprite.frames==20,'Expected twenty punch poses')
local gun=Image(1024,128,ColorMode.RGB)
local gunSlots={}
for index,cell in ipairs(plan.gun.cells) do
  local frame=Image(32,32,ColorMode.RGB)
  frame:drawSprite(gunSprite,index)
  gun:drawImage(frame,Point(cell*32,0))
  gunSlots[#gunSlots+1]=cell
end
assert(#gunSlots==20,'Expected twenty mapped punch cells')
-- Collar masks are composited onto native resting arms at runtime.
local gold=app.pixelColor.rgba(161,127,30,255)
local shade=app.pixelColor.rgba(102,89,51,255)
local function chainMask(bodyCell,armCell,armX,armY,firstY)
 local count=0
 for y=firstY or 18,29 do for x=armX,31 do
  local pixel=body:getPixel((bodyCell%32)*32+x,math.floor(bodyCell/32)*32+y)
  if pixel==gold or pixel==shade then
   gun:drawPixel((armCell%32)*32+x-armX,math.floor(armCell/32)*32+y+armY,pixel)
   count=count+1
  end
 end end
 assert(count>0,'Missing collar chain in body cell '..bodyCell)
end
chainMask(0,21,4,0,17)
for phase=0,7 do chainMask(32+phase,32+phase,4,0) end
-- Dash bodies and arms both shift one pixel right, sharing the run masks.
for phase=0,7 do chainMask(96+phase,32+phase,5,0) end
for phase=0,11 do
 chainMask(64+phase,64+phase,4,0)
 chainMask(64+phase,80+phase,4,1)
 chainMask(64+phase,112+phase,4,2)
end
gun:saveAs(app.fs.joinPath(output,'gun-patch.png'))
gunSprite:close()
local sprite=assert(app.open(app.fs.joinPath(source,plan.avatar.file)))
assert(sprite.width==32 and sprite.height==64 and #sprite.frames==4,'Expected four 32x64 portraits')
local avatar=Image(128,64,ColorMode.RGB)
for index=1,4 do
  local frame=Image(32,64,ColorMode.RGB)
  frame:drawSprite(sprite,index)
  avatar:drawImage(frame,Point((index-1)*32,0))
end
avatar:saveAs(app.fs.joinPath(output,'avatar.png'))
sprite:close()
local iconSource=app.fs.joinPath(source,plan.icon.file)
local iconSprite=assert(app.open(iconSource),'Missing editable time-stop icon')
assert(iconSprite.width==16 and iconSprite.height==16 and #iconSprite.frames==1,'Expected one 16x16 skill icon')
local icon=Image(16,16,ColorMode.RGB)
icon:drawSprite(iconSprite,1)
icon:saveAs(app.fs.joinPath(output,'special-time-stop.png'))
icon:saveAs(app.fs.joinPath(source,'05_贴图','special-time-stop.png'))
iconSprite:close()
local standSource=app.fs.joinPath(source,'06_替身_白金之星')
local stand=Image(512,128,ColorMode.RGB)
local idle=assert(app.open(app.fs.joinPath(standSource,'白金之星_全身待机.aseprite')))
assert(idle.width==32 and idle.height==32 and #idle.frames==6)
for i=1,6 do
 local frame=Image(32,32,ColorMode.RGB);frame:drawSprite(idle,i)
 stand:drawImage(frame,Point((i-1)*32,0))
end
idle:close()
local legs=assert(app.open(app.fs.joinPath(standSource,'白金之星_出拳下半身.aseprite')))
local lower=Image(32,32,ColorMode.RGB);lower:drawSprite(legs,1);legs:close()
local upper=assert(app.open(app.fs.joinPath(standSource,'白金之星_出拳上半身.aseprite')))
assert(upper.width==32 and upper.height==32 and #upper.frames==13)
for i=1,13 do
 local frame=Image(lower)
 local arms=Image(32,32,ColorMode.RGB);arms:drawSprite(upper,i)
 frame:drawImage(arms,Point(0,0))
 local cell=6+i-1
 stand:drawImage(frame,Point((cell%16)*32,math.floor(cell/16)*32))
end
upper:close()
for _,item in ipairs({{name='白金之星_渐入.aseprite',row=2}, {name='白金之星_渐隐.aseprite',row=3}}) do
 local transition=assert(app.open(app.fs.joinPath(standSource,item.name)))
 assert(transition.width==32 and transition.height==32 and #transition.frames==16)
 for i=1,16 do
  local frame=Image(32,32,ColorMode.RGB);frame:drawSprite(transition,i)
  stand:drawImage(frame,Point((i-1)*32,item.row*32))
 end
 transition:close()
end
stand:saveAs(app.fs.joinPath(output,'star-platinum.png'))
print('EXPORTED 184 body cells, twenty punch poses, four portraits, time-stop icon and 51 stand cells')
