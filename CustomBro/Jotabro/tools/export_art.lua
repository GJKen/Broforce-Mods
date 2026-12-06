-- Export existing artist-editable sources; never regenerate them on build.
local root=assert(app.params['root'])
local output=assert(app.params['output'])
local source=app.fs.joinPath(root,'aseprite-source')
local plan=dofile(app.fs.joinPath(root,'tools','art_actions.lua'))
local body=Image(1024,512,ColorMode.RGB)
local hidden=Image(1024,512,ColorMode.RGB)
local slotCount=0
local used={}
for _,item in ipairs(plan.body) do
  local sprite=assert(app.open(app.fs.joinPath(source,item.file)))
  assert(sprite.width==32 and sprite.height==32,'Expected native 32x32 cells')
  assert(#sprite.frames==(item.frameCount or #item.cells),'Frame count differs from action mapping: '..item.file)
  local full,maskLayer
  for _,layer in ipairs(sprite.layers) do
    if layer.name=='完整身体' then full=layer end
    if layer.name=='出拳隐藏遮罩' then maskLayer=layer end
  end
  assert(full,'Missing full body group in '..item.file)
  for index,cell in ipairs(item.cells) do
    local sourceFrame=item.frames and item.frames[index] or index
    assert(not used[cell] and cell>=0 and cell<512,'Duplicate/out-of-bounds cell')
    used[cell]=true
    slotCount=slotCount+1
    local point=Point((cell%32)*32,math.floor(cell/32)*32)
    full.isVisible=true
    if maskLayer then maskLayer.isVisible=false end
    local frame=Image(32,32,ColorMode.RGB)
    frame:drawSprite(sprite,sourceFrame)
    body:drawImage(frame,point)
    if maskLayer then
      full.isVisible=false
      maskLayer.isVisible=true
      frame:clear()
      frame:drawSprite(sprite,sourceFrame)
      hidden:drawImage(frame,point)
    end
  end
  sprite:close()
end
local carry=dofile(app.fs.joinPath(root,'tools','export_mook_pickup.lua'))
for _,action in ipairs(carry) do
 plan.body[#plan.body+1]={cells=action.cells}
 for index,cell in ipairs(action.cells) do
  assert(not used[cell] and cell>=0 and cell<512,'Duplicate/out-of-bounds carry cell')
  used[cell]=true
  local shared=action.bodyCells and action.bodyCells[index]
  local image=shared and Image(body,Rectangle(shared%32*32,math.floor(shared/32)*32,32,32)) or action.bodies[index]
  body:drawImage(image,Point(cell%32*32,math.floor(cell/32)*32))
  slotCount=slotCount+1
 end
end
assert(slotCount==231,'Expected 231 supplied body cells')
-- Punch mode shares the normal pose and hides its original upper body.
-- Keep the normal collar colors instead of storing near-identical variants.
local frames,draws,normalByPixels,actions,attached={},{},{},{},{}
for _,item in ipairs(plan.body) do
 local action={index=#actions+1,length=item.atlasSortLength or #item.cells,draws={},firstCell=item.cells[1],atlasAfter=item.atlasAfter,atlasRow=item.atlasRow}
 actions[#actions+1]=action
 if item.atlasAfter then attached[item.atlasAfter]=action end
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
  local draw=normalByPixels[normal.bytes]
  if not draw then
   draw={image=normal}
   normalByPixels[normal.bytes]=draw
   draws[#draws+1]=draw
   action.draws[#action.draws+1]=draw
  end
  frames[#frames+1]={cell,draw,-1,table.concat(mask)}
 end
end
-- Use the longest action's unique poses as the physical atlas width.
-- Shorter actions follow in order, with one empty cell between neighbors.
-- atlasSortLength keeps an appended source group at its existing sort priority.
table.sort(actions,function(a,b)
 if a.length==b.length then return a.index<b.index end
 return a.length>b.length
end)
local columns=0
for _,action in ipairs(actions) do columns=math.max(columns,#action.draws) end
local row,column=0,0
local rowEnds={}
for _,action in ipairs(actions) do
 if #action.draws>0 and not action.atlasAfter and not action.atlasRow then
  local neighbor=attached[action.firstCell]
  local width=#action.draws+(neighbor and 1+#neighbor.draws or 0)
  assert(width<=columns,'Related actions exceed atlas width')
  if column>0 then
   if column+1+width<=columns then
    column=column+1
   else
    row=row+1;column=0
   end
  end
  for _,draw in ipairs(action.draws) do
   -- Mapping IDs retain the loader's logical 32-column stride even when
   -- the PNG is narrower; its actual width determines the pixel stride.
   draw.cell=row*32+column
   column=column+1
  end
  if neighbor then
   column=column+1
   for _,draw in ipairs(neighbor.draws) do
    draw.cell=row*32+column
    column=column+1
   end
  end
  rowEnds[row+1]=column
 end
end
-- Short actions fill the requested earlier row tails, retaining a blank separator.
for _,action in ipairs(actions) do
 if #action.draws>0 and action.atlasRow then
  local target=action.atlasRow-1
  local column=assert(rowEnds[target+1],'Missing backfill row')+1
  assert(column+#action.draws<=columns,'Backfilled action exceeds atlas width')
  for _,draw in ipairs(action.draws) do
   draw.cell=target*32+column
   column=column+1
  end
  rowEnds[target+1]=column
 end
end
local atlas=Image(columns*32,(row+1)*32,ColorMode.RGB)
for _,draw in ipairs(draws) do
 atlas:drawImage(draw.image,Point(draw.cell%32*32,math.floor(draw.cell/32)*32))
end
atlas:saveAs(app.fs.joinPath(output,'sprite-patch.png'))
local parts=assert(io.open(app.fs.joinPath(output,'sprite-parts.txt'),'w'))
for _,frame in ipairs(frames) do
 frame[2]=frame[2].cell
 parts:write(table.concat(frame,','),'\n')
end
parts:close()
print('GRID '..#draws..' whole body poses in '..atlas.width..'x'..atlas.height..' body atlas')
local gunSprite=assert(app.open(app.fs.joinPath(source,plan.gun.file)))
assert(gunSprite.width==32 and gunSprite.height==32 and #gunSprite.frames==20,'Expected twenty punch poses')
local collarMasks=Image(1024,128,ColorMode.RGB)
local gunColumns=#plan.gun.cells
local gunSlots={}
local gunByPixels,gunMappings,gunDraws={},{},{}
local function mapGun(cell,image,offset,nativeCell)
 for y=0,31 do for x=0,31 do
  if app.pixelColor.rgbaA(image:getPixel(x,y))==0 then image:drawPixel(x,y,0) end
 end end
 local sourceCell=gunByPixels[image.bytes]
 if not sourceCell then
  local index=#gunDraws
  sourceCell=math.floor(index/gunColumns)*32+index%gunColumns
  gunByPixels[image.bytes]=sourceCell
  gunDraws[#gunDraws+1]={cell=sourceCell,image=image}
 end
 gunMappings[#gunMappings+1]={cell,sourceCell,offset[1],offset[2],nativeCell}
end
for index,cell in ipairs(plan.gun.cells) do
  local frame=Image(32,32,ColorMode.RGB)
  frame:drawSprite(gunSprite,index)
  mapGun(cell,frame,{0,0})
  gunSlots[#gunSlots+1]=cell
end
assert(#gunSlots==20,'Expected twenty mapped punch cells')
local zipline=assert(app.open(app.fs.joinPath(source,plan.zipline.file)))
assert(#zipline.frames==6 and zipline.width==32 and zipline.height==32)
for index,cell in ipairs(plan.zipline.cells) do
 local frame=Image(32,32,ColorMode.RGB);frame:drawSprite(zipline,index)
 mapGun(cell,frame,{0,0})
end
zipline:close()
-- Collar masks are composited onto native resting arms at runtime.
local gold=app.pixelColor.rgba(161,127,30,255)
local shade=app.pixelColor.rgba(102,89,51,255)
local function chainMask(bodyCell,armCell,armX,armY,firstY)
 -- Updated movement artwork can omit the chain; leave its overlay empty.
 for y=firstY or 18,29 do for x=armX,31 do
  local pixel=body:getPixel((bodyCell%32)*32+x,math.floor(bodyCell/32)*32+y)
  if pixel==gold or pixel==shade then
   collarMasks:drawPixel((armCell%32)*32+x-armX,math.floor(armCell/32)*32+y+armY,pixel)
  end
 end end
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
for _,action in ipairs(carry) do
 for index,image in ipairs(action.arms) do
  local cell=action.armCells and action.armCells[index] or action.armFirst+index-1
  mapGun(cell,image,action.offsets[index])
 end
end
local armMappingCount=#gunMappings
local function mapMask(cell,nativeCell)
 local image=Image(collarMasks,Rectangle(cell%32*32,math.floor(cell/32)*32,32,32))
 mapGun(cell,image,{0,0},nativeCell)
end
mapMask(21,0)
for phase=0,7 do mapMask(32+phase,32+phase) end
for phase=0,11 do
 mapMask(64+phase,0)
 mapMask(80+phase,0)
 mapMask(112+phase,0)
end
local gun=Image(gunColumns*32,math.ceil(#gunDraws/gunColumns)*32,ColorMode.RGB)
for _,draw in ipairs(gunDraws) do
 gun:drawImage(draw.image,Point(draw.cell%32*32,math.floor(draw.cell/32)*32))
end
gun:saveAs(app.fs.joinPath(output,'gun-patch.png'))
local gunParts=assert(io.open(app.fs.joinPath(output,'gun-parts.txt'),'w'))
for _,mapping in ipairs(gunMappings) do gunParts:write(table.concat(mapping,','),'\n') end
gunParts:close()
print('ARMS '..armMappingCount..' arm mappings and '..(#gunMappings-armMappingCount)..' collar masks share '..#gunDraws..' poses in '..gun.width..'x'..gun.height)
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
local standAvatarSource=assert(app.open(app.fs.joinPath(source,plan.standAvatar.file)))
assert(standAvatarSource.width==32 and standAvatarSource.height==64 and #standAvatarSource.frames==2,
 'Expected normal and attacking 32x64 stand portraits')
local standAvatar=Image(64,128,ColorMode.RGB)
for index=1,2 do
 local frame=Image(32,64,ColorMode.RGB); frame:drawSprite(standAvatarSource,index)
 standAvatar:drawImage(frame,Point((index-1)*32,0))
 for y=0,63 do for x=0,31 do
  local p=frame:getPixel(x,y)
  standAvatar:drawPixel((index-1)*32+x,y+64,app.pixelColor.rgba(
   math.floor(app.pixelColor.rgbaR(p)*0.2+0.5),math.floor(app.pixelColor.rgbaG(p)*0.2+0.5),
   math.floor(app.pixelColor.rgbaB(p)*0.2+0.5),app.pixelColor.rgbaA(p)))
 end end
end
standAvatar:saveAs(app.fs.joinPath(output,'stand-avatar.png'))
standAvatarSource:close()
local iconSource=app.fs.joinPath(source,plan.icon.file)
local iconSprite=assert(app.open(iconSource),'Missing editable time-stop icon')
assert(iconSprite.width==16 and iconSprite.height==16 and #iconSprite.frames==1,'Expected one 16x16 skill icon')
local icon=Image(16,16,ColorMode.RGB)
icon:drawSprite(iconSprite,1)
icon:saveAs(app.fs.joinPath(output,'special-time-stop.png'))
icon:saveAs(app.fs.joinPath(source,'04_贴图','special-time-stop.png'))
iconSprite:close()
local standSource=app.fs.joinPath(source,'05_替身_白金之星')
local stand=Image(512,128,ColorMode.RGB)
local idle=assert(app.open(app.fs.joinPath(standSource,'idle_全身待机.aseprite')))
assert(idle.width==32 and idle.height==32 and #idle.frames==6)
for i=1,6 do
 local frame=Image(32,32,ColorMode.RGB);frame:drawSprite(idle,i)
 stand:drawImage(frame,Point((i-1)*32,0))
end
idle:close()
local legs=assert(app.open(app.fs.joinPath(standSource,'barrage-lower-body_出拳下半身.aseprite')))
local lower=Image(32,32,ColorMode.RGB);lower:drawSprite(legs,1);legs:close()
local upper=assert(app.open(app.fs.joinPath(standSource,'barrage-upper-body_出拳上半身.aseprite')))
assert(upper.width==32 and upper.height==32 and #upper.frames==13)
for i=1,13 do
 local frame=Image(lower)
 local arms=Image(32,32,ColorMode.RGB);arms:drawSprite(upper,i)
 frame:drawImage(arms,Point(0,0))
 local cell=6+i-1
 stand:drawImage(frame,Point((cell%16)*32,math.floor(cell/16)*32))
end
upper:close()
local advance=assert(app.open(app.fs.joinPath(standSource,'advance_前进.aseprite')))
assert(advance.width==32 and advance.height==32 and #advance.frames==6,'Expected six stand advance frames')
for i=1,6 do
 local frame=Image(32,32,ColorMode.RGB);frame:drawSprite(advance,i)
 local cell=19+i-1
 stand:drawImage(frame,Point((cell%16)*32,math.floor(cell/16)*32))
end
advance:close()
for _,item in ipairs({{name='fade-in_渐入.aseprite',row=2}, {name='fade-out_渐隐.aseprite',row=3}}) do
 local transition=assert(app.open(app.fs.joinPath(standSource,item.name)))
 assert(transition.width==32 and transition.height==32 and #transition.frames==16)
 for i=1,16 do
  local frame=Image(32,32,ColorMode.RGB);frame:drawSprite(transition,i)
  stand:drawImage(frame,Point((i-1)*32,item.row*32))
 end
 transition:close()
end
stand:saveAs(app.fs.joinPath(output,'star-platinum.png'))
local intro=assert(app.open(app.fs.joinPath(source,'04_贴图','jotabro_登场立绘.aseprite')))
assert(intro.width==192 and intro.height==224 and #intro.frames==1,
 'Expected one layered 192x224 intro portrait frame')
for _,part in ipairs({{'承太郎_前景','intro-portrait.png'},{'白金之星_后景','intro-stand.png'}}) do
 for _,layer in ipairs(intro.layers) do layer.isVisible=layer.name==part[1] end
 local image=Image(intro.width,intro.height,ColorMode.RGB)
 image:drawSprite(intro,1)
 image:saveAs(app.fs.joinPath(output,part[2]))
end
intro:close()
print('EXPORTED two static intro portrait layers for menu compositing and introduction animation')
print('EXPORTED 231 body cells including pickup/carry ladder/run/dash/crouch, shared gun cells, four hero and two stand portraits, time-stop icon and 57 stand cells')
