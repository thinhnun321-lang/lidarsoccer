using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
  

    int timePlay = 60;
    public TextMeshProUGUI timePlay_Text;
    public Button startGame;

    [SerializeField] private GameObject spawnZone;


    private void Awake()
    {
       

        
    }
    private void Start()
    {
       

        spawnZone.SetActive(false);
    }
    private void Update()
    {
        
    }

    public void RestartGame()
    {
        Time.timeScale = 1f; // phòng khi đang pause
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void StartGame()
    {
        spawnZone.SetActive(true);
        StartCoroutine(Countdown());
      


    }
    IEnumerator Countdown()
    {
        while (timePlay > 0)
        {

            timePlay_Text.text = $"{timePlay}";
            yield return new WaitForSeconds(1f);

            timePlay--;
          
        }

        RestartGame();


    }

}
