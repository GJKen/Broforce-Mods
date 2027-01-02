-- Export the saved, editable artwork. Frame order matches ArsenalArt.cs.
local join = app.fs.joinPath
local root = app.params.root
local source = join(root, 'aseprite-source', '04_贴图')
local output = app.params.arsenalOutput or join(root, '_Mod')
local function openSource(prefix)
  for _, name in ipairs(app.fs.listFiles(source)) do
    if name:sub(1, #prefix+1) == prefix..'_' and app.fs.fileExtension(name) == 'aseprite' then
      return assert(app.open(join(source, name)))
    end
  end
  error('Missing saved source '..prefix)
end

local arsenal = openSource('arsenal')
assert(arsenal.width == 32 and arsenal.height == 32 and #arsenal.frames == 13, 'Arsenal requires thirteen 32 px frames')
local sheet = Image(416, 32, ColorMode.RGB)
for frame = 1, 13 do
  local image = Image(32, 32, ColorMode.RGB)
  image:drawSprite(arsenal, frame)
  assert(not image:isEmpty(), 'Empty arsenal frame '..frame)
  sheet:drawImage(image, Point((frame-1)*32, 0))
end
sheet:saveAs(join(output, 'arsenal.png'))
arsenal:close()

local icon = openSource('special-icon')
assert(icon.width == 16 and icon.height == 16 and #icon.frames == 1, 'Special icon requires one 16 px frame')
local image = Image(16, 16, ColorMode.RGB)
image:drawSprite(icon, 1)
image:saveAs(join(output, 'special.png'))
icon:close()
print('Arsenal: thirteen saved frames and skill icon exported')
