-- Export existing artist-editable sources; never regenerate them on build.
local root=assert(app.params['root'])
local output=assert(app.params['output'])
local source=app.fs.joinPath(root,'aseprite-source')
local plan=dofile(app.fs.joinPath(root,'tools','art_actions.lua'))
local body=Image(1024,512,ColorMode.RGB)
local punch=Image(1024,512,ColorMode.RGB)
local slots={}
local used={}
for _,item in ipairs(plan.body) do
  local sprite=assert(app.open(app.fs.joinPath(source,item.file)))
  assert(sprite.width==32 and sprite.height==32,'Expected native 32x32 cells')
  assert(#sprite.frames==#item.cells,'Frame count differs from action mapping: '..item.file)
  local full,bare
  for _,layer in ipairs(sprite.layers) do
    if layer.name=='完整身体' then full=layer end
    if layer.name=='出拳身体' then bare=layer end
  end
  assert(full and bare,'Missing full/punch body groups in '..item.file)
  for index,cell in ipairs(item.cells) do
    assert(not used[cell] and cell>=0 and cell<512,'Duplicate/out-of-bounds cell')
    used[cell]=true
    slots[#slots+1]=cell
    local point=Point((cell%32)*32,math.floor(cell/32)*32)
    full.isVisible=true
    bare.isVisible=false
    local frame=Image(32,32,ColorMode.RGB)
    frame:drawSprite(sprite,index)
    body:drawImage(frame,point)
    full.isVisible=false
    bare.isVisible=true
    frame:clear()
    frame:drawSprite(sprite,index)
    punch:drawImage(frame,point)
  end
  sprite:close()
end
assert(#slots==152,'Expected 152 supplied body cells')
table.sort(slots)
body:saveAs(app.fs.joinPath(output,'sprite-patch.png'))
punch:saveAs(app.fs.joinPath(output,'sprite-punch-patch.png'))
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
print('EXPORTED 152 body cells, twenty punch poses, four portraits and time-stop skill icon')
