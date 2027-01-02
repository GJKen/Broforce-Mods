-- Saved 32 px poses retain their source order when split into body and weapon layers.
local join = app.fs.joinPath
local root = app.params.root
local source, output = join(root, 'aseprite-source'), join(root, '_Mod')
local poses, files = {}, {}
local layered = { idle=true,run=true,crouch=true,['crouch-walk']=true,jump=true,['ground-dash']=true,
  ['dual-pistol-fire']=true,['run-fire']=true,['crouch-fire']=true,['jump-fire']=true }
local function scan(dir)
  for _,name in ipairs(app.fs.listFiles(dir)) do
    local path = join(dir,name)
    if app.fs.isDirectory(path) then
      if name:lower() ~= 'archive' then scan(path) end
    elseif app.fs.fileExtension(path) == 'aseprite' then
      local id = name:match('^([^_]+)_')
      if id then files[id] = path end
    end
  end
end
scan(source)
local function collectLayers(layers,result,isArm)
  for _,layer in ipairs(layers) do
    if layer.isVisible then
      local name = layer.name
      local arm = isArm or name:find('手') or name:find('臂') or name:find('枪') or name:find('武器') or name:find('火光')
      if layer.isGroup then collectLayers(layer.layers,result,arm)
      else result[#result+1] = {layer=layer,arm=not not arm} end
    end
  end
end
local function render(spr,frame)
  local image = Image(32,32,ColorMode.RGB)
  image:drawSprite(spr,frame)
  for y=0,31 do for x=0,31 do
    if app.pixelColor.rgbaA(image:getPixel(x,y))==0 then image:drawPixel(x,y,0) end
  end end
  return image
end
local layeredFrames,sameColorPixels,occludedPixels = 0,0,0
local function load(id,count)
  local spr = assert(app.open(assert(files[id],id)),id)
  assert(spr.width == 32 and spr.height == 32 and #spr.frames == count,id..' source layout changed')
  if id == 'idle' then
    for _,layer in ipairs(spr.layers) do
      if layer.name == '右手的枪-正面' then layer.isVisible = true end
    end
  end
  local images = {}
  for i=1,count do
    local image = render(spr,i)
    assert(not image:isEmpty(),id..' empty frame '..i)
    images[i] = {full=image,body=image,group=id}
  end
  if layered[id] then
    local layers = {}
    collectLayers(spr.layers,layers,false)
    for _,entry in ipairs(layers) do entry.layer.isVisible = not entry.arm end
    for i=1,count do images[i].body = render(spr,i) end
    for _,entry in ipairs(layers) do entry.layer.isVisible = entry.arm end
    for i=1,count do images[i].arms = render(spr,i) end
    for i=1,count do images[i].visibleArms = Image(32,32,ColorMode.RGB) end
    for _,entry in ipairs(layers) do entry.layer.isVisible = false end
    -- Composite source arms in layer order, removing only coverage from later body layers.
    for _,entry in ipairs(layers) do
      entry.layer.isVisible = true
      for i=1,count do
        local image,visible = render(spr,i),images[i].visibleArms
        if entry.arm then visible:drawImage(image)
        else
          for y=0,31 do for x=0,31 do
            local cover = app.pixelColor.rgbaA(image:getPixel(x,y))
            if cover>0 then
              local pixel = visible:getPixel(x,y)
              local alpha = math.floor(app.pixelColor.rgbaA(pixel)*(255-cover)/255)
              visible:drawPixel(x,y,alpha==0 and 0 or app.pixelColor.rgba(
                app.pixelColor.rgbaR(pixel),app.pixelColor.rgbaG(pixel),app.pixelColor.rgbaB(pixel),alpha))
            end
          end end
        end
      end
      entry.layer.isVisible = false
    end
    for i=1,count do
      local pose = images[i]
      local corrections = {}
      for y=0,31 do for x=0,31 do
        local arm = pose.arms:getPixel(x,y)
        local visible = pose.visibleArms:getPixel(x,y)
        if arm~=visible then
          local change = tostring((31-y)*32+x)
          if visible~=0 then
            change = change..':'..string.format('%02x%02x%02x%02x',
              app.pixelColor.rgbaR(visible),app.pixelColor.rgbaG(visible),
              app.pixelColor.rgbaB(visible),app.pixelColor.rgbaA(visible))
          end
          corrections[#corrections+1] = change
        end
        if app.pixelColor.rgbaA(arm)>0 then
          if app.pixelColor.rgbaA(visible)<app.pixelColor.rgbaA(arm) then
            occludedPixels = occludedPixels+1
          elseif visible==pose.body:getPixel(x,y) then
            sameColorPixels = sameColorPixels+1
          end
        end
      end end
      local combined = Image(32,32,ColorMode.RGB)
      combined:drawImage(pose.body)
      combined:drawImage(pose.visibleArms)
      assert(combined.bytes == pose.full.bytes,id..' layer composition changed at frame '..i)
      pose.armCorrections = table.concat(corrections,';')
      layeredFrames = layeredFrames+1
    end
  end
  spr:close()
  return images
end
local function place(start,frames,first,last)
  first = first or 1
  for i=first,last or #frames do
    local slot = start+i-first
    assert(not poses[slot] and slot < 512,'overlap at '..slot)
    poses[slot] = assert(frames[i])
  end
end
local function put(slot,id,count) place(slot,load(id,count)) end
local idle = load('idle',1)[1]
poses[0],poses[3],poses[24] = idle,idle,idle
put(4,'death',2)
put(6,'crouch',4)
put(10,'death-gibs',1)
put(15,'strung-up',1)
put(17,'high-five',6)
put(25,'standing-melee',7)
put(32,'run',8)
put(40,'crouch-walk',8)
put(51,'roll',13)
put(64,'jump',12)
local climb = load('ledge-grab-and-wall-climb',20)
place(76,climb)
put(96,'ground-dash',8)
local hang = load('hang-and-zipline',18)
place(107,hang)
put(145,'throw',8)
-- BroHard uses the legacy ladder path. Animation.cs maps its movement to the run cycle.
-- Archived two-handed ladder and transition drafts have no active runtime mapping.
put(177,'moving-melee',7)
put(203,'wall-flip',12)
put(235,'parasitic-death',8)
put(330,'front-somersault',12)
local flex = load('flex',23)
place(352,flex,1,21)
place(373,flex,20,20)
place(374,flex,22,23)
put(402,'air-flex',5)
local slam = load('elbow-slam-and-land',8)
place(434,slam,1,4)
place(466,slam,5,8)
-- Action cells used exclusively by Animation.cs.
put(256,'dual-pistol-fire',10)
put(266,'run-fire',12)
put(278,'crouch-fire',20)
put(298,'jump-fire',20)
put(384,'crouch-melee',7)
put(391,'rope-melee',8)
-- Legacy traversal/pocketed grenades can select the older rows.
for i=0,7 do poses[128+i] = poses[145+i] end
poses[1],poses[2] = poses[64],poses[67]
local fallback = {body=idle.full,group='compatibility'}
local function exportAtlas(name,field,maxColumns)
  local groups,groupByName,byPixels,mappings = {},{},{},{}
  for cell=0,511 do
    local pose = poses[cell] or fallback
    local frame = pose[field]
    if frame and not frame:isEmpty() then
      local key = frame.bytes
      local draw = byPixels[key]
      if not draw then
        draw = {image=frame}
        byPixels[key] = draw
        local group = groupByName[pose.group]
        if not group then
          group = {draws={},index=#groups+1}
          groups[#groups+1],groupByName[pose.group] = group,group
        end
        group.draws[#group.draws+1] = draw
      end
      mappings[#mappings+1] = {cell,draw,field=='arms' and pose.armCorrections or ''}
    end
  end
  table.sort(groups,function(a,b)
    if #a.draws == #b.draws then return a.index < b.index end
    return #a.draws > #b.draws
  end)
  local columns = math.min(maxColumns,#groups[1].draws)
  local rows = {}
  for _,group in ipairs(groups) do
    local first = 1
    while first <= #group.draws do
      local length = math.min(columns,#group.draws-first+1)
      local row = #rows+1
      for candidate,last in ipairs(rows) do
        if last+1+length <= columns then row=candidate;break end
      end
      local last = rows[row] or 0
      local column = last>0 and last+1 or 0
      for index=first,first+length-1 do
        local draw = group.draws[index]
        draw.cell = (row-1)*32+column
        column = column+1
      end
      rows[row] = column
      first = first+length
    end
  end
  local atlas = Image(columns*32,#rows*32,ColorMode.RGB)
  local count = 0
  for _,draw in pairs(byPixels) do
    local at = Point(draw.cell%32*32,draw.cell//32*32)
    atlas:drawImage(draw.image,at)
    count = count+1
  end
  atlas:saveAs(join(output,name..'-patch.png'))
  local mapping = assert(io.open(join(output,name..'-parts.txt'),'w'))
  for _,entry in ipairs(mappings) do
    mapping:write(entry[1],',',entry[2].cell)
    if entry[3]~='' then mapping:write(',',entry[3]) end
    mapping:write('\n')
  end
  mapping:close()
  print(name..': '..#mappings..' runtime cells share '..count..' poses in '..atlas.width..'x'..atlas.height)
end
exportAtlas('sprite','body',24)
exportAtlas('gun','arms',16)
print(layeredFrames..' layered frames verified; '..sameColorPixels..' same-color arm pixels and '..occludedPixels..' occluded arm pixels retained')

if app.params.preview then
  local preview = Image(128,7*32,ColorMode.RGB)
  for row,cell in ipairs({0,32,40,6,64,256,266}) do
    local pose = poses[cell]
    local at = Point(0,(row-1)*32)
    preview:drawImage(pose.full,at)
    preview:drawImage(pose.body,Point(32,at.y))
    if pose.arms then preview:drawImage(pose.arms,Point(64,at.y)) end
    preview:drawImage(pose.body,Point(96,at.y))
    if pose.arms then preview:drawImage(pose.visibleArms,Point(96,at.y)) end
  end
  preview:saveAs(app.params.preview)
end

-- Keep all four original Rambro HUD expressions while Panty's artwork is in progress.
local avatar = assert(Image{fromFile=join(root,'..','..','Broforce_src','GameAssets','avatar','avatar_rambo_1_128x64.png')})
avatar:saveAs(join(output,'avatar.png'))
dofile(join(root,'tools','arsenal_art.lua'))
print('Pantybro export complete')
