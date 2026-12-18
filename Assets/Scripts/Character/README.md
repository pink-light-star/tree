# Character — 캐릭터 프로그래밍 (박채완)

- `FirstPersonPlayer.cs` — 3D 1인칭 이동: WASD, Shift 달리기, Space 점프, 마우스 시점, 왼쪽 클릭 휘두르기
- `TopDownPlayer.cs` — 2D 농장 화면 플레이어: WASD 이동, Shift 달리기, 왼쪽 클릭/Space 휘두르기
- `WanderMob.cs` — 2D 농장 나무의 움직임: 자기 자리 근처를 돌아다니고, 플레이어가 다가오면 도망가고, 지치면 쉬고, 맞으면 밀려남 (도망 속도·지치는 시간·쉬는 시간 숫자로 조절)

간트 차트 작업: 이동(WASD), 흡입기 빨아들이기·쏘기, 인벤토리 슬롯 선택, 물 채우기(연못), 밭 구매, 판매함

참고: 이 프로젝트는 새 Input System을 써요 (`UnityEngine.InputSystem`).
