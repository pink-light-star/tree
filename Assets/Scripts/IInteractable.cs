using System.Collections.Generic;
using UnityEngine;

public interface IInteractable
{
    Vector3 Position { get; }
    string Prompt(Player p);
    void Interact(Player p);
    void SecondaryInteract(Player p);
}

public static class Interactables
{
    public static readonly List<IInteractable> All = new List<IInteractable>();
}
