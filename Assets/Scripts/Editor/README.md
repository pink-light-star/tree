# Editor — 씬 만드는 에디터 메뉴 (모두)

Unity 위쪽 메뉴 **Tree**에서 실행해요.

- `Game3DSetup.cs` — Tree > Build 3D Game Scene → `Assets/Scenes/Game3D.unity` (땅, 나무 4종, 1인칭 플레이어, UI)
- `GameUISetup.cs` — Tree > Build Game UI → `Assets/UI`의 화면 설정과 `Assets/Scenes/GameUI.unity`
- `FarmSetup.cs` — Tree > Build Farm Scene → `Assets/Scenes/Farm.unity` (위에서 내려다보는 2D 농장, 아직 안 만듦)

메뉴 스크립트는 `Assets/Art/...` 경로를 직접 쓰고 있어서, 그림 폴더를 옮기면 이 스크립트도 같이 고쳐야 해요.
