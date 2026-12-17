using System.Collections.Generic;
using UnityEngine;

// 목장의 밭 한 칸. 씨앗을 쏘아 넣으면 심어지고, 물을 주면 자라서 열매를 떨어뜨린다.
// 다 자란 나무에 다른 종류 씨앗을 쏘면 접목되어 두 가지 열매를 번갈아 맺는다.
public class Plot : MonoBehaviour, IInteractable
{
    public bool unlocked;
    public int unlockPrice;

    public readonly List<int> species = new List<int>();
    public float growth;   // 0~1
    public float water;    // 0~1
    float produceTimer;
    int nextFruit;

    SpriteRenderer soil, tree;

    public bool Empty => species.Count == 0;
    public bool Mature => growth >= 1f;
    public bool Hybrid => species.Count > 1;
    public Vector3 Position => transform.position;

    const float WaterPerUse = 0.5f;
    const int PlayerWaterCost = 20;
    const int MaxFruitAround = 4;

    public void Init(bool unlocked, int price)
    {
        this.unlocked = unlocked;
        unlockPrice = price;

        var col = gameObject.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = Vector2.one;
        transform.localScale = Vector3.one * 2f;

        soil = Shapes.AddSprite(gameObject, null, false, Color.gray, 0);
        tree = Shapes.AddSprite(Shapes.Child(transform, "Tree", Vector2.zero, 0f), null, true, Color.white, 2);
        Refresh();
    }

    void OnEnable() { Interactables.All.Add(this); }
    void OnDisable() { Interactables.All.Remove(this); }

    void Update()
    {
        if (Empty) return;
        float dt = Time.deltaTime;

        if (water > 0f)
        {
            water = Mathf.Max(0f, water - Avg(s => s.waterUse) * dt);
            if (!Mature)
            {
                growth = Mathf.Min(1f, growth + dt / Avg(s => s.growTime));
            }
            else
            {
                produceTimer += dt;
                float interval = Avg(s => s.produceInterval) * (Hybrid ? 0.8f : 1f);
                if (produceTimer >= interval)
                {
                    produceTimer = 0f;
                    if (WorldItem.CountNear(transform.position, 2.5f) < MaxFruitAround)
                    {
                        int s = species[nextFruit % species.Count];
                        nextFruit++;
                        Vector2 dir = Random.insideUnitCircle.normalized;
                        WorldItem.Spawn(s, (Vector2)transform.position + dir * 1.3f, dir * 2f, false);
                    }
                }
            }
        }
        Refresh();
    }

    float Avg(System.Func<TreeSpecies, float> f)
    {
        float sum = 0f;
        foreach (int s in species) sum += f(GameManager.I.species[s]);
        return sum / species.Count;
    }

    public bool TryReceive(WorldItem item)
    {
        if (!unlocked) return false;

        if (Empty)
        {
            species.Add(item.species);
            growth = 0f;
            water = Mathf.Max(water, 0.3f);
            produceTimer = 0f;
            Refresh();
            return true;
        }

        if (Mature && !Hybrid && species[0] != item.species)
        {
            species.Add(item.species);
            Refresh();
            return true;
        }
        return false;
    }

    public void ChopDown()
    {
        // 나무를 베면 각 종류 씨앗 하나씩 돌려준다.
        foreach (int s in species)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            WorldItem.Spawn(s, (Vector2)transform.position + dir, dir * 2f, false);
        }
        species.Clear();
        growth = 0f;
        produceTimer = 0f;
        nextFruit = 0;
        Refresh();
    }

    public void Refresh()
    {
        var gm = GameManager.I;
        soil.color = !unlocked ? new Color(0.25f, 0.25f, 0.25f)
                   : Color.Lerp(new Color(0.55f, 0.5f, 0.45f), new Color(0.35f, 0.4f, 0.55f), water);

        if (Empty)
        {
            tree.transform.localScale = Vector3.zero;
            return;
        }

        var main = gm.species[species[0]];
        Color c = main.placeholderColor;
        if (Hybrid) c = Color.Lerp(c, gm.species[species[1]].placeholderColor, 0.5f);
        Sprite art = Mature ? main.matureSprite : main.saplingSprite;
        Shapes.SetSprite(tree, art, true, c);
        // 트리는 부모(밭) 스케일 2 기준
        tree.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 0.9f, growth);
    }

    // --- 상호작용 (E) ---
    public string Prompt(Player p)
    {
        if (!unlocked) return $"[E] 밭 구매 ({unlockPrice} 코인)";
        if (Empty) return null;
        string s = $"[E] 물 주기 (물 -{PlayerWaterCost})";
        s += "   [X] 나무 베기";
        return s;
    }

    public void Interact(Player p)
    {
        var gm = GameManager.I;
        if (!unlocked)
        {
            if (gm.coins >= unlockPrice)
            {
                gm.coins -= unlockPrice;
                unlocked = true;
                Refresh();
            }
            else gm.Toast("코인이 부족해요");
            return;
        }
        if (Empty) return;
        if (p.water >= PlayerWaterCost)
        {
            p.water -= PlayerWaterCost;
            water = Mathf.Min(1f, water + WaterPerUse);
        }
        else gm.Toast("물통이 비었어요. 연못에서 채우세요");
    }

    public void SecondaryInteract(Player p)
    {
        if (unlocked && !Empty) ChopDown();
    }

    void OnGUI()
    {
        var gm = GameManager.I;
        string text;
        if (!unlocked) text = $"잠긴 밭\n{unlockPrice} 코인";
        else if (Empty) text = "빈 밭\n(씨앗을 쏘세요)";
        else
        {
            string name = gm.species[species[0]].displayName;
            if (Hybrid) name += " × " + gm.species[species[1]].displayName;
            string state = Mature ? "다 자람" : $"성장 {Mathf.RoundToInt(growth * 100)}%";
            text = $"{name}\n{state} · 물 {Mathf.RoundToInt(water * 100)}%";
            if (water <= 0f) text += "\n(물 부족!)";
        }
        Shapes.WorldLabel(transform.position + Vector3.down * 1.3f, text);
    }
}
