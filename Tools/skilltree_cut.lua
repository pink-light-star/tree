-- 스킬트리 그림을 스킬트리 창 조각 PNG로 자릅니다.
-- 사용법 (프로젝트 폴더에서):
--   A=/Applications/Aseprite.app/Contents/MacOS/aseprite
--   $A -b Assets/Art/UI/skilltree.aseprite        --script-param out=Assets/Art/UI/SkillTree/Resources/SkillTree --script-param name=skill_box    --script Tools/skilltree_cut.lua
--   $A -b Assets/Art/UI/skilltree_branch.aseprite --script-param out=Assets/Art/UI/SkillTree/Resources/SkillTree --script-param name=skill_branch --script-param flip=1 --script Tools/skilltree_cut.lua
--   (나뭇가지는 --script-param flip=1 을 붙이면 좌우를 뒤집어 저장: 지금 쓰는 방향)
-- 빈 테두리는 잘라 내고 그림 부분만 저장한다.
local spr = app.activeSprite
local full = Image(spr.width, spr.height, spr.colorMode)
full:drawSprite(spr, 1)
local r = full:shrinkBounds()
local c = Image(r.width, r.height, full.colorMode)
c:drawImage(full, Point(-r.x, -r.y))
if app.params["flip"] == "1" then c:flip(FlipType.HORIZONTAL) end
c:saveAs(app.params["out"] .. "/" .. app.params["name"] .. ".png")
print(app.params["name"], r.x, r.y, r.width, r.height)
