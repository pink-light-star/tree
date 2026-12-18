using System.Collections;
using UnityEngine;

// 위에서 내려다보는 화면의 나무. 정해진 횟수만큼 맞으면 그루터기만 남고, 시간이 지나면 다시 자란다.
public class FarmTree : MonoBehaviour
{
    public string species = "참나무";
    public int hitsToFell = 3;
    public float regrowSeconds = 20f;
    [Tooltip("나무 그림 (줄기+잎). 쓰러지면 숨김")]
    public SpriteRenderer crown;
    [Tooltip("그루터기 그림. 쓰러지면 보임")]
    public SpriteRenderer stump;

    public bool Felled { get; private set; }
    public int Hits => hits;

    int hits;
    float shake;
    Vector3 crownPos;

    void Awake()
    {
        crownPos = crown.transform.localPosition;
        stump.enabled = false;
    }

    // 쓰러뜨렸으면 true
    public bool Hit()
    {
        if (Felled) return false;
        hits++;
        shake = 0.25f;
        if (hits < hitsToFell) return false;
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

    IEnumerator FallAndRegrow()
    {
        Felled = true;
        // 옆으로 기울며 사라짐
        var t0 = crown.transform;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            t0.localRotation = Quaternion.Euler(0f, 0f, -80f * t * t);
            crown.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        crown.enabled = false;
        stump.enabled = true;
        t0.localRotation = Quaternion.identity;
        t0.localPosition = crownPos;

        yield return new WaitForSeconds(regrowSeconds);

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
        hits = 0;
        Felled = false;
    }
}
