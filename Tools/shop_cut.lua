-- 상점 그림(shop.aseprite)을 UI 조각 PNG로 자릅니다.
-- 사용법 (프로젝트 폴더에서):
--   /Applications/Aseprite.app/Contents/MacOS/aseprite -b Assets/Art/UI/shop.aseprite \
--     --script-param out=Assets/Art/UI/Shop --script Tools/shop_cut.lua
-- 가격 숫자는 그림에서 지우고, 게임에서 글자로 씁니다.
local spr = app.activeSprite
local out = app.params["out"] or "."

local function only(names)
  for _, l in ipairs(spr.layers) do l.isVisible = names[l.name] == true end
  local img = Image(spr.width, spr.height, spr.colorMode)
  img:drawSprite(spr, 1)
  return img
end

local function crop(img, x, y, w, h)
  local c = Image(w, h, img.colorMode)
  c:drawImage(img, Point(-x, -y))
  return c
end

-- 판 + 제목 (칸·가격표·선택·닫기는 따로)
only({ Panel = true, Title = true }):saveAs(out .. "/shop_panel.png")
crop(only({ CloseButton = true }), 114, 2, 18, 18):saveAs(out .. "/shop_close.png")
crop(only({ Slots = true }), 16, 28, 32, 32):saveAs(out .. "/shop_slot.png")
crop(only({ Selection = true }), 14, 26, 36, 36):saveAs(out .. "/shop_select.png")

-- 가격표: 숫자 자리(x 17~29)를 같은 줄 바탕색(x 10)으로 덮기
local tag = crop(only({ PriceTags = true }), 16, 62, 32, 11)
for y = 3, 8 do
  local bg = tag:getPixel(10, y)
  for x = 17, 29 do tag:drawPixel(x, y, bg) end
end
tag:saveAs(out .. "/shop_price.png")
