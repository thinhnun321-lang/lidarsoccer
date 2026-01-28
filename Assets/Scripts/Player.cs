using TMPro;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

public class Player : MonoBehaviour
{
    int playerScore = 0;

    public TextMeshProUGUI playerScore_Text;

    private void Awake()
    {
        
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void UpdatePlayerScore(int score)
    {
        playerScore += score;
        playerScore_Text.text = $"{playerScore}";
    }
    public void ResetScore()
    {
        playerScore = 0;
        
    }

}
