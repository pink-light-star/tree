# tree — 통나무즈

진짜 나무 종류(참나무, 소나무, 자작나무, 단풍나무)를 베고 키우는 목장 게임.

- Unity 6000.7.0f1 (Unity 6.7), URP (2D 렌더러 + 3D 씬용 Renderer3D), 새 Input System, Aseprite Importer
- 시작 씬: `Assets/Scenes/Game3D.unity` → Play (마우스를 쓰려면 게임 화면을 한 번 클릭)

## 씬

| 씬 | 내용 |
|---|---|
| `Assets/Scenes/Game3D.unity` | 1인칭 3D 숲에서 나무 베기 + UI |
| `Assets/Scenes/GameUI.unity` | UI 테스트 화면 |
| `Assets/Scenes/Farm.unity` | 위에서 내려다보는 2D 농장 (Tree > Build Farm Scene 메뉴로 만듦, 아직 없음) |

## 폴더와 담당

| 폴더 | 영역 | 담당 |
|---|---|---|
| `Assets/Scripts/Tree` | 나무: 베기, 다시 자라기, 심기·성장 등 | 박재홍 |
| `Assets/Scripts/Character` | 캐릭터: 1인칭·2D 이동, 몹 | 박채완 |
| `Assets/Scripts/UI`, `Assets/UI` | UI/UX 코드와 화면 파일 | 최민준 |
| `Assets/Scripts/TechTree` | 테크트리 (업그레이드) | 최민준 |
| `Assets/Scripts/Sound` | 사운드 재생 코드 | 최민준 |
| `Assets/Art` | UI 아이콘, 무기, 이펙트, 월드 그림, 재질 | 성윤지 |
| `Assets/Audio` | 효과음(`SFX`), 배경음(`BGM`) 파일 | 최민준, 성윤지 |
| `Assets/Scripts/Core` | 공용 코드 — 고칠 때 팀에 알리기 | 모두 |
| `Assets/Scripts/Editor` | 씬 만드는 에디터 메뉴 (Tree 메뉴) | 모두 |
| `Docs/screenshots` | 미리보기 사진 | 모두 |

각 폴더의 README에 파일 설명과 간트 차트 작업이 있어요.

## 조작 (3D)

WASD 이동 · Shift 달리기 · Space 점프 · 마우스 둘러보기 · 왼쪽 클릭 나무 베기 · Tab 인벤토리 · Esc 설정

## 미리보기

![나무 베기](Docs/screenshots/preview_3d_swing.png)
![나무 쓰러짐](Docs/screenshots/preview_3d_fall.png)
![UI](Docs/screenshots/ui_preview.png)
