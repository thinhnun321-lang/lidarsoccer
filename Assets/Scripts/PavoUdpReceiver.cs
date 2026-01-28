using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using System.Collections.Generic;

public class PavoUdpReceiver : MonoBehaviour
{
    [Header("UDP Config")]
    public int listenPort = 2368;
    public bool autoStart = true;

    [Header("LiDAR Range (m)")]
    public float minDistance = 0.3f;
    public float maxDistance = 6.0f;

    [Header("Angle Resolution")]
    [Tooltip("Degree per ray (should match viewer angleStep)")]
    public float angleResolution = 1f;

    private UdpClient udpClient;
    private Thread receiveThread;
    private bool running;

    private Vector3 lidarOrigin;

    // ===== REALTIME FRAME =====
    private List<Vector3> currentFrame = new();
    private volatile bool hasNewFrame;

    void Start()
    {
        lidarOrigin = transform.position;

        if (autoStart)
            StartUDP();
    }

    void OnDestroy()
    {
        StopUDP();
    }

    public void StartUDP()
    {
        try
        {
            udpClient = new UdpClient(listenPort);
            udpClient.Client.ReceiveBufferSize = 1024 * 1024;

            running = true;
            receiveThread = new Thread(ReceiveLoop);
            receiveThread.IsBackground = true;
            receiveThread.Start();

            Debug.Log($"[PAVO] UDP Listening on port {listenPort}");
        }
        catch (Exception e)
        {
            Debug.LogError("[PAVO] UDP Start Error: " + e.Message);
        }
    }

    public void StopUDP()
    {
        running = false;
        receiveThread = null;

        udpClient?.Close();
        udpClient = null;
    }

    void ReceiveLoop()
    {
        IPEndPoint remoteEP = new(IPAddress.Any, 0);

        while (running)
        {
            try
            {
                byte[] data = udpClient.Receive(ref remoteEP);
                ParsePacket(data);
            }
            catch (SocketException e)
            {
                if (running)
                    Debug.LogWarning("[PAVO] UDP Receive Error: " + e.Message);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PAVO] UDP Receive Error: " + e.Message);
            }
        }
    }

    // ======================================
    // PARSE PACKET – NEAREST PER ANGLE
    // ======================================
    void ParsePacket(byte[] data)
    {
        int pointSize = 6;
        int count = data.Length / pointSize;

        // 🔥 buffer theo góc: mỗi góc chỉ giữ 1 điểm gần nhất
        Dictionary<int, Vector3> anglePoint = new();
        Dictionary<int, float> angleDistance = new();

        for (int i = 0; i < count; i++)
        {
            int offset = i * pointSize;

            ushort angleRaw = BitConverter.ToUInt16(data, offset);
            ushort distanceRaw = BitConverter.ToUInt16(data, offset + 2);

            float angleDeg = angleRaw * 0.01f;
            float distanceM = distanceRaw * 0.002f;

            if (distanceM < minDistance || distanceM > maxDistance)
                continue;

            int angleKey = Mathf.FloorToInt(angleDeg / angleResolution);

            float rad = angleDeg * Mathf.Deg2Rad;
            Vector3 localPos = new(
                Mathf.Cos(rad) * distanceM,
                0f,
                Mathf.Sin(rad) * distanceM
            );

            Vector3 worldPos = lidarOrigin + localPos;

            if (!angleDistance.ContainsKey(angleKey))
            {
                angleDistance[angleKey] = distanceM;
                anglePoint[angleKey] = worldPos;
            }
            else if (distanceM < angleDistance[angleKey])
            {
                angleDistance[angleKey] = distanceM;
                anglePoint[angleKey] = worldPos;
            }
        }

        // build frame
        var frame = new List<Vector3>(anglePoint.Count);
        foreach (var kv in anglePoint)
            frame.Add(kv.Value);

        // overwrite realtime frame
        lock (currentFrame)
        {
            currentFrame = frame;
            hasNewFrame = true;
        }
    }

    // ======================================
    // MAIN THREAD ACCESS
    // ======================================
    public bool TryGetFrame(out List<Vector3> frame)
    {
        if (!hasNewFrame)
        {
            frame = null;
            return false;
        }

        lock (currentFrame)
        {
            frame = currentFrame;
            hasNewFrame = false;
            return true;
        }
    }

    public IReadOnlyList<Vector3> CurrentFrame
    {
        get
        {
            lock (currentFrame)
                return currentFrame;
        }
    }
}
