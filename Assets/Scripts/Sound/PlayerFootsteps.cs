using UnityEngine;

// 플레이어 발소리. TopDownPlayer 가 한 걸음 디딜 때마다 (Stepped) 소리를 하나 냄.
// 소리는 걷는 녹음을 한 걸음씩 자른 Assets/Audio/SFX/Resources/Footsteps/*.wav (Tools/footstep_cut.py)
// clips 를 비워 두면 그 폴더에서 자동으로 불러옴.
[RequireComponent(typeof(TopDownPlayer))]
public class PlayerFootsteps : MonoBehaviour
{
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 0.15f;
    [Tooltip("걸을 때마다 음 높이를 이만큼 랜덤으로 (반복되는 느낌 줄이기)")]
    public float pitchJitter = 0.08f;
    [Tooltip("달릴 때 음 높이를 조금 올림")]
    public float runPitch = 1.1f;

    TopDownPlayer player;
    AudioSource source;
    int last = -1;

    void Awake()
    {
        player = GetComponent<TopDownPlayer>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D 소리
        if (clips == null || clips.Length == 0) clips = Resources.LoadAll<AudioClip>("Footsteps");
    }

    void OnEnable() { if (player != null) player.Stepped += OnStep; }
    void OnDisable() { if (player != null) player.Stepped -= OnStep; }

    void OnStep(bool running)
    {
        if (clips == null || clips.Length == 0) return;
        // 같은 소리가 연달아 나오지 않게
        int i = Random.Range(0, clips.Length);
        if (clips.Length > 1 && i == last) i = (i + 1) % clips.Length;
        last = i;
        source.pitch = (running ? runPitch : 1f) + Random.Range(-pitchJitter, pitchJitter);
        source.PlayOneShot(clips[i], volume * SoundSettings.Sfx * Random.Range(0.85f, 1f));
    }
}
