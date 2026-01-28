using System;
using System.Collections.Generic;
using UnityEngine;

public class ParticleZoneHitDetector : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private ParticleSystem ps;

    [Header("Effect")]
    [SerializeField] private GameObject hitEffectPrefab;
    [SerializeField] private float effectLifetime = 1.5f;

    [Header("Zone")]
    [SerializeField] private List<Collider> zoneColliders = new();

    [Header("Detection")]
    [SerializeField] private float hitCooldown = 0.15f;

    public event Action<Collider, Vector3> OnHit;

    private ParticleSystem.Particle[] particles;
    private float lastHitTime;

    // cache bounds để tránh gọi col.bounds nhiều lần
    private readonly List<Bounds> cachedBounds = new();

    void Awake()
    {
        if (!ps)
            ps = GetComponent<ParticleSystem>();

        int max = ps.main.maxParticles;
        particles = new ParticleSystem.Particle[max];
    }

    // =============================
    // PUBLIC API
    // =============================

    public void RegisterCollider(Collider col)
    {
        if (!col) return;
        if (zoneColliders.Contains(col)) return;

        zoneColliders.Add(col);
        cachedBounds.Add(col.bounds); // cache lần đầu
    }

    public void ClearColliders()
    {
        zoneColliders.Clear();
        cachedBounds.Clear();
    }

    // =============================
    // UPDATE LOOP
    // =============================

    void Update()
    {
        if (zoneColliders.Count == 0) return;
        if (Time.time - lastHitTime < hitCooldown) return;

        int count = ps.GetParticles(particles);
        if (count == 0) return;

        // update bounds (trường hợp collider di chuyển)
        for (int i = 0; i < zoneColliders.Count; i++)
        {
            if (zoneColliders[i])
                cachedBounds[i] = zoneColliders[i].bounds;
        }

        for (int i = 0; i < count; i++)
        {
            Vector3 worldPos = particles[i].position;

            for (int c = 0; c < cachedBounds.Count; c++)
            {
                if (cachedBounds[c].Contains(worldPos))
                {
                    Collider hitCol = zoneColliders[c];
                    if (!hitCol) continue;

                    lastHitTime = Time.time;
                    OnHit?.Invoke(hitCol, worldPos);
                    SpawnHitEffect(worldPos);
                    return; // 🔴 chỉ cần 1 hit / frame
                }
            }
        }
    }

    // =============================
    // EFFECT
    // =============================

    void SpawnHitEffect(Vector3 pos)
    {
        if (!hitEffectPrefab) return;
        Destroy(Instantiate(hitEffectPrefab, pos, Quaternion.identity), effectLifetime);
    }
}
