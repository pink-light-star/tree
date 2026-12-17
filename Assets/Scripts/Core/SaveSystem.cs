using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 진행 상황을 JSON 파일로 저장한다. (Application.persistentDataPath/save.json)
// 30초마다, 그리고 게임을 끌 때 자동 저장. 시작할 때 자동으로 불러온다.
public static class SaveSystem
{
    [System.Serializable]
    class PlotData
    {
        public bool unlocked;
        public List<int> species = new List<int>();
        public float growth, water;
    }

    [System.Serializable]
    class SaveData
    {
        public int coins;
        public float playerWater;
        public Vector2 playerPos;
        public List<Slot> slots = new List<Slot>();
        public List<PlotData> plots = new List<PlotData>();
        public List<float> priceMult = new List<float>();
    }

    public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    public static void Save(GameManager gm)
    {
        var d = new SaveData
        {
            coins = gm.coins,
            playerWater = gm.player.water,
            playerPos = gm.player.transform.position,
            slots = new List<Slot>(gm.player.slots),
            priceMult = new List<float>(gm.priceMult),
        };
        foreach (var p in gm.plots)
            d.plots.Add(new PlotData { unlocked = p.unlocked, species = new List<int>(p.species), growth = p.growth, water = p.water });

        File.WriteAllText(FilePath, JsonUtility.ToJson(d, true));
    }

    public static bool Load(GameManager gm)
    {
        if (!File.Exists(FilePath)) return false;
        SaveData d;
        try { d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)); }
        catch (System.Exception e) { Debug.LogWarning("저장 파일을 읽지 못했어요: " + e.Message); return false; }
        if (d == null) return false;

        int n = gm.species.Count;
        gm.coins = d.coins;
        gm.player.water = Mathf.Clamp(d.playerWater, 0f, gm.player.waterMax);
        gm.player.transform.position = d.playerPos;

        for (int i = 0; i < gm.player.slots.Length; i++)
        {
            var s = i < d.slots.Count ? d.slots[i] : null;
            bool valid = s != null && s.species >= 0 && s.species < n && s.count > 0;
            gm.player.slots[i] = valid ? s : new Slot();
        }

        for (int i = 0; i < gm.plots.Count && i < d.plots.Count; i++)
        {
            var src = d.plots[i];
            var p = gm.plots[i];
            p.unlocked = src.unlocked;
            p.species.Clear();
            foreach (int s in src.species)
                if (s >= 0 && s < n && p.species.Count < 2) p.species.Add(s);
            p.growth = Mathf.Clamp01(src.growth);
            p.water = Mathf.Clamp01(src.water);
            p.Refresh();
        }

        for (int i = 0; i < gm.priceMult.Length && i < d.priceMult.Count; i++)
            gm.priceMult[i] = Mathf.Clamp(d.priceMult[i], gm.minPriceMultiplier, 1f);

        return true;
    }

    public static void Delete()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }
}
