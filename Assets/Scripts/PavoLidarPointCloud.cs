using UnityEngine;
using System.Collections.Generic;

public class PavoLidarPointCloud : MonoBehaviour
{
    [Header("Input")]
    public PavoUdpReceiver lidar;

    [Header("Particle")]
    public ParticleSystem ps;
    public float pointSize = 0.04f;
    public Color pointColor = Color.green;

    [Header("Motion")]
    [Range(0, 1)] public float smooth = 0.6f;

    [Header("Angle")]
    [Tooltip("Degree per slot (1 = 360 points, 0.5 = 720 points)")]
    public float angleStep = 1f;

    private ParticleSystem.Particle[] particles;

    private int[] slotAge;
    public int maxSlotAge = 5; // số frame được phép sống


    // slotIndex -> last position
    private Vector3[] lastPositions;
    private bool[] slotUpdatedThisFrame;

    private int slotCount;

    void Start()
    {
        slotCount = Mathf.RoundToInt(360f / angleStep);

        slotAge = new int[slotCount];

        if (!ps) ps = GetComponent<ParticleSystem>();


        var main = ps.main;
        main.loop = false;
        main.startSpeed = 0;
        main.startLifetime = Mathf.Infinity;
        main.maxParticles = slotCount;

        particles = new ParticleSystem.Particle[slotCount];
        lastPositions = new Vector3[slotCount];
        slotUpdatedThisFrame = new bool[slotCount];

        ps.Emit(slotCount);
        ps.GetParticles(particles);

        for (int i = 0; i < slotCount; i++)
        {
            particles[i].remainingLifetime = Mathf.Infinity;
            particles[i].startSize = pointSize;
            particles[i].startColor = pointColor;
            particles[i].position = Vector3.zero;
            lastPositions[i] = Vector3.zero;
        }

        ps.SetParticles(particles, slotCount);
    }

    void LateUpdate()
    {
        if (lidar == null) return;

        var frame = lidar.CurrentFrame;
        if (frame == null) return;

        // reset slot flags
        for (int i = 0; i < slotCount; i++)
            slotUpdatedThisFrame[i] = false;

        Vector3 lidarPos = lidar.transform.position;

        // ===== 1️⃣ UPDATE SLOT CÓ DATA =====
        foreach (var p in frame)
        {
            float dx = p.x - lidarPos.x;
            float dz = p.z - lidarPos.z;

            float angleDeg = Mathf.Atan2(dz, dx) * Mathf.Rad2Deg;
            if (angleDeg < 0) angleDeg += 360f;

            int slot = Mathf.RoundToInt(angleDeg / angleStep) % slotCount;

            // ---- DISTANCE FILTER (loại vòng tròn giả) ----
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist < 0.05f || dist > 20f) continue;

            // ---- JUMP FILTER (chặn nhảy tạo ring) ----
            if (lastPositions[slot] != Vector3.zero)
            {
                float jump = Vector3.Distance(lastPositions[slot], p);
                if (jump > 0.5f) continue;
            }

            Vector3 smoothPos = Vector3.Lerp(lastPositions[slot], p, smooth);

            particles[slot].position = smoothPos;
            particles[slot].startSize = pointSize;
            particles[slot].startColor = pointColor;

            lastPositions[slot] = smoothPos;
            slotUpdatedThisFrame[slot] = true;
        }

        // ===== 2️⃣ SLOT KHÔNG CÓ DATA → ẨN (GIỐNG PAVO VIEW) =====
        for (int i = 0; i < slotCount; i++)
        {
            if (!slotUpdatedThisFrame[i])
            {
                // Giữ điểm ở vị trí cũ, nhưng tăng tuổi của slot lên
                slotAge[i]++;
                if (slotAge[i] > maxSlotAge) // maxSlotAge là số frame được phép sống (bạn đã có biến này)
                {
                    // Chỉ ẩn điểm nếu nó đã cũ (quá nhiều frame không có data)
                    particles[i].position = Vector3.one * 9999f; // Đẩy ra xa để ẩn đi thay vì kill particle
                    lastPositions[i] = Vector3.zero;
                }
            }
            else
            {
                particles[i].remainingLifetime = Mathf.Infinity; // Giữ lại nếu có data
                slotAge[i] = 0; // Reset tuổi
            }
        }

        ps.SetParticles(particles, slotCount);
    }

}
