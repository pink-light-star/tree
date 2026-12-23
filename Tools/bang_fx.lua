-- "쾅" 튀기는 이펙트 (무기 단계가 낮아 튕겼을 때). 32x32, 6장
-- 사용법 (프로젝트 폴더에서):
--   aseprite -b --script-param out=Assets/Art/Effects --script Tools/bang_fx.lua
local out = app.params["out"] or "."
local N, C = 32, 15.5
local pc = app.pixelColor
local DARK, RED, ORANGE = pc.rgba(92,38,30,255), pc.rgba(226,74,44,255), pc.rgba(255,150,40,255)
local YELLOW, WHITE = pc.rgba(255,226,92,255), pc.rgba(255,252,232,255)

-- 뾰족뾰족한 별. 긴 뿔과 짧은 뿔이 번갈아 나옴. hole 안쪽은 비움
local function star(img, long, short, inner, turn, bands, hole)
  local spikes = 12
  for y = 0, N-1 do for x = 0, N-1 do
    local dx, dy = x-C, y-C
    local d = math.sqrt(dx*dx + dy*dy)
    local a = ((math.atan(dy, dx) + turn) / (2*math.pi) * spikes) % spikes
    local tip = (math.floor(a + 0.5) % 2 == 0) and long or short
    local k = 1 - math.abs(a - math.floor(a + 0.5)) * 2
    local r = inner + (tip - inner) * k * k
    if d <= r and d >= hole then
      local q = d / r
      local c = bands[#bands][2]
      for _, b in ipairs(bands) do if q <= b[1] then c = b[2]; break end end
      img:drawPixel(x, y, c)
    end
  end end
end

-- 바깥 테두리
local function outline(img, c)
  local src = img:clone()
  for y = 0, N-1 do for x = 0, N-1 do
    if pc.rgbaA(src:getPixel(x, y)) == 0 then
      for _, o in ipairs{{1,0},{-1,0},{0,1},{0,-1}} do
        local u, v = x+o[1], y+o[2]
        if u >= 0 and v >= 0 and u < N and v < N and pc.rgbaA(src:getPixel(u, v)) > 0 then img:drawPixel(x, y, c); break end
      end
    end
  end end
end

-- 튀는 불똥: 바깥으로 날아가는 짧은 줄
local function sparks(img, dist, len, size, c1, c2)
  for i = 0, 9 do
    local a = i / 10 * 2*math.pi + 0.3 + (i % 3) * 0.12
    local far = dist + (i % 3) * 2
    for s = 0, len do
      local px, py = C + math.cos(a)*(far - s), C + math.sin(a)*(far - s)
      local w = (s == 0) and size or math.max(1, size - 1)
      for ox = 0, w-1 do for oy = 0, w-1 do
        local x, y = math.floor(px + ox + 0.5), math.floor(py + oy + 0.5)
        if x >= 0 and y >= 0 and x < N and y < N then img:drawPixel(x, y, s == 0 and c1 or c2) end
      end end
    end
  end
end

local spr = Sprite(N, N, ColorMode.RGB)
for i = 2, 6 do spr:newEmptyFrame(i) end
local draw = {
  function(m) star(m, 8, 6, 4, 0, {{0.8, WHITE}, {1, YELLOW}}, 0); outline(m, ORANGE) end,
  function(m) star(m, 13.5, 9, 6, 0, {{0.5, WHITE}, {0.75, YELLOW}, {1, ORANGE}}, 0); outline(m, DARK) end,
  function(m) star(m, 13.5, 10.5, 7, 0.12, {{0.35, WHITE}, {0.62, YELLOW}, {0.85, ORANGE}, {1, RED}}, 0); outline(m, DARK) end,
  function(m) star(m, 12.5, 10, 7, 0.2, {{0.8, YELLOW}, {1, ORANGE}}, 5); outline(m, RED); sparks(m, 11, 2, 1, WHITE, YELLOW) end,
  function(m) sparks(m, 11, 3, 2, YELLOW, ORANGE) end,
  function(m) sparks(m, 12, 1, 1, ORANGE, RED) end,
}
for i, f in ipairs(draw) do
  local m = Image(N, N, ColorMode.RGB); f(m)
  spr:newCel(spr.layers[1], i, m, Point(0, 0))
  spr.frames[i].duration = (i == 1) and 0.04 or 0.06
  m:saveAs(out .. "/Frames/bang_" .. (i-1) .. ".png")
end
spr:saveAs(out .. "/bang_fx.aseprite")
