using UnityEngine;

// 화면 HUD: 코인, 물통, 시세, 인벤토리 슬롯, 안내 문구, 알림.
// 값은 GameManager / Player에서 읽어와 보여주기만 한다.
public class Hud : MonoBehaviour
{
    void OnGUI()
    {
        var gm = GameManager.I;
        if (gm == null || gm.player == null || !Shapes.ShowPlaceholders) return;
        var player = gm.player;
        var species = gm.species;

        GUILayout.BeginArea(new Rect(10, 10, 260, 200), GUI.skin.box);
        GUILayout.Label($"코인: {gm.coins}");
        GUILayout.Label($"물통: {Mathf.RoundToInt(player.water)} / {player.waterMax}");
        GUILayout.EndArea();

        GUILayout.BeginArea(new Rect(Screen.width - 230, 10, 220, 30 + species.Count * 22), GUI.skin.box);
        GUILayout.Label("시세");
        for (int i = 0; i < species.Count; i++)
            GUILayout.Label($"{species[i].fruitName}: {gm.PriceOf(i)} 코인");
        GUILayout.EndArea();

        float w = 150, h = 40, total = player.slots.Length * (w + 6);
        float x0 = (Screen.width - total) / 2f, y = Screen.height - h - 40;
        for (int i = 0; i < player.slots.Length; i++)
        {
            var s = player.slots[i];
            string label = s.Empty ? "(비어있음)" : $"{species[s.species].fruitName} x{s.count}";
            string mark = i == player.selected ? "▶ " : "";
            GUI.Box(new Rect(x0 + i * (w + 6), y, w, h), $"{mark}[{i + 1}] {label}");
        }

        GUI.Label(new Rect(10, Screen.height - 28, Screen.width - 20, 24),
            "WASD 이동 | 좌클릭 빨아들이기 | 우클릭 쏘기 | 1-4/휠 슬롯 선택 | E 상호작용 | X 나무 베기 | F5 저장 | F9 처음부터");

        var prompt = player.Nearest?.Prompt(player);
        if (!string.IsNullOrEmpty(prompt))
            GUI.Box(new Rect(Screen.width / 2f - 170, y - 40, 340, 28), prompt);

        if (Time.time < gm.ToastUntil)
            GUI.Box(new Rect(Screen.width / 2f - 150, 20, 300, 28), gm.ToastText);
    }
}
