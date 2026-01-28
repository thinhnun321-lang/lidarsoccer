using System;
using UnityEngine;
using UnityEngine.UI;

public class ScoreBox : MonoBehaviour
{
    int scoreBall;
    Text scoreText;

    Collider myCollider;
    ParticleZoneHitDetector detector;

    Player player;

    private void Awake()
    {
        scoreText = GetComponentInChildren<Text>();
        myCollider = GetComponentInChildren<Collider>();

        detector = FindAnyObjectByType<ParticleZoneHitDetector>();

        player = FindAnyObjectByType<Player>();

        if (player == null)
            Debug.LogError("❌ ScoreBox: Không tìm thấy Player trong scene");

    }

    private void OnEnable()
    {
        if (detector != null)
            detector.OnHit += HandleScoreBoxImpactParticle;
    }

    private void OnDisable()
    {
        if (detector != null)
            detector.OnHit -= HandleScoreBoxImpactParticle;
    }

    public void Init(int score)
    {
        scoreBall = score;
        scoreText.text = scoreBall.ToString();
    }

    // ⚠️ CHỮ KÝ PHẢI GIỐNG EVENT
    void HandleScoreBoxImpactParticle(Collider hitCol, Vector3 hitPos)
    {
        // ❗ chỉ destroy nếu particle hit ĐÚNG collider của box này
        if (hitCol == myCollider)
        {
            player.UpdatePlayerScore(scoreBall);
            Destroy(gameObject);
        }
    }
}
