using System.Collections.Generic;
using UnityEngine;

// 야생 나무: 주변에 열매를 떨어뜨린다. 처음 씨앗을 얻는 곳.
public class WildTree : MonoBehaviour
{
    public int species;
    float timer;

    public void Init(int species)
    {
        this.species = species;
        var sp = GameManager.I.species[species];
        transform.localScale = Vector3.one * 2.4f;
        Shapes.AddSprite(gameObject, sp.matureSprite, true, sp.placeholderColor * 0.8f, 1);
        gameObject.AddComponent<CircleCollider2D>().radius = 0.2f; // 줄기만 막힘
        timer = Random.Range(0f, sp.produceInterval);
    }

    void Update()
    {
        var sp = GameManager.I.species[species];
        timer += Time.deltaTime;
        if (timer < sp.produceInterval * 1.5f) return;
        timer = 0f;
        if (WorldItem.CountNear(transform.position, 3f) >= 3) return;
        Vector2 dir = Random.insideUnitCircle.normalized;
        WorldItem.Spawn(species, (Vector2)transform.position + dir * Random.Range(1.4f, 2.2f), Vector2.zero, false);
    }

    void OnGUI()
    {
        Shapes.WorldLabel(transform.position + Vector3.down * 1.6f, "야생 " + GameManager.I.species[species].displayName);
    }
}
