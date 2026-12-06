local root=assert(app.params['root'])
local output=assert(app.params['output'])
local art=app.fs.joinPath(root,'aseprite-source','05_贴图')
local sprite=assert(app.open(app.fs.joinPath(art,'aquabro_登场立绘.aseprite')),'Missing intro portrait source')
assert(sprite.width==192 and sprite.height==224 and #sprite.frames==1,'Expected one 192x224 intro portrait frame')
local image=Image(sprite.width,sprite.height,ColorMode.RGB)
image:drawSprite(sprite,1)
image:saveAs(app.fs.joinPath(output,'intro-portrait.png'))
if app.fs.normalizePath(output)~=app.fs.normalizePath(art) then
  image:saveAs(app.fs.joinPath(art,'intro-portrait.png'))
end
sprite:close()
print('EXPORTED intro portrait (192x224, source RGBA pixels)')
