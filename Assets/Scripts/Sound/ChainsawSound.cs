using UnityEngine;

// 전기톱 공격 소리. 공격하는 순간 "위잉" 올라가고, 연달아 공격하면 이어지다가, 멈추면 잦아든다.
// 소리는 Assets/Audio/SFX/Resources/Sfx/chainsaw_attack.wav (Tools/chainsaw_cut.py 로 자름). GameSounds 가 자동으로 붙임.
public class ChainsawSound : MonoBehaviour
{
    [Header("소리")]
    [Tooltip("비워 두면 Resources/Sfx/chainsaw_attack 을 씀 (끊김 없이 반복되는 소리)")]
    [SerializeField] private AudioClip clip;
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.4f;

    [Header("시간 (초)")]
    [Tooltip("소리가 커지는 시간")]
    [SerializeField] private float riseSeconds = 0.06f;
    [Tooltip("한 번 공격하면 이만큼 이어짐")]
    [SerializeField] private float holdSeconds = 0.45f;
    [Tooltip("공격을 멈춘 뒤 잦아드는 시간")]
    [SerializeField] private float fallSeconds = 0.3f;

    [Header("음 높이")]
    [Tooltip("잦아들었을 때의 음 높이 (1 = 그대로)")]
    [SerializeField] private float lowPitch = 0.7f;

    private AudioSource source;
    private GameUIController ui;
    private float holdLeft;
    private float motorPitch = 1f;
    private float power;   // 0 = 꺼짐, 1 = 세게

    private void Awake()
    {
        if (clip == null) clip = Resources.Load<AudioClip>("Sfx/chainsaw_attack");
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = true;
        source.clip = clip;
    }

    private void Start()
    {
        ui = FindAnyObjectByType<GameUIController>();
        if (ui != null) ui.ChainsawAttacked += OnAttack;
    }

    private void OnDestroy()
    {
        if (ui != null) ui.ChainsawAttacked -= OnAttack;
    }

    private void OnAttack()
    {
        holdLeft = holdSeconds;
        if (clip == null || source.isPlaying) return;
        source.volume = 0f;
        source.Play();
    }

    private void Update()
    {
        if (!source.isPlaying) return;
        if (ui == null || !ui.HoldingChainsaw) holdLeft = 0f;   // 다른 무기로 바꾸거나 부서지면 바로 잦아듦

        if (holdLeft > 0f)
        {
            holdLeft -= Time.unscaledDeltaTime;
            power = Mathf.MoveTowards(power, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, riseSeconds));
        }
        else
        {
            power = Mathf.MoveTowards(power, 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, fallSeconds));
        }

        source.volume = power * volume * SoundSettings.Sfx;
        if (ui != null && ui.HoldingChainsaw) motorPitch = ui.MotorPitch;   // 원형 톱은 더 높은 소리
        source.pitch = Mathf.Lerp(lowPitch, 1f, power) * motorPitch;
        if (power <= 0f) source.Stop();
    }
}
