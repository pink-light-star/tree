-- 오른쪽 위 UI(나무·코인·버튼)의 나무 판 그림 만들기. 길 팻말(Tools/signs.lua)과 같은 색
--   aseprite -b --script Tools/hud_art.lua   → Assets/Art/UI/Hud/*.png
-- 게임에서 3배로 보임. board·slot 은 가운데를 늘려 쓰는 그림(9-slice, 테두리 6칸 / 4칸)
local pc = app.pixelColor
local function rgb(r, g, b) return pc.rgba(r, g, b) end
local LINE, DARK, MID, LIGHT, EDGE = rgb(58, 32, 26), rgb(117, 60, 34), rgb(142, 82, 51), rgb(172, 108, 58), rgb(203, 141, 82)
local PAPER, SHADE = rgb(254, 215, 135), rgb(226, 176, 100)
local LEAF, LEAF2, LEAFLINE = rgb(153, 229, 80), rgb(63, 189, 115), rgb(27, 62, 72)

local function save(img, name)
  local s = Sprite(img.width, img.height, ColorMode.RGB)
  s:newCel(s.layers[1], 1, img, Point(0, 0))
  s:saveCopyAs("Assets/Art/UI/Hud/" .. name .. ".png"); s:close()
end

-- 모서리를 둥글린 상자. pick(x, y) = 안쪽 색
local function box(w, h, cut, pick)
  local m = Image(w, h, ColorMode.RGB)
  for y = 0, h - 1 do for x = 0, w - 1 do
    local dx, dy = math.min(x, w - 1 - x), math.min(y, h - 1 - y)
    if dx + dy >= cut then
      local edge = dx == 0 or dy == 0 or dx + dy == cut
      m:drawPixel(x, y, edge and LINE or pick(x, y))
    end
  end end
  return m
end

-- 나무 판: 판자 두 장
save(box(24, 28, 2, function(x, y)
  if y <= 2 then return EDGE elseif y == 3 then return LIGHT elseif y >= 25 then return DARK end
  if y == 14 then return DARK elseif y == 15 then return LIGHT end
  if x <= 1 or x >= 22 then return DARK end
  return MID
end), "hud_board")

-- 숫자 칸: 판을 파낸 종이색 칸
save(box(12, 18, 1, function(x, y) return y == 1 and SHADE or PAPER end), "hud_slot")

-- 판을 매단 밧줄 (세로로 이어 붙임)
local rope = Image(4, 12, ColorMode.RGB)
for y = 0, 11 do
  rope:drawPixel(0, y, LINE); rope:drawPixel(3, y, LINE)
  rope:drawPixel(1, y, y % 3 == 0 and SHADE or EDGE); rope:drawPixel(2, y, y % 3 == 1 and SHADE or LIGHT)
end
save(rope, "hud_rope")

-- 판 모서리의 새잎 두 장
local leaves = Image(15, 11, ColorMode.RGB)
local shape = { "....##.", "..####.", ".#####.", ".####..", "#......" }
for j, row in ipairs(shape) do for i = 1, #row do
  if row:sub(i, i) == "#" then
    leaves:drawPixel(6 + i, j, i + j < 7 and LEAF or LEAF2)
    leaves:drawPixel(8 - i, j + 4, i + j < 7 and LEAF or LEAF2)
  end
end end
local src = leaves:clone()
for y = 0, 10 do for x = 0, 14 do
  local function on(a, b) return a >= 0 and b >= 0 and a < 15 and b < 11 and pc.rgbaA(src:getPixel(a, b)) > 0 end
  if not on(x, y) and (on(x - 1, y) or on(x + 1, y) or on(x, y - 1) or on(x, y + 1)) then leaves:drawPixel(x, y, LEAFLINE) end
end end
save(leaves, "hud_leaves")
