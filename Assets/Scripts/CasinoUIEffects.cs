using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// CasinoUIEffects - Provides casino-style visual effects for the HUD
/// Features:
/// - Glowing borders on important UI elements
/// - Subtle sparkle effects
/// - Gold/red casino color scheme styling
/// - Animated elements for excitement
/// </summary>
public class CasinoUIEffects : MonoBehaviour
{
    public static CasinoUIEffects Instance { get; private set; }

    // Animation timers
    private float pulseTime = 0f;
    private float sparkleTimer = 0f;

    // Sparkle effects list
    private List<UISparkle> sparkles = new List<UISparkle>();
    private const int MAX_SPARKLES = 15;

    // Win celebration effects
    private bool celebrationActive = false;
    private float celebrationTimer = 0f;
    private int celebrationGoldAmount = 0;
    private List<CoinBurst> coinBursts = new List<CoinBurst>();

    // Cached textures
    private Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();
    private bool initialized = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        CreateTextures();
        initialized = true;
    }

    void CreateTextures()
    {
        CacheTexture("gold", new Color(1f, 0.85f, 0.2f, 1f));
        CacheTexture("goldGlow", new Color(1f, 0.85f, 0.2f, 0.3f));
        CacheTexture("red", new Color(0.9f, 0.2f, 0.15f, 1f));
        CacheTexture("redGlow", new Color(0.9f, 0.2f, 0.15f, 0.3f));
        CacheTexture("white", Color.white);
        CacheTexture("green", new Color(0.2f, 0.9f, 0.3f, 1f));
        CacheTexture("greenGlow", new Color(0.2f, 0.9f, 0.3f, 0.3f));
    }

    void CacheTexture(string name, Color color)
    {
        if (!textureCache.ContainsKey(name))
        {
            Texture2D tex = new Texture2D(2, 2);
            Color[] pixels = new Color[4];
            for (int i = 0; i < 4; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            textureCache[name] = tex;
        }
    }

    Texture2D GetTexture(string name)
    {
        return textureCache.TryGetValue(name, out Texture2D tex) ? tex : Texture2D.whiteTexture;
    }

    void Update()
    {
        if (!MainMenu.GameStarted) return;

        pulseTime += Time.deltaTime;
        sparkleTimer += Time.deltaTime;

        // Update sparkles
        for (int i = sparkles.Count - 1; i >= 0; i--)
        {
            var s = sparkles[i];
            s.lifetime -= Time.deltaTime;
            s.y -= Time.deltaTime * 20f; // Float up
            if (s.lifetime <= 0)
            {
                sparkles.RemoveAt(i);
            }
            else
            {
                sparkles[i] = s;
            }
        }

        // Update celebration
        if (celebrationActive)
        {
            celebrationTimer -= Time.deltaTime;
            if (celebrationTimer <= 0)
            {
                celebrationActive = false;
                coinBursts.Clear();
            }

            // Update coin bursts
            for (int i = coinBursts.Count - 1; i >= 0; i--)
            {
                var coin = coinBursts[i];
                coin.x += coin.vx * Time.deltaTime;
                coin.y += coin.vy * Time.deltaTime;
                coin.vy += 500f * Time.deltaTime; // Gravity
                coin.lifetime -= Time.deltaTime;
                coin.rotation += coin.rotSpeed * Time.deltaTime;

                if (coin.lifetime <= 0)
                {
                    coinBursts.RemoveAt(i);
                }
                else
                {
                    coinBursts[i] = coin;
                }
            }
        }
    }

    void OnGUI()
    {
        if (!MainMenu.GameStarted || !initialized) return;
        if (CasinoMainMenu.CasinoMenuActive) return;

        // Draw sparkles
        DrawSparkles();

        // Draw celebration effects
        if (celebrationActive)
        {
            DrawCelebration();
        }
    }

    void DrawSparkles()
    {
        foreach (var sparkle in sparkles)
        {
            float alpha = sparkle.lifetime / sparkle.maxLifetime;
            float pulse = Mathf.Sin(sparkle.lifetime * 15f) * 0.3f + 0.7f;

            GUI.color = new Color(
                sparkle.color.r,
                sparkle.color.g,
                sparkle.color.b,
                alpha * pulse
            );

            float size = sparkle.size * (0.5f + alpha * 0.5f);
            GUI.DrawTexture(new Rect(sparkle.x - size / 2, sparkle.y - size / 2, size, size), GetTexture("white"));
        }
        GUI.color = Color.white;
    }

    void DrawCelebration()
    {
        // Draw coin bursts
        foreach (var coin in coinBursts)
        {
            float alpha = Mathf.Min(1f, coin.lifetime * 2f);
            GUI.color = new Color(1f, 0.85f, 0.2f, alpha);

            // Simple coin representation
            Matrix4x4 matrixBackup = GUI.matrix;
            GUIUtility.RotateAroundPivot(coin.rotation, new Vector2(coin.x, coin.y));
            GUI.DrawTexture(new Rect(coin.x - 8, coin.y - 8, 16, 16), GetTexture("gold"));
            GUI.matrix = matrixBackup;
        }

        // Draw win text
        if (celebrationTimer > 0)
        {
            float scale = 1f + Mathf.Sin(pulseTime * 8f) * 0.1f;
            float alpha = Mathf.Min(1f, celebrationTimer);

            GUIStyle winStyle = new GUIStyle();
            winStyle.fontSize = Mathf.RoundToInt(48 * scale);
            winStyle.fontStyle = FontStyle.Bold;
            winStyle.alignment = TextAnchor.MiddleCenter;
            winStyle.normal.textColor = new Color(1f, 0.9f, 0.2f, alpha);

            // Glow behind text
            GUI.color = new Color(1f, 0.85f, 0.2f, alpha * 0.3f);
            GUI.DrawTexture(new Rect(Screen.width / 2 - 200, Screen.height / 3 - 40, 400, 80), GetTexture("white"));

            GUI.Label(new Rect(0, Screen.height / 3 - 30, Screen.width, 60),
                $"+{celebrationGoldAmount}g!", winStyle);
        }

        GUI.color = Color.white;
    }

    // ============ PUBLIC API ============

    /// <summary>
    /// Draw a glowing gold border around a rect
    /// </summary>
    public void DrawGlowingBorder(Rect rect, float thickness = 2f, string color = "gold")
    {
        if (!initialized) return;

        float pulse = 0.6f + Mathf.Sin(pulseTime * 3f) * 0.4f;

        // Outer glow
        GUI.color = new Color(
            color == "gold" ? 1f : (color == "red" ? 0.9f : 0.2f),
            color == "gold" ? 0.85f : (color == "red" ? 0.2f : 0.9f),
            color == "gold" ? 0.2f : (color == "red" ? 0.15f : 0.3f),
            0.2f * pulse
        );
        GUI.DrawTexture(new Rect(rect.x - 4, rect.y - 4, rect.width + 8, rect.height + 8), GetTexture("white"));

        // Inner border
        GUI.color = new Color(
            color == "gold" ? 1f : (color == "red" ? 0.9f : 0.2f),
            color == "gold" ? 0.85f : (color == "red" ? 0.2f : 0.9f),
            color == "gold" ? 0.2f : (color == "red" ? 0.15f : 0.3f),
            pulse
        );

        // Top
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), GetTexture("white"));
        // Bottom
        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), GetTexture("white"));
        // Left
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), GetTexture("white"));
        // Right
        GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), GetTexture("white"));

        GUI.color = Color.white;
    }

    /// <summary>
    /// Spawn sparkles at a position
    /// </summary>
    public void SpawnSparkles(float x, float y, int count = 5, Color? color = null)
    {
        Color sparkleColor = color ?? new Color(1f, 0.9f, 0.3f);

        for (int i = 0; i < count && sparkles.Count < MAX_SPARKLES; i++)
        {
            sparkles.Add(new UISparkle
            {
                x = x + Random.Range(-30f, 30f),
                y = y + Random.Range(-20f, 20f),
                size = Random.Range(4f, 10f),
                lifetime = Random.Range(0.5f, 1f),
                maxLifetime = Random.Range(0.5f, 1f),
                color = sparkleColor
            });
        }
    }

    /// <summary>
    /// Trigger a win celebration effect
    /// </summary>
    public void TriggerWinCelebration(int goldAmount, float x = -1, float y = -1)
    {
        celebrationActive = true;
        celebrationTimer = 2.5f;
        celebrationGoldAmount = goldAmount;

        // Default to center of screen
        if (x < 0) x = Screen.width / 2;
        if (y < 0) y = Screen.height / 2;

        // Spawn coin bursts
        int coinCount = Mathf.Min(goldAmount / 10, 30); // More coins for bigger wins
        for (int i = 0; i < coinCount; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float speed = Random.Range(200f, 500f);

            coinBursts.Add(new CoinBurst
            {
                x = x,
                y = y,
                vx = Mathf.Cos(angle) * speed,
                vy = Mathf.Sin(angle) * speed - 300f, // Initial upward boost
                lifetime = Random.Range(1f, 2f),
                rotation = Random.Range(0f, 360f),
                rotSpeed = Random.Range(-500f, 500f)
            });
        }

        // Also spawn some sparkles
        SpawnSparkles(x, y, 15, new Color(1f, 0.9f, 0.3f));
    }

    /// <summary>
    /// Draw a casino-style panel background
    /// </summary>
    public void DrawCasinoPanel(Rect rect, bool withGlow = true)
    {
        if (!initialized) return;

        // Outer glow
        if (withGlow)
        {
            float pulse = 0.3f + Mathf.Sin(pulseTime * 2f) * 0.1f;
            GUI.color = new Color(1f, 0.85f, 0.2f, pulse);
            GUI.DrawTexture(new Rect(rect.x - 6, rect.y - 6, rect.width + 12, rect.height + 12), GetTexture("white"));
        }

        // Dark panel background
        GUI.color = new Color(0.04f, 0.02f, 0.02f, 0.98f);
        GUI.DrawTexture(rect, GetTexture("white"));

        // Gold border
        DrawGlowingBorder(rect, 2f, "gold");

        GUI.color = Color.white;
    }

    /// <summary>
    /// Get a pulsing alpha value for animations
    /// </summary>
    public float GetPulse(float speed = 1f, float min = 0.5f, float max = 1f)
    {
        return min + (Mathf.Sin(pulseTime * speed) + 1f) * 0.5f * (max - min);
    }

    /// <summary>
    /// Get the current pulse time
    /// </summary>
    public float GetPulseTime()
    {
        return pulseTime;
    }

    void OnDestroy()
    {
        foreach (var tex in textureCache.Values)
        {
            if (tex != null) Destroy(tex);
        }
        textureCache.Clear();
    }

    // Helper structs
    private struct UISparkle
    {
        public float x, y;
        public float size;
        public float lifetime;
        public float maxLifetime;
        public Color color;
    }

    private struct CoinBurst
    {
        public float x, y;
        public float vx, vy;
        public float lifetime;
        public float rotation;
        public float rotSpeed;
    }
}
