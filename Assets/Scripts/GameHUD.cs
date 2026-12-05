using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameHUD : MonoBehaviour
{
    [Header("references")]
    public EnhancedMeshGenerator gameManager;
    public TMP_Text timerText;
    public GameObject[] lifeCircles;

    [Header("timer settings")]
    public float roundDuration = 30f;

    private float remainingTime;
    private int lastLives = -1;
    private bool hasReloaded;

    void Start()
    {
        remainingTime = roundDuration;
        UpdateTimerUI();
        UpdateLivesUI();
    }

    void Update()
    {
        if (hasReloaded) return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            UpdateTimerUI();
            hasReloaded = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        UpdateTimerUI();
        UpdateLivesUI();
    }

    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            timerText.text = $"Time: {Mathf.CeilToInt(remainingTime)}s";
        }
    }

    private void UpdateLivesUI()
    {
        if (gameManager == null || lifeCircles == null) return;

        int lives = gameManager.PlayerLives;
        if (lives == lastLives) return;

        lastLives = lives;
        for (int i = 0; i < lifeCircles.Length; i++)
        {
            if (lifeCircles[i] != null)
            {
                lifeCircles[i].SetActive(i < lives);
            }
        }
    }
}