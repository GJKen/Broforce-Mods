-- Export compact shared poses; runtime slots are retained by mapping tables.
local root=assert(app.params['root'])
local output=assert(app.params['output'])
local source=app.fs.joinPath(root,'aseprite-source')
local plan=dofile(app.fs.joinPath(root,'tools','art_actions.lua'))

local function open(item,width,height,frames)
  local sprite=assert(app.open(app.fs.joinPath(source,item.file)))
  assert(sprite.width==width and sprite.height==height,'Unexpected canvas: '..item.file)
  assert(#sprite.frames==frames,'Unexpected frame count: '..item.file)
  return sprite
end

local function exportAtlas(items,png,mapping,maxColumns,limit,expected)
  local draws,byPixels,actions,mappings,used={},{},{},{},{}
  for _,item in ipairs(items) do
    local sprite=open(item,32,32,item.frameCount or #item.cells)
    if item.layers then
      for _,layer in ipairs(sprite.layers) do
        layer.isVisible=false
        for _,name in ipairs(item.layers) do
          if layer.name==name then layer.isVisible=true end
        end
      end
    end
    for _,name in ipairs(item.hideLayers or {}) do
      for _,layer in ipairs(sprite.layers) do
        if layer.name==name then layer.isVisible=false end
      end
    end
    local action={index=#actions+1,draws={}}
    actions[#actions+1]=action
    for index,cell in ipairs(item.cells) do
      assert(not used[cell] and cell>=0 and cell<limit,'Duplicate/out-of-bounds slot')
      used[cell]=true
      local frame=Image(32,32,ColorMode.RGB)
      frame:drawSprite(sprite,item.frames and item.frames[index] or index)
      if item.offset then
        local shifted=Image(32,32,ColorMode.RGB)
        shifted:drawImage(frame,Point(item.offset[1],item.offset[2]))
        frame=shifted
      end
      for y=0,31 do for x=0,31 do
        if app.pixelColor.rgbaA(frame:getPixel(x,y))==0 then frame:drawPixel(x,y,0) end
      end end
      local draw=byPixels[frame.bytes]
      if not draw then
        draw={image=frame}
        byPixels[frame.bytes]=draw
        draws[#draws+1]=draw
        action.draws[#action.draws+1]=draw
      end
      mappings[#mappings+1]={cell,draw}
    end
    sprite:close()
  end
  assert(#mappings==expected,'Unexpected runtime mapping count')
  -- Keep action groups together, longest first; fill earlier row tails.
  table.sort(actions,function(a,b)
    if #a.draws==#b.draws then return a.index<b.index end
    return #a.draws>#b.draws
  end)
  local columns=0
  for _,action in ipairs(actions) do columns=math.max(columns,#action.draws) end
  columns=math.min(columns,maxColumns)
  local rowEnds={}
  for _,action in ipairs(actions) do
    local first=1
    while first<=#action.draws do
      local length=math.min(columns,#action.draws-first+1)
      local row=#rowEnds+1
      for candidate,last in ipairs(rowEnds) do
        if last+1+length<=columns then row=candidate;break end
      end
      local last=rowEnds[row] or 0
      local column=last>0 and last+1 or 0
      for index=first,first+length-1 do
        local draw=action.draws[index]
        -- Shared IDs retain the native logical 32-column stride.
        draw.cell=(row-1)*32+column
        column=column+1
      end
      rowEnds[row]=column
      first=first+length
    end
  end
  local atlas=Image(columns*32,#rowEnds*32,ColorMode.RGB)
  for _,draw in ipairs(draws) do
    atlas:drawImage(draw.image,Point(draw.cell%32*32,math.floor(draw.cell/32)*32))
  end
  atlas:saveAs(app.fs.joinPath(output,png))
  local parts=assert(io.open(app.fs.joinPath(output,mapping),'w'))
  for _,entry in ipairs(mappings) do parts:write(entry[1],',',entry[2].cell,'\n') end
  parts:close()
  print(png..': '..#mappings..' runtime slots share '..#draws..' poses in '..atlas.width..'x'..atlas.height)
end

exportAtlas(plan.body,'sprite-patch.png','sprite-parts.txt',24,512,251)
exportAtlas(plan.gun,'gun-patch.png','gun-parts.txt',16,128,77)

for _,item in ipairs(plan.textures) do
  local sprite=open(item,item.width,item.height,item.frames)
  local sheet=Image(item.width*item.frames,item.height,ColorMode.RGB)
  for index=1,item.frames do
    local frame=Image(item.width,item.height,ColorMode.RGB)
    frame:drawSprite(sprite,index)
    sheet:drawImage(frame,Point((index-1)*item.width,0))
  end
  sheet:saveAs(app.fs.joinPath(output,item.output))
  sprite:close()
end
print('Exported shared body/knife mappings and five UI/effect textures.')
