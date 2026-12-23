-- 길 안내 팻말 그림 만들기 (상점 →, 농장 ↓, 숲 ↑). 글자는 유니티에서 얹음 (ShopNpcSetup.cs)
--   aseprite -b --script Tools/signs.lua   → Assets/Art/World/Signs/sign_shop.png, sign_farm.png, sign_forest.png
-- 1유닛 = 32칸
local pc = app.pixelColor
local function rgb(r, g, b) return pc.rgba(r, g, b) end
local LINE, DARK, MID, LIGHT, EDGE = rgb(58, 32, 26), rgb(117, 60, 34), rgb(142, 82, 51), rgb(172, 108, 58), rgb(203, 141, 82)
local CREAM = rgb(255, 236, 190)
local LEAF, LEAF2, LEAFLINE = rgb(153, 229, 80), rgb(63, 189, 115), rgb(27, 62, 72)
local W, H = 74, 58
local TOP, BOTTOM = 7, 31      -- 판의 위와 아래

local function shrunk(file, w, h)
  local s = app.open(file)
  local m = Image(s.width, s.height, ColorMode.RGB)
  for _, l in ipairs(s.layers) do
    if #s.layers == 1 or l.name == "Layer 1" then local c = l:cel(1); m:drawImage(c.image, c.position) end
  end
  s:close()
  m = Image(m, m:shrinkBounds())
  if w then m:resize(w, h) end
  return m
end

local function outline(img, color)
  local src = img:clone()
  local function solid(x, y) return x >= 0 and y >= 0 and x < src.width and y < src.height and pc.rgbaA(src:getPixel(x, y)) > 0 end
  for y = 0, img.height - 1 do for x = 0, img.width - 1 do
    if not solid(x, y) and (solid(x - 1, y) or solid(x + 1, y) or solid(x, y - 1) or solid(x, y + 1)) then img:drawPixel(x, y, color) end
  end end
end

local function layer(draw, line)
  local m = Image(W, H, ColorMode.RGB)
  draw(m)
  outline(m, line)
  return m
end

-- arrow: true 면 오른쪽 끝이 화살표처럼 뾰족한 판
local function board(m, arrow)
  local middle = (TOP + BOTTOM) / 2
  for y = TOP, BOTTOM do
    local right = 66
    if arrow then right = math.floor(71 - math.abs(y - middle)) end
    if y == TOP or y == BOTTOM then right = right - 1 end
    for x = (y == TOP or y == BOTTOM) and 4 or 3, right do
      local c = MID
      if y <= TOP + 1 then c = EDGE elseif y <= TOP + 2 then c = LIGHT elseif y >= BOTTOM - 1 then c = DARK end
      -- 판자 두 장 사이의 틈과 나뭇결
      if y == 19 then c = DARK end
      if (y == 13 and (x % 23 < 7)) or (y == 25 and ((x + 11) % 27 < 9)) then c = DARK end
      if (y == 14 and (x % 23 < 4)) or (y == 20) then c = c == DARK and DARK or LIGHT end
      m:drawPixel(x, y, c)
    end
  end
end

local function leaf(m, x, y, flip)
  local shape = { "..##.", ".####", "#####", "####.", ".#..." }
  for j, row in ipairs(shape) do for i = 1, #row do
    if row:sub(i, i) == "#" then m:drawPixel(x + (flip and 5 - i or i), y + j, (i + j < 6) and LEAF or LEAF2) end
  end end
end

local function sign(name, arrow, icon, up)
  local all = Image(W, H, ColorMode.RGB)
  -- 기둥
  all:drawImage(layer(function(m)
    for y = 2, H - 4 do for x = 31, 37 do
      m:drawPixel(x, y, x <= 32 and LIGHT or x >= 36 and DARK or MID)
      if (y * 7 + x * 3) % 29 == 0 then m:drawPixel(x, y, DARK) end
    end end
  end, LINE))
  all:drawImage(layer(function(m) board(m, arrow) end, LINE))
  local framed = Image(icon.width + 2, icon.height + 2, ColorMode.RGB)
  framed:drawImage(icon, Point(1, 1)); outline(framed, LINE); icon = framed   -- 판과 색이 섞이지 않게
  all:drawImage(icon, Point(6 + math.floor((17 - icon.width) / 2), math.floor((TOP + BOTTOM - icon.height) / 2) + 1))
  -- 화살표가 아닌 판에는 아래(up 이면 위) 화살표를 그려 넣음
  if not arrow then
    local a = Image(11, 14, ColorMode.RGB)
    for y = 1, 6 do for x = 4, 6 do a:drawPixel(x, y, CREAM) end end
    for i = 0, 4 do for x = 1 + i, 9 - i do a:drawPixel(x, 7 + i, CREAM) end end
    outline(a, LINE)
    if up then a:flip(FlipType.VERTICAL) end
    all:drawImage(a, Point(53, 13))
  end
  -- 새잎과 발밑의 풀
  all:drawImage(layer(function(m) leaf(m, 38, 0, false); leaf(m, 25, 1, true) end, LEAFLINE))
  all:drawImage(layer(function(m)
    local high = { 1, 2, 4, 2, 3, 5, 3, 2, 4, 3, 2, 3, 5, 3, 2, 4, 2, 1 }
    for i, h in ipairs(high) do for k = 0, h do m:drawPixel(24 + i, H - 2 - k, k >= h - 1 and LEAF or LEAF2) end end
  end, LEAFLINE))
  local s = Sprite(W, H, ColorMode.RGB)
  s:newCel(s.layers[1], 1, all, Point(0, 0))
  s:saveCopyAs("Assets/Art/World/Signs/" .. name .. ".png")
  s:close()
end

sign("sign_shop", true, shrunk("Tools/icon_source/coin.aseprite"))
sign("sign_farm", false, shrunk("Assets/Art/Trees/Frames/tree1_idle_0.png", 17, 19))
sign("sign_forest", false, shrunk("Assets/Art/Trees/Frames/tree3_idle_0.png", 17, 19), true)
