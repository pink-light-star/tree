-- 오른쪽 위 설정 버튼 그림: 나무색 톱니바퀴 (24x24, 화면에서 2배).
--   aseprite -b --script Tools/setting_icon.lua
local pc, W = app.pixelColor, 24
local function C(h) return pc.rgba(tonumber(h:sub(1, 2), 16), tonumber(h:sub(3, 4), 16), tonumber(h:sub(5, 6), 16)) end
local img = Image(W, W, ColorMode.RGB)
-- 톱니 8개를 네모나게. 가운데가 11.5 라서 위아래·좌우가 똑같음
local function gear(x, y)
  local dx, dy = x - 11.5, y - 11.5
  local r = math.sqrt(dx * dx + dy * dy)
  if r <= 7.9 then return r end
  if r > 10.8 then return nil end
  local a, b = math.abs(dx), math.abs(dy)
  if a <= 2 or b <= 2 or math.abs(a - b) / 1.414 <= 2 then return r end
end
for y = 0, W - 1 do for x = 0, W - 1 do
  local r = gear(x, y)
  if r and r > 2.9 then
    local light = (11.5 - x) + (11.5 - y)
    local c = "c98a4b"
    if r > 5.6 then c = light > 5 and "f0c585" or light < -6 and "9a5c2c" or "c98a4b"
    elseif r > 4.4 then c = "7a4420"
    else c = "e0a862" end
    img:drawPixel(x, y, C(c))
  end
end end
local src = img:clone()
for y = 0, W - 1 do for x = 0, W - 1 do if pc.rgbaA(src:getPixel(x, y)) == 0 then
  for _, d in ipairs{ { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } } do local a, b = x + d[1], y + d[2]
    if a >= 0 and b >= 0 and a < W and b < W and pc.rgbaA(src:getPixel(a, b)) > 0 then img:drawPixel(x, y, C("3b1d16")) break end end
end end end
local s = Sprite(W, W, ColorMode.RGB); s.layers[1].name = "Layer 1"; s:newCel(s.layers[1], 1, img, Point(0, 0))
s:saveAs("Assets/Art/UI/setting.aseprite"); s:close()
