# Audio — 소리 파일 (최민준, 성윤지)

- `SFX/` — 효과음
- `BGM/` — 배경음

## 발소리 (`SFX/Resources/Footsteps`)

걷는 소리 녹음에서 또렷한 걸음 6개를 잘라 만든 `footstep_walk_1~6.wav`. 플레이어의 발이 땅에 닿을 때마다 하나씩 섞어서 나와요.

다시 자르려면 `python3 Tools/footstep_cut.py <녹음.wav> Assets/Audio/SFX/Resources/Footsteps` (자를 때와 크기는 파일 맨 위 숫자). 이 폴더에 넣은 소리는 모두 발소리로 쓰여요.

## 게임 소리 (`BGM/Resources/BGM`, `SFX/Resources/Sfx`)

`Tools/make_sounds.py`로 합성한 소리예요 (파이썬만 있으면 됨). 소리를 바꾸려면 그 파일의 숫자를 고치고 `python3 Tools/make_sounds.py`를 다시 실행하면 (타격음만: `... hit`, 나무 발소리만: `... step`) 같은 이름으로 덮어써요. 직접 만든 소리로 바꿀 땐 같은 이름의 wav로 덮어쓰면 돼요.

| 파일 | 언제 |
|---|---|
| `BGM/farm_bgm.wav` | 배경음 (100 BPM, 38.4초, 끊김 없이 반복) |
| `Sfx/tree_hit_block.wav` | 무기 단계가 나무 단계보다 낮아 안 베어질 때 (돌 때린 것처럼 "탱!") |
| `Sfx/tree_hit.mp3` | 나무를 때려서 데미지가 들어갈 때 (받아 온 mp3, 합성 아님) |
| `Sfx/tree_fell.mp3` | 나무가 쓰러질 때 (받아 온 mp3, 합성 아님) |
| `Sfx/tree_step_1~3.wav` | 나무가 뛰어다닐 때 (뿌리 "툭" + 잎 "사락", 가까운 나무만, 도망칠 땐 더 크게) |
| `Sfx/tree_get.wav` | 나무를 다 베서 나무 수가 오를 때 |
| `Sfx/equip.wav` | 무기 장착 (해제는 같은 소리를 낮게) |
| `Sfx/ui_open.wav`, `ui_close.wav` | 인벤토리·설정·상점·테크 트리 창 열기/닫기 |
| `Sfx/swing.wav` | 무기 휘두르기 "휙" (전기톱은 안 냄) |
| `Sfx/chainsaw_attack.wav` | 전기톱 공격 "위잉" (녹음을 `Tools/chainsaw_cut.py`로 자름) |
| `Sfx/skill_learn.wav` | 테크 트리에서 기술을 배울 때 |
| `Sfx/shop_buy.wav` | 상점에서 물건을 살 때 (동전 짤랑) |
| `Sfx/loading.wav` | 로딩 화면이 나올 때 (LoadingScreen 이 직접 냄) |
