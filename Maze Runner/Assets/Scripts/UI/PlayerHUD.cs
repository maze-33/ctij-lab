using UnityEngine;

public class PlayerHUD : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] Health health;
    [SerializeField] PlayerCombat combat;
    [SerializeField] PlayerInteractor interactor;
    [SerializeField] Heartbeat heartbeat;

    static readonly Color HealthColor = new Color(0.85f, 0.2f, 0.2f);
    static readonly Color StaminaColor = new Color(0.25f, 0.6f, 1f);
    static readonly Color BackColor = new Color(0f, 0f, 0f, 0.6f);

    float damageFlashUntil;

    void Awake()
    {
        if (player == null) player = GetComponent<PlayerController>();
        if (health == null) health = GetComponent<Health>();
        if (combat == null) combat = GetComponent<PlayerCombat>();
        if (interactor == null) interactor = GetComponent<PlayerInteractor>();
        if (heartbeat == null) heartbeat = GetComponent<Heartbeat>();
    }

    void OnEnable()
    {
        if (health != null) health.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        if (health != null) health.Damaged -= OnDamaged;
    }

    void OnDamaged(float amount)
    {
        damageFlashUntil = Time.time + 0.15f;
    }

    void OnGUI()
    {
        if (heartbeat != null && heartbeat.Pulse > 0f) DrawEdges(new Color(0.6f, 0f, 0f, heartbeat.Pulse * 0.45f), 40f);

        if (Time.time < damageFlashUntil)
            DrawRect(new Rect(0, 0, Screen.width, Screen.height), new Color(1f, 0f, 0f, 0.25f));

        DrawRect(new Rect(Screen.width / 2f - 2f, Screen.height / 2f - 2f, 4f, 4f), Color.white);

        float y = Screen.height - 70f;
        if (health != null)
        {
            DrawBar(new Rect(20f, y, 260f, 20f), health.Current / health.Max, HealthColor,
                $"HP {Mathf.CeilToInt(health.Current)} / {health.Max:0}");
        }

        if (player != null)
        {
            DrawBar(new Rect(20f, y + 26f, 260f, 14f), player.Stamina / player.MaxStamina, StaminaColor, "");

            string dash = player.DashCooldownLeft > 0f ? $"Dash {player.DashCooldownLeft:0.0}s" : "Dash ready";
            GUI.Label(new Rect(290f, y + 22f, 200f, 22f), dash);
        }

        if (combat != null && combat.Current != null)
        {
            GUIStyle right = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleRight };
            GUI.Label(new Rect(Screen.width - 320f, Screen.height - 50f, 300f, 30f), combat.Current.displayName, right);
        }

        if (interactor != null && interactor.Current != null)
        {
            GUIStyle prompt = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0f, Screen.height / 2f + 30f, Screen.width, 30f), interactor.Current.Prompt, prompt);
        }

        GameManager game = GameManager.Instance;
        if (game != null)
        {
            GUIStyle info = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            GUI.Label(new Rect(20f, 15f, 300f, 26f), $"Keys {game.KeysCollected} / {game.KeysRequired}", info);
            GUI.Label(new Rect(20f, 40f, 300f, 26f), $"Lives {game.Lives}", info);

            if (game.HasMessage)
            {
                GUIStyle message = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                GUI.Label(new Rect(0f, Screen.height * 0.2f, Screen.width, 40f), game.Message, message);
            }
        }

        if (game != null && game.State == GameState.Won)
        {
            DrawRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.6f));
            BigText("YOU ESCAPED!", $"Press {KeyCode.R} to play again");
        }
        else if (game != null && game.State == GameState.GameOver)
        {
            DrawRect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.2f, 0f, 0f, 0.6f));
            BigText("GAME OVER", "Restarting...");
        }
        else if (health != null && health.IsDead)
        {
            BigText("YOU DIED", "");
        }
    }

    static void BigText(string title, string subtitle)
    {
        GUIStyle big = new GUIStyle(GUI.skin.label) { fontSize = 48, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height), title, big);

        if (subtitle.Length == 0) return;
        GUIStyle small = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        GUI.Label(new Rect(0, 60f, Screen.width, Screen.height), subtitle, small);
    }

    static void DrawBar(Rect rect, float fill, Color color, string label)
    {
        DrawRect(rect, BackColor);
        DrawRect(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fill), rect.height), color);
        if (label.Length > 0) GUI.Label(new Rect(rect.x + 6f, rect.y, rect.width, rect.height), label);
    }

    static void DrawEdges(Color color, float thickness)
    {
        DrawRect(new Rect(0f, 0f, Screen.width, thickness), color);
        DrawRect(new Rect(0f, Screen.height - thickness, Screen.width, thickness), color);
        DrawRect(new Rect(0f, thickness, thickness, Screen.height - thickness * 2f), color);
        DrawRect(new Rect(Screen.width - thickness, thickness, thickness, Screen.height - thickness * 2f), color);
    }

    static void DrawRect(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
