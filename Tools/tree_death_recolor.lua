-- 색만 다른 나무의 쓰러지는 그림 만들기: 노란 나무(나무 2)의 쓰러지는 그림에 새 나무 색을 입힘.
--   aseprite -b --script-param src="Assets/Art/Trees/나무 3 idle.aseprite" --script-param out="Assets/Art/Trees/Frames/tree3_death_" --script Tools/tree_death_recolor.lua
-- 두 나무는 모양이 같아서, 같은 자리의 색끼리 짝지어 바꾼다.
local function frame(path, n)
  local s = app.open(path); local list = {}
  for i = 1, #s.frames do local m = Image(s.width, s.height, ColorMode.RGB); m:drawSprite(s, i); list[i] = m end
  s:close(); return list
end
local from, to = frame("Assets/Art/Trees/나무 2 idle.aseprite"), frame(app.params.src)
local pc = app.pixelColor
-- 잎과 줄기는 같은 갈색을 쓸 수 있어서 따로 짝지음 (줄기 = 가운데 아래)
local function part(x, y) return (y >= 39 and x >= 15 and x <= 32) and "t" or "l" end
local votes = {}
local a, b = from[1], to[1]
for y = 0, 49 do for x = 0, 49 do
  local c, d = a:getPixel(x, y), b:getPixel(x, y)
  if pc.rgbaA(c) > 0 and pc.rgbaA(d) > 0 then
    local k = part(x, y) .. c; votes[k] = votes[k] or {}; votes[k][d] = (votes[k][d] or 0) + 1
  end
end end
local map = {}
for k, v in pairs(votes) do local best, n = nil, 0; for d, m in pairs(v) do if m > n then best, n = d, m end end; map[k] = best end
local miss = 0
local trunk = b:getPixel(24, 45)   -- 줄기가 흰 나무(자작나무)는 잘린 윗면도 밝은 나무색으로
local top = pc.rgbaR(trunk) > 200 and pc.rgbaB(trunk) > 180 and pc.rgba(222, 196, 150) or nil
for i, m in ipairs(frame("Assets/Art/Trees/나무 2 death.aseprite")) do
  for y = 0, 49 do for x = 0, 49 do
    local c = m:getPixel(x, y)
    if pc.rgbaA(c) > 0 then
      local p = part(x, y); local o = p == "t" and "l" or "t"
      local d = map[p .. c] or map[o .. c]
      -- 잘린 윗면: 바꾼 뒤에도 갈색으로 남은 점
      local now = d or c
      if top and y >= 35 and x >= 15 and x <= 32 and pc.rgbaR(now) > pc.rgbaG(now) + 25 and pc.rgbaR(now) > 60 then
        d = pc.rgbaR(now) > 120 and top or pc.rgba(176, 142, 100)
      end
      if d then m:drawPixel(x, y, d) else miss = miss + 1 end
    end
  end end
  m:saveAs(app.params.out .. (i - 1) .. ".png")
end
print(app.params.src, "못 바꾼 점", miss)
