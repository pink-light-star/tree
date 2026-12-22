using UnityEngine;

// 두 칸을 잇는 나뭇가지. From 에서 To 로 자란다.
// From 은 칸·갈래 아무거나 (RectTransform), To 가 기술 칸이면 잠겼을 때 가지와 잎도 어두워진다.
// 그림은 TechTreeDrawing 이 나무 한 그루로 이어서 그린다.
public class SkillBranch : MonoBehaviour
{
    [SerializeField] private RectTransform from;
    [SerializeField] private RectTransform to;

    public RectTransform From => from;
    public RectTransform To => to;
    public bool Locked { get; set; }
}
