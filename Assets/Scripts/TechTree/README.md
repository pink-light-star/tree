# 스킬 트리 (TechTree)

무기, 능력치, 재화를 키우는 스킬이에요. 게임에서 **K 키**로 창을 열어요.

## 파일

| 파일 | 하는 일 |
|---|---|
| `SkillData.cs` | 스킬 하나 (이름, 설명, 아이콘, 값, 효과). Create > 통나무즈 > 스킬 로 만들어요. |
| `SkillTree.cs` | 스킬 레벨(시작할 때마다 0부터, `keepLevels`를 켜면 저장), 배우기, 효과 합계. 다른 코드는 `SkillTree.Bonus(...)` / `SkillTree.Multiplier(...)`로 읽어요. |
| `SkillTreeUI.cs` | 창 열고 닫기(K, Esc, X), 칸 고르기, 아래 설명 상자, [배우기] 버튼. |
| `SkillSlot.cs` | 창의 칸 하나. 레벨에 맞는 아이콘과 색(잠김 = 어둡게, 최고 레벨 = 노랗게)을 보여 줘요. |
| `SkillBranch.cs` | 두 칸을 잇는 나뭇가지. 칸을 옮기면 가지가 따라와요(편집 중에도). |

## 스킬 고치기

- 스킬 파일은 `Assets/Data/Skills`에 있어요. 파일을 누르고 Inspector에서 고치면 돼요.
  - `Icons`: 0번 = 안 배움, 1번 = 1레벨 ... 그림
  - `Need Skill` / `Need Level`: 먼저 배워야 하는 스킬 (없으면 비워 두기)
  - `Stat` / `Value Per Level`: 무엇을 얼마나 올리는지
  - `Cost Per Level`: 레벨마다 값을 직접 적기 (비우면 `Cost`에 `Cost Growth`를 곱해 가요)
  - `Weapon Index`: 이 무기를 들었을 때만 (-1 = 모든 무기)

## 칸 옮기기, 새 스킬 넣기

- 씬의 `GameUI > SkillTreeWindow`를 Hierarchy에서 켜면 창이 보여요(편집이 끝나면 다시 꺼 두기).
- 칸 옮기기: `Panel > Tree > Skill_...`을 끌어서 옮기면 가지가 따라와요.
- 새 스킬 넣기
  1. Project 창에서 Create > 통나무즈 > 스킬 로 파일을 만들어요.
  2. 칸 하나를 Ctrl+D로 복사하고, `SkillSlot`의 `Skill`에 새 파일을 넣어요.
  3. 가지 하나도 Ctrl+D로 복사해서 `SkillBranch`의 `From`(앞 칸)과 `To`(새 칸)를 바꿔요.
  - 칸만 씬에 있으면 SkillTree가 알아서 그 스킬을 써요. 따로 목록에 넣을 필요는 없어요.

## 처음 만들기 (한 번만)

- 메뉴 Tree > Create Default Skills: 기본 스킬 11개를 만들어요(이미 있으면 그대로 둬요).
- 메뉴 Tree > Build Legacy UI: GameUI를 다시 만들면서 스킬 트리 창도 같이 만들어요.
  - **주의**: 다시 누르면 씬에서 옮긴 칸 위치가 처음대로 돌아가요.

## 그림

- 칸 틀: `Assets/Art/UI/skilltree.aseprite`, 나뭇가지: `skilltree_branch.aseprite`
  - 다시 자르기: `Tools/skilltree_cut.lua`(사용법은 파일 맨 위)
- 스킬 아이콘: `Assets/Art/UI/SkillIcons/<이름>.aseprite` (32x32, 아이콘마다 파일 하나)
  - axe 도끼, chainsaw 전기톱, greataxe 큰 도끼, muscle 근육, range 범위, leg 다리(걷기), boot 신발, run 달리는 사람, logs 통나무, coin 동전, tag 가격표, trunk 나무 밑동
  - 레이어: `Layer 1` = 그림, `1` `2` `3` = 레벨 숫자(I, II, III). 숨겨 둔 레이어도 써요.
  - 고친 다음 `Tools/skill_icon_cut.lua`를 돌리면 전부 PNG로 잘려요(사용법은 파일 맨 위).
- 화면: `Docs/screenshots/skilltree_ui.png`
