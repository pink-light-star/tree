-- 기술 아이콘 aseprite 를 전부 테크 트리 창용 PNG로 자릅니다.
-- 사용법 (프로젝트 폴더에서):
--   /Applications/Aseprite.app/Contents/MacOS/aseprite -b --script Tools/skill_icon_cut.lua
--
-- 아이콘 그림: Assets/Art/UI/SkillIcons/<이름>.aseprite (32x32)
--   레이어 "Layer 1" = 아이콘, "1" "2" "3" = 레벨 숫자(I, II, III). 숨겨 둔 레이어도 씀.
--   결과: Assets/Art/UI/SkillTree/Resources/SkillTree/Icons/<이름>_0.png (숫자 없음 = 안 배움) ~ <이름>_3.png
--   표(SkillTreeTable.cs)에서 icon: "<이름>" 으로 씀. 새 아이콘은 이 폴더에 같은 레이어 이름으로 그려 넣으면 돼요.
-- trunk.aseprite 는 나무 밑동: Resources/SkillTree/skill_trunk.png 로 저장 (보이는 레이어 그대로).
local SRC = app.params["src"] or "Assets/Art/UI/SkillIcons"
local OUT = app.params["out"] or "Assets/Art/UI/SkillTree/Resources/SkillTree"

local function find(spr, n)
  for _, l in ipairs(spr.layers) do if l.name == n then return l end end
end

local function put(img, layer)
  if layer == nil then return end
  local cel = layer:cel(1)
  if cel then img:drawImage(cel.image, cel.position) end
end

for _, file in ipairs(app.fs.listFiles(SRC)) do
  local name = file:match("^(.+)%.aseprite$")
  if name and name ~= "skilltree_button" then   -- 버튼 그림은 Tools/skilltree_button.lua 가 저장
    local spr = app.open(app.fs.joinPath(SRC, file))
    if name == "trunk" then
      local img = Image(spr.width, spr.height, spr.colorMode)
      img:drawSprite(spr, 1)
      img:saveAs(OUT .. "/skill_trunk.png")
    else
      local base = find(spr, "Layer 1")
      for lv = 0, 3 do
        if lv == 0 or find(spr, tostring(lv)) then
          local img = Image(spr.width, spr.height, spr.colorMode)
          put(img, base)
          if lv > 0 then put(img, find(spr, tostring(lv))) end
          img:saveAs(OUT .. "/Icons/" .. name .. "_" .. lv .. ".png")
        end
      end
    end
    spr:close()
    print("ok", name)
  end
end
