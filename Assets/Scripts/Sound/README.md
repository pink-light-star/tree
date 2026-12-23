# Sound — 사운드 코드 (최민준)

효과음·배경음을 재생하는 코드를 넣을 곳이에요. 소리 파일은 `Assets/Audio`에 넣어요.

- `PlayerFootsteps.cs` — 플레이어 발소리. `TopDownPlayer`가 한 걸음 디딜 때마다 `Assets/Audio/SFX/Resources/Footsteps`의 소리 중 하나를 음 높이를 살짝 바꿔 재생 (달리면 조금 높게). 플레이어에 없으면 자동으로 붙어요.
- `ChainsawSound.cs` — 전기톱 공격 소리. 공격하면 나고, 연달아 공격하면 이어지고, 멈추면 잦아들어요. `GameSounds`가 생길 때 같이 붙어요.
- `GameSounds.cs` — 배경음과 효과음 (나무 타격 3종·나무 발소리·나무 획득, 장비 장착, 창 열기/닫기). 씬에 `GameUIController`가 있으면 자동으로 생겨요. 창 상태·장착 무기·나무 수가 바뀌는 걸 지켜보다가 소리를 내고, 나무 타격은 `FarmTree.AnyStrike`(막힘 → `tree_hit_block.wav`, 데미지 → `tree_hit.mp3`, 쓰러짐 → `tree_fell.mp3`), 나무 발소리는 `WanderMob.AnyStep` 이벤트를 들어요. 발소리는 화면 가운데에서 `treeStepHearRadius`칸 안의 나무만, 가까울수록 크게 나요. 음량은 `musicVolume`, `sfxVolume` 이고, 여기에 플레이어가 설정 창에서 정한 크기(`SoundSettings`)가 곱해져요. 다른 스크립트에서 `GameSounds.Instance.Play(clip)`으로 소리를 낼 수도 있어요.
