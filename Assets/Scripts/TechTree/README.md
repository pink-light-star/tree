# TechTree — 스킬 트리 (최민준)

무기·능력치·재화를 키우는 스킬 트리예요.

- `SkillNode.cs` — 스킬 하나 (ScriptableObject). Project 창 우클릭 → **Create → 통나무즈 → 스킬** 로 만들어요.
  이름·설명·아이콘, 종류(무기/능력치/재화), 최고 레벨, 값(코인 또는 나무, 레벨마다 비싸짐), 먼저 배울 스킬, 효과.
- `SkillTree.cs` — 레벨 저장(PlayerPrefs), 배우기(`TryUpgrade`), 효과 합계. 씬의 `GameUI` 오브젝트에 붙어 있어요.

## 효과 (SkillStat)

| 값 | 쓰는 곳 |
|---|---|
| 공격력 | `TopDownPlayer`: 한 번 휘두를 때 나무를 더 때림 (무기 번호를 정하면 그 무기만) |
| 휘두르기 속도 % | `GameUIController`: 휘두르는 애니메이션이 빨라짐 |
| 공격 범위 % | `TopDownPlayer`: 때리는 원이 커짐 |
| 걷기 / 달리기 속도 % | `TopDownPlayer` |
| 나무 추가 획득 | `TopDownPlayer`: 쓰러뜨리면 나무를 더 얻음 |
| 코인 획득 % | `GameUIController.EarnCoins` (코인 버는 곳에서 이걸 부르면 됨) |
| 상점 할인 % | `ShopUI.PriceOf` (최대 90%) |

다른 코드에서는 `SkillTree.Bonus(SkillStat.공격력…)`, `SkillTree.Multiplier(...)` 로 읽어요. 씬에 스킬 트리가 없으면 0 / 1 이에요.

## 기본 스킬
메뉴 **Tree → Build Default Skills** 가 `Assets/Data/Skills` 에 10개를 만들어요 (이미 있는 파일은 그대로 둠).

- 무기: 날 갈기 → 손목 힘 → 넓게 베기, 날 갈기 2레벨 → 전기톱 튜닝
- 능력치: 튼튼한 다리 → 달리기 연습, 튼튼한 다리 2레벨 → 나무꾼 체력 (나무로 배움)
- 재화: 나무꾼 요령 (나무로 배움), 장사 수완 → 단골 손님

값과 효과는 스킬 파일 Inspector 에서 바로 고치면 돼요.

## 시험하기
`UITest` 씬 Play → 오른쪽 위 **스킬 트리 상자** (F2 숨기기). 버튼을 누르면 배우고, 아래에 지금 효과 합계가 보여요.
스킬 트리 화면(UI 그림)은 아직 없어요. `SkillNode.gridPosition` 을 칸 위치로 쓰면 돼요.
