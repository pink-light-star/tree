-- 톱·원형 톱 그림 한 장으로 무기 동작, 몸 동작, 이펙트를 만듭니다. 사용법 (프로젝트 폴더에서):
--   /Applications/Aseprite.app/Contents/MacOS/aseprite -b --script Tools/saw_weapons.lua
--
-- 원본: Assets/Art/Weapons/Source/saw_art.aseprite, circular_saw_art.aseprite (32x32, 여기를 고치고 다시 돌리면 됨)
-- 결과: Assets/Art/Weapons/saw.aseprite, circular_saw.aseprite (96x96, 몸과 캔버스 가운데가 같음)
--       Assets/Art/Character/Frames/saw_N.png, circular_saw_N.png (50x50, 무기와 프레임이 1:1)
--       Assets/Art/Effects/saw_chips_fx.aseprite, circular_spark_fx.aseprite
--       Assets/Art/UI/SkillIcons/saw.aseprite, circular_saw.aseprite (기술 아이콘)
local W, FR, FX, IC = "Assets/Art/Weapons/", "Assets/Art/Character/Frames/", "Assets/Art/Effects/", "Assets/Art/UI/SkillIcons/"
local pc = app.pixelColor
local function C(r, g, b, a) return pc.rgba(r, g, b, a or 255) end

local function load(path)
  local s = app.open(path); local m = Image(s.width, s.height, ColorMode.RGB); m:drawSprite(s, 1); s:close(); return m
end
local function get(m, x, y) if x < 0 or y < 0 or x >= m.width or y >= m.height then return 0 end return m:getPixel(x, y) end
local function put(m, x, y, c) if x >= 0 and y >= 0 and x < m.width and y < m.height then m:drawPixel(x, y, c) end end
local function mirror(m)
  local o = Image(m.width, m.height, ColorMode.RGB)
  for y = 0, m.height - 1 do for x = 0, m.width - 1 do put(o, m.width - 1 - x, y, get(m, x, y)) end end
  return o
end
-- 도트가 안 뭉개지게 돌리려고 두 배씩 부드럽게 키움 (Scale2x)
local function scale2x(m)
  local o = Image(m.width * 2, m.height * 2, ColorMode.RGB)
  for y = 0, m.height - 1 do for x = 0, m.width - 1 do
    local p, a, b, c, d = get(m, x, y), get(m, x, y - 1), get(m, x + 1, y), get(m, x - 1, y), get(m, x, y + 1)
    local e, f, g, h = p, p, p, p
    if c == a and c ~= d and a ~= b then e = a end
    if a == b and a ~= c and b ~= d then f = b end
    if d == c and d ~= b and c ~= a then g = c end
    if b == d and b ~= a and d ~= c then h = d end
    put(o, x * 2, y * 2, e); put(o, x * 2 + 1, y * 2, f); put(o, x * 2, y * 2 + 1, g); put(o, x * 2 + 1, y * 2 + 1, h)
  end end
  return o
end
-- big: 8배로 키운 그림. (gx,gy) 손잡이가 캔버스 (px,py) 에 오게, deg 만큼 시계 반대로 돌려 그림
local function spin(dst, big, gx, gy, px, py, deg)
  local r = math.rad(deg); local co, si = math.cos(r), math.sin(r)
  for y = 0, dst.height - 1 do for x = 0, dst.width - 1 do
    local dx, dy = x - px, y - py
    local sx, sy = dx * co - dy * si, dx * si + dy * co
    local c = get(big, math.floor((gx + sx + 0.5) * 8), math.floor((gy + sy + 0.5) * 8))
    if pc.rgbaA(c) > 127 then put(dst, x, y, c) end
  end end
end

local function save(path, frames, times, size)
  local s = Sprite(size, size, ColorMode.RGB)
  for i = 2, #frames do s:newEmptyFrame() end
  for i, m in ipairs(frames) do
    s.frames[i].duration = times[i] / 1000
    s:newCel(s.layers[1], i, m, Point(0, 0))
  end
  s:saveAs(path); s:close(); print(path)
end

-- ================= 톱 =================
local saw = load(W .. "Source/saw_art.aseprite")
local sawR = scale2x(scale2x(scale2x(saw)))
local sawL = scale2x(scale2x(scale2x(mirror(saw))))
-- 몸 그림(도끼 동작에서 빌림) 번호, 손 자리(64 칸 기준, 96 캔버스에는 16 더함), 돌리는 각도, 상체 기울기, 시간
local steps = {
  { b = 0, x = 32, y = 35, right = true, a = 0,  lean = 0,  t = 90 },    -- 어깨에 메기
  { b = 7, x = 27, y = 33, a = 5,   lean = 0,  t = 70 },
  { b = 6, x = 21, y = 38, a = 38,  lean = 1,  t = 60 },
  { b = 5, x = 20, y = 39, a = 45,  lean = -1, t = 70 },    -- 밀기
  { b = 5, x = 20, y = 39, a = 45,  lean = 3,  t = 80 },    -- 당기기
  { b = 5, x = 20, y = 39, a = 45,  lean = -2, t = 70 },    -- 밀기 (여기서 맞음)
  { b = 5, x = 20, y = 39, a = 45,  lean = 3,  t = 80 },
  { b = 5, x = 20, y = 39, a = 45,  lean = -1, t = 70 },
  { b = 7, x = 27, y = 33, a = 5,   lean = 0,  t = 80 },
}
local frames, times = {}, {}
for i, s in ipairs(steps) do
  local m = Image(96, 96, ColorMode.RGB)
  if s.right then spin(m, sawR, 7, 26, s.x + 16, s.y + 16, s.a) else spin(m, sawL, 24, 26, s.x + s.lean + 16, s.y + 16, s.a) end
  frames[i] = m; times[i] = s.t
  -- 몸: 발은 그대로, 위로 갈수록 기울이기
  local body = Image { fromFile = FR .. "axe_" .. s.b .. ".png" }
  local o = Image(50, 50, ColorMode.RGB)
  for y = 0, 49 do
    local k = y < 34 and 1 or y > 44 and 0 or (44 - y) / 10
    local d = math.floor(s.lean * k + 0.5)
    for x = 0, 49 do put(o, x + d, y, get(body, x, y)) end
  end
  o:saveAs(FR .. "saw_" .. (i - 1) .. ".png")
end
save(W .. "saw.aseprite", frames, times, 96)

-- ================= 원형 톱 =================
local art = mirror(load(W .. "Source/circular_saw_art.aseprite"))
local bx, by = 31 - 18.5, 21.5   -- 날 가운데
frames, times = {}, {}
for i = 0, 7 do
  local m = Image(96, 96, ColorMode.RGB)
  local down = (i % 4 >= 2) and 1 or 0
  local a0 = i * math.pi / 8
  for y = 0, 31 do for x = 0, 31 do
    local c = get(art, x, y)
    if pc.rgbaA(c) > 0 then
      local r, g, b = pc.rgbaR(c), pc.rgbaG(c), pc.rgbaB(c)
      local dx, dy = x - bx, y - by
      local d = math.sqrt(dx * dx + dy * dy)
      local gray = math.abs(r - g) < 12 and math.abs(g - b) < 12
      -- 회색 날만 빛나는 줄을 돌려서 도는 것처럼 (받침판 두 줄과 가운데 나사는 그대로)
      if gray and d > 1.2 and d < 7.6 and r > 90 and not (y == 22 or y == 23) then
        local s = math.sin(2 * (math.atan(dy, dx) - a0))
        if s > 0.55 then c = C(236, 236, 236) elseif s < -0.5 then c = C(136, 136, 140) else c = C(168, 168, 172) end
      end
      put(m, x + 14, y + 41 + down, c)   -- 손잡이 구멍이 앞으로 뻗은 손에
    end
  end end
  frames[i + 1] = m; times[i + 1] = 40
  -- 몸: 도끼 동작에서 팔을 앞으로 뻗은 그림. 윗몸만 톱과 같이 떨림
  local body = Image { fromFile = FR .. "axe_6.png" }
  local o = Image(50, 50, ColorMode.RGB)
  for y = 0, 49 do for x = 0, 49 do put(o, x, y, get(body, x, y < 40 and y - down or y)) end end
  o:saveAs(FR .. "circular_saw_" .. i .. ".png")
end
save(W .. "circular_saw.aseprite", frames, times, 96)

-- ================= 이펙트 (64x64, 왼쪽을 보고 그림. 가운데가 맞는 자리) =================
math.randomseed(7)
local function chips(n, colors, speedMin, speedMax, sizeMax)
  local list = {}
  for i = 1, n do
    local a = math.rad(math.random(20, 160))
    local v = speedMin + (speedMax - speedMin) * math.random()
    list[i] = { vx = math.cos(a) * v, vy = -math.sin(a) * v, c = colors[math.random(#colors)], s = math.random(sizeMax), life = math.random(4, 7) }
  end
  return list
end
-- 톱: 나뭇조각이 위로 튀었다가 떨어짐 + 톱밥
local wood = { C(255, 226, 164), C(224, 166, 96), C(173, 109, 56), C(118, 58, 28) }
local list = chips(34, wood, 2.5, 7, 3)
frames, times = {}, {}
for f = 1, 7 do
  local m = Image(64, 64, ColorMode.RGB)
  for _, p in ipairs(list) do
    if f <= p.life then
      local x = math.floor(32 + p.vx * f * 0.8 + 0.5); local y = math.floor(34 + p.vy * f * 0.85 + 0.62 * f * f + 0.5)
      put(m, x, y, p.c)
      if p.s > 1 then put(m, x + 1, y, p.c); put(m, x, y + 1, p.c); put(m, x + 1, y + 1, wood[4]) end
      if p.s > 2 then if f % 2 == 0 then put(m, x + 2, y, p.c); put(m, x + 2, y + 1, wood[4]) else put(m, x, y - 1, p.c); put(m, x + 1, y - 1, p.c) end end
    end
  end
  -- 퍼지는 톱밥 구름
  if f <= 4 then
    for k = 1, 16 do
      local a = k * 0.39 + f; local d = 3 + f * 2.6
      put(m, math.floor(32 + math.cos(a) * d + 0.5), math.floor(35 + math.sin(a) * d * 0.45 + 0.5), k % 2 == 0 and wood[1] or wood[2])
    end
  end
  if f <= 3 then   -- 톱날이 지나간 자국
    for x = -12, 12 do
      local k = math.abs(x)
      if k < 14 - f * 3 then put(m, 32 + x, 35, C(255, 236, 190)) end
      if k < 12 - f * 3 then put(m, 32 + x, 34, C(255, 255, 255)); put(m, 32 + x, 33, C(255, 255, 255)) end
    end
  end
  frames[f] = m; times[f] = 55
end
save(FX .. "saw_chips_fx.aseprite", frames, times, 64)

-- 원형 톱: 도는 날 모양의 빛 고리 + 불꽃
local fire = { C(255, 255, 255), C(255, 240, 150), C(255, 200, 70), C(240, 130, 40) }
list = chips(30, fire, 4, 9, 2)
frames, times = {}, {}
for f = 1, 6 do
  local m = Image(64, 64, ColorMode.RGB)
  -- 소용돌이치는 날 자국 세 갈래 (끝으로 갈수록 가늘게)
  if f <= 5 then
    for arm = 0, 2 do for k = 0, 26 do
      local a = arm * 2.094 + f * 0.9 + k * 0.055
      local d = 5 + f * 1.7
      local thick = math.max(0, (k / 26) * (3.4 - f * 0.55))
      for q = 0, math.floor(thick) do
        put(m, math.floor(32 + math.cos(a) * (d - q) + 0.5), math.floor(32 + math.sin(a) * (d - q) + 0.5), q == 0 and C(255, 255, 255) or C(196, 226, 232))
      end
    end end
  end
  for _, p in ipairs(list) do
    if f <= p.life then
      local x = 32 + p.vx * f * 0.75; local y = 32 + p.vy * f * 0.75 + 0.45 * f * f
      for q = 0, p.s do put(m, math.floor(x - p.vx * 0.13 * q + 0.5), math.floor(y - p.vy * 0.13 * q + 0.5), fire[math.min(4, q + (f > 3 and 3 or 1))]) end
      put(m, math.floor(x + 1.5), math.floor(y + 0.5), p.c)
    end
  end
  frames[f] = m; times[f] = 45
end
save(FX .. "circular_spark_fx.aseprite", frames, times, 64)

-- ================= 기술 아이콘 (레벨 숫자는 전기톱 아이콘 것을 그대로) =================
for name, img in pairs({ saw = saw, circular_saw = load(W .. "Source/circular_saw_art.aseprite") }) do
  local s = app.open(IC .. "chainsaw.aseprite")
  for _, l in ipairs(s.layers) do if l.name == "Layer 1" then l:cel(1).image = img; l:cel(1).position = Point(0, 0) end end
  s:saveAs(IC .. name .. ".aseprite"); s:close(); print(name)
end
