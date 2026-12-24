-- 톱·원형 톱 이펙트를 그립니다. 사용법 (프로젝트 폴더에서):
--   /Applications/Aseprite.app/Contents/MacOS/aseprite -b --script Tools/saw_fx.lua
--
-- 결과: Assets/Art/Effects/saw_chips_fx.aseprite   톱: 휘두른 자국 → 톱니 모양 베인 자국 + 나뭇조각과 톱밥
--       Assets/Art/Effects/circular_spark_fx.aseprite   원형 톱: 도는 칼바람 + 불꽃
-- 태그 Side(왼쪽을 봄) / Down / Up. 캔버스 128x128, 가운데(64,64)가 몸 가운데라서 무기 그림(96x96)과 +16 만큼 어긋남
local FX, SIZE = "Assets/Art/Effects/", 128
local function C(r, g, b) return app.pixelColor.rgba(r, g, b, 255) end
local WHITE, CREAM = C(255, 255, 255), C(255, 240, 196)
local WOOD = { C(238, 178, 105), C(196, 121, 66), C(133, 76, 48) }        -- 밝은 속살, 나무, 껍질
local DUST = { C(250, 224, 170), C(230, 190, 128) }
local FIRE = { C(255, 255, 255), C(255, 232, 110), C(255, 168, 48), C(224, 88, 40) }
local WIND = { C(255, 255, 255), C(190, 244, 206), C(104, 204, 142) }     -- 원형 톱 색에 맞춘 초록 바람

local function put(m, x, y, c)
  x, y = math.floor(x + 0.5), math.floor(y + 0.5)
  if x >= 0 and y >= 0 and x < SIZE and y < SIZE then m:drawPixel(x, y, c) end
end
local function block(m, x, y, w, c) for a = 0, w - 1 do for b = 0, w - 1 do put(m, x + a, y + b, c) end end end

-- 끝으로 갈수록 가늘어지는 활 모양. 각도는 도 (0 오른쪽, 90 위, 180 왼쪽), from 이 꼬리, to 가 머리
local function arc(m, cx, cy, r, from, to, thick, colors)
  local steps = math.floor(math.abs(to - from) * r / 30)
  for i = 0, steps do
    local t = i / steps
    local a = math.rad(from + (to - from) * t)
    local w = math.max(1, thick * math.sin(math.min(1, t * 1.15) * math.pi * 0.62))
    for k = 0, math.floor(w) do
      local c = k / w < 0.4 and colors[1] or k / w < 0.75 and colors[2] or (colors[3] or colors[2])
      put(m, cx + math.cos(a) * (r - k), cy - math.sin(a) * (r - k), c)
    end
  end
end
local function star(m, x, y, r, c1, c2)
  for i = -r, r do
    put(m, x + i, y, c1); put(m, x, y + i, c1)
    if math.abs(i) < r / 2 then put(m, x + i, y + 1, c1); put(m, x + 1, y + i, c1) end
    if math.abs(i) <= r * 0.55 then put(m, x + i, y + i, c2); put(m, x + i, y - i, c2) end
  end
  block(m, x - 1, y - 1, 3, WHITE)
end
-- 톱니처럼 지그재그인 베인 자국
local function zigzag(m, x, y, half, thick, c1, c2)
  for i = -half, half do
    local edge = 1 - math.abs(i) / half
    local tooth = math.abs((i + half) % 6 - 3)
    for k = 0, math.floor(thick * math.min(1, edge * 2.2)) do put(m, x + i, y + tooth - 1 + k, k == 0 and c1 or c2) end
    if edge > 0.12 then put(m, x + i, y + tooth + math.floor(thick * math.min(1, edge * 2.2)), WOOD[2]) end
  end
end
local function puff(m, x, y, r, c)
  for a = -r, r do for b = -r, r do if a * a + b * b <= r * r + r * 0.6 then put(m, x + a, y + b, c) end end end
end

-- 튀는 조각: 방향(도) 범위 안에서 날아가다 무게로 떨어짐
local function throw(n, a1, a2, slow, fast, big)
  local list = {}
  for i = 1, n do
    local a, v = math.rad(a1 + (a2 - a1) * math.random()), slow + (fast - slow) * math.random()
    list[i] = { x = math.cos(a) * v, y = -math.sin(a) * v, size = math.random(1, big), kind = math.random(), life = 0.55 + 0.45 * math.random() }
  end
  return list
end

local function save(name, clips, seconds)
  local s = Sprite(SIZE, SIZE, ColorMode.RGB)
  local n = 0
  local marks = {}
  for _, clip in ipairs(clips) do
    local first = n + 1
    for i, image in ipairs(clip.frames) do
      n = n + 1
      if n > 1 then s:newEmptyFrame(n) end
      s.frames[n].duration = seconds[i]
      s:newCel(s.layers[1], n, image, Point(0, 0))
    end
    marks[#marks + 1] = { clip.name, first, n }
  end
  for _, k in ipairs(marks) do local t = s:newTag(k[2], k[3]); t.name = k[1] end
  s:saveAs(FX .. name)
  s:close()
end

-- ===== 톱 ===== 1~3 휘두른 자국, 4 닿음(=맞는 프레임 3), 5~10 썰면서 튐
local function saw(hx, hy, swing, a1, a2)
  math.randomseed(7)
  local bits, dust, frames = throw(26, a1, a2, 3.2, 8.5, 3), throw(12, a1, a2, 1.2, 3.4, 1), {}
  for f = 1, 10 do
    local m = Image(SIZE, SIZE, ColorMode.RGB)
    if f <= 4 then swing(m, f) end
    local t = f - 4
    if t >= 0 then
      for _, d in ipairs(dust) do   -- 톱밥 구름: 커졌다가 작아짐
        local r = t == 0 and 1 or t <= 3 and 2 + (d.kind > 0.5 and 1 or 0) or 5 - t + (d.kind > 0.5 and 1 or 0)
        if t < 6 * d.life + 1 and r > 0 then puff(m, hx + d.x * (t + 0.5), hy + d.y * (t + 0.5) * 0.7, r, d.kind > 0.4 and DUST[1] or DUST[2]) end
      end
      if t <= 4 then   -- 앞뒤로 켜는 자국
        local shift = (t % 2 == 0) and -4 or 4
        zigzag(m, hx + shift, hy, ({ 20, 24, 20, 15, 9 })[t + 1], ({ 3, 3, 2, 1, 0 })[t + 1], WHITE, CREAM)
      end
      for _, b in ipairs(bits) do
        if t <= 6 * b.life then
          local x, y = hx + b.x * (t + 0.6), hy + b.y * (t + 0.6) + 0.55 * t * t
          local w = t >= 5 and math.max(1, b.size - 1) or b.size
          local c = b.kind < 0.45 and WOOD[1] or b.kind < 0.8 and WOOD[2] or WOOD[3]
          block(m, x, y, w, c)
          if w == 3 then put(m, x + 1, y + 3, WOOD[3]); put(m, x + 2, y + 3, WOOD[3]) end
        end
      end
      if t <= 1 then star(m, hx, hy, t == 0 and 9 or 6, WHITE, CREAM) end
    end
    frames[f] = m
  end
  return frames
end
local BLADE = { WHITE, C(222, 232, 244), C(164, 184, 214) }
local function swing(cx, cy, r, from, to)
  local d = to - from
  local span = { { 0, 0.4, 5 }, { 0.12, 0.8, 7 }, { 0.45, 1, 6 }, { 0.75, 1, 3 } }
  return function(m, f) local s = span[f]; arc(m, cx, cy, r, from + d * s[1], from + d * s[2], s[3], BLADE) end
end
local sawTimes = { 0.04, 0.04, 0.05, 0.06, 0.06, 0.06, 0.06, 0.06, 0.07, 0.07 }
save("saw_chips_fx.aseprite", {
  { name = "Side", frames = saw(30, 73, swing(62, 68, 43, 75, 188), 35, 165) },
  { name = "Down", frames = saw(64, 101, swing(64, 66, 36, 195, 340), 15, 165) },
  { name = "Up", frames = saw(64, 27, swing(64, 62, 38, 165, 20), 15, 165) },
}, sawTimes)

-- ===== 원형 톱 ===== 누르고 있으면 이어지므로 처음과 끝이 비지 않게. 6장에 한 번 벰
local function wheel(cx, cy, r, hx, hy, a1, a2)
  math.randomseed(11)
  local sparks, frames = throw(30, a1, a2, 4, 10, 2), {}
  for f = 1, 6 do
    local m = Image(SIZE, SIZE, ColorMode.RGB)
    local grow = ({ 0, 2, 3, 4, 4, 5 })[f]
    local thick = ({ 4, 5, 5, 4, 3, 1 })[f]
    for k = 0, 2 do   -- 세 갈래 칼바람이 톱날을 따라 돎
      local a = -f * 47 + k * 120
      arc(m, cx, cy, r + grow, a + 88, a, thick, WIND)
    end
    for _, s in ipairs(sparks) do
      local t = f - 1 + s.life * 0.8
      if f <= 6 * s.life + 0.6 then
        local x, y = hx + s.x * t, hy + s.y * t + 0.45 * t * t
        local heat = math.min(4, math.floor(t * 0.7 + s.kind * 1.6) + 1)
        local len = f <= 3 and 3 or 2   -- 날아가는 쪽으로 긴 불꽃
        for q = 0, len do put(m, x - s.x * 0.16 * q, y - (s.y + 0.9 * t) * 0.16 * q, FIRE[math.min(4, heat + (q > 1 and 1 or 0))]) end
        if s.size == 2 and f <= 4 then block(m, x, y, 2, FIRE[heat]) end
      end
    end
    if f <= 3 then star(m, hx, hy, ({ 6, 8, 5 })[f], FIRE[1], FIRE[2]) end
    frames[f] = m
  end
  return frames
end
save("circular_spark_fx.aseprite", {
  { name = "Side", frames = wheel(44, 79, 13, 33, 82, 60, 200) },
  { name = "Down", frames = wheel(64, 103, 13, 64, 110, 10, 170) },
  { name = "Up", frames = wheel(64, 26, 13, 64, 20, 10, 170) },
}, { 0.045, 0.045, 0.045, 0.045, 0.045, 0.045 })
