-- 톱·원형 톱 그림 한 장으로 무기 동작과 몸 동작을 만듭니다 (이펙트는 Tools/saw_fx.lua). 사용법 (프로젝트 폴더에서):
--   /Applications/Aseprite.app/Contents/MacOS/aseprite -b --script Tools/saw_weapons.lua
--
-- 원본: Assets/Art/Weapons/Source/saw_art.aseprite, circular_saw_art.aseprite (32x32, 여기를 고치고 다시 돌리면 됨)
-- 결과: Assets/Art/Weapons/saw.aseprite, circular_saw.aseprite (96x96, 몸과 캔버스 가운데가 같음)
--       Assets/Art/Character/Frames/saw_N.png, circular_saw_N.png (50x50, 무기와 프레임이 1:1)
--       Assets/Art/UI/SkillIcons/saw.aseprite, circular_saw.aseprite (기술 아이콘)
local W, FR, IC = "Assets/Art/Weapons/", "Assets/Art/Character/Frames/", "Assets/Art/UI/SkillIcons/"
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

-- ================= 기술 아이콘 (레벨 숫자는 전기톱 아이콘 것을 그대로) =================
for name, img in pairs({ saw = saw, circular_saw = load(W .. "Source/circular_saw_art.aseprite") }) do
  local s = app.open(IC .. "chainsaw.aseprite")
  for _, l in ipairs(s.layers) do if l.name == "Layer 1" then l:cel(1).image = img; l:cel(1).position = Point(0, 0) end end
  s:saveAs(IC .. name .. ".aseprite"); s:close(); print(name)
end
