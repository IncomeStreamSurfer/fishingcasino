using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// CasinoMainMenu - Flashy casino-style intro screen for Fishing Casino
/// Features:
/// - Animated lights (gold, red, flashing)
/// - Big "FISHING CASINO" title
/// - Clear "$1 MINIMUM BUY-IN" emphasis
/// - "Deposit Funds" button prominently displayed
/// - "Play" button to start a session
/// </summary>
public class CasinoMainMenu : MonoBehaviour
{
    public static CasinoMainMenu Instance { get; private set; }
    public static bool CasinoMenuActive { get; private set; } = true;

    // Menu states
    private enum MenuState { Main, Deposit, Settings }
    private MenuState currentState = MenuState.Main;

    // Animation timers
    private float animTime = 0f;
    private float titlePulse = 0f;
    private float lightCycle = 0f;
    private float sparkleTimer = 0f;
    private float menuFadeIn = 0f;

    // Animated lights around the border
    private List<CasinoLight> borderLights = new List<CasinoLight>();
    private const int BORDER_LIGHT_COUNT = 40;

    // Sparkle effects
    private List<Sparkle> sparkles = new List<Sparkle>();
    private const int MAX_SPARKLES = 30;

    // Cached textures
    private Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();
    private bool initialized = false;

    // Deposit UI state
    private string depositAmountStr = "10";
    private float selectedDepositAmount = 10f;
    private string transactionMessage = "";
    private float messageTimer = 0f;

    // 16:9 safe area
    private Rect safeArea;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreateInstance()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("CasinoMainMenu");
            go.AddComponent<CasinoMainMenu>();
        }
    }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        CasinoMenuActive = true;
        MainMenu.GameStarted = false;
        Invoke("Initialize", 0.1f);
    }

    void Initialize()
    {
        CreateCachedTextures();
        InitializeBorderLights();
        initialized = true;
    }

    void CreateCachedTextures()
    {
        // Background and panels
        CacheTexture("bgDark", new Color(0.02f, 0.01f, 0.03f, 1f));
        CacheTexture("bgGradient", new Color(0.08f, 0.02f, 0.02f, 0.95f));
        CacheTexture("panelDark", new Color(0.05f, 0.02f, 0.02f, 0.98f));
        CacheTexture("panelBorder", new Color(0.85f, 0.65f, 0.1f, 1f));

        // Colors for casino theme
        CacheTexture("gold", new Color(1f, 0.85f, 0.2f, 1f));
        CacheTexture("goldDark", new Color(0.7f, 0.55f, 0.1f, 1f));
        CacheTexture("red", new Color(0.9f, 0.15f, 0.1f, 1f));
        CacheTexture("redDark", new Color(0.5f, 0.08f, 0.05f, 1f));
        CacheTexture("white", Color.white);
        CacheTexture("black", new Color(0f, 0f, 0f, 0.8f));
        CacheTexture("green", new Color(0.1f, 0.7f, 0.2f, 1f));
        CacheTexture("greenDark", new Color(0.05f, 0.4f, 0.1f, 1f));

        // Button textures
        CacheTexture("btnGold", new Color(0.8f, 0.6f, 0.1f, 1f));
        CacheTexture("btnGoldHover", new Color(1f, 0.8f, 0.2f, 1f));
        CacheTexture("btnRed", new Color(0.6f, 0.1f, 0.08f, 1f));
        CacheTexture("btnRedHover", new Color(0.85f, 0.15f, 0.1f, 1f));
        CacheTexture("btnGreen", new Color(0.15f, 0.5f, 0.15f, 1f));
        CacheTexture("btnGreenHover", new Color(0.2f, 0.7f, 0.2f, 1f));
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

    void InitializeBorderLights()
    {
        borderLights.Clear();
        for (int i = 0; i < BORDER_LIGHT_COUNT; i++)
        {
            borderLights.Add(new CasinoLight
            {
                phase = i * (360f / BORDER_LIGHT_COUNT),
                isGold = i % 2 == 0,
                brightness = 1f
            });
        }
    }

    void Update()
    {
        if (!CasinoMenuActive) return;

        // Update animation timers
        animTime += Time.deltaTime;
        titlePulse += Time.deltaTime * 2f;
        lightCycle += Time.deltaTime * 3f;
        sparkleTimer += Time.deltaTime;
        menuFadeIn = Mathf.Min(1f, menuFadeIn + Time.deltaTime * 2f);

        // Message timer
        if (messageTimer > 0) messageTimer -= Time.deltaTime;

        // Update border lights
        for (int i = 0; i < borderLights.Count; i++)
        {
            var light = borderLights[i];
            float phase = (lightCycle * 60f + light.phase) % 360f;
            light.brightness = 0.4f + Mathf.Sin(phase * Mathf.Deg2Rad) * 0.6f;
            borderLights[i] = light;
        }

        // Spawn sparkles
        if (sparkleTimer > 0.1f && sparkles.Count < MAX_SPARKLES)
        {
            sparkleTimer = 0f;
            sparkles.Add(new Sparkle
            {
                x = Random.Range(0f, Screen.width),
                y = Random.Range(0f, Screen.height),
                size = Random.Range(2f, 8f),
                lifetime = Random.Range(0.5f, 1.5f),
                maxLifetime = Random.Range(0.5f, 1.5f),
                isGold = Random.value > 0.3f
            });
        }

        // Update sparkles
        for (int i = sparkles.Count - 1; i >= 0; i--)
        {
            var s = sparkles[i];
            s.lifetime -= Time.deltaTime;
            if (s.lifetime <= 0)
            {
                sparkles.RemoveAt(i);
            }
            else
            {
                sparkles[i] = s;
            }
        }

        // Handle ESC
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (currentState != MenuState.Main)
            {
                currentState = MenuState.Main;
            }
        }
    }

    void CalculateSafeArea()
    {
        float targetAspect = 16f / 9f;
        float currentAspect = (float)Screen.width / Screen.height;

        if (currentAspect > targetAspect)
        {
            float safeWidth = Screen.height * targetAspect;
            float marginX = (Screen.width - safeWidth) / 2f;
            safeArea = new Rect(marginX, 0, safeWidth, Screen.height);
        }
        else
        {
            float safeHeight = Screen.width / targetAspect;
            float marginY = (Screen.height - safeHeight) / 2f;
            safeArea = new Rect(0, marginY, Screen.width, safeHeight);
        }
    }

    void OnGUI()
    {
        if (!CasinoMenuActive || !initialized) return;

        CalculateSafeArea();

        // Dark casino background
        DrawCasinoBackground();

        // Animated border lights
        DrawBorderLights();

        // Sparkle effects
        DrawSparkles();

        // Main content based on state
        switch (currentState)
        {
            case MenuState.Main:
                DrawMainMenu();
                break;
            case MenuState.Deposit:
                DrawDepositMenu();
                break;
        }

        // Transaction message
        if (messageTimer > 0)
        {
            DrawTransactionMessage();
        }
    }

    void DrawCasinoBackground()
    {
        // Base dark background
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), GetTexture("bgDark"));

        // Red gradient overlay with animation
        float pulse = 0.3f + Mathf.Sin(animTime * 0.5f) * 0.1f;
        GUI.color = new Color(1, 1, 1, pulse);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), GetTexture("bgGradient"));

        // Gold corner accents
        GUI.color = new Color(1, 1, 1, 0.15f);
        float cornerSize = 300f;
        GUI.DrawTexture(new Rect(0, 0, cornerSize, cornerSize), GetTexture("gold"));
        GUI.DrawTexture(new Rect(Screen.width - cornerSize, 0, cornerSize, cornerSize), GetTexture("gold"));
        GUI.DrawTexture(new Rect(0, Screen.height - cornerSize, cornerSize, cornerSize), GetTexture("gold"));
        GUI.DrawTexture(new Rect(Screen.width - cornerSize, Screen.height - cornerSize, cornerSize, cornerSize), GetTexture("gold"));

        GUI.color = Color.white;
    }

    void DrawBorderLights()
    {
        float lightSize = 12f;
        float margin = 20f;

        // Top border
        int topCount = BORDER_LIGHT_COUNT / 4;
        float topSpacing = (Screen.width - margin * 2) / topCount;
        for (int i = 0; i < topCount; i++)
        {
            var light = borderLights[i];
            DrawLight(margin + i * topSpacing, margin, lightSize, light);
        }

        // Bottom border
        for (int i = 0; i < topCount; i++)
        {
            var light = borderLights[topCount + i];
            DrawLight(margin + i * topSpacing, Screen.height - margin - lightSize, lightSize, light);
        }

        // Left border
        int sideCount = BORDER_LIGHT_COUNT / 4;
        float sideSpacing = (Screen.height - margin * 2) / sideCount;
        for (int i = 0; i < sideCount; i++)
        {
            var light = borderLights[topCount * 2 + i];
            DrawLight(margin, margin + i * sideSpacing, lightSize, light);
        }

        // Right border
        for (int i = 0; i < sideCount; i++)
        {
            var light = borderLights[topCount * 2 + sideCount + i];
            DrawLight(Screen.width - margin - lightSize, margin + i * sideSpacing, lightSize, light);
        }
    }

    void DrawLight(float x, float y, float size, CasinoLight light)
    {
        // Outer glow
        Color glowColor = light.isGold ?
            new Color(1f, 0.85f, 0.2f, light.brightness * 0.3f) :
            new Color(1f, 0.2f, 0.15f, light.brightness * 0.3f);
        GUI.color = glowColor;
        GUI.DrawTexture(new Rect(x - size * 0.5f, y - size * 0.5f, size * 2f, size * 2f), GetTexture("white"));

        // Inner bright light
        Color lightColor = light.isGold ?
            new Color(1f, 0.9f, 0.4f, light.brightness) :
            new Color(1f, 0.3f, 0.2f, light.brightness);
        GUI.color = lightColor;
        GUI.DrawTexture(new Rect(x, y, size, size), GetTexture("white"));

        GUI.color = Color.white;
    }

    void DrawSparkles()
    {
        foreach (var sparkle in sparkles)
        {
            float alpha = sparkle.lifetime / sparkle.maxLifetime;
            float pulse = Mathf.Sin(sparkle.lifetime * 10f) * 0.3f + 0.7f;

            Color sparkleColor = sparkle.isGold ?
                new Color(1f, 0.9f, 0.3f, alpha * pulse) :
                new Color(1f, 1f, 1f, alpha * pulse * 0.7f);

            GUI.color = sparkleColor;
            float size = sparkle.size * (1f + (1f - alpha) * 0.5f);
            GUI.DrawTexture(new Rect(sparkle.x - size / 2, sparkle.y - size / 2, size, size), GetTexture("white"));
        }
        GUI.color = Color.white;
    }

    void DrawMainMenu()
    {
        float centerX = safeArea.x + safeArea.width / 2f;
        float startY = safeArea.y + safeArea.height * 0.08f;

        // ============ TITLE SECTION ============
        DrawCasinoTitle(centerX, startY);

        // ============ "$1 MINIMUM BUY-IN" BANNER ============
        float bannerY = startY + 200f;
        DrawMinimumBuyInBanner(centerX, bannerY);

        // ============ BALANCE DISPLAY ============
        float balanceY = bannerY + 80f;
        DrawBalanceDisplay(centerX, balanceY);

        // ============ MAIN BUTTONS ============
        float buttonY = balanceY + 120f;
        float buttonWidth = 280f;
        float buttonHeight = 55f;
        float buttonSpacing = 20f;

        // DEPOSIT FUNDS button (most prominent)
        if (DrawCasinoButton(new Rect(centerX - buttonWidth / 2, buttonY, buttonWidth, buttonHeight),
            "DEPOSIT FUNDS", "gold", true))
        {
            currentState = MenuState.Deposit;
        }

        // PLAY button - always enabled in test mode
        buttonY += buttonHeight + buttonSpacing;
        bool isTestMode = FundsManager.Instance != null && FundsManager.Instance.IsTestMode();
        bool canPlay = isTestMode || (FundsManager.Instance != null && FundsManager.Instance.CanStartSession());
        if (DrawCasinoButton(new Rect(centerX - buttonWidth / 2, buttonY, buttonWidth, buttonHeight),
            "PLAY", "green", true))
        {
            StartGame();
        }

        // QUIT button (smaller, less prominent)
        buttonY += buttonHeight + buttonSpacing + 20f;
        float quitWidth = 150f;
        if (DrawCasinoButton(new Rect(centerX - quitWidth / 2, buttonY, quitWidth, 40f),
            "QUIT", "red", true, true))
        {
            QuitGame();
        }

        // Test mode indicator
        if (FundsManager.Instance != null && FundsManager.Instance.IsTestMode())
        {
            GUIStyle testStyle = new GUIStyle();
            testStyle.fontSize = 14;
            testStyle.fontStyle = FontStyle.Bold;
            testStyle.alignment = TextAnchor.MiddleCenter;
            testStyle.normal.textColor = new Color(1f, 0.5f, 0f, 0.8f);
            GUI.Label(new Rect(safeArea.x, safeArea.y + safeArea.height - 40, safeArea.width, 30),
                "[TEST MODE - Press F12 for Debug Console]", testStyle);
        }
    }

    void DrawCasinoTitle(float centerX, float startY)
    {
        // Glow behind title
        float glowPulse = 0.4f + Mathf.Sin(titlePulse) * 0.2f;
        GUI.color = new Color(1f, 0.85f, 0.2f, glowPulse);
        GUI.DrawTexture(new Rect(centerX - 350, startY + 20, 700, 150), GetTexture("white"));
        GUI.color = new Color(1f, 0.2f, 0.1f, glowPulse * 0.5f);
        GUI.DrawTexture(new Rect(centerX - 320, startY + 40, 640, 110), GetTexture("white"));

        // "FISHING" text
        GUIStyle fishingStyle = new GUIStyle();
        fishingStyle.fontSize = 72;
        fishingStyle.fontStyle = FontStyle.Bold;
        fishingStyle.alignment = TextAnchor.MiddleCenter;

        // Shadow
        fishingStyle.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(safeArea.x + 4, startY + 24, safeArea.width, 80), "FISHING", fishingStyle);

        // Gold text
        float goldPulse = 0.85f + Mathf.Sin(titlePulse * 1.5f) * 0.15f;
        fishingStyle.normal.textColor = new Color(1f * goldPulse, 0.85f * goldPulse, 0.2f, 1f);
        GUI.Label(new Rect(safeArea.x, startY + 20, safeArea.width, 80), "FISHING", fishingStyle);

        // "CASINO" text (larger, more dramatic)
        GUIStyle casinoStyle = new GUIStyle();
        casinoStyle.fontSize = 90;
        casinoStyle.fontStyle = FontStyle.Bold;
        casinoStyle.alignment = TextAnchor.MiddleCenter;

        // Shadow
        casinoStyle.normal.textColor = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(safeArea.x + 4, startY + 94, safeArea.width, 100), "CASINO", casinoStyle);

        // Red with gold outline effect
        float redPulse = 0.9f + Mathf.Sin(titlePulse * 2f) * 0.1f;
        casinoStyle.normal.textColor = new Color(0.9f * redPulse, 0.15f, 0.1f, 1f);
        GUI.Label(new Rect(safeArea.x, startY + 90, safeArea.width, 100), "CASINO", casinoStyle);

        GUI.color = Color.white;
    }

    void DrawMinimumBuyInBanner(float centerX, float y)
    {
        float bannerWidth = 400f;
        float bannerHeight = 50f;

        // Pulsing gold background
        float pulse = 0.7f + Mathf.Sin(animTime * 4f) * 0.3f;
        GUI.color = new Color(1f, 0.85f, 0.2f, pulse);
        GUI.DrawTexture(new Rect(centerX - bannerWidth / 2, y, bannerWidth, bannerHeight), GetTexture("white"));

        // Dark inner
        GUI.color = new Color(0.1f, 0.05f, 0.02f, 0.9f);
        GUI.DrawTexture(new Rect(centerX - bannerWidth / 2 + 4, y + 4, bannerWidth - 8, bannerHeight - 8), GetTexture("white"));

        // Text
        GUIStyle buyInStyle = new GUIStyle();
        buyInStyle.fontSize = 28;
        buyInStyle.fontStyle = FontStyle.Bold;
        buyInStyle.alignment = TextAnchor.MiddleCenter;
        buyInStyle.normal.textColor = new Color(1f, 0.9f, 0.3f, 1f);
        GUI.Label(new Rect(centerX - bannerWidth / 2, y, bannerWidth, bannerHeight), "$1 MINIMUM BUY-IN", buyInStyle);

        GUI.color = Color.white;
    }

    void DrawBalanceDisplay(float centerX, float y)
    {
        if (FundsManager.Instance == null) return;

        float panelWidth = 350f;
        float panelHeight = 90f;

        // Panel background
        GUI.color = new Color(0.05f, 0.02f, 0.02f, 0.95f);
        GUI.DrawTexture(new Rect(centerX - panelWidth / 2, y, panelWidth, panelHeight), GetTexture("white"));

        // Gold border
        GUI.color = new Color(1f, 0.85f, 0.2f, 0.6f);
        DrawBorder(new Rect(centerX - panelWidth / 2, y, panelWidth, panelHeight), 2);

        GUI.color = Color.white;

        // Title
        GUIStyle titleStyle = new GUIStyle();
        titleStyle.fontSize = 14;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
        GUI.Label(new Rect(centerX - panelWidth / 2, y + 5, panelWidth, 20), "YOUR BALANCE", titleStyle);

        // Real money balance
        GUIStyle balanceStyle = new GUIStyle();
        balanceStyle.fontSize = 32;
        balanceStyle.fontStyle = FontStyle.Bold;
        balanceStyle.alignment = TextAnchor.MiddleCenter;
        balanceStyle.normal.textColor = new Color(0.3f, 1f, 0.3f);

        float realBalance = FundsManager.Instance.GetRealBalance();
        GUI.Label(new Rect(centerX - panelWidth / 2, y + 25, panelWidth, 45), $"${realBalance:F2}", balanceStyle);

        // Wallet gold
        GUIStyle goldStyle = new GUIStyle();
        goldStyle.fontSize = 16;
        goldStyle.fontStyle = FontStyle.Bold;
        goldStyle.alignment = TextAnchor.MiddleCenter;
        goldStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);

        int walletGold = FundsManager.Instance.GetWalletGold();
        GUI.Label(new Rect(centerX - panelWidth / 2, y + 65, panelWidth, 22), $"Wallet: {walletGold}g", goldStyle);
    }

    void DrawDepositMenu()
    {
        float panelWidth = 500f;
        float panelHeight = 450f;
        float panelX = safeArea.x + (safeArea.width - panelWidth) / 2;
        float panelY = safeArea.y + (safeArea.height - panelHeight) / 2;

        // Dark panel background
        GUI.color = new Color(0.03f, 0.01f, 0.01f, 0.98f);
        GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, panelHeight), GetTexture("white"));

        // Gold border
        GUI.color = new Color(1f, 0.85f, 0.2f, 1f);
        DrawBorder(new Rect(panelX, panelY, panelWidth, panelHeight), 3);

        GUI.color = Color.white;

        // Header
        GUIStyle headerStyle = new GUIStyle();
        headerStyle.fontSize = 32;
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.alignment = TextAnchor.MiddleCenter;
        headerStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
        GUI.Label(new Rect(panelX, panelY + 20, panelWidth, 45), "DEPOSIT FUNDS", headerStyle);

        // Close button
        if (GUI.Button(new Rect(panelX + panelWidth - 45, panelY + 10, 35, 35), "X"))
        {
            currentState = MenuState.Main;
        }

        float contentY = panelY + 80;

        // Current balance display
        if (FundsManager.Instance != null)
        {
            GUIStyle balanceLabel = new GUIStyle();
            balanceLabel.fontSize = 16;
            balanceLabel.alignment = TextAnchor.MiddleCenter;
            balanceLabel.normal.textColor = new Color(0.8f, 0.8f, 0.8f);

            float realBalance = FundsManager.Instance.GetRealBalance();
            GUI.Label(new Rect(panelX, contentY, panelWidth, 25),
                $"Current Balance: ${realBalance:F2}", balanceLabel);
            contentY += 35;
        }

        // Quick deposit buttons
        GUIStyle sectionLabel = new GUIStyle();
        sectionLabel.fontSize = 18;
        sectionLabel.fontStyle = FontStyle.Bold;
        sectionLabel.alignment = TextAnchor.MiddleCenter;
        sectionLabel.normal.textColor = new Color(1f, 0.9f, 0.4f);
        GUI.Label(new Rect(panelX, contentY, panelWidth, 25), "Quick Deposit", sectionLabel);
        contentY += 35;

        // Deposit amount buttons
        float btnWidth = 90f;
        float btnHeight = 45f;
        float btnSpacing = 15f;
        float[] amounts = { 1f, 5f, 10f, 25f, 50f, 100f };
        float totalWidth = amounts.Length * btnWidth + (amounts.Length - 1) * btnSpacing;
        float startX = panelX + (panelWidth - totalWidth) / 2;

        for (int i = 0; i < amounts.Length; i++)
        {
            float btnX = startX + i * (btnWidth + btnSpacing);
            bool isSelected = Mathf.Approximately(selectedDepositAmount, amounts[i]);

            if (DrawCasinoButton(new Rect(btnX, contentY, btnWidth, btnHeight),
                $"${amounts[i]}", isSelected ? "gold" : "red", true, true))
            {
                selectedDepositAmount = amounts[i];
                depositAmountStr = amounts[i].ToString();
            }
        }
        contentY += btnHeight + 30;

        // Custom amount input
        GUIStyle customLabel = new GUIStyle();
        customLabel.fontSize = 14;
        customLabel.alignment = TextAnchor.MiddleCenter;
        customLabel.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        GUI.Label(new Rect(panelX, contentY, panelWidth, 20), "Or enter custom amount:", customLabel);
        contentY += 25;

        // Input field
        float inputWidth = 150f;
        depositAmountStr = GUI.TextField(
            new Rect(panelX + (panelWidth - inputWidth) / 2, contentY, inputWidth, 35),
            depositAmountStr);

        if (float.TryParse(depositAmountStr, out float customAmount))
        {
            selectedDepositAmount = customAmount;
        }
        contentY += 50;

        // Deposit button
        if (DrawCasinoButton(new Rect(panelX + (panelWidth - 200) / 2, contentY, 200, 50),
            $"DEPOSIT ${selectedDepositAmount:F2}", "green", true))
        {
            ProcessDeposit(selectedDepositAmount);
        }
        contentY += 70;

        // Convert to gold section
        GUI.Label(new Rect(panelX, contentY, panelWidth, 25), "Convert to Gold", sectionLabel);
        contentY += 35;

        if (DrawCasinoButton(new Rect(panelX + (panelWidth - 250) / 2, contentY, 250, 45),
            "CONVERT ALL TO GOLD", "gold", true))
        {
            if (FundsManager.Instance != null)
            {
                float balance = FundsManager.Instance.GetRealBalance();
                if (balance > 0)
                {
                    FundsManager.Instance.ConvertToGold(balance);
                    ShowMessage($"Converted ${balance:F2} to {Mathf.FloorToInt(balance * 100)}g!");
                }
            }
        }

        // Test mode buttons
        if (FundsManager.Instance != null && FundsManager.Instance.IsTestMode())
        {
            contentY += 60;
            GUIStyle testLabel = new GUIStyle();
            testLabel.fontSize = 12;
            testLabel.fontStyle = FontStyle.Bold;
            testLabel.alignment = TextAnchor.MiddleCenter;
            testLabel.normal.textColor = new Color(1f, 0.5f, 0f);
            GUI.Label(new Rect(panelX, contentY, panelWidth, 20), "--- TEST MODE ---", testLabel);
            contentY += 25;

            if (DrawCasinoButton(new Rect(panelX + 20, contentY, 140, 35), "+$100 TEST", "red", true, true))
            {
                FundsManager.Instance.AddTestFunds(100f);
                ShowMessage("[TEST] Added $100 fake balance!");
            }

            if (DrawCasinoButton(new Rect(panelX + 170, contentY, 140, 35), "+1000g TEST", "red", true, true))
            {
                FundsManager.Instance.AddTestGold(1000);
                ShowMessage("[TEST] Added 1000g to session!");
            }

            if (DrawCasinoButton(new Rect(panelX + 320, contentY, 140, 35), "RESET TEST", "red", true, true))
            {
                FundsManager.Instance.ClearAllData();
                ShowMessage("[TEST] All data cleared!");
            }
        }
    }

    void DrawBorder(Rect rect, float thickness)
    {
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), GetTexture("white"));
        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), GetTexture("white"));
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), GetTexture("white"));
        GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), GetTexture("white"));
    }

    bool DrawCasinoButton(Rect rect, string text, string colorScheme, bool enabled, bool small = false)
    {
        bool hover = rect.Contains(Event.current.mousePosition) && enabled;

        // Button colors based on scheme
        Color bgColor, hoverColor, textColor;
        switch (colorScheme)
        {
            case "gold":
                bgColor = new Color(0.7f, 0.55f, 0.1f, enabled ? 1f : 0.5f);
                hoverColor = new Color(1f, 0.85f, 0.2f, 1f);
                textColor = Color.white;
                break;
            case "green":
                bgColor = new Color(0.1f, 0.5f, 0.15f, enabled ? 1f : 0.5f);
                hoverColor = new Color(0.15f, 0.7f, 0.2f, 1f);
                textColor = Color.white;
                break;
            case "red":
            default:
                bgColor = new Color(0.5f, 0.1f, 0.08f, enabled ? 1f : 0.5f);
                hoverColor = new Color(0.75f, 0.15f, 0.1f, 1f);
                textColor = new Color(0.9f, 0.9f, 0.9f);
                break;
        }

        // Glow effect on hover
        if (hover)
        {
            GUI.color = new Color(hoverColor.r, hoverColor.g, hoverColor.b, 0.3f);
            GUI.DrawTexture(new Rect(rect.x - 5, rect.y - 5, rect.width + 10, rect.height + 10), GetTexture("white"));
        }

        // Button background
        GUI.color = hover ? hoverColor : bgColor;
        GUI.DrawTexture(rect, GetTexture("white"));

        // Border
        GUI.color = new Color(1f, 0.85f, 0.2f, hover ? 1f : 0.5f);
        DrawBorder(rect, 2);

        // Text
        GUIStyle btnStyle = new GUIStyle();
        btnStyle.fontSize = small ? 14 : 20;
        btnStyle.fontStyle = FontStyle.Bold;
        btnStyle.alignment = TextAnchor.MiddleCenter;
        btnStyle.normal.textColor = enabled ? textColor : new Color(0.5f, 0.5f, 0.5f);
        GUI.Label(rect, text, btnStyle);

        GUI.color = Color.white;

        return enabled && GUI.Button(rect, "", GUIStyle.none);
    }

    void DrawTransactionMessage()
    {
        float msgWidth = 400f;
        float msgHeight = 50f;
        float msgX = safeArea.x + (safeArea.width - msgWidth) / 2;
        float msgY = safeArea.y + safeArea.height - 100f;

        float alpha = Mathf.Min(1f, messageTimer);

        GUI.color = new Color(0.1f, 0.3f, 0.1f, alpha * 0.95f);
        GUI.DrawTexture(new Rect(msgX, msgY, msgWidth, msgHeight), GetTexture("white"));

        GUI.color = new Color(0.3f, 1f, 0.3f, alpha);
        DrawBorder(new Rect(msgX, msgY, msgWidth, msgHeight), 2);

        GUIStyle msgStyle = new GUIStyle();
        msgStyle.fontSize = 16;
        msgStyle.fontStyle = FontStyle.Bold;
        msgStyle.alignment = TextAnchor.MiddleCenter;
        msgStyle.normal.textColor = new Color(0.9f, 1f, 0.9f, alpha);
        GUI.Label(new Rect(msgX, msgY, msgWidth, msgHeight), transactionMessage, msgStyle);

        GUI.color = Color.white;
    }

    void ProcessDeposit(float amount)
    {
        if (FundsManager.Instance == null) return;

        if (FundsManager.Instance.DepositRealMoney(amount))
        {
            ShowMessage($"Deposited ${amount:F2} successfully!");
        }
        else
        {
            ShowMessage($"Deposit failed - minimum ${FundsManager.MINIMUM_DEPOSIT}");
        }
    }

    void ShowMessage(string message)
    {
        transactionMessage = message;
        messageTimer = 3f;
    }

    void StartGame()
    {
        if (FundsManager.Instance != null)
        {
            // In test mode, auto-add funds if needed
            if (FundsManager.Instance.IsTestMode() && FundsManager.Instance.GetTotalGold() < FundsManager.SESSION_ENTRY_FEE)
            {
                FundsManager.Instance.AddTestFunds(10f); // Add $10 test funds
                FundsManager.Instance.ConvertToGold(10f); // Convert to 1000g
            }

            // Try to start a session with the entry fee
            if (FundsManager.Instance.GetWalletGold() >= FundsManager.SESSION_ENTRY_FEE)
            {
                FundsManager.Instance.StartSession();
            }
            else if (FundsManager.Instance.GetRealBalance() >= FundsManager.MINIMUM_DEPOSIT)
            {
                // Auto-convert minimum deposit to gold
                FundsManager.Instance.ConvertToGold(FundsManager.MINIMUM_DEPOSIT);
                FundsManager.Instance.StartSession();
            }
        }

        CasinoMenuActive = false;
        MainMenu.GameStarted = true;

        // Enable player using GameCache (same as MainMenu does)
        if (GameCache.IsPlayerValid() && GameCache.PlayerObject != null)
        {
            var controller = GameCache.PlayerObject.GetComponent<PlayerController>();
            if (controller != null) controller.enabled = true;
            var rodAnim = GameCache.PlayerObject.GetComponent<FishingRodAnimator>();
            if (rodAnim != null) rodAnim.enabled = true;
            Debug.Log("[CASINO] Player enabled via GameCache");
        }
        else
        {
            // Fallback: Try finding player directly
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) player = GameObject.Find("Player");

            if (player != null)
            {
                var controller = player.GetComponent<PlayerController>();
                if (controller != null) controller.enabled = true;
                var rodAnim = player.GetComponent<FishingRodAnimator>();
                if (rodAnim != null) rodAnim.enabled = true;
                Debug.Log("[CASINO] Player enabled via direct find: " + player.name);
            }
            else
            {
                Debug.LogWarning("[CASINO] Could not find player! Try regenerating scene with Tools > Setup Fishing Game");
            }
        }

        // Session start sound disabled
        // if (CasinoAudioManager.Instance != null)
        // {
        //     CasinoAudioManager.Instance.PlaySessionStart();
        // }

        Debug.Log("[CASINO] Game started!");
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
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
    private struct CasinoLight
    {
        public float phase;
        public bool isGold;
        public float brightness;
    }

    private struct Sparkle
    {
        public float x, y;
        public float size;
        public float lifetime;
        public float maxLifetime;
        public bool isGold;
    }
}
