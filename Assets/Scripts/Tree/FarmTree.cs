using System.Collections;
using UnityEngine;

// 위에서 내려다보는 화면의 나무. 정해진 횟수만큼 맞으면 그루터기만 남고, 시간이 지나면 다시 자란다.
// 같은 오브젝트에 WanderMob 이 있으면 돌아다니다 플레이어를 보면 도망간다 (베이면 멈춤, 다시 자라면 또 움직임).
public class FarmTree : MonoBehaviour
{
    [Tooltip("나무 데이터 (Create → 통나무즈 → 나무 데이터). 넣으면 아래 값과 그림, 움직임을 이걸로 덮어씀")]
    public TreeData data;

    public string species = "참나무";
    [Tooltip("나무 체력. 무기 공격력만큼 깎이고 0 이 되면 쓰러짐 (체력 40 ÷ 공격력 10 = 4방)")]
    [Min(1)] public int health = 40;
    [Tooltip("나무 단계. 이보다 낮은 단계 무기로는 데미지가 안 들어감")]
    [Min(1)] public int tier = 1;
    public float regrowSeconds = 20f;
    [Tooltip("베면 받는 코인")]
    [Min(0)] public int coins = 5;
    [Tooltip("나무 그림 (줄기+잎). 쓰러지면 숨김")]
    public SpriteRenderer crown;
    [Tooltip("그루터기 그림. 쓰러지면 보임")]
    public SpriteRenderer stump;
    [Tooltip("쓰러질 때 옆으로 기울기 (쓰러지는 그림이 따로 있으면 끄기)")]
    public bool tipOver = true;
    [Tooltip("쓰러져서 사라지는 데 걸리는 시간(초)")]
    public float fallSeconds = 0.5f;

    public bool Felled { get; private set; }

    // 한 번 휘둘러 맞힌 결과
    public enum StrikeResult { Blocked, Damaged, Felled }
    // 어느 나무든 휘두르기에 맞으면 한 번 (맞은 나무, 결과, 한 방에 쓰러뜨렸는지). 타격음이 이걸 들음 (GameSounds)
    public static event System.Action<FarmTree, StrikeResult, bool> AnyStrike;

    float wound;   // 다친 정도 (1 이 되면 쓰러짐)
    float shake;
    Vector3 crownPos;
    WanderMob mover;
    Rigidbody2D rb;

    void Awake()
    {
        if (data != null) data.ApplyTo(this, GetComponent<WanderMob>());
        crownPos = crown.transform.localPosition;
        stump.enabled = false;
        mover = GetComponent<WanderMob>();
        rb = GetComponent<Rigidbody2D>();
    }

    // 한 번 휘두르기. attack: 무기 공격력 (기술 포함), weaponTier: 무기 단계.
    // critical: 급소를 때렸는지 (공격력은 이미 2배로 들어옴. 나무가 더 크게 흔들림)
    // 무기 단계가 나무 단계보다 낮으면 데미지 없이 튕겨 나옴 (Blocked).
    public StrikeResult Strike(Vector2 from, int attack, int weaponTier, bool critical = false)
    {
        if (Felled) return StrikeResult.Blocked;
        if (weaponTier < tier)
        {
            shake = 0.08f;   // 살짝만 떨림
            AnyStrike?.Invoke(this, StrikeResult.Blocked, false);
            return StrikeResult.Blocked;
        }
        bool fresh = wound <= 0f;
        bool felled = Hit(from, attack);
        if (critical && !felled) shake = 0.5f;
        var result = felled ? StrikeResult.Felled : StrikeResult.Damaged;
        AnyStrike?.Invoke(this, result, felled && fresh);   // 멀쩡한 나무를 한 번에 쓰러뜨림 = 한 방
        return result;
    }

    // 이 공격력으로 몇 방에 쓰러지는지
    public int HitsNeeded(int attack)
    {
        return Mathf.Max(1, Mathf.CeilToInt(health / (float)Mathf.Max(1, attack)));
    }

    // 한 대 때리기 (단계 확인·소리 없음). 쓰러뜨렸으면 true. from: 때린 방향 (도망갈 방향)
    private bool Hit(Vector2 from, int attack)
    {
        if (Felled) return false;
        wound += Mathf.Max(1, attack) / (float)Mathf.Max(1, health);   // 중간에 무기를 바꿔도 다친 만큼 이어짐
        shake = 0.25f;
        if (wound < 0.999f)
        {
            if (mover != null) mover.Hit(from);
            return false;
        }
        StartCoroutine(FallAndRegrow());
        return true;
    }

    void Update()
    {
        if (Felled || shake <= 0f) return;
        shake -= Time.deltaTime;
        float x = Mathf.Sin(shake * 70f) * shake * 0.25f;   // 맞으면 좌우로 흔들림
        crown.transform.localPosition = crownPos + new Vector3(x, 0f, 0f);
        if (shake <= 0f) crown.transform.localPosition = crownPos;
    }

    // ---- 그루터기 밀기: 플레이어가 밀 때만 밀리고, 떨어지면 바로 멈춤 (다른 나무가 부딪혀도 안 움직임) ----
    const float StumpDamping = 8f;

    void HoldStump()
    {
        rb.linearVelocity = Vector2.zero;
        rb.constraints = RigidbodyConstraints2D.FreezeAll;
    }

    void OnCollisionEnter2D(Collision2D c) { OnCollisionStay2D(c); }

    void OnCollisionStay2D(Collision2D c)
    {
        if (Felled && rb != null && c.collider.GetComponentInParent<TopDownPlayer>() != null) rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void OnCollisionExit2D(Collision2D c)
    {
        if (Felled && rb != null && c.collider.GetComponentInParent<TopDownPlayer>() != null) HoldStump();
    }

    IEnumerator FallAndRegrow()
    {
        Felled = true;
        if (mover != null) mover.enabled = false;   // 그루터기는 못 움직임
        // 제자리에 고정. 플레이어가 미는 동안만 풀어 줌 (OnCollisionStay2D)
        RigidbodyConstraints2D freeBody = RigidbodyConstraints2D.FreezeRotation;
        float damping = 0f;
        if (rb != null)
        {
            freeBody = rb.constraints;
            damping = rb.linearDamping;
            rb.linearDamping = StumpDamping;
            HoldStump();
        }
        // 옆으로 기울며 사라짐
        var t0 = crown.transform;
        t0.localPosition = crownPos;      // 흔들리던 중이면 제자리로
        stump.flipX = crown.flipX;        // 보던 쪽 그대로 그루터기로 (안 그러면 옆으로 튐)
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, fallSeconds))
        {
            if (tipOver) t0.localRotation = Quaternion.Euler(0f, 0f, -80f * t * t);
            // 기울 때는 흐려지고, 쓰러지는 그림이 있으면 그대로 (마지막 장이 그루터기라 자연스럽게 이어짐)
            if (tipOver) crown.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        crown.enabled = false;
        stump.enabled = true;
        t0.localRotation = Quaternion.identity;
        t0.localPosition = crownPos;

        yield return new WaitForSeconds(regrowSeconds / Mathf.Max(0.1f, SkillTree.Multiplier(SkillStat.RegrowSpeed)));

        // 다시 자람
        stump.enabled = false;
        crown.enabled = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            t0.localScale = new Vector3(k, k, 1f);
            crown.color = new Color(1f, 1f, 1f, k);
            yield return null;
        }
        t0.localScale = Vector3.one;
        crown.color = Color.white;
        wound = 0f;
        Felled = false;
        if (rb != null)
        {
            rb.constraints = freeBody;
            rb.linearDamping = damping;
        }
        if (mover != null) mover.enabled = true;
    }
}
