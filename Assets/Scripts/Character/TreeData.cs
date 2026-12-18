using UnityEngine;

[CreateAssetMenu(fileName = "NewTreeData", menuName = "Tree/TreeData")]
public class TreeData : MonoBehaviour
{
    public string treeName;
    public GameObject treePrefab;
    public float maxHP = 100f;
    public float moveSpeed = 2f;
    public GameObject dropItemPrefab;
}