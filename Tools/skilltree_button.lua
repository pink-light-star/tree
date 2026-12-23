-- 오른쪽 위 테크 트리 버튼 그림 (24x24, 화면에서 2배). 세 갈래 가지 끝마다 잎 뭉치와 기술 칸.
--   aseprite -b --script Tools/skilltree_button.lua
local pc = app.pixelColor
local W = 24
local function C(h) return pc.rgba(tonumber(h:sub(1, 2), 16), tonumber(h:sub(3, 4), 16), tonumber(h:sub(5, 6), 16)) end
local img = Image(W, W, ColorMode.RGB)
local function P(x, y, c) if x >= 0 and y >= 0 and x < W and y < W then img:drawPixel(x, y, C(c)) end end
local function R(x, y, w, h, c) for j = y, y + h - 1 do for i = x, x + w - 1 do P(i, j, c) end end end
local function O(cx, cy, r, c) for y = 0, W - 1 do for x = 0, W - 1 do if (x - cx) ^ 2 + (y - cy) ^ 2 <= r * r then P(x, y, c) end end end end
local function outline(c)
  local src = img:clone()
  for y = 0, W - 1 do for x = 0, W - 1 do if pc.rgbaA(src:getPixel(x, y)) == 0 then
    for _, d in ipairs{ { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } } do local a, b = x + d[1], y + d[2]
      if a >= 0 and b >= 0 and a < W and b < W and pc.rgbaA(src:getPixel(a, b)) > 0 then P(x, y, c) break end end
  end end end
end
-- 줄기와 가지
R(10, 11, 4, 11, "8f5130"); R(10, 11, 2, 11, "b06d3c"); R(8, 21, 8, 1, "8f5130"); R(9, 20, 6, 1, "8f5130"); R(9, 21, 3, 1, "b06d3c")
for i = 0, 4 do R(5 + i, 13 + i, 2, 2, "b06d3c"); R(17 - i, 13 + i, 2, 2, "8f5130") end
outline("3b1d16")
-- 잎 뭉치 (뒤 → 앞)
local top = img
local function clump(cx, cy, r)
  img = Image(W, W, ColorMode.RGB)
  O(cx, cy, r, "2f8f4e"); O(cx - 0.6, cy - 0.8, r - 0.9, "5cc04a"); O(cx - 1.2, cy - 1.8, r - 2.6, "a4e05a")
  outline("17402b"); top:drawImage(img, Point(0, 0))
end
clump(5, 10, 3.9); clump(18, 10, 3.9); clump(11.5, 5.5, 4.6)
img = top
-- 기술 칸 (금색 보석처럼)
local function slot(x, y) R(x, y, 4, 4, "c4691f"); R(x, y, 3, 3, "ffc44a"); R(x, y, 2, 2, "fff0b0") end
slot(10, 4); slot(3, 9); slot(17, 9)
local s = Sprite(W, W, ColorMode.RGB); s.layers[1].name = "Layer 1"; s:newCel(s.layers[1], 1, img, Point(0, 0))
s:saveAs("Assets/Art/UI/SkillIcons/skilltree_button.aseprite"); s:close()
img:saveAs("Assets/Art/UI/SkillTree/Resources/SkillTree/skilltree_button.png")
