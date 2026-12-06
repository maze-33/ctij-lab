using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState
{
    Playing,
    Won,
    GameOver
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] int keysRequired = 0;
    [SerializeField] int startingLives = 3;
    [SerializeField] float respawnDelay = 2f;
    [SerializeField] float respawnInvulnerability = 2f;
    [SerializeField] float gameOverRestartDelay = 3f;
    [SerializeField] KeyCode restartKey = KeyCode.R;

    PlayerDeath player;
    Vector3 checkpointPosition;
    Quaternion checkpointRotation;
    float messageUntil;

    public GameState State { get; private set; } = GameState.Playing;
    public int KeysCollected { get; private set; }
    public int KeysRequired { get; private set; }
    public int Lives { get; private set; }
    public bool HasAllKeys => KeysCollected >= KeysRequired;
    public string Message { get; private set; } = "";
    public bool HasMessage => Time.time < messageUntil;

    void Awake()
    {
        Instance = this;
        Lives = startingLives;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.GetComponent<PlayerDeath>();
            SetCheckpoint(playerObject.transform.position, playerObject.transform.rotation);
        }

        KeysRequired = keysRequired > 0
            ? keysRequired
            : FindObjectsByType<KeyPickup>(FindObjectsSortMode.None).Length;

        ShowMessage(KeysRequired > 0 ? $"Find {KeysRequired} keys to open the exit" : "Find the exit", 4f);
    }

    void Update()
    {
        if (State != GameState.Playing && Input.GetKeyDown(restartKey)) Restart();
    }

    public void CollectKey(KeyPickup key)
    {
        if (State != GameState.Playing) return;

        KeysCollected++;
        if (player != null) SetCheckpoint(key.transform.position + Vector3.up * 0.05f, player.transform.rotation);

        ShowMessage(HasAllKeys
            ? "All keys found - get to the exit!"
            : $"Key {KeysCollected} / {KeysRequired} - checkpoint saved");
    }

    public void PlayerDied()
    {
        if (State != GameState.Playing) return;

        Lives--;
        if (Lives > 0)
        {
            ShowMessage(Lives == 1 ? "Last life!" : $"{Lives} lives left", respawnDelay + 1.5f);
            Invoke(nameof(RespawnPlayer), respawnDelay);
        }
        else
        {
            State = GameState.GameOver;
            Invoke(nameof(Restart), gameOverRestartDelay);
        }
    }

    public void Win()
    {
        if (State != GameState.Playing) return;

        State = GameState.Won;
        if (player != null) player.Freeze();
    }

    public void Restart()
    {
        CancelInvoke();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ShowMessage(string text, float seconds = 2.5f)
    {
        Message = text;
        messageUntil = Time.time + seconds;
    }

    void SetCheckpoint(Vector3 position, Quaternion rotation)
    {
        checkpointPosition = position;
        checkpointRotation = rotation;
    }

    void RespawnPlayer()
    {
        if (player != null) player.Respawn(checkpointPosition, checkpointRotation, respawnInvulnerability);
    }
}
