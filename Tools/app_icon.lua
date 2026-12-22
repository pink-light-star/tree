-- 게임(앱) 아이콘 만들기: 크림색 둥근 판 위에 초록 나무.
-- 사용법: aseprite -b --script-param tree=<나무 그림.png> --script-param out=<나오는 파일.png> --script Tools/app_icon.lua
local N, BOX, R, EDGE = 1024, 832, 184, 32   -- 전체 / 판 크기 / 모서리 둥글기 / 테두리
local tree = Image{ fromFile = app.params["tree"] }
local box = tree:shrinkBounds()
tree = Image(tree, box)
local pc = app.pixelColor
local out = Image(N, N, ColorMode.RGB)
local c, h = N / 2, BOX / 2

-- 둥근 네모 가장자리까지의 거리 (안쪽이 -)
local function dist(x, y, half, r)
  local dx, dy = math.abs(x + 0.5 - c) - (half - r), math.abs(y + 0.5 - c) - (half - r)
  return math.sqrt(math.max(dx, 0) ^ 2 + math.max(dy, 0) ^ 2) + math.min(math.max(dx, dy), 0) - r
end
for y = 0, N - 1 do
  for x = 0, N - 1 do
    local a = math.max(0, math.min(1, 0.5 - dist(x, y, h, R)))
    if a > 0 then
      local k = math.max(0, math.min(1, 0.5 - dist(x, y, h - EDGE, R - EDGE)))   -- 1 = 안쪽 판
      local function mix(b, f) return math.floor(b + (f - b) * k + 0.5) end
      out:drawPixel(x, y, pc.rgba(mix(142, 255), mix(80, 216), mix(48, 136), math.floor(a * 255 + 0.5)))
    end
  end
end
-- 도트가 안 뭉개지게 정수 배로 키우기
local s = math.floor((BOX - EDGE * 2 - 90) / math.max(tree.width, tree.height))
print("나무", tree.width, tree.height, s .. "배")
local ox, oy = (N - tree.width * s) // 2, (N - tree.height * s) // 2
for it in tree:pixels() do
  local p = it()
  if pc.rgbaA(p) > 0 then
    for j = 0, s - 1 do for i = 0, s - 1 do out:drawPixel(ox + it.x * s + i, oy + it.y * s + j, p) end end
  end
end
out:saveAs(app.params["out"])
