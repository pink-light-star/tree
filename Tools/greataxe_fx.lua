-- 큰 도끼 이펙트 만들기: 도끼 그림의 궤적(Smear)을 주황으로 칠하고, 땅 충격(greataxe_slam_fx 의 Slam_Down)을 도끼날이 닿는 점에 붙인다.
-- 도끼 그림과 캔버스 가운데가 같아서, 도끼 그림을 고친 뒤 다시 돌리면 자리가 알아서 맞는다.
-- 사용법: aseprite -b --script-param root=<프로젝트 폴더> --script Tools/greataxe_fx.lua
local root = app.params["root"]
local axe = app.open(root .. "/Assets/Art/Weapons/greataxe.aseprite")
local slam = app.open(root .. "/Assets/Art/Effects/greataxe_slam_fx.aseprite")
local W, H = 128, 96                 -- 도끼는 96x96. 흙먼지가 안 잘리게 옆으로만 넓힘
local PAD = (W - axe.width) // 2
local FIRST, HIT = 6, 10             -- 궤적이 시작하는 장면, 도끼가 땅에 닿는 장면 (1부터)
local FLASH = Point(32, 51)          -- 충격 그림에서 터지는 점

local function layerImage(name, frame)
  local im = Image(axe.width, axe.height, ColorMode.RGB)
  for _, l in ipairs(axe.layers) do
    if l.name == name then
      local cel = l:cel(frame)
      if cel then im:drawImage(cel.image, cel.position) end
    end
  end
  return im
end

-- 도끼날 끝 = 땅에 닿는 장면에서 도끼 그림의 가장 아래 점
local blade = layerImage("Weapon", HIT)
local tipX, tipY, count = 0, -1, 0
for it in blade:pixels() do
  if app.pixelColor.rgbaA(it()) > 0 then
    if it.y > tipY then tipX, tipY, count = it.x, it.y, 1
    elseif it.y == tipY then tipX, count = tipX + it.x, count + 1 end
  end
end
tipX = tipX // count
print("도끼날 끝", tipX, tipY)

local out = Sprite(W, H, ColorMode.RGB)
local layer = out.layers[1]
layer.name = "FX"
local pc = app.pixelColor
local n = 0
local function add(im, duration)
  n = n + 1
  if n > 1 then out:newEmptyFrame(n) end
  out:newCel(layer, n, im, Point(0, 0))
  out.frames[n].duration = duration
end

for f = FIRST, HIT - 1 do
  local smear, axeOnly = layerImage("Smear", f), layerImage("Weapon", f)
  local im = Image(W, H, ColorMode.RGB)
  for it in smear:pixels() do
    local p = it()
    if pc.rgbaA(p) > 0 and pc.rgbaA(axeOnly:getPixel(it.x, it.y)) == 0 then
      local v = (pc.rgbaR(p) + pc.rgbaG(p) + pc.rgbaB(p)) / 3
      local c = v > 240 and pc.rgba(255, 255, 255, 255) or v > 205 and pc.rgba(255, 176, 112, 255) or pc.rgba(235, 92, 58, 255)
      im:drawPixel(it.x + PAD, it.y, c)
    end
  end
  add(im, axe.frames[f].duration)
end
-- Slam_Down 의 4~10번 장면이 충격 (1~3번은 도끼와 안 맞던 옛 궤적이라 뺌)
for f = 4, 10 do
  local src = Image(slam.width, slam.height, ColorMode.RGB)
  src:drawSprite(slam, f)
  if f == 4 then   -- 옛 궤적 조각 지우기
    for y = 0, FLASH.y - 6 do for x = 0, src.width - 1 do src:drawPixel(x, y, 0) end end
  end
  local im = Image(W, H, ColorMode.RGB)
  im:drawImage(src, Point(tipX + PAD - FLASH.x, tipY - FLASH.y))
  add(im, slam.frames[f].duration)
end
local tag = out:newTag(1, n)
tag.name = "Slam_Down"
out:saveAs(root .. "/Assets/Art/Effects/greataxe_hit_fx.aseprite")
