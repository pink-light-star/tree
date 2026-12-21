-- 로딩 그림(loading.aseprite, 185x55)을 로딩 화면 조각 PNG로 자릅니다.
-- 사용법 (프로젝트 폴더에서):
--   /Applications/Aseprite.app/Contents/MacOS/aseprite -b Assets/Art/UI/loading.aseprite \
--     --script-param out=Assets/Art/UI/Loading/Resources/Loading --script Tools/loading_cut.lua
-- 나무는 통통 뛰고, 점(...)은 하나씩 찍히게 따로 자른다. 그림을 고치면 아래 좌표도 확인.
local spr = app.activeSprite
local out = app.params["out"] or "."
local full = Image(spr.width, spr.height, spr.colorMode)
full:drawSprite(spr, 1)

local function cut(name, x, y, w, h)
  local c = Image(w, h, full.colorMode)
  c:drawImage(full, Point(-x, -y))
  c:saveAs(out .. "/" .. name .. ".png")
end

cut("loading_tree", 0, 0, 34, 48)     -- 나무 (풀밭 위까지)
cut("loading_text", 34, 0, 101, 48)   -- LOADING 글자
cut("loading_dot1", 135, 0, 4, 48)    -- 점 세 개
cut("loading_dot2", 141, 0, 4, 48)
cut("loading_dot3", 147, 0, 4, 48)
cut("loading_ground", 0, 48, spr.width, 7)   -- 풀밭 (풀잎 포함)
