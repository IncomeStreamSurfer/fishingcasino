using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// GoldParticleSystem - Creates spectacular gold coin particle effects for rare fish catches.
/// Spawns gold coins that erupt from the water, arc upward, and fade as they fall.
/// Effect intensity scales with fish rarity (Epic, Legendary, Mythic).
/// </summary>
public class GoldParticleSystem : MonoBehaviour
{
    public static GoldParticleSystem Instance { get; private set; }

    [Header("Particle Settings")]
    [Range(0f, 2f)] public float effectIntensity = 1.0f;
    [Range(0.5f, 5f)] public float coinLifetime = 2.5f;
    [Range(1f, 5f)] public float maxArcHeight = 3.5f;

    // Materials for coins and sparkles
    private Material goldCoinMat;
    private Material sparkleMat;
    private Material glowMat;

    // Active particles tracking
    private List<GameObject> activeCoins = new List<GameObject>();
    private List<GameObject> activeSparkles = new List<GameObject>();

    // Coin burst configurations per rarity
    private readonly Dictionary<Rarity, CoinBurstConfig> burstConfigs = new Dictionary<Rarity, CoinBurstConfig>
    {
        { Rarity.Epic, new CoinBurstConfig { coinCount = 25, sparkleCount = 15, arcHeight = 2.5f, spread = 2f, hasExtraSparkle = false } },
        { Rarity.Legendary, new CoinBurstConfig { coinCount = 45, sparkleCount = 30, arcHeight = 3.5f, spread = 3f, hasExtraSparkle = true } },
        { Rarity.Mythic, new CoinBurstConfig { coinCount = 80, sparkleCount = 50, arcHeight = 4.5f, spread = 4f, hasExtraSparkle = true } }
    };

    [System.Serializable]
    public class CoinBurstConfig
    {
        public int coinCount;
        public int sparkleCount;
        public float arcHeight;
        public float spread;
        public bool hasExtraSparkle;
    }

    /// <summary>
    /// Auto-create the particle system when the game starts if it doesn't exist
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateInstance()
    {
        if (Instance == null)
        {
            Debug.Log("[GoldParticleSystem] Auto-creating instance at runtime");
            GameObject go = new GameObject("GoldParticleSystem");
            go.AddComponent<GoldParticleSystem>();
        }
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[GoldParticleSystem] Instance registered");
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        CreateMaterials();
        Debug.Log("[GoldParticleSystem] Gold particle system initialized");
    }

    void CreateMaterials()
    {
        // Gold coin material - shiny metallic gold
        goldCoinMat = new Material(Shader.Find("Standard"));
        goldCoinMat.color = new Color(1f, 0.85f, 0.2f); // Golden yellow
        goldCoinMat.SetFloat("_Metallic", 0.95f);
        goldCoinMat.SetFloat("_Glossiness", 0.85f);
        goldCoinMat.EnableKeyword("_EMISSION");
        goldCoinMat.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.2f) * 0.5f);

        // Sparkle material - bright white/gold with transparency
        sparkleMat = new Material(Shader.Find("Standard"));
        sparkleMat.color = new Color(1f, 1f, 0.8f, 0.9f);
        sparkleMat.SetFloat("_Mode", 3); // Transparent
        sparkleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        sparkleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        sparkleMat.SetInt("_ZWrite", 0);
        sparkleMat.EnableKeyword("_ALPHABLEND_ON");
        sparkleMat.EnableKeyword("_EMISSION");
        sparkleMat.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.6f) * 2f);
        sparkleMat.renderQueue = 3000;

        // Glow material - for aura effects
        glowMat = new Material(Shader.Find("Standard"));
        glowMat.color = new Color(1f, 0.9f, 0.4f, 0.3f);
        glowMat.SetFloat("_Mode", 3);
        glowMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        glowMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); // Additive
        glowMat.SetInt("_ZWrite", 0);
        glowMat.EnableKeyword("_ALPHABLEND_ON");
        glowMat.renderQueue = 3001;
    }

    // === PUBLIC METHODS ===

    /// <summary>
    /// Spawn gold coin burst effect for a fish catch based on rarity
    /// </summary>
    public void SpawnCoinBurst(Vector3 position, Rarity rarity)
    {
        if (!burstConfigs.ContainsKey(rarity))
        {
            Debug.Log($"[GoldParticleSystem] No coin burst configured for rarity: {rarity}");
            return;
        }

        CoinBurstConfig config = burstConfigs[rarity];
        StartCoroutine(SpawnCoinBurstCoroutine(position, config, rarity));

        Debug.Log($"[GoldParticleSystem] Spawning coin burst for {rarity} - {config.coinCount} coins");
    }

    /// <summary>
    /// Spawn sparkle effect around a position (for fish catch popup)
    /// </summary>
    public void SpawnSparkleEffect(Vector3 position, Rarity rarity)
    {
        if (rarity < Rarity.Rare) return; // Only for rare+ catches

        int sparkleCount = rarity >= Rarity.Legendary ? 20 : 10;
        StartCoroutine(SpawnSparklesAroundPosition(position, sparkleCount, rarity));
    }

    /// <summary>
    /// Spawn UI sparkles around screen position (for catch popup)
    /// </summary>
    public void SpawnUISparkles(Rect screenRect, Rarity rarity)
    {
        if (rarity < Rarity.Rare) return;

        int sparkleCount = rarity >= Rarity.Legendary ? 15 : 8;
        StartCoroutine(SpawnUISparklesCoroutine(screenRect, sparkleCount, rarity));
    }

    // === COROUTINES ===

    IEnumerator SpawnCoinBurstCoroutine(Vector3 centerPos, CoinBurstConfig config, Rarity rarity)
    {
        int coinCount = Mathf.RoundToInt(config.coinCount * effectIntensity);
        float arcHeight = config.arcHeight * effectIntensity;
        float spread = config.spread;

        // Spawn coins in waves for more dramatic effect
        int wavesCount = rarity >= Rarity.Legendary ? 3 : 2;
        int coinsPerWave = coinCount / wavesCount;

        for (int wave = 0; wave < wavesCount; wave++)
        {
            for (int i = 0; i < coinsPerWave; i++)
            {
                SpawnSingleCoin(centerPos, arcHeight, spread, config.hasExtraSparkle);
            }

            // Brief delay between waves
            yield return new WaitForSeconds(0.1f);
        }

        // Spawn sparkles
        int sparkleCount = Mathf.RoundToInt(config.sparkleCount * effectIntensity);
        for (int i = 0; i < sparkleCount; i++)
        {
            SpawnSparkle(centerPos, spread * 1.5f);
            if (i % 5 == 0) yield return null; // Spread sparkle spawning across frames
        }

        // Extra golden glow burst for legendary/mythic
        if (config.hasExtraSparkle)
        {
            SpawnGlowBurst(centerPos, rarity);
        }
    }

    void SpawnSingleCoin(Vector3 centerPos, float arcHeight, float spread, bool addTrail)
    {
        // Create coin as flat cylinder (disc shape)
        GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        coin.name = "GoldCoinParticle";
        coin.transform.position = centerPos + new Vector3(0, 0.5f, 0); // Start slightly above water
        coin.transform.localScale = new Vector3(0.12f, 0.02f, 0.12f); // Flat disc

        // Remove collider for performance
        Object.Destroy(coin.GetComponent<Collider>());

        // Apply material
        coin.GetComponent<Renderer>().material = new Material(goldCoinMat);

        activeCoins.Add(coin);

        // Start animation
        StartCoroutine(AnimateCoin(coin, centerPos, arcHeight, spread, addTrail));
    }

    IEnumerator AnimateCoin(GameObject coin, Vector3 startPos, float arcHeight, float spread, bool addTrail)
    {
        if (coin == null) yield break;

        Vector3 basePos = startPos + new Vector3(0, 0.5f, 0);

        // Random direction for this coin
        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float distance = Random.Range(0.5f, spread);
        Vector3 targetOffset = new Vector3(
            Mathf.Cos(angle) * distance,
            0,
            Mathf.Sin(angle) * distance
        );

        // Random arc height variation
        float thisArcHeight = arcHeight * Random.Range(0.7f, 1.3f);
        float duration = coinLifetime * Random.Range(0.8f, 1.2f);
        float fadeStartTime = duration * 0.6f;

        // Random rotation speed
        Vector3 rotationSpeed = new Vector3(
            Random.Range(-360f, 360f),
            Random.Range(500f, 900f), // Fast spin on Y axis
            Random.Range(-360f, 360f)
        );

        // Optional sparkle trail for legendary+
        List<GameObject> trailSparkles = new List<GameObject>();

        float t = 0f;
        while (t < duration && coin != null)
        {
            t += Time.deltaTime;
            float progress = t / duration;

            // Parabolic arc motion
            float heightFactor = 4f * progress * (1f - progress); // Peaks at 0.5
            Vector3 currentPos = basePos + targetOffset * progress;
            currentPos.y = basePos.y + thisArcHeight * heightFactor - progress * 0.5f; // Slight downward drift at end

            coin.transform.position = currentPos;

            // Spin the coin
            coin.transform.Rotate(rotationSpeed * Time.deltaTime);

            // Spawn trail sparkles occasionally for legendary+
            if (addTrail && Random.value < 0.1f && t < fadeStartTime)
            {
                GameObject sparkle = CreateTrailSparkle(currentPos);
                if (sparkle != null) trailSparkles.Add(sparkle);
            }

            // Fade out in the last portion
            if (t > fadeStartTime)
            {
                float fadeProgress = (t - fadeStartTime) / (duration - fadeStartTime);
                ApplyCoinFade(coin, 1f - fadeProgress);
            }

            yield return null;
        }

        // Cleanup
        if (coin != null)
        {
            activeCoins.Remove(coin);
            Destroy(coin);
        }

        // Cleanup trail sparkles
        foreach (var sparkle in trailSparkles)
        {
            if (sparkle != null) Destroy(sparkle);
        }
    }

    void ApplyCoinFade(GameObject coin, float alpha)
    {
        if (coin == null) return;

        Renderer renderer = coin.GetComponent<Renderer>();
        if (renderer == null) return;

        Material mat = renderer.material;
        Color color = mat.color;
        color.a = alpha;
        mat.color = color;

        // Set to transparent mode if not already
        if (alpha < 1f)
        {
            mat.SetFloat("_Mode", 3);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
        }

        // Fade emission too
        Color emissionColor = mat.GetColor("_EmissionColor");
        mat.SetColor("_EmissionColor", emissionColor * alpha);
    }

    void SpawnSparkle(Vector3 centerPos, float spread)
    {
        GameObject sparkle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sparkle.name = "GoldSparkle";

        // Random position around center
        Vector3 randomOffset = new Vector3(
            Random.Range(-spread, spread),
            Random.Range(0.5f, spread),
            Random.Range(-spread, spread)
        );
        sparkle.transform.position = centerPos + randomOffset;
        sparkle.transform.localScale = Vector3.one * Random.Range(0.03f, 0.08f);

        Object.Destroy(sparkle.GetComponent<Collider>());
        sparkle.GetComponent<Renderer>().material = new Material(sparkleMat);

        activeSparkles.Add(sparkle);
        StartCoroutine(AnimateSparkle(sparkle));
    }

    IEnumerator AnimateSparkle(GameObject sparkle)
    {
        if (sparkle == null) yield break;

        float lifetime = Random.Range(0.5f, 1.5f);
        float maxScale = sparkle.transform.localScale.x;
        Vector3 startPos = sparkle.transform.position;

        float t = 0f;
        while (t < lifetime && sparkle != null)
        {
            t += Time.deltaTime;
            float progress = t / lifetime;

            // Pulse and fade
            float pulse = Mathf.Sin(progress * Mathf.PI * 3f) * 0.5f + 0.5f;
            float scale = maxScale * (1f - progress * 0.5f) * (0.5f + pulse * 0.5f);
            sparkle.transform.localScale = Vector3.one * scale;

            // Drift upward slightly
            sparkle.transform.position = startPos + Vector3.up * progress * 0.5f;

            // Fade alpha
            Material mat = sparkle.GetComponent<Renderer>().material;
            Color c = mat.color;
            c.a = (1f - progress) * 0.9f;
            mat.color = c;

            yield return null;
        }

        if (sparkle != null)
        {
            activeSparkles.Remove(sparkle);
            Destroy(sparkle);
        }
    }

    GameObject CreateTrailSparkle(Vector3 position)
    {
        GameObject sparkle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sparkle.name = "TrailSparkle";
        sparkle.transform.position = position;
        sparkle.transform.localScale = Vector3.one * 0.04f;

        Object.Destroy(sparkle.GetComponent<Collider>());
        sparkle.GetComponent<Renderer>().material = new Material(sparkleMat);

        StartCoroutine(FadeAndDestroy(sparkle, 0.3f));
        return sparkle;
    }

    IEnumerator FadeAndDestroy(GameObject obj, float duration)
    {
        if (obj == null) yield break;

        float t = 0f;
        Renderer renderer = obj.GetComponent<Renderer>();

        while (t < duration && obj != null)
        {
            t += Time.deltaTime;
            float alpha = 1f - (t / duration);

            if (renderer != null)
            {
                Material mat = renderer.material;
                Color c = mat.color;
                c.a = alpha;
                mat.color = c;
            }

            // Shrink
            obj.transform.localScale = Vector3.one * 0.04f * alpha;

            yield return null;
        }

        if (obj != null) Destroy(obj);
    }

    void SpawnGlowBurst(Vector3 position, Rarity rarity)
    {
        // Create expanding glow sphere
        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glow.name = "GoldenGlow";
        glow.transform.position = position + Vector3.up * 1f;
        glow.transform.localScale = Vector3.one * 0.5f;

        Object.Destroy(glow.GetComponent<Collider>());
        glow.GetComponent<Renderer>().material = new Material(glowMat);

        float maxSize = rarity >= Rarity.Mythic ? 6f : 4f;
        StartCoroutine(AnimateGlowBurst(glow, maxSize));
    }

    IEnumerator AnimateGlowBurst(GameObject glow, float maxSize)
    {
        if (glow == null) yield break;

        float duration = 1.2f;
        float t = 0f;

        while (t < duration && glow != null)
        {
            t += Time.deltaTime;
            float progress = t / duration;

            // Expand and fade
            float size = Mathf.Lerp(0.5f, maxSize, progress);
            glow.transform.localScale = Vector3.one * size;

            Material mat = glow.GetComponent<Renderer>().material;
            Color c = mat.color;
            c.a = 0.3f * (1f - progress);
            mat.color = c;

            yield return null;
        }

        if (glow != null) Destroy(glow);
    }

    IEnumerator SpawnSparklesAroundPosition(Vector3 position, int count, Rarity rarity)
    {
        float radius = rarity >= Rarity.Legendary ? 2f : 1.5f;

        for (int i = 0; i < count; i++)
        {
            Vector3 offset = Random.insideUnitSphere * radius;
            offset.y = Mathf.Abs(offset.y); // Keep above water
            SpawnSparkle(position + offset, 0.5f);

            yield return new WaitForSeconds(0.05f);
        }
    }

    IEnumerator SpawnUISparklesCoroutine(Rect screenRect, int count, Rarity rarity)
    {
        // Convert screen rect to world positions near camera
        Camera cam = Camera.main;
        if (cam == null) yield break;

        for (int i = 0; i < count; i++)
        {
            // Random position within screen rect
            float screenX = screenRect.x + Random.Range(0, screenRect.width);
            float screenY = screenRect.y + Random.Range(0, screenRect.height);

            // Convert to world position near camera
            Vector3 screenPos = new Vector3(screenX, Screen.height - screenY, 5f);
            Vector3 worldPos = cam.ScreenToWorldPoint(screenPos);

            // Create small sparkle
            GameObject sparkle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sparkle.name = "UISparkle";
            sparkle.transform.position = worldPos;
            sparkle.transform.localScale = Vector3.one * 0.02f;

            Object.Destroy(sparkle.GetComponent<Collider>());

            // Brighter sparkle for legendary
            Material mat = new Material(sparkleMat);
            if (rarity >= Rarity.Legendary)
            {
                mat.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.6f) * 3f);
            }
            sparkle.GetComponent<Renderer>().material = mat;

            StartCoroutine(AnimateUISparkle(sparkle));

            yield return new WaitForSeconds(0.08f);
        }
    }

    IEnumerator AnimateUISparkle(GameObject sparkle)
    {
        if (sparkle == null) yield break;

        float lifetime = Random.Range(0.3f, 0.8f);
        float t = 0f;

        while (t < lifetime && sparkle != null)
        {
            t += Time.deltaTime;
            float progress = t / lifetime;

            // Twinkle effect
            float twinkle = Mathf.Sin(progress * Mathf.PI * 6f) * 0.5f + 0.5f;
            float scale = 0.02f * (1f - progress * 0.7f) * (0.5f + twinkle * 0.5f);
            sparkle.transform.localScale = Vector3.one * scale;

            yield return null;
        }

        if (sparkle != null) Destroy(sparkle);
    }

    void OnDestroy()
    {
        // Cleanup all active particles
        foreach (var coin in activeCoins)
        {
            if (coin != null) Destroy(coin);
        }
        foreach (var sparkle in activeSparkles)
        {
            if (sparkle != null) Destroy(sparkle);
        }

        // Cleanup materials
        if (goldCoinMat != null) Destroy(goldCoinMat);
        if (sparkleMat != null) Destroy(sparkleMat);
        if (glowMat != null) Destroy(glowMat);
    }
}
