# Core (공용)

여러 영역이 같이 쓰는 코드. 고칠 때는 팀에 먼저 알려 주세요.

- `CameraFollow2D.cs` — 2D 화면 카메라가 플레이어를 따라가고, 맵 밖은 안 보이게 막음
- `MapExit.cs` — 맵 끝을 밟으면 옆 맵으로 이동 (농장 ↔ 위쪽 숲). 숲은 농장 씬을 연 채 메뉴 **Tree → Add Forest Map (농장 위쪽 숲)**으로 다시 놓음 (`Editor/ForestMapSetup.cs`)
- `CameraViewSize.cs` — 창 크기나 화면 비율이 달라도 보이는 범위를 똑같이 맞춤 (가로 20칸, 세로 11.25칸까지)
