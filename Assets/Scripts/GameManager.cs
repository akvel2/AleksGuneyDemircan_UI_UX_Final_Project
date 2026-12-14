using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs the waves of triangles, keeps score and decides win or lose.
/// Esc opens the pause menu during play; after the round, R restarts and Esc returns to the Main Menu.
/// </summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private GameHUD hud;
    [SerializeField] private PauseMenu pauseMenu;

    [Header("Waves")]
    [SerializeField] private int totalWaves = 5;
    [SerializeField] private int firstWaveCount = 4;
    [SerializeField] private int extraEnemiesPerWave = 2;
    [SerializeField] private float baseEnemySpeed = 2f;
    [SerializeField] private float speedPerWave = 0.35f;
    [SerializeField] private float spawnInterval = 0.5f;
    [SerializeField] private float breakBetweenWaves = 2f;

    [SerializeField] private string menuSceneName = "MainMenu";

    private Camera cam;
    private int score;
    private int aliveEnemies;
    private bool roundOver;

    public void Configure(PlayerController playerController, Enemy enemy, GameHUD gameHud, PauseMenu pause)
    {
        player = playerController;
        enemyPrefab = enemy;
        hud = gameHud;
        pauseMenu = pause;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        cam = Camera.main;
        player.HealthChanged += hud.SetHealth;
        player.Died += OnPlayerDied;
        hud.SetHealth(player.Health);
        hud.SetScore(0);
        StartCoroutine(RunWaves());
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (roundOver || pauseMenu == null)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(menuSceneName);
            }
            else
            {
                pauseMenu.HandleEscape();
            }
        }
        else if (roundOver && keyboard.rKey.wasPressedThisFrame)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private IEnumerator RunWaves()
    {
        for (int wave = 1; wave <= totalWaves; wave++)
        {
            hud.SetWave(wave, totalWaves);
            hud.ShowBanner(wave == totalWaves ? "FINAL WAVE" : $"WAVE {wave}");
            yield return new WaitForSeconds(breakBetweenWaves);

            int count = firstWaveCount + extraEnemiesPerWave * (wave - 1);
            float speed = baseEnemySpeed + speedPerWave * (wave - 1);
            for (int i = 0; i < count; i++)
            {
                if (roundOver) yield break;
                SpawnEnemy(speed);
                yield return new WaitForSeconds(spawnInterval);
            }

            while (aliveEnemies > 0 && !roundOver)
            {
                yield return null;
            }
            if (roundOver) yield break;
        }

        roundOver = true;
        hud.ShowEnd("YOU SURVIVED", score);
    }

    private void SpawnEnemy(float speed)
    {
        Enemy enemy = Instantiate(enemyPrefab, RandomPointOutsideView(), Quaternion.identity);
        enemy.Init(player, speed);
        enemy.Killed += OnEnemyKilled;
        aliveEnemies++;
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        aliveEnemies--;
        score += enemy.ScoreValue;
        hud.SetScore(score);
    }

    private void OnPlayerDied()
    {
        if (roundOver) return;
        roundOver = true;
        hud.ShowEnd("YOU DIED", score);
    }

    private Vector2 RandomPointOutsideView()
    {
        float halfHeight = cam.orthographicSize + 1f;
        float halfWidth = cam.orthographicSize * cam.aspect + 1f;
        Vector2 centre = cam.transform.position;
        switch (Random.Range(0, 4))
        {
            case 0: return centre + new Vector2(Random.Range(-halfWidth, halfWidth), halfHeight);
            case 1: return centre + new Vector2(Random.Range(-halfWidth, halfWidth), -halfHeight);
            case 2: return centre + new Vector2(-halfWidth, Random.Range(-halfHeight, halfHeight));
            default: return centre + new Vector2(halfWidth, Random.Range(-halfHeight, halfHeight));
        }
    }
}
