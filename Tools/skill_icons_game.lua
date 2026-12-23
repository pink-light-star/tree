-- 테크 트리 기술 아이콘 만들기: 게임에 나오는 그림(무기, 주인공, 통나무, 상인)을 그대로 쓰고
-- 왼쪽 위 작은 표시로 무엇이 좋아지는지 구분해요.
--   UP 빨강 = 공격력, FAST 노랑 = 속도, WIDE 파랑 = 범위, PLUS 초록 = 내구도·개수, DOWN = 값 내리기, TWO = 2배
-- 사용법 (프로젝트 폴더에서):
--   aseprite -b --script Tools/skill_icons_game.lua   → Assets/Art/UI/SkillIcons/<이름>.aseprite
--   그다음 Tools/skill_icon_cut.lua 를 돌리면 게임용 PNG가 나와요.
-- 밑그림은 Tools/icon_source 에 있어요. 손으로 고친 뒤 다시 돌리면 덮어쓰니까 조심.
local ART, SRC, OUT = "Assets/Art/", "Tools/icon_source/", "Assets/Art/UI/SkillIcons/"
local pc = app.pixelColor

-- 게임 그림(나무, 상점 판)에서 뽑은 색. 직접 그린 아이콘은 이 색으로만 바꿔서 게임과 어울리게 함
local PALETTE = {
  { 58, 32, 26 }, { 117, 60, 34 }, { 142, 82, 51 }, { 172, 108, 58 }, { 254, 215, 135 }, { 255, 246, 226 },
  { 155, 227, 123 }, { 63, 189, 115 }, { 24, 140, 126 }, { 27, 62, 72 },
  { 233, 152, 152 }, { 222, 52, 54 }, { 178, 32, 38 }, { 240, 180, 70 }, { 196, 144, 48 },
  { 205, 211, 220 }, { 142, 150, 162 }, { 78, 78, 84 }, { 151, 166, 214 },
}
local BADGE = {
  UP = { { 222, 52, 54 }, "...#...", "..###..", ".#####.", "#######", "..###..", "..###..", "..###.." },
  FAST = { { 240, 180, 70 }, "#..#...", "##.##..", ".##.##.", "..##.##", ".##.##.", "##.##..", "#..#..." },
  WIDE = { { 151, 166, 214 }, ".......", "..#.#..", ".##.##.", "#######", ".##.##.", "..#.#..", "......." },
  DOWN = { { 222, 52, 54 }, "..###..", "..###..", "..###..", "#######", ".#####.", "..###..", "...#..." },
  TWO = { { 240, 180, 70 }, ".......", "....###", "#.#...#", ".#..###", "#.#.#..", "....###", ".......", box = true },
  PLUS = { { 63, 189, 115 }, "..###..", "..###..", "#######", "#######", "#######", "..###..", "..###.." },
}
local function rgb(c) return pc.rgba(c[1], c[2], c[3]) end

local function outline(img, color)
  local src = img:clone()
  local function solid(x, y) return x >= 0 and y >= 0 and x < src.width and y < src.height and pc.rgbaA(src:getPixel(x, y)) > 0 end
  for y = 0, img.height - 1 do for x = 0, img.width - 1 do
    if not solid(x, y) and (solid(x - 1, y) or solid(x + 1, y) or solid(x, y - 1) or solid(x, y + 1)) then img:drawPixel(x, y, color) end
  end end
end

-- 밑그림의 그림 레이어
local function art(name, plain)
  local s = app.open(SRC .. name .. ".aseprite")
  local m = Image(32, 32, ColorMode.RGB)
  for _, l in ipairs(s.layers) do if l.name == "Layer 1" then local c = l:cel(1); m:drawImage(c.image, c.position) end end
  s:close()
  if name == "chainsaw" then for y = 6, 15 do for x = 0, 5 do m:drawPixel(x, y, 0) end end end   -- 옆에 떠 있는 연기 점 빼기
  if plain then return m end
  for p in m:pixels() do
    local v = p()
    if pc.rgbaA(v) < 128 then p(0) else
      local best, near = 1e9, nil
      for _, c in ipairs(PALETTE) do
        local r, g, b = pc.rgbaR(v) - c[1], pc.rgbaG(v) - c[2], pc.rgbaB(v) - c[3]
        local d = r * r * 0.3 + g * g * 0.59 + b * b * 0.3
        if d < best then best, near = d, c end
      end
      p(rgb(near))
    end
  end
  return m
end

-- 게임 그림의 한 장면에서 잘라 오기. from/rows: 그림이 있는 곳의 위에서 몇 줄째부터 몇 줄
local function scene(file, frame, from, rows, shift)
  local s = app.open(ART .. file)
  local whole = Image(s.width, s.height, ColorMode.RGB)
  whole:drawSprite(s, frame)
  local b = whole:shrinkBounds()
  s:close()
  local cut = Image(whole, Rectangle(b.x, b.y + from, b.width, math.min(rows, b.height - from)))
  local m = Image(32, 32, ColorMode.RGB)
  m:drawImage(cut, Point(math.floor((32 - cut.width) / 2) + (shift or 0), math.floor((32 - cut.height) / 2)))
  return m
end

-- 무기 두 개를 엇갈리게 (뒤의 것은 좌우로 뒤집어서)
local function crossed(back, front)
  local m = art(back, true)
  m:flip(FlipType.HORIZONTAL)
  m:drawImage(art(front, true), Point(0, 0))
  return m
end

-- 전기톱 + 설정 톱니바퀴 = 정비
local function repaired()
  local s = app.open("Assets/Art/UI/setting.aseprite")
  local whole = Image(s.width, s.height, ColorMode.RGB)
  whole:drawSprite(s, 1); s:close()
  local gear = Image(whole, whole:shrinkBounds())
  gear:resize(15, 15)
  local m = art("chainsaw", true)
  m:drawImage(gear, Point(16, 16))
  return m
end

-- 게임의 초록 나무를 아이콘 크기로
local function smallTree()
  local s = app.open(ART .. "Trees/Frames/tree1_idle_0.png")
  local whole = Image(s.width, s.height, ColorMode.RGB)
  whole:drawSprite(s, 1); s:close()
  local tree = Image(whole, whole:shrinkBounds())
  tree:resize(29, 31)
  local m = Image(32, 32, ColorMode.RGB)
  m:drawImage(tree, Point(1, 0))
  return m
end

-- 게임 코인을 여러 개. at = { x, y, x, y, ... }
local function coinPile(at)
  local coin = art("coin", true)
  coin = Image(coin, coin:shrinkBounds())
  local m = Image(32, 32, ColorMode.RGB)
  for i = 1, #at, 2 do m:drawImage(coin, Point(at[i], at[i + 1])) end
  return m
end

local function badge(img, name)
  local b = BADGE[name]
  local m = Image(9, 9, ColorMode.RGB)
  if b.box then m:clear(Color{ r = 58, g = 32, b = 26 }) end   -- 글자는 어두운 네모 위에
  for y = 1, 7 do for x = 1, 7 do if b[y + 1]:sub(x, x) == "#" then m:drawPixel(x, y, rgb(b[1])) end end end
  outline(m, rgb(PALETTE[1]))
  img:drawImage(m, Point(0, 0))
  return img
end

-- 휘두르기 자국: 오른쪽 반원만 (테두리를 둘러 종이 위에서도 보이게)
local function slash()
  local s = app.open(ART .. "Effects/slash.aseprite")
  local whole = Image(s.width, s.height, ColorMode.RGB)
  whole:drawSprite(s, 3); s:close()
  local b = whole:shrinkBounds()
  local m = Image(32, 32, ColorMode.RGB)
  m:drawImage(Image(whole, Rectangle(b.x + b.width - 29, b.y, 29, 27)), Point(1, 4))
  outline(m, rgb(PALETTE[1]))
  return m
end

local function both(back, front, a, b)
  local m = Image(32, 32, ColorMode.RGB)
  m:drawImage(back, a); m:drawImage(front, b)
  return m
end

-- 버티기: 쾅 튕기는 이펙트를 맞고도 서 있는 주인공
local function steady()
  local function cut(file, frame)
    local s = app.open(ART .. file)
    local whole = Image(s.width, s.height, ColorMode.RGB)
    whole:drawSprite(s, frame); s:close()
    return Image(whole, whole:shrinkBounds())
  end
  local man = cut("Character/Frames/idle_0.png", 1)
  local bang = cut("Effects/bang_fx.aseprite", 3)
  bang:resize(17, math.floor(bang.height * 17 / bang.width + 0.5))
  local m = Image(32, 32, ColorMode.RGB)
  m:drawImage(Image(man, Rectangle(0, 0, man.width, 31)), Point(0, 1))   -- 상반신만
  m:drawImage(bang, Point(15, 3))
  return m
end

local RUN, PUNCH = "Character/플레이어 run.aseprite", "Character/플레이어_attack_punch.aseprite"
local icons = {
  -- 갈래
  g_weapon = art("axe", true), g_body = art("muscle", true), g_coin = art("coin", true),
  -- 무기
  whetstone = badge(crossed("axe", "saw"), "UP"), target = badge(scene("Effects/bang_fx.aseprite", 3, 0, 32, 2), "TWO"), split_log = badge(art("axe", true), "FAST"), shield = badge(art("axe", true), "PLUS"),
  muscle = badge(scene(PUNCH, 5, 0, 31, 3), "FAST"),
  range = badge(slash(), "WIDE"),
  axe = badge(art("axe", true), "UP"),
  greataxe = badge(art("greataxe", true), "FAST"), heavy = badge(art("greataxe", true), "UP"), spin = badge(art("greataxe", true), "WIDE"),
  chainsaw = badge(art("chainsaw", true), "PLUS"), engine = badge(crossed("chainsaw", "chainsaw"), "PLUS"), flame = badge(repaired(), "PLUS"),
  saw = badge(art("saw", true), "FAST"), teeth = badge(art("saw", true), "UP"),
  circular_saw = badge(art("circular_saw", true), "UP"), blade_care = badge(art("circular_saw", true), "PLUS"), oil = badge(art("circular_saw", true), "FAST"),
  -- 능력치
  leg = scene(RUN, 5, 18, 29), wings = badge(scene(RUN, 1, 18, 29, 3), "FAST"),
  boot = badge(scene(RUN, 3, 18, 29, 3), "FAST"), run = art("run", true), wind = badge(scene(RUN, 1, 0, 31, 4), "FAST"),
  heart = badge(scene("Character/Frames/greataxe_4.png", 1, 0, 31, 4), "FAST"), barbell = steady(),
  long_arm = badge(scene(PUNCH, 3, 0, 31, 4), "WIDE"),
  power = badge(art("muscle", true), "UP"),
  footprint = scene("Character/Frames/pickup_3.png", 1, 0, 32),
  world_tree = smallTree(),
  -- 재화
  coin = art("coin", true), logs = art("logs", true), coins = coinPile({ 3, 11, 13, 5 }), tag = badge(coinPile({ 9, 9 }), "DOWN"),
  gift = badge(both(scene("Character/Frames/npc_0.png", 1, 0, 31, 4), coinPile({ 0, 14 }), Point(0, 0), Point(0, 0)), "DOWN"),
  sack = badge(scene("Trees/Frames/tree1_drop.png", 1, 0, 32, 1), "PLUS"),
  apple = badge(both(scene("Trees/Frames/tree2_drop.png", 1, 0, 32), scene("Trees/Frames/tree1_drop.png", 1, 0, 32), Point(3, -4), Point(-3, 4)), "TWO"),
  crown = scene("Character/Frames/npc_0.png", 1, 0, 31),
  sprout = badge(scene("Trees/Frames/tree1_death_5.png", 1, 0, 32, 1), "FAST"), clover = badge(coinPile({ 9, 9 }), "TWO"), chest = coinPile({ 8, 1, 1, 13, 15, 13 }),
}
for name, img in pairs(icons) do
  local s = app.open(SRC .. "boot.aseprite")   -- 레벨 숫자 레이어는 이 파일 것을 씀
  for _, l in ipairs(s.layers) do if l.name == "Layer 1" then s:newCel(l, 1, img, Point(0, 0)) end end
  s:saveAs(OUT .. name .. ".aseprite"); s:close()
end
