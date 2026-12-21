using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class TreeSpawnZone2D : MonoBehaviour
{
    [Header("스폰 설정")]
    [SerializeField] private TreeMove treePrefab;
    [SerializeField] private Transform spawnParent;
    [SerializeField] private int spawnCount = 3;

    private BoxCollider2D _zoneCollider;

    public Bounds ZoneBounds => _zoneCollider.bounds;

    private void Awake()
    {
        _zoneCollider = GetComponent<BoxCollider2D>();
        SpawnTrees();
    }

    public void SpawnTrees()
    {
        if (treePrefab == null) return;

        Bounds b = _zoneCollider.bounds;
        Transform parentTransform = spawnParent != null ? spawnParent : transform;

        for (int i = 0; i < spawnCount; i++)
        {
            Vector2 spawnPos = new Vector2(
                Random.Range(b.min.x, b.max.x),
                Random.Range(b.min.y, b.max.y)
            );

            TreeMove tree = Instantiate(treePrefab, spawnPos, Quaternion.identity, parentTransform);
            tree.Initialize(this);
        }
    }
}