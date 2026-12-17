using System.Collections.Generic;
using UnityEngine;

// 연못: 물통 채우기
public class Pond : MonoBehaviour, IInteractable
{
    public Vector3 Position => transform.position;

    public void Init()
    {
        transform.localScale = Vector3.one * 3f;
        Shapes.AddSprite(gameObject, null, true, new Color(0.35f, 0.5f, 0.8f), 0);
    }

    void OnEnable() { Interactables.All.Add(this); }
    void OnDisable() { Interactables.All.Remove(this); }

    public string Prompt(Player p) => "[E] 물통 채우기";
    public void Interact(Player p) { p.water = p.waterMax; }
    public void SecondaryInteract(Player p) { }

    void OnGUI() { Shapes.WorldLabel(transform.position, "연못"); }
}
