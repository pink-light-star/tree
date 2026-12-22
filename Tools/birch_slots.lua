-- 인벤토리 칸을 자작나무 모양으로 (하얀 껍질 + 검은 줄무늬 + 밝은 나이테)
-- 원래 칸(inventory*.aseprite)의 모양을 그대로 읽어서 inventory*_birch.aseprite 로 저장
-- 사용법 (프로젝트 폴더에서): aseprite -b --script Tools/birch_slots.lua
local dir = "Assets/Art/UI/"
local pc = app.pixelColor
local OUT, BARK, SHADE, EDGE = pc.rgba(84,74,70,255), pc.rgba(250,248,242,255), pc.rgba(224,219,209,255), pc.rgba(168,150,130,255)
local MARK, SOFT = pc.rgba(58,50,48,255), pc.rgba(140,130,122,255)
local LIGHT, RING, SYMBOL = pc.rgba(252,239,210,255), pc.rgba(240,221,184,255), pc.rgba(140,104,78,255)
-- 껍질 줄무늬: 변(0 위, 1 오른쪽, 2 아래, 3 왼쪽), 시작, 길이, 진한 줄인지
local marks = { {0,5,4,true},{0,14,2,false},{0,21,5,true}, {1,7,3,false},{1,14,5,true},{1,24,3,true},
                {2,4,2,false},{2,10,5,true},{2,22,4,true}, {3,5,5,true},{3,15,2,false},{3,21,4,true} }
for _, name in ipairs{"inventory", "inventory_sword", "inventory_head"} do
  local src = app.open(dir .. name .. ".aseprite")
  local w = src.width
  local m = Image(w, w, ColorMode.RGB); m:drawSprite(src, 1)
  for y = 0, w-1 do for x = 0, w-1 do
    local d = math.min(x, y, w-1-x, w-1-y)
    local v = m:getPixel(x, y)
    local c
    if d == 0 then c = OUT elseif d == 1 then c = BARK elseif d == 2 then c = SHADE elseif d == 3 then c = EDGE
    elseif pc.rgbaR(v) > 200 then c = pc.rgbaG(v) > 210 and LIGHT or RING
    else c = SYMBOL end
    m:drawPixel(x, y, c)
  end end
  for i, k in ipairs(marks) do
    for s = 0, k[3]-1 do
      local depth = 1 + (i % 2)          -- 바깥 줄 / 안쪽 줄 번갈아
      local p = k[2] + s
      local x, y = p, depth
      if k[1] == 1 then x, y = w-1-depth, p elseif k[1] == 2 then x, y = p, w-1-depth elseif k[1] == 3 then x, y = depth, p end
      m:drawPixel(x, y, k[4] and MARK or SOFT)
    end
  end
  local out = Sprite(w, w, ColorMode.RGB)
  out:newCel(out.layers[1], 1, m, Point(0, 0))
  out:saveAs(dir .. name .. "_birch.aseprite")
end
