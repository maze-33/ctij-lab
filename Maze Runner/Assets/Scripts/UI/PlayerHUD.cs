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
    static readonly Color CalmTrace = new Color(0.35f, 1f, 0.45f);
    static readonly Color DangerTrace = new Color(1f, 0.25f, 0.2f);
    const float TraceWindow = 2.5f;

    static Texture2D heartTexture;

    float damageFlashUntil;
    readonly float[] beats = new float[12];
    int beatIndex;
    float lastSeenBeat = -10f;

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

    void Update()
    {
        if (heartbeat == null || heartbeat.LastBeat == lastSeenBeat) return;

        lastSeenBeat = heartbeat.LastBeat;
        beats[beatIndex] = lastSeenBeat;
        beatIndex = (beatIndex + 1) % beats.Length;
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

        if (combat != null) DrawWeapons();
        if (heartbeat != null) DrawHeartMonitor();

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

    void DrawWeapons()
    {
        float right = Screen.width - 20f;
        GUIStyle name = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleRight };
        if (combat.Current != null) GUI.Label(new Rect(right - 300f, Screen.height - 58f, 300f, 30f), combat.Current.displayName, name);

        if (combat.Ranged != null)
        {
            string melee = combat.Melee != null ? combat.Melee.displayName : "Fists";
            string first = combat.RangedSelected ? $"<color=#888888>[1] {melee}</color>" : $"<b>[1] {melee}</b>";
            string second = combat.RangedSelected ? $"<b>[2] {combat.Ranged.displayName}</b>" : $"<color=#888888>[2] {combat.Ranged.displayName}</color>";
            GUIStyle slots = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleRight, richText = true };
            GUI.Label(new Rect(right - 300f, Screen.height - 30f, 300f, 22f), $"{first}   {second}", slots);
        }

        if (!combat.RangedSelected) return;

        GUIStyle ammo = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        GUIStyle hint = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleRight };
        Rect ammoRect = new Rect(right - 300f, Screen.height - 96f, 300f, 38f);

        Color old = GUI.color;
        if (combat.Magazine == 0) GUI.color = new Color(1f, 0.4f, 0.35f);
        GUI.Label(ammoRect, $"{combat.Magazine} <size=18>/ {combat.Reserve}</size>", new GUIStyle(ammo) { richText = true });
        GUI.color = old;

        if (combat.IsReloading)
        {
            DrawBar(new Rect(right - 140f, Screen.height - 108f, 140f, 8f), combat.ReloadProgress, Color.white, "");
            GUI.Label(new Rect(right - 300f, Screen.height - 128f, 300f, 22f), "Reloading...", hint);
        }
        else if (combat.Magazine == 0 && combat.Reserve == 0)
        {
            GUI.Label(new Rect(right - 300f, Screen.height - 120f, 300f, 22f), "No ammo", hint);
        }
        else if (combat.Magazine < combat.Ranged.magazineSize && combat.Reserve > 0)
        {
            GUI.Label(new Rect(right - 300f, Screen.height - 120f, 300f, 22f), "[R] Reload", hint);
        }
    }

    void DrawHeartMonitor()
    {
        float now = Time.time;
        float threat = heartbeat.Threat;
        Rect panel = new Rect(Screen.width - 260f, 15f, 240f, 56f);
        DrawRect(panel, BackColor);

        float since = now - heartbeat.LastBeat;
        float beatScale = 1f + 0.28f * Mathf.Exp(-since * 9f);
        float size = 34f * beatScale;
        Rect heart = new Rect(panel.x + 28f - size / 2f, panel.y + 28f - size / 2f, size, size);
        Color old = GUI.color;
        GUI.color = Color.Lerp(new Color(0.85f, 0.25f, 0.3f), new Color(1f, 0.1f, 0.1f), threat);
        GUI.DrawTexture(heart, HeartTexture());
        GUI.color = old;

        GUIStyle bpm = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerLeft };
        GUIStyle unit = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.UpperLeft };
        GUI.Label(new Rect(panel.x + 54f, panel.y + 4f, 60f, 30f), heartbeat.Bpm.ToString(), bpm);
        GUI.Label(new Rect(panel.x + 55f, panel.y + 33f, 60f, 18f), "BPM", unit);

        Rect trace = new Rect(panel.x + 112f, panel.y + 6f, 120f, panel.height - 12f);
        DrawTrace(trace, now, Color.Lerp(CalmTrace, DangerTrace, threat));
    }

    void DrawTrace(Rect area, float now, Color color)
    {
        float baseline = area.y + area.height * 0.62f;
        float scale = area.height * 0.55f;
        float previous = baseline;
        int columns = Mathf.FloorToInt(area.width);

        for (int x = 0; x < columns; x++)
        {
            float low = float.MaxValue;
            float high = float.MinValue;
            for (int sub = 0; sub < 4; sub++)
            {
                float t = now - TraceWindow * (1f - (x + sub / 4f) / columns);
                float y = baseline - Ecg(t) * scale;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }

            low = Mathf.Min(low, previous);
            high = Mathf.Max(high, previous);
            float fade = Mathf.Lerp(0.25f, 1f, x / (float)columns);
            DrawRect(new Rect(area.x + x, low - 0.75f, 1.5f, high - low + 1.5f), new Color(color.r, color.g, color.b, fade));
            previous = baseline - Ecg(now - TraceWindow * (1f - (x + 1f) / columns)) * scale;
        }
    }

    float Ecg(float time)
    {
        float latest = float.MinValue;
        foreach (float beat in beats)
        {
            if (beat <= time && beat > latest) latest = beat;
        }
        if (latest == float.MinValue) return 0f;

        float s = time - latest;
        return 0.12f * Bump(s, 0.04f, 0.02f)
             - 0.15f * Bump(s, 0.09f, 0.012f)
             + 1f * Bump(s, 0.11f, 0.016f)
             - 0.3f * Bump(s, 0.135f, 0.014f)
             + 0.22f * Bump(s, 0.28f, 0.04f);
    }

    static float Bump(float x, float center, float width)
    {
        float d = (x - center) / width;
        return Mathf.Exp(-0.5f * d * d);
    }

    static Texture2D HeartTexture()
    {
        if (heartTexture != null) return heartTexture;

        const int size = 64;
        heartTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < 4; sy++)
                {
                    for (int sx = 0; sx < 4; sx++)
                    {
                        float u = (x + (sx + 0.5f) / 4f) / size * 2.7f - 1.35f;
                        float v = (y + (sy + 0.5f) / 4f) / size * 2.7f - 1.25f;
                        float a = u * u + v * v - 1f;
                        if (a * a * a - u * u * v * v * v <= 0f) inside++;
                    }
                }
                pixels[y * size + x] = new Color(1f, 1f, 1f, inside / 16f);
            }
        }

        heartTexture.SetPixels(pixels);
        heartTexture.Apply();
        return heartTexture;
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
