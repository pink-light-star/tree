# Audio — 소리 파일 (최민준, 성윤지)

- `SFX/` — 효과음
- `BGM/` — 배경음

## 발소리 (`SFX/Resources/Footsteps`)

[jsfxr](https://sfxr.me)로 만든 흙·잔디 발소리 4개. 아래 링크를 열면 sfxr.me에서 같은 설정으로 열려서 바로 고쳐 볼 수 있어요. 고친 뒤 Export .wav 해서 같은 이름으로 덮어쓰면 돼요.

- [`footstep_grass_1.wav`](https://sfxr.me/#7BMHBGL5rZbdtpCJePEWE6STfC8F5ws4fNkYUhBwEJzne5ukCfUgYuaBAEMhLzb97a7AAVtK5fg2GzKA8TMFdFLJ3LrKprMguMjGqnb1MSDFHEsNw3Q3pgtbR)
- [`footstep_grass_2.wav`](https://sfxr.me/#7BMHBGL5rZbdtpCJeLBw9y4WCFQgJhVa9pZPATq2NRZ5kHcq7DLQBYH9GY8bEsEUv5Uu7n5nHnFWUCAtdAqKZ3dxS7uhBdobJhKVmaQ5ZskftHtAPdHfQPDWX)
- [`footstep_grass_3.wav`](https://sfxr.me/#7BMHBGL5rZbdtpCJeFF7VoWBAZBcsbzfE8EqrmzUF6Fths72pQfSWZJjk8fTLEwR7xo8XJaAhXUDempf2nwQZvFnDfx8Xs4CkxbWVeLU99QdVC3bWfNrKovBR)
- [`footstep_grass_4.wav`](https://sfxr.me/#7BMHBGL5rZbfZtho8GFW51GcLfKGNm3KGYfbiBjVWwnQWN7F3Q3Ag1Yf79jLwQ8o9fmZrbESjVER9dF3JmTzXbi8BBwHatse3hWvfwqrD6JMTKX4nopzVZC2T)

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
| `Sfx/ui_open.wav`, `ui_close.wav` | 인벤토리·설정·상점·스킬 트리 창 열기/닫기 |
| `Sfx/swing.wav` | 무기 휘두르기 "휙" (전기톱은 안 냄) |
| `Sfx/skill_learn.wav` | 스킬 트리에서 스킬을 배울 때 |
| `Sfx/shop_buy.wav` | 상점에서 물건을 살 때 (동전 짤랑) |
| `Sfx/loading.wav` | 로딩 화면이 나올 때 (LoadingScreen 이 직접 냄) |
