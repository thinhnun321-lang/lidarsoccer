using System.Collections.Generic;
using UnityEngine;

public class ZoneHexSpawner : MonoBehaviour
{
    private BoxCollider spawnZone;
    public GameObject scoreBoxPrefab;

    [SerializeField] private Transform cellParent;
    [SerializeField] private ParticleZoneHitDetector detector;

    [Header("Spawn")]
    public int spawnCount = 20;

    [Header("Scale")]
    [Range(0.3f, 1f)]
    public float fitRatio = 0.9f;

    [Header("Score")]
    public int minScore = 10;
    public int maxScore = 100;

    private readonly List<GameObject> spawnedBoxes = new();

    private void Awake()
    {
        spawnZone = GetComponent<BoxCollider>();
    }

    private void Start()
    {
        SpawnAll();
    }

    public void SpawnAll()
    {
        Clear();

        Bounds b = spawnZone.bounds;

        float zoneWidth = b.size.x;
        float zoneHeight = b.size.z;

        int columns = Mathf.CeilToInt(Mathf.Sqrt(spawnCount * zoneWidth / zoneHeight));
        int rows = Mathf.CeilToInt((float)spawnCount / columns);

        float cellWidth = zoneWidth / columns;
        float cellHeight = zoneHeight / (rows * 0.75f);
        float cellSize = Mathf.Min(cellWidth, cellHeight);

        float xSpacing = cellSize;
        float zSpacing = cellSize * 0.866f;

        int spawned = 0;
        int row = 0;

        for (float z = b.min.z + cellSize / 2; z < b.max.z && spawned < spawnCount; z += zSpacing)
        {
            bool offsetRow = row % 2 == 1;
            float startX = b.min.x + cellSize / 2 + (offsetRow ? xSpacing / 2 : 0);

            for (float x = startX; x < b.max.x && spawned < spawnCount; x += xSpacing)
            {
                SpawnOne(new Vector3(x, b.center.y, z), cellSize);
                spawned++;
            }

            row++;
        }
    }

    void SpawnOne(Vector3 pos, float cellSize)
    {
        GameObject box = Instantiate(scoreBoxPrefab, pos, Quaternion.identity, cellParent);
        spawnedBoxes.Add(box);

        // Scale
        Renderer r = box.GetComponentInChildren<Renderer>();
        if (r != null)
        {
            float scale = (cellSize / Mathf.Max(r.bounds.size.x, r.bounds.size.z)) * fitRatio;
            box.transform.localScale = Vector3.one * scale;
        }

        // Collider
        Collider col = box.GetComponentInChildren<Collider>();
        if (col != null && detector != null)
        {
            detector.RegisterCollider(col);
        }

        // Score
        if (box.TryGetComponent(out ScoreBox sb))
        {
            sb.Init(Random.Range(minScore, maxScore + 1));
        }
    }

    void Clear()
    {
        foreach (var go in spawnedBoxes)
            if (go != null) Destroy(go);

        spawnedBoxes.Clear();

        if (detector != null)
            detector.ClearColliders();
    }
}
