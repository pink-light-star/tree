# tree — 통나무즈

야생 나무에서 열매(씨앗)를 흡입기로 모아 밭에 쏘아 심고, 물을 줘서 키워 열매를 파는 2D 탑다운 목장 게임.

- Unity 6000.7.0f1 (Unity 6.7), URP, 새 Input System
- 시작 씬: `Assets/Scenes/Main.unity` → Play

## 폴더와 담당

| 폴더 | 영역 | 담당 |
|---|---|---|
| `Assets/Scripts/Tree` | 나무: 심기, 성장, 물 주기, 나무 베기, 야생 열매, 나무 능력 | 박재홍 |
| `Assets/Scripts/Character` | 캐릭터: 이동, 흡입기, 인벤토리, 연못·판매함·밭 구매 상호작용 | 박채완 |
| `Assets/Scripts/UI` | UI/UX: HUD | 최민준 |
| `Assets/Scripts/TechTree` | 테크트리 (업그레이드) | 최민준 |
| `Assets/Scripts/Sound` | 사운드 재생 코드 | 최민준 |
| `Assets/Art` | 배경, 나무·식물, 캐릭터, 애니메이션 | 성윤지 |
| `Assets/Audio` | 효과음, 배경음 파일 | 최민준, 성윤지 |
| `Assets/Scripts/Core` | 공용 (GameManager, 맵, 저장, 카메라) — 고칠 때 팀에 알리기 | 모두 |
| `Assets/Scripts/Editor` | 씬 만드는 에디터 메뉴 (TreeRanch > Create Main Scene) | 모두 |

## 조작

WASD 이동 · 좌클릭 빨아들이기 · 우클릭 쏘기 · 1-4/휠 슬롯 선택 · E 상호작용 · X 나무 베기 · F5 저장 · F9 처음부터

## 임시 도형

GameManager 인스펙터의 `showPlaceholders`를 켜면 그림이 없는 곳에 임시 도형과 글자가 보여요 (기본은 꺼짐).
