using System.Collections.Generic;
using UnityEngine;

// 판매함: 열매를 쏘아 넣으면 팔린다. 같은 걸 많이 팔면 가격이 떨어졌다가 서서히 회복된다.
public class Market : MonoBehaviour
{
    public void Init()
    {
        transform.localScale = Vector3.one * 1.6f;
        Shapes.AddSprite(gameObject, null, false, new Color(0.6f, 0.55f, 0.3f), 1);
        var col = gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = Vector2.one;
    }

    public void Sell(WorldItem item)
    {
        GameManager.I.Sell(item.species);
    }

    void OnGUI() { Shapes.WorldLabel(transform.position + Vector3.down * 1.2f, "판매함\n(열매를 쏘아 넣기)"); }
}
