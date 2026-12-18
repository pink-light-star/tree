# Editor — 씬 만드는 에디터 메뉴 (모두)

Unity 위쪽 메뉴 **Tree**에서 실행해요.

- `GameUISetup.cs` — Tree > Build Legacy UI (모든 씬) → 레거시 UI(Canvas)로 `GameUI.unity`, `UITest.unity` 만들기 + `Farm.unity` UI 바꾸기
- `FarmSetup.cs` — Tree > Build Farm Scene → `Assets/Scenes/Farm.unity` (위에서 내려다보는 2D 농장: 타일 땅, 돌아다니며 도망가는 나무 4종, 플레이어, UI. 임시 그림은 `Assets/Art/Placeholder`)

메뉴 스크립트는 `Assets/Art/...` 경로를 직접 쓰고 있어서, 그림 폴더를 옮기면 이 스크립트도 같이 고쳐야 해요.
