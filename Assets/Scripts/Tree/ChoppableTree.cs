using System.Collections;
using UnityEngine;

// 벨 수 있는 나무. 정해진 횟수만큼 맞으면 쓰러지고, 시간이 지나면 다시 자란다.
public class ChoppableTree : MonoBehaviour
{
    public string species = "참나무";
    public int hitsToFell = 3;
    public float regrowSeconds = 20f;

    public bool Felled { get; private set; }
    public int Hits => hits;

    int hits;
    float shake;
    Quaternion baseRotation;
    Vector3 baseScale;
    Collider[] colliders;

    void Awake()
    {
        baseRotation = transform.localRotation;
        baseScale = transform.localScale;
        colliders = GetComponentsInChildren<Collider>();
    }

    // 쓰러뜨렸으면 true
    public bool Hit()
    {
        if (Felled) return false;
        hits++;
        shake = 0.3f;
        if (hits < hitsToFell) return false;
        StartCoroutine(FallAndRegrow());
        return true;
    }

    void Update()
    {
        if (Felled || shake <= 0f) return;
        shake -= Time.deltaTime;
        float a = Mathf.Sin(shake * 60f) * shake * 12f;   // 맞으면 살짝 흔들림
        transform.localRotation = baseRotation * Quaternion.Euler(a, 0f, a * 0.5f);
        if (shake <= 0f) transform.localRotation = baseRotation;
    }

    IEnumerator FallAndRegrow()
    {
        Felled = true;
        foreach (var c in colliders) c.enabled = false;

        // 플레이어 반대쪽으로 쓰러짐
        var cam = Camera.main;
        Vector3 away = cam != null ? transform.position - cam.transform.position : transform.forward;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
        Vector3 axis = Vector3.Cross(Vector3.up, away.normalized);
        Quaternion start = baseRotation;
        Quaternion end = Quaternion.AngleAxis(88f, axis) * baseRotation;

        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f)
        {
            transform.localRotation = Quaternion.Slerp(start, end, t * t);   // 점점 빨라짐
            yield return null;
        }
        transform.localRotation = end;
        yield return new WaitForSeconds(1.2f);

        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
        {
            transform.localScale = baseScale * (1f - t);
            yield return null;
        }

        transform.localScale = Vector3.zero;
        transform.localRotation = baseRotation;
        yield return new WaitForSeconds(regrowSeconds);

        // 다시 자람
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
        {
            transform.localScale = baseScale * Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }
        transform.localScale = baseScale;
        hits = 0;
        Felled = false;
        foreach (var c in colliders) c.enabled = true;
    }
}
