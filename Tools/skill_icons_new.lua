-- 테크 트리 기술 아이콘 그리기 (다른 기술과 그림이 겹치던 것들).
--   aseprite -b --script Tools/skill_icons_new.lua   → Tools/icon_source/<이름>.aseprite (밑그림)
--   그다음 Tools/skill_icons_game.lua, Tools/skill_icon_cut.lua 를 차례로 돌리면 게임용 PNG가 나와요. 레벨 숫자 레이어는 boot.aseprite 것을 씀.
-- 손으로 고친 뒤에 이 스크립트를 다시 돌리면 덮어쓰니까 조심.
local DIR = "Tools/icon_source/"   -- 밑그림. 게임용은 skill_icons_game.lua 가 만듦
local pc = app.pixelColor
local img
local function C(h) return pc.rgba(tonumber(h:sub(1, 2), 16), tonumber(h:sub(3, 4), 16), tonumber(h:sub(5, 6), 16)) end
local function P(x, y, c) if x >= 0 and y >= 0 and x < 32 and y < 32 then img:drawPixel(x, y, C(c)) end end
local function R(x, y, w, h, c) for j = y, y + h - 1 do for i = x, x + w - 1 do P(i, j, c) end end end
local function O(cx, cy, rx, ry, c) for y = 0, 31 do for x = 0, 31 do if ((x - cx) / rx) ^ 2 + ((y - cy) / ry) ^ 2 <= 1 then P(x, y, c) end end end end
local function G(p, c)   -- 다각형 {x,y, x,y, ...}
  local n = #p / 2
  for y = 0, 31 do for x = 0, 31 do
    local inside, j = false, n
    for i = 1, n do
      local xi, yi, xj, yj = p[i * 2 - 1], p[i * 2], p[j * 2 - 1], p[j * 2]
      if (yi > y) ~= (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi) + xi then inside = not inside end
      j = i
    end
    if inside then P(x, y, c) end
  end end
end
local function L(x0, y0, x1, y1, w, c)   -- 굵은 선
  local n = math.max(math.abs(x1 - x0), math.abs(y1 - y0)) * 2
  for i = 0, n do local x, y = x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n
    for b = 0, w - 1 do for a = 0, w - 1 do P(math.floor(x + a + 0.5), math.floor(y + b + 0.5), c) end end end
end
local function outline(c)
  local src = img:clone()
  for y = 0, 31 do for x = 0, 31 do if pc.rgbaA(src:getPixel(x, y)) == 0 then
    for _, d in ipairs{ { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } } do local a, b = x + d[1], y + d[2]
      if a >= 0 and b >= 0 and a < 32 and b < 32 and pc.rgbaA(src:getPixel(a, b)) > 0 then P(x, y, c) break end end
  end end end
end
local function base(name)   -- 이미 있는 아이콘 그림
  local s = app.open(DIR .. name .. ".aseprite"); local m = Image(32, 32, ColorMode.RGB)
  for _, l in ipairs(s.layers) do if l.name == "Layer 1" then local c = l:cel(1); m:drawImage(c.image, c.position) end end
  s:close(); return m
end
local function star(cx, cy, n, a, b, c) local p = {}
  for i = 0, n * 2 - 1 do local r = i % 2 == 0 and a or b; local t = math.pi * i / n - math.pi / 2; p[#p + 1] = cx + math.cos(t) * r; p[#p + 1] = cy + math.sin(t) * r end
  G(p, c) end
local function disc(cx, cy, r, teeth)
  star(cx, cy, teeth, r + 2, r - 1, "9aa3ad"); O(cx, cy, r - 1, r - 1, "c9d1d8"); O(cx + 1, cy + 1, r - 3, r - 3, "aab3bc"); O(cx - 1, cy - 1, r - 4, r - 4, "dfe5ea")
end
local DARK = "3b1d16"

local icons = {
  -- 날 갈기: 숫돌 위에서 불꽃 튀는 날
  whetstone = function()
    G({ 2, 21, 7, 16, 28, 16, 23, 21 }, "b9c0c7"); G({ 2, 21, 23, 21, 23, 27, 2, 27 }, "7d868f"); G({ 23, 21, 28, 16, 28, 22, 23, 27 }, "5e666f"); R(4, 23, 6, 1, "98a1aa")
    G({ 8, 15, 22, 3, 26, 7, 14, 17 }, "dfe5ea"); G({ 11, 16, 25, 5, 27, 8, 14, 18 }, "9aa3ad"); L(24, 3, 28, 0, 3, "a8562c")
    outline(DARK)
    for _, s in ipairs{ { 5, 12 }, { 3, 8 }, { 8, 6 }, { 1, 14 } } do P(s[1], s[2], "ffd23e"); P(s[1] + 1, s[2], "ff9a2e"); P(s[1], s[2] - 1, "fff2a8") end
  end,
  -- 묵직한 한 방: 쾅 터지는 별 앞의 큰 도끼
  heavy = function()
    star(15, 15, 9, 15, 9, "f08a24"); star(15, 15, 9, 12, 7, "ffd23e"); star(15, 15, 9, 7, 4, "fff2a8"); outline("9c3b1b")
    img:drawImage(base("greataxe"), Point(1, 1))
  end,
  -- 강한 엔진: 톱니바퀴와 번개
  engine = function()
    for i = 0, 7 do local t = math.pi * i / 4; local x, y = 14 + math.cos(t) * 11, 14 + math.sin(t) * 11; O(x, y, 2.9, 2.9, "7d868f") end
    O(14, 14, 10.5, 10.5, "7d868f"); O(13.5, 13.5, 9, 9, "b9c0c7"); O(14, 14, 6.5, 6.5, "5e666f"); outline(DARK)
    G({ 17, 3, 8, 16, 13, 16, 10, 26, 21, 12, 15, 12, 20, 3 }, "ffd23e"); L(17, 4, 11, 13, 1, "fff2a8")
    local bolt = { [C("ffd23e")] = true, [C("fff2a8")] = true }; local src = img:clone()
    for y = 1, 30 do for x = 1, 30 do if not bolt[src:getPixel(x, y)] and (bolt[src:getPixel(x + 1, y)] or bolt[src:getPixel(x - 1, y)] or bolt[src:getPixel(x, y + 1)] or bolt[src:getPixel(x, y - 1)]) then P(x, y, DARK) end end end
  end,
  -- 톱니 세우기: 뾰족하게 선 톱니
  teeth = function()
    R(2, 16, 26, 9, "b9c0c7"); R(2, 22, 26, 3, "8c959e"); R(4, 18, 20, 1, "eef2f5")
    for i = 0, 3 do local x = 2 + i * 6.5; G({ x, 16, x + 3.2, 6, x + 6.5, 16 }, "b9c0c7"); G({ x + 1, 16, x + 3.2, 7, x + 3.4, 16 }, "eef2f5") end
    outline(DARK)
    for _, s in ipairs{ { 11, 3 }, { 24, 3 } } do local x, y = s[1], s[2]; R(x - 2, y, 5, 1, "ffb52e"); R(x, y - 2, 1, 5, "ffb52e"); P(x, y, "fff2a8") end
  end,
  -- 톱날 관리: 둥근 톱날과 렌치
  blade_care = function()
    disc(12, 12, 10, 14); O(12, 12, 2, 2, "5e666f"); outline(DARK)
    local back = img; img = Image(32, 32, ColorMode.RGB)
    L(11, 25, 22, 14, 3, "d9482f"); L(11, 25, 22, 14, 1, "f58a5c"); O(24.5, 12, 5, 5, "d9482f"); G({ 24, 13, 26, 5, 32, 5, 32, 11 }, "000000"); O(10.5, 26, 3.4, 3.4, "d9482f")
    for y = 0, 31 do for x = 0, 31 do if img:getPixel(x, y) == C("000000") then img:drawPixel(x, y, 0) end end end
    outline(DARK); back:drawImage(img, Point(0, 0)); img = back
  end,
  -- 바람처럼: 소용돌이 바람
  wind = function()
    local function curl(x0, y, x1, r, up)
      L(x0, y, x1, y, 2, "bfe9f5"); local s = up and -1 or 1
      for i = 0, 40 do local t = math.pi * 1.45 * i / 40; local x, z = x1 + math.sin(t) * r, y + s * (r - math.cos(t) * r); R(math.floor(x + 0.5), math.floor(z + 0.5), 2, 2, "bfe9f5") end
      L(x0, y, x1 - 1, y, 1, "ffffff")
    end
    curl(4, 12, 15, 4, true); curl(1, 16, 22, 5, true); curl(5, 20, 14, 3.5, false); outline("2f7f9c")
  end,
  -- 가벼운 신발: 날개 달린 운동화
  boot = function()
    -- 몸통 (발목 → 발등 → 앞코)
    G({ 9, 9, 16, 9, 17, 13, 22, 15, 25, 18, 25, 21, 8, 21 }, "d9482f"); R(8, 19, 17, 2, "b3352a")
    G({ 20, 14.5, 25, 17.5, 25, 21, 19, 21 }, "f7e3c0"); L(21, 16, 22, 17, 1, "ffffff")
    R(9, 8, 8, 2, "f7e3c0")
    -- 밑창
    R(7, 21, 19, 2, "f4f1ea"); R(7, 22, 19, 1, "b9c0c7")
    -- 끈
    L(14, 12, 16, 11, 1, "ffffff"); L(15, 14, 18, 13, 1, "ffffff")
    outline(DARK)
    -- 날개
    local back = img; img = Image(32, 32, ColorMode.RGB)
    G({ 13, 17, 10, 19, 6, 17, 2, 8, 6, 10, 5, 5, 10, 9, 13, 13 }, "ffffff"); G({ 13, 17, 10, 19, 6, 17, 5, 14, 9, 15 }, "bfe0f0")
    L(4, 10, 8, 14, 1, "bfe0f0"); L(7, 8, 10, 12, 1, "bfe0f0")
    outline(DARK); back:drawImage(img, Point(2, 1)); img = Image(32, 32, ColorMode.RGB); img:drawImage(back, Point(-1, 1))
  end,
  -- 나무꾼 체력: 하트
  heart = function()
    O(9.5, 10.5, 6.6, 6.6, "e23b3b"); O(20.5, 10.5, 6.6, 6.6, "e23b3b"); G({ 3.2, 12, 26.8, 12, 15.5, 27, 14.5, 27 }, "e23b3b")
    G({ 26.6, 11, 27, 13, 15.5, 27, 14, 25 }, "b3262f"); O(8, 8.5, 2.6, 2.2, "ff9a94"); P(7, 7, "ffffff"); P(8, 7, "ffffff"); outline(DARK)
  end,
  -- 긴 팔: 용수철에 달린 권투 장갑
  long_arm = function()
    for i = 0, 3 do local x, y = 2 + i * 3, 27 - i * 3; L(x, y - 4, x + 4, y, 2, i % 2 == 0 and "b9c0c7" or "8c959e") end
    outline(DARK)
    local back = img; img = Image(32, 32, ColorMode.RGB)
    G({ 10, 14, 15, 9, 22, 16, 17, 21 }, "fff2d8"); G({ 12, 16, 13, 15, 18, 20, 17, 21 }, "d8c4a0")
    O(21.5, 9.5, 8.4, 8.4, "b3262f"); O(20.8, 8.8, 7.6, 7.6, "e2452b"); O(15.5, 8, 3.6, 4.4, "e2452b"); L(18, 6, 18, 12, 1, "8e1c26"); L(15, 13, 18, 12, 1, "8e1c26")
    O(23.5, 5.5, 2.6, 1.8, "ff8a7a"); outline(DARK); back:drawImage(img, Point(0, 0)); img = back
  end,
  -- 나무 보따리: 나무 그림이 있는 자루
  sack = function()
    G({ 8, 2, 12, 4, 15, 2, 18, 4, 22, 2, 19, 9, 11, 9 }, "d8b47c"); O(15, 19, 12.4, 10.4, "d8b47c"); O(18, 21, 9, 8, "c09a60"); O(14.5, 18.5, 10, 9, "d8b47c"); R(10, 8, 10, 3, "b3262f"); R(10, 8, 10, 1, "e2452b")
    R(13, 20, 3, 6, "8f5130"); G({ 14.5, 11, 21, 21, 8, 21 }, "3f8f3c"); G({ 14, 12, 15, 20, 9, 20 }, "6fc44a"); outline(DARK)
  end,
  -- 흥정의 달인: 쌓인 코인
  coins = function()
    local function coin(x, y) O(x, y + 2, 7, 3.4, "c98a1e"); O(x, y, 7, 3.4, "ffd23e"); O(x, y, 4.4, 1.8, "f0a92a"); R(x - 4, y - 2, 4, 1, "fff2a8") end
    local function stack(x, y, n) local back = img; img = Image(32, 32, ColorMode.RGB); for i = 0, n - 1 do coin(x, y - i * 4)
        if i < n - 1 then for k = -6, 6 do P(x + k, y - i * 4 - 1 + math.floor(2 * math.sqrt(1 - (k / 7) ^ 2) + 0.5), "8a5a14") end end end
      outline(DARK); back:drawImage(img, Point(0, 0)); img = back end
    stack(20, 19, 3); stack(10, 24, 5)
  end,
  -- 단골 우대: 왕관
  crown = function()
    G({ 3, 7, 9, 14, 14.5, 3, 20, 14, 26, 7, 24, 23, 5, 23 }, "ffd23e"); G({ 20, 14, 26, 7, 24, 23, 17, 23 }, "f0a92a"); R(5, 20, 20, 4, "f0a92a"); R(5, 20, 20, 1, "fff2a8")
    O(3, 6, 1.6, 1.6, "ffd23e"); O(14.5, 3, 1.9, 1.9, "ffd23e"); O(26, 6, 1.6, 1.6, "ffd23e"); outline(DARK)
    O(14.5, 15, 2.2, 2.6, "d9363c"); P(14, 14, "ff9a94"); P(9, 22, "3aa0d8"); P(10, 22, "3aa0d8"); P(19, 22, "3aa0d8"); P(20, 22, "3aa0d8")
  end,
  -- 급소 노리기: 과녁과 화살
  target = function()
    O(13, 16, 11.5, 11.5, "d9363c"); O(13, 16, 8.6, 8.6, "f7efe0"); O(13, 16, 5.8, 5.8, "d9363c"); O(13, 16, 2.8, 2.8, "f7efe0"); outline(DARK)
    local back = img; img = Image(32, 32, ColorMode.RGB)
    L(14, 15, 25, 4, 1, "c98a4b"); L(15, 15, 26, 4, 1, "a8562c"); G({ 23, 2, 27, 0, 27, 5, 31, 4, 28, 9, 23, 7 }, "5cc04a"); outline(DARK); back:drawImage(img, Point(0, 0)); img = back
  end,
  -- 장작 패기: 도끼에 두 쪽으로 갈라지는 통나무
  split_log = function()
    G({ 1, 14, 8, 10, 15, 26, 7, 29 }, "a8562c"); G({ 6, 11, 11, 11, 15, 26, 11, 27.5 }, "f0c585"); L(4, 17, 8, 26, 1, "7e3d1e")
    G({ 29, 14, 22, 10, 15, 26, 23, 29 }, "a8562c"); G({ 24, 11, 19, 11, 15, 26, 19, 27.5 }, "f0c585"); L(26, 17, 22, 26, 1, "7e3d1e"); outline(DARK)
    local back = img; img = Image(32, 32, ColorMode.RGB)
    L(17, 7, 28, 2, 2, "c98a4b"); G({ 10, 3, 19, 3, 18, 13, 15, 19, 12, 13 }, "b9c0c7"); G({ 12, 11, 18, 11, 15, 19 }, "eef2f5"); outline(DARK); back:drawImage(img, Point(0, 0)); img = back
  end,
  -- 회전 베기: 빙 도는 화살표 속의 양날 도끼
  spin = function()
    for i = 0, 100 do local a = math.rad(-65 + i * 2.8); O(15 + math.cos(a) * 11.6, 16 + math.sin(a) * 11.6, 1.8, 1.8, "58b8e8") end
    for i = 0, 100 do local a = math.rad(-65 + i * 2.8); P(math.floor(15 + math.cos(a) * 12), math.floor(16 + math.sin(a) * 12), "d8f4ff") end
    G({ 15, 1, 3, 3, 12, 13 }, "58b8e8"); outline("1d4a66")
    local back = img; img = Image(32, 32, ColorMode.RGB)
    R(14, 8, 3, 16, "a8562c"); G({ 14, 11, 8, 8, 8, 19, 14, 16 }, "d5dbe0"); G({ 17, 11, 23, 8, 23, 19, 17, 16 }, "9aa3ac"); R(13, 11, 5, 5, "7d868f"); outline(DARK); back:drawImage(img, Point(0, 0)); img = back
  end,
  -- 튼튼한 손잡이: 방패
  shield = function()
    G({ 3, 5, 14.5, 2, 26, 5, 25, 17, 14.5, 28, 4, 17 }, "b9c0c7"); G({ 6, 7.5, 14.5, 5, 23, 7.5, 22, 16, 14.5, 24.5, 7, 16 }, "3f7fd0"); G({ 14.5, 5, 23, 7.5, 22, 16, 14.5, 24.5 }, "2f62ac")
    R(13, 8, 3, 12, "ffd23e"); R(9, 11, 11, 3, "ffd23e"); outline(DARK)
  end,
  -- 터보 엔진: 불꽃
  flame = function()
    G({ 15, 1, 20, 9, 23, 7, 26, 17, 24, 24, 18, 28, 11, 28, 5, 24, 3, 17, 7, 9, 10, 12 }, "e2452b"); G({ 15, 8, 19, 15, 22, 15, 22, 21, 18, 27, 11, 27, 7, 21, 8, 15, 11, 17 }, "ff9a2e"); G({ 14.5, 15, 18, 21, 17, 26, 12, 26, 11, 21 }, "ffe27a"); outline(DARK)
  end,
  -- 기름칠: 주둥이가 긴 기름통
  oil = function()
    for i = 0, 30 do local a = math.rad(100 + i * 5.4); O(6 + math.cos(a) * 4.5, 20 + math.sin(a) * 5, 1, 1, "7d868f") end
    G({ 8, 15, 17, 15, 21, 28, 4, 28 }, "d9363c"); G({ 14, 15, 17, 15, 21, 28, 15, 28 }, "b3262f"); G({ 10, 10, 15, 10, 17, 15, 8, 15 }, "b9c0c7"); L(13, 10, 24, 3, 2, "b9c0c7"); R(7, 20, 9, 4, "ffd23e"); outline(DARK)
    local back = img; img = Image(32, 32, ColorMode.RGB); G({ 27, 6, 30, 12, 29, 15, 25, 15, 24, 12 }, "f0a92a"); P(26, 12, "fff2a8"); outline(DARK); back:drawImage(img, Point(0, 0)); img = back
  end,
  -- 번개 걸음: 번개 무늬 장화와 바람 줄
  wings = function()
    G({ 11, 2, 22, 2, 22, 17, 28, 19, 30, 22, 30, 26, 11, 26 }, "3f7fd0"); G({ 11, 2, 14, 2, 14, 26, 11, 26 }, "7db8f2"); G({ 19, 17, 22, 17, 28, 19, 30, 22, 30, 25, 20, 25 }, "2f62ac")
    R(10, 2, 13, 4, "fff2d8"); R(10, 5, 13, 1, "d8c4a0"); R(10, 25, 21, 3, "5b3a26"); outline(DARK)
    G({ 19, 7, 14, 15, 17, 15, 15, 22, 22, 13, 18.5, 13, 21, 7 }, "ffd23e")
    R(2, 8, 6, 2, "58b8e8"); R(0, 14, 8, 2, "58b8e8"); R(3, 20, 5, 2, "58b8e8")
  end,
  -- 살금살금: 고양이 발바닥
  footprint = function()
    O(15, 22, 8.4, 6.4, "8f6bd0"); O(10, 24, 4.4, 4.4, "8f6bd0"); O(20, 24, 4.4, 4.4, "8f6bd0")
    O(5, 14, 3.4, 4.4, "8f6bd0"); O(11, 7, 3.4, 4.6, "8f6bd0"); O(19, 7, 3.4, 4.6, "8f6bd0"); O(25, 14, 3.4, 4.4, "8f6bd0")
    O(12.5, 19.5, 3.6, 2, "c9b4f5"); O(4.5, 12.5, 1.5, 1.8, "c9b4f5"); O(10.5, 5.5, 1.5, 1.8, "c9b4f5"); O(18.5, 5.5, 1.5, 1.8, "c9b4f5"); O(24.5, 12.5, 1.5, 1.8, "c9b4f5"); outline("37235e")
  end,
  -- 거인의 힘: 빨갛게 타오르는 위 화살표
  power = function()
    G({ 14.5, 1, 26, 13, 20, 13, 20, 21, 9, 21, 9, 13, 3, 13 }, "e2452b"); G({ 14.5, 4, 21, 11, 17, 11, 17, 19, 12, 19, 12, 11, 8, 11 }, "ff9a5c"); R(9, 23, 11, 3, "e2452b"); R(9, 23, 11, 1, "ff9a5c"); outline(DARK)
  end,
  -- 세계수의 축복: 금빛 나무
  world_tree = function()
    R(13, 15, 5, 11, "b06d3c"); R(16, 15, 2, 11, "8f5130"); G({ 7, 28, 13, 22, 18, 22, 24, 28 }, "b06d3c"); outline(DARK)
    local back = img; img = Image(32, 32, ColorMode.RGB)
    O(8, 13, 6, 5, "e0a92a"); O(23, 13, 6, 5, "e0a92a"); O(15.5, 8, 8, 6.5, "ffd23e"); O(13, 6, 4, 3, "fff2a8"); O(7, 11, 2.6, 2, "ffe27a"); O(21, 11, 2.6, 2, "ffe27a"); outline(DARK)
    back:drawImage(img, Point(0, 0)); img = back
  end,
  -- 새싹 돌보기
  sprout = function()
    O(15, 25, 10, 3.6, "8f5130"); O(14, 24, 7, 2, "b06d3c"); L(14, 13, 14, 23, 2, "5cc04a")
    G({ 14, 14, 11, 6, 2, 4, 3, 11, 8, 15 }, "8fdc54"); G({ 14, 14, 3, 5, 3, 11, 8, 15 }, "5cc04a"); G({ 16, 12, 19, 4, 28, 1, 27, 9, 22, 13 }, "8fdc54"); G({ 16, 12, 27, 3, 27, 9, 22, 13 }, "5cc04a"); outline("234a2c")
  end,
  -- 풍년: 빨간 사과
  apple = function()
    O(10.5, 18.5, 8.4, 9.4, "b3262f"); O(19.5, 18.5, 8.4, 9.4, "b3262f"); O(10, 17.5, 7.8, 8.6, "e23a3a"); O(17.5, 17.5, 7.8, 8.6, "e23a3a")
    G({ 11, 8, 20, 8, 15.5, 12 }, "8e1c26"); O(7.5, 14, 2, 3, "ff9a94"); P(6, 18, "ff9a94")
    L(15, 4, 15, 10, 2, "7e4a2a"); O(21, 5, 4.6, 2.8, "6fc44a"); L(18, 6, 24, 4, 1, "3f8f3c"); outline(DARK)
  end,
  -- 행운의 클로버
  clover = function()
    L(15, 16, 19, 27, 2, "3f8f3c")
    for _, c in ipairs{ { 9, 9 }, { 20, 9 }, { 9, 19 }, { 20, 19 } } do local x, y = c[1], c[2]; O(x - 1.6, y, 4, 4.4, "5cc04a"); O(x + 1.6, y, 4, 4.4, "5cc04a"); O(x - 1.5, y - 1.5, 1.8, 1.6, "a4e05a") end
    O(14.5, 14, 2, 2, "3f8f3c"); outline("1f4a28")
  end,
  -- 보물 상자
  chest = function()
    R(3, 14, 24, 12, "a8562c"); R(3, 22, 24, 4, "8a4422"); G({ 3, 14, 3, 9, 7, 5, 23, 5, 27, 9, 27, 14 }, "c4733a"); R(5, 6, 20, 2, "dc9150")
    R(6, 5, 3, 21, "ffd23e"); R(21, 5, 3, 21, "ffd23e"); R(3, 13, 24, 2, "f0a92a"); R(12, 11, 6, 7, "ffd23e"); R(14, 13, 2, 3, DARK); outline(DARK)
  end,
  -- 선물 꾸러미
  gift = function()
    R(4, 14, 22, 13, "e2452b"); R(17, 14, 9, 13, "b3262f"); R(2, 9, 26, 5, "ff8a6a"); R(12, 9, 5, 18, "ffd23e"); O(9, 5.5, 4.6, 3, "ffd23e"); O(20, 5.5, 4.6, 3, "ffd23e"); O(9, 5.5, 2, 1, "c98a1e"); O(20, 5.5, 2, 1, "c98a1e"); O(14.5, 7, 2.4, 2.4, "f0a92a"); outline(DARK)
  end,
  -- 공격 범위: 네 방향으로 넓어지는 화살표
  range = function()
    R(14, 6, 3, 6, "4f9be0"); R(14, 19, 3, 6, "4f9be0"); R(6, 14, 6, 3, "4f9be0"); R(19, 14, 6, 3, "4f9be0")
    for i = 0, 5 do R(15 - i, 1 + i, 1 + i * 2, 1, "4f9be0"); R(15 - i, 29 - i, 1 + i * 2, 1, "4f9be0"); R(1 + i, 15 - i, 1, 1 + i * 2, "4f9be0"); R(29 - i, 15 - i, 1, 1 + i * 2, "4f9be0") end
    R(14, 5, 1, 7, "9fd0fa"); R(14, 19, 1, 6, "9fd0fa"); R(5, 14, 7, 1, "9fd0fa"); R(19, 14, 6, 1, "9fd0fa"); O(15, 15, 2.3, 2.3, "ffd23e"); outline("1d3a66")
  end,
  -- 튼튼한 다리: 반바지와 운동화를 신은 다리
  leg = function()
    G({ 6, 13, 18, 13, 16, 25, 8, 25 }, "f7bd94"); G({ 13, 13, 18, 13, 16, 25, 13, 25 }, "e39a72")
    G({ 4, 2, 20, 2, 20, 14, 5, 14 }, "3f7fd0"); G({ 14, 2, 20, 2, 20, 14, 15, 14 }, "2f62ac"); R(5, 12, 15, 2, "9fd0fa")
    R(8, 20, 9, 4, "ffffff"); R(8, 21, 9, 1, "d9363c"); G({ 7, 23, 17, 23, 18, 29, 1, 29, 1, 26, 5, 25 }, "d9363c"); R(1, 28, 17, 2, "ffffff"); outline(DARK)
  end,
  -- 버티기: 역기 (긴 봉에 둥근 추)
  barbell = function()
    R(0, 13, 31, 3, "b9c0c7"); R(0, 13, 31, 1, "eef2f5")
    for k = 0, 1 do local function X(x, w) return k == 0 and x or 31 - x - w end
      R(X(6, 4), 4, 4, 21, "d9363c"); R(X(6, 4), 5, 1, 19, "ff7a6a"); R(X(2, 3), 8, 3, 13, "4d5763"); R(X(2, 3), 9, 1, 11, "7d868f"); R(X(11, 1), 11, 1, 7, "4d5763") end
    outline(DARK)
  end,
  -- 상점 할인: 빨간 가격표
  tag = function()
    G({ 1, 14.5, 9, 5, 28, 5, 28, 24, 9, 24 }, "e2452b"); R(10, 5, 18, 2, "ff8a6a"); R(9, 22, 19, 2, "b3262f"); O(7, 14.5, 2, 2, "fff2d8")
    O(14.5, 10.5, 2.6, 2.6, "ffffff"); O(14.5, 10.5, 1, 1, "e2452b"); O(22, 18, 2.6, 2.6, "ffffff"); O(22, 18, 1, 1, "e2452b"); L(14, 20, 23, 9, 2, "ffffff"); outline(DARK)
  end,
}
for name, draw in pairs(icons) do
  img = Image(32, 32, ColorMode.RGB); draw()
  local s = app.open(DIR .. "boot.aseprite")
  for _, l in ipairs(s.layers) do if l.name == "Layer 1" then s:newCel(l, 1, img, Point(0, 0)) end end
  s:saveAs(DIR .. name .. ".aseprite"); s:close()
end
