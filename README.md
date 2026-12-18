# tree — 통나무즈

진짜 나무 종류(참나무, 소나무, 자작나무, 단풍나무)를 베고 키우는 **2D 탑뷰 농장 게임** (위에서 내려다보는 농장 장르).

- Unity 6000.7.0f1 (Unity 6.7), URP 2D 렌더러, 새 Input System, Aseprite Importer
- 시작 씬: `Assets/Scenes/Farm.unity` → Play

## 씬

| 씬 | 내용 |
|---|---|
| `Assets/Scenes/Farm.unity` | **메인.** 위에서 내려다보는 2D 농장: 타일맵 땅, 돌아다니며 도망가는 나무 41그루 (Tree > Build Farm Scene 메뉴로 다시 만들 수 있음) |
| `Assets/Scenes/GameUI.unity` | UI 테스트 화면 |
| `Assets/Scenes/TreeTest.unity` | 나무 프리팹 테스트 (박재홍) |

## 폴더와 담당

| 폴더 | 영역 | 담당 |
|---|---|---|
| `Assets/Scripts/Tree`, `Assets/Prefab/Tree`, `Assets/Data/Trees` | 나무: 베기, 다시 자라기, 체력·이동·아이템 드롭, 나무 프리팹, 나무 종류 데이터 | 박재홍 |
| `Assets/Scripts/Character` | 캐릭터: 2D 이동, 나무가 돌아다니고 도망가는 움직임 | 박채완 |
| `Assets/Scripts/UI`, `Assets/UI` | UI/UX 코드와 화면 파일 | 최민준 |
| `Assets/Scripts/TechTree` | 테크트리 (업그레이드) | 최민준 |
| `Assets/Scripts/Sound` | 사운드 재생 코드 | 최민준 |
| `Assets/Art` | 배경, 나무·플레이어 애니메이션, UI 아이콘, 무기, 이펙트, 월드 그림, 임시 그림(`Placeholder`) | 성윤지 |
| `Assets/Audio` | 효과음(`SFX`), 배경음(`BGM`) 파일 | 최민준, 성윤지 |
| `Assets/Scripts/Core` | 공용 코드 — 고칠 때 팀에 알리기 | 모두 |
| `Assets/Scripts/Editor` | 씬 만드는 에디터 메뉴 (Tree 메뉴) | 모두 |
| `Docs/screenshots` | 미리보기 사진 | 모두 |

각 폴더의 README에 파일 설명과 간트 차트 작업이 있어요.

## 조작 (2D 농장)

WASD/방향키 이동 · Shift 달리기 · 왼쪽 클릭/Space 바라보는 쪽 휘두르기(나무 베기) · Tab 인벤토리 · Esc 설정

나무는 자기 자리 근처를 돌아다니다가, 플레이어가 3.5칸 안으로 오면 도망가요. 2.5초쯤 도망치면 지쳐서 잠깐 쉬는데, 이때가 벨 기회예요. 다 베면 그루터기가 남고 20초 뒤 다시 자라요. 맵 가장자리 숲은 벽이라 움직이지 않아요.

| 나무 | 도망 속도 | 필요한 타격 |
|---|---|---|
| 자작나무 | 3.8 | 2번 |
| 단풍나무 | 3.2 | 3번 |
| 참나무 | 3.0 | 3번 |
| 소나무 | 2.5 | 4번 |

플레이어는 걷기 4, Shift 달리기 6.5예요.

나무 종류별 숫자는 `Assets/Data/Trees`의 나무 데이터에서 바꿔요. 새 종류는 Project 창 우클릭 → **Create → 통나무즈 → 나무 데이터**로 만들어요.

## 임시 그림

캐릭터·나무·땅은 아직 진짜 그림이 없어서 `Assets/Art/Placeholder`의 단순한 그림을 써요. 진짜 그림을 **같은 파일 이름으로 덮어쓰면** 바로 바뀌어요.

## 미리보기

![2D 농장](Docs/screenshots/preview_farm.png)
![UI](Docs/screenshots/ui_preview.png)
