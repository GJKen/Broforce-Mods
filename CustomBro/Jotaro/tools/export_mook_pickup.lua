-- Read saved carry artwork; the main exporter packs both planes in shared atlases.
local root=assert(app.params['root'])
local output=assert(app.params['output'])
local plan=dofile(app.fs.joinPath(root,'tools','art_actions.lua'))
local result={}
for _,item in ipairs(plan.carry) do
 local sprite=assert(app.open(app.fs.joinPath(root,'aseprite-source',item.file)))
 assert(sprite.width==item.width and sprite.height==item.height and #sprite.frames==#item.cells,
  'Carry source dimensions/frame count differ: '..item.file)
 local body,arms
 for _,layer in ipairs(sprite.layers) do
  if layer.name==item.bodyGroup then body=layer end
  if layer.name=='承太郎_前景手臂' then arms=layer end
  layer.isVisible=false
 end
 assert(body and arms,'Missing carry body/foreground arms')
 local action={cells=item.cells,armFirst=item.armFirst,armCells=item.armCells,bodyCells=item.bodyCells,bodies={},arms={},offsets={}}
 local timing=item.pickup and assert(io.open(app.fs.joinPath(output,'mook-pickup.txt'),'w'))
 for frame=1,#item.cells do
  body.isVisible=true;arms.isVisible=false
  local back=Image(sprite.width,sprite.height,ColorMode.RGB);back:drawSprite(sprite,frame)
  body.isVisible=false;arms.isVisible=true
  local front=Image(sprite.width,sprite.height,ColorMode.RGB);front:drawSprite(sprite,frame)
  local expected=Image(back);expected:drawImage(front)
  if item.pickup and frame==4 then
   for y=0,sprite.height-1 do for x=20,sprite.width-1 do
    local pixel=front:getPixel(x,y)
    if app.pixelColor.rgbaA(pixel)>0 then back:drawPixel(x,y,pixel);front:drawPixel(x,y,0) end
   end end
  end
  local actual=Image(back);actual:drawImage(front)
  for y=0,sprite.height-1 do for x=0,sprite.width-1 do
   local a,b=actual:getPixel(x,y),expected:getPixel(x,y)
   assert(a==b or (app.pixelColor.rgbaA(a)==0 and app.pixelColor.rgbaA(b)==0),
    'Carry split changed artist pixels in frame '..frame)
   if x>=32 or y<item.cropY or y>=item.cropY+32 then
    assert(app.pixelColor.rgbaA(back:getPixel(x,y))==0 and app.pixelColor.rgbaA(front:getPixel(x,y))==0,
     'Carry artwork exceeds native 32x32 bounds')
   end
  end end
  action.bodies[frame]=Image(back,Rectangle(0,item.cropY,32,32))
  action.arms[frame]=Image(front,Rectangle(0,item.cropY,32,32))
  local dx,dy=0,0
  if not item.pickup then
   local cel=assert(arms.layers[1]:cel(frame))
   dx,dy=cel.data:match('^(-?%d+),(-?%d+)$')
   assert(dx and dy,'Missing carry enemy offset in source frame '..frame)
  end
  action.offsets[frame]={tonumber(dx),tonumber(dy)}
  if timing then timing:write(string.format('%.3f\n',sprite.frames[frame].duration)) end
 end
 if timing then timing:close() end
 sprite:close()
 result[#result+1]=action
end
return result
