using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// DepositUI - In-game deposit and withdrawal interface
/// Accessible during gameplay via a "DEPOSIT MORE" button
/// Shows current balances and allows fund management
/// </summary>
public class DepositUI : MonoBehaviour
{
    public static DepositUI Instance { get; private set; }

    // UI State
    private bool isOpen = false;
    private int currentTab = 0; // 0 = Deposit, 1 = Withdraw, 2 = Pete's Bank

    // Animation
    private float slideAnimation = 0f;
    private float targetSlide = 0f;

    // Input state
    private string depositAmountStr = "10";
    private string withdrawGoldStr = "100";
    private string peteDepositStr = "100";

    // Message display
    private string statusMessage = "";
    private float messageTimer = 0f;
    private bool isError = false;

    // Cached textures
    private Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();
    private bool initialized = false;

    // 16:9 safe area
    private Rect safeArea;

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
        Invoke("Initialize", 0.3f);
    }

    void Initialize()
    {
        CreateTextures();
        initialized = true;

        // Subscribe to FundsManager events
        if (FundsManager.Instance != null)
        {
            FundsManager.Instance.OnTransactionComplete += OnTransaction;
        }
    }

    void CreateTextures()
    {
        CacheTexture("panelBg", new Color(0.03f, 0.02f, 0.02f, 0.98f));
        CacheTexture("headerBg", new Color(0.08f, 0.04f, 0.02f, 1f));
        CacheTexture("gold", new Color(1f, 0.85f, 0.2f, 1f));
        CacheTexture("goldDark", new Color(0.6f, 0.45f, 0.1f, 1f));
        CacheTexture("red", new Color(0.8f, 0.15f, 0.1f, 1f));
        CacheTexture("green", new Color(0.15f, 0.6f, 0.2f, 1f));
        CacheTexture("greenDark", new Color(0.1f, 0.4f, 0.15f, 1f));
        CacheTexture("white", Color.white);
        CacheTexture("tabActive", new Color(0.15f, 0.1f, 0.05f, 1f));
        CacheTexture("tabInactive", new Color(0.08f, 0.05f, 0.03f, 1f));
        CacheTexture("inputBg", new Color(0.12f, 0.08f, 0.06f, 1f));
        CacheTexture("success", new Color(0.1f, 0.35f, 0.15f, 0.95f));
        CacheTexture("error", new Color(0.4f, 0.1f, 0.1f, 0.95f));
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

        // Toggle with D key or button click
        if (Input.GetKeyDown(KeyCode.P))
        {
            TogglePanel();
        }

        // Close on ESC
        if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePanel();
        }

        // Animate slide
        slideAnimation = Mathf.Lerp(slideAnimation, targetSlide, Time.deltaTime * 10f);

        // Message timer
        if (messageTimer > 0) messageTimer -= Time.deltaTime;
    }

    public void TogglePanel()
    {
        if (isOpen)
            ClosePanel();
        else
            OpenPanel();
    }

    public void OpenPanel()
    {
        isOpen = true;
        targetSlide = 1f;
    }

    public void ClosePanel()
    {
        isOpen = false;
        targetSlide = 0f;
    }

    void OnTransaction(string message)
    {
        statusMessage = message;
        messageTimer = 3f;
        isError = message.Contains("fail") || message.Contains("Insufficient") || message.Contains("Minimum");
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
        if (!MainMenu.GameStarted || !initialized) return;
        if (CasinoMainMenu.CasinoMenuActive) return;

        CalculateSafeArea();

        // Draw the "DEPOSIT MORE" button (always visible)
        DrawDepositButton();

        // Draw panel if open (slide animation)
        if (slideAnimation > 0.01f)
        {
            DrawDepositPanel();
        }
    }

    void DrawDepositButton()
    {
        float btnWidth = 130f;
        float btnHeight = 35f;
        float btnX = safeArea.x + safeArea.width - btnWidth - 15f;
        float btnY = safeArea.y + 15f;

        // Pulsing glow when low on funds
        bool lowFunds = FundsManager.Instance != null && FundsManager.Instance.GetSessionGold() < 100;
        float pulse = lowFunds ? (0.7f + Mathf.Sin(Time.time * 4f) * 0.3f) : 1f;

        // Button background
        GUI.color = new Color(0.6f * pulse, 0.45f * pulse, 0.1f, 0.95f);
        GUI.DrawTexture(new Rect(btnX, btnY, btnWidth, btnHeight), GetTexture("white"));

        // Gold border
        GUI.color = new Color(1f, 0.85f, 0.2f, pulse);
        DrawBorder(new Rect(btnX, btnY, btnWidth, btnHeight), 2);

        // Text
        GUIStyle btnStyle = new GUIStyle();
        btnStyle.fontSize = 12;
        btnStyle.fontStyle = FontStyle.Bold;
        btnStyle.alignment = TextAnchor.MiddleCenter;
        btnStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(btnX, btnY, btnWidth, btnHeight), "DEPOSIT [P]", btnStyle);

        GUI.color = Color.white;

        // Click handler
        if (GUI.Button(new Rect(btnX, btnY, btnWidth, btnHeight), "", GUIStyle.none))
        {
            TogglePanel();
        }
    }

    void DrawDepositPanel()
    {
        float panelWidth = 420f;
        float panelHeight = 400f;
        float panelX = safeArea.x + safeArea.width - panelWidth - 15f;
        float panelY = safeArea.y + 60f;

        // Slide animation (from right)
        float slideOffset = (1f - slideAnimation) * (panelWidth + 20f);
        panelX += slideOffset;

        // Dark overlay behind panel
        if (slideAnimation > 0.5f)
        {
            GUI.color = new Color(0, 0, 0, (slideAnimation - 0.5f) * 0.4f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), GetTexture("white"));
        }

        // Panel background
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, panelHeight), GetTexture("panelBg"));

        // Gold border with glow
        GUI.color = new Color(1f, 0.85f, 0.2f, 0.8f);
        DrawBorder(new Rect(panelX, panelY, panelWidth, panelHeight), 3);

        // Header
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, 45), GetTexture("headerBg"));

        GUIStyle headerStyle = new GUIStyle();
        headerStyle.fontSize = 20;
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.alignment = TextAnchor.MiddleCenter;
        headerStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
        GUI.Label(new Rect(panelX, panelY + 5, panelWidth, 40), "FUNDS MANAGER", headerStyle);

        // Close button
        if (GUI.Button(new Rect(panelX + panelWidth - 40, panelY + 8, 30, 30), "X"))
        {
            ClosePanel();
        }

        // Tabs
        float tabY = panelY + 50;
        float tabWidth = panelWidth / 3;
        string[] tabNames = { "DEPOSIT", "WITHDRAW", "PETE'S BANK" };

        for (int i = 0; i < 3; i++)
        {
            bool isActive = currentTab == i;
            GUI.color = isActive ? new Color(0.2f, 0.15f, 0.08f, 1f) : new Color(0.1f, 0.07f, 0.04f, 1f);
            GUI.DrawTexture(new Rect(panelX + i * tabWidth, tabY, tabWidth, 30), GetTexture("white"));

            if (isActive)
            {
                GUI.color = new Color(1f, 0.85f, 0.2f);
                GUI.DrawTexture(new Rect(panelX + i * tabWidth, tabY + 27, tabWidth, 3), GetTexture("white"));
            }

            GUIStyle tabStyle = new GUIStyle();
            tabStyle.fontSize = 11;
            tabStyle.fontStyle = FontStyle.Bold;
            tabStyle.alignment = TextAnchor.MiddleCenter;
            tabStyle.normal.textColor = isActive ? new Color(1f, 0.9f, 0.4f) : new Color(0.6f, 0.55f, 0.45f);
            GUI.Label(new Rect(panelX + i * tabWidth, tabY, tabWidth, 30), tabNames[i], tabStyle);

            if (GUI.Button(new Rect(panelX + i * tabWidth, tabY, tabWidth, 30), "", GUIStyle.none))
            {
                currentTab = i;
            }
        }

        GUI.color = Color.white;

        // Content area
        float contentY = tabY + 40;
        float contentHeight = panelHeight - (contentY - panelY) - 60;

        // Draw current tab content
        switch (currentTab)
        {
            case 0:
                DrawDepositTab(panelX, contentY, panelWidth, contentHeight);
                break;
            case 1:
                DrawWithdrawTab(panelX, contentY, panelWidth, contentHeight);
                break;
            case 2:
                DrawPeteBankTab(panelX, contentY, panelWidth, contentHeight);
                break;
        }

        // Status message at bottom
        if (messageTimer > 0)
        {
            float msgY = panelY + panelHeight - 45;
            GUI.color = isError ? new Color(0.5f, 0.1f, 0.1f, 0.95f) : new Color(0.1f, 0.4f, 0.15f, 0.95f);
            GUI.DrawTexture(new Rect(panelX + 10, msgY, panelWidth - 20, 35), GetTexture("white"));

            GUIStyle msgStyle = new GUIStyle();
            msgStyle.fontSize = 12;
            msgStyle.fontStyle = FontStyle.Bold;
            msgStyle.alignment = TextAnchor.MiddleCenter;
            msgStyle.normal.textColor = Color.white;
            msgStyle.wordWrap = true;
            GUI.Label(new Rect(panelX + 15, msgY, panelWidth - 30, 35), statusMessage, msgStyle);
        }

        GUI.color = Color.white;
    }

    void DrawDepositTab(float x, float y, float width, float height)
    {
        if (FundsManager.Instance == null) return;

        float contentX = x + 20;
        float contentWidth = width - 40;

        // Current balance
        GUIStyle labelStyle = new GUIStyle();
        labelStyle.fontSize = 14;
        labelStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
        labelStyle.alignment = TextAnchor.MiddleLeft;

        GUI.Label(new Rect(contentX, y, contentWidth, 22), "Real Money Balance:", labelStyle);

        GUIStyle valueStyle = new GUIStyle();
        valueStyle.fontSize = 24;
        valueStyle.fontStyle = FontStyle.Bold;
        valueStyle.normal.textColor = new Color(0.3f, 1f, 0.3f);
        valueStyle.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(contentX, y + 20, contentWidth, 30), $"${FundsManager.Instance.GetRealBalance():F2}", valueStyle);

        y += 60;

        // Quick deposit amounts
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);
        GUI.Label(new Rect(contentX, y, contentWidth, 22), "Quick Deposit:", labelStyle);
        y += 28;

        float[] amounts = { 1f, 5f, 10f, 25f };
        float btnWidth = (contentWidth - 30) / 4;
        for (int i = 0; i < amounts.Length; i++)
        {
            if (DrawSmallButton(new Rect(contentX + i * (btnWidth + 10), y, btnWidth, 35), $"${amounts[i]}"))
            {
                FundsManager.Instance.DepositRealMoney(amounts[i]);
            }
        }

        y += 50;

        // Custom amount
        labelStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        labelStyle.fontStyle = FontStyle.Normal;
        GUI.Label(new Rect(contentX, y, 100, 22), "Custom: $", labelStyle);

        GUI.color = new Color(0.15f, 0.1f, 0.08f, 1f);
        GUI.DrawTexture(new Rect(contentX + 70, y, 80, 28), GetTexture("white"));
        GUI.color = Color.white;
        depositAmountStr = GUI.TextField(new Rect(contentX + 75, y + 2, 70, 24), depositAmountStr);

        if (DrawSmallButton(new Rect(contentX + 160, y - 3, 100, 34), "DEPOSIT", "green"))
        {
            if (float.TryParse(depositAmountStr, out float amount))
            {
                FundsManager.Instance.DepositRealMoney(amount);
            }
        }

        y += 50;

        // Convert to gold section
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
        GUI.Label(new Rect(contentX, y, contentWidth, 22), "Convert to Gold:", labelStyle);
        y += 28;

        labelStyle.fontStyle = FontStyle.Normal;
        labelStyle.fontSize = 12;
        labelStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
        GUI.Label(new Rect(contentX, y, contentWidth, 20), "Rate: $1 = 100 gold", labelStyle);
        y += 25;

        if (DrawSmallButton(new Rect(contentX, y, contentWidth, 40), "CONVERT ALL TO GOLD", "gold"))
        {
            float balance = FundsManager.Instance.GetRealBalance();
            if (balance > 0)
            {
                FundsManager.Instance.ConvertToGold(balance);
            }
            else
            {
                statusMessage = "No balance to convert!";
                messageTimer = 2f;
                isError = true;
            }
        }
    }

    void DrawWithdrawTab(float x, float y, float width, float height)
    {
        if (FundsManager.Instance == null) return;

        float contentX = x + 20;
        float contentWidth = width - 40;

        // Current wallet gold
        GUIStyle labelStyle = new GUIStyle();
        labelStyle.fontSize = 14;
        labelStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
        labelStyle.alignment = TextAnchor.MiddleLeft;

        GUI.Label(new Rect(contentX, y, contentWidth, 22), "Wallet Gold (Safe):", labelStyle);

        GUIStyle valueStyle = new GUIStyle();
        valueStyle.fontSize = 24;
        valueStyle.fontStyle = FontStyle.Bold;
        valueStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
        valueStyle.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(contentX, y + 20, contentWidth, 30), $"{FundsManager.Instance.GetWalletGold()}g", valueStyle);

        y += 60;

        // Withdraw info
        labelStyle.fontSize = 12;
        labelStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
        GUI.Label(new Rect(contentX, y, contentWidth, 20), $"Minimum withdrawal: ${FundsManager.MINIMUM_WITHDRAWAL} (1000g)", labelStyle);
        y += 25;

        GUI.Label(new Rect(contentX, y, contentWidth, 20), "Rate: 100 gold = $1", labelStyle);
        y += 35;

        // Withdraw amount
        labelStyle.fontSize = 14;
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);
        GUI.Label(new Rect(contentX, y, contentWidth, 22), "Withdraw Gold:", labelStyle);
        y += 28;

        labelStyle.fontStyle = FontStyle.Normal;
        labelStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        GUI.Label(new Rect(contentX, y, 60, 22), "Gold:", labelStyle);

        GUI.color = new Color(0.15f, 0.1f, 0.08f, 1f);
        GUI.DrawTexture(new Rect(contentX + 50, y, 100, 28), GetTexture("white"));
        GUI.color = Color.white;
        withdrawGoldStr = GUI.TextField(new Rect(contentX + 55, y + 2, 90, 24), withdrawGoldStr);

        // Show USD value
        if (int.TryParse(withdrawGoldStr, out int goldAmount))
        {
            float usdValue = goldAmount * FundsManager.GOLD_TO_USD_RATE;
            labelStyle.normal.textColor = new Color(0.3f, 1f, 0.3f);
            GUI.Label(new Rect(contentX + 160, y, 100, 28), $"= ${usdValue:F2}", labelStyle);
        }

        y += 45;

        if (DrawSmallButton(new Rect(contentX, y, contentWidth, 40), "WITHDRAW TO BALANCE", "red"))
        {
            if (int.TryParse(withdrawGoldStr, out int amount))
            {
                FundsManager.Instance.WithdrawToRealMoney(amount);
            }
        }

        y += 55;

        // Current real balance
        labelStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f);
        GUI.Label(new Rect(contentX, y, contentWidth, 22), "Real Balance:", labelStyle);
        valueStyle.normal.textColor = new Color(0.3f, 1f, 0.3f);
        valueStyle.fontSize = 20;
        GUI.Label(new Rect(contentX, y + 20, contentWidth, 28), $"${FundsManager.Instance.GetRealBalance():F2}", valueStyle);
    }

    void DrawPeteBankTab(float x, float y, float width, float height)
    {
        if (FundsManager.Instance == null) return;

        float contentX = x + 20;
        float contentWidth = width - 40;

        // Header
        GUIStyle headerStyle = new GUIStyle();
        headerStyle.fontSize = 16;
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.normal.textColor = new Color(0.5f, 0.9f, 1f);
        headerStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(contentX, y, contentWidth, 25), "Wetsuit Pete's Safe Deposit", headerStyle);
        y += 30;

        // Info text
        GUIStyle infoStyle = new GUIStyle();
        infoStyle.fontSize = 11;
        infoStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
        infoStyle.wordWrap = true;
        GUI.Label(new Rect(contentX, y, contentWidth, 35),
            "Gold in your wallet is SAFE! Session gold is AT RISK - you lose it if you die!", infoStyle);
        y += 40;

        // Balance display
        GUIStyle labelStyle = new GUIStyle();
        labelStyle.fontSize = 13;
        labelStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f);

        // Session gold (at risk)
        GUI.color = new Color(0.3f, 0.15f, 0.1f, 0.5f);
        GUI.DrawTexture(new Rect(contentX, y, contentWidth, 45), GetTexture("white"));
        GUI.color = Color.white;

        labelStyle.normal.textColor = new Color(1f, 0.5f, 0.3f);
        GUI.Label(new Rect(contentX + 10, y + 5, 150, 20), "Session Gold (AT RISK):", labelStyle);

        GUIStyle valueStyle = new GUIStyle();
        valueStyle.fontSize = 20;
        valueStyle.fontStyle = FontStyle.Bold;
        valueStyle.normal.textColor = new Color(1f, 0.6f, 0.3f);
        valueStyle.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(contentX, y + 5, contentWidth - 15, 35), $"{FundsManager.Instance.GetSessionGold()}g", valueStyle);
        y += 50;

        // Wallet gold (safe)
        GUI.color = new Color(0.1f, 0.25f, 0.15f, 0.5f);
        GUI.DrawTexture(new Rect(contentX, y, contentWidth, 45), GetTexture("white"));
        GUI.color = Color.white;

        labelStyle.normal.textColor = new Color(0.4f, 1f, 0.5f);
        GUI.Label(new Rect(contentX + 10, y + 5, 150, 20), "Wallet Gold (SAFE):", labelStyle);

        valueStyle.normal.textColor = new Color(0.4f, 1f, 0.5f);
        GUI.Label(new Rect(contentX, y + 5, contentWidth - 15, 35), $"{FundsManager.Instance.GetWalletGold()}g", valueStyle);
        y += 55;

        // Transfer controls
        labelStyle.fontStyle = FontStyle.Bold;
        labelStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);
        GUI.Label(new Rect(contentX, y, contentWidth, 20), "Transfer Gold:", labelStyle);
        y += 25;

        // Amount input
        labelStyle.fontStyle = FontStyle.Normal;
        labelStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        GUI.Label(new Rect(contentX, y, 60, 22), "Amount:", labelStyle);

        GUI.color = new Color(0.15f, 0.1f, 0.08f, 1f);
        GUI.DrawTexture(new Rect(contentX + 60, y, 80, 28), GetTexture("white"));
        GUI.color = Color.white;
        peteDepositStr = GUI.TextField(new Rect(contentX + 65, y + 2, 70, 24), peteDepositStr);

        y += 40;

        // Transfer buttons
        float btnWidth = (contentWidth - 20) / 2;

        // Deposit to Pete (safe)
        if (DrawSmallButton(new Rect(contentX, y, btnWidth, 40), "DEPOSIT\n(Make Safe)", "green"))
        {
            if (int.TryParse(peteDepositStr, out int amount))
            {
                FundsManager.Instance.DepositWithPete(amount);
            }
        }

        // Withdraw from Pete (put at risk)
        if (DrawSmallButton(new Rect(contentX + btnWidth + 20, y, btnWidth, 40), "WITHDRAW\n(Put At Risk)", "red"))
        {
            if (int.TryParse(peteDepositStr, out int amount))
            {
                FundsManager.Instance.WithdrawFromPete(amount);
            }
        }
    }

    bool DrawSmallButton(Rect rect, string text, string colorScheme = "gold")
    {
        bool hover = rect.Contains(Event.current.mousePosition);

        Color bgColor, hoverColor;
        switch (colorScheme)
        {
            case "green":
                bgColor = new Color(0.12f, 0.4f, 0.15f, 1f);
                hoverColor = new Color(0.18f, 0.55f, 0.22f, 1f);
                break;
            case "red":
                bgColor = new Color(0.45f, 0.12f, 0.1f, 1f);
                hoverColor = new Color(0.6f, 0.18f, 0.15f, 1f);
                break;
            case "gold":
            default:
                bgColor = new Color(0.55f, 0.4f, 0.1f, 1f);
                hoverColor = new Color(0.75f, 0.55f, 0.15f, 1f);
                break;
        }

        GUI.color = hover ? hoverColor : bgColor;
        GUI.DrawTexture(rect, GetTexture("white"));

        GUI.color = new Color(1f, 0.85f, 0.2f, hover ? 1f : 0.5f);
        DrawBorder(rect, 2);

        GUIStyle btnStyle = new GUIStyle();
        btnStyle.fontSize = 12;
        btnStyle.fontStyle = FontStyle.Bold;
        btnStyle.alignment = TextAnchor.MiddleCenter;
        btnStyle.normal.textColor = Color.white;
        btnStyle.wordWrap = true;
        GUI.Label(rect, text, btnStyle);

        GUI.color = Color.white;
        return GUI.Button(rect, "", GUIStyle.none);
    }

    void DrawBorder(Rect rect, float thickness)
    {
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), GetTexture("white"));
        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), GetTexture("white"));
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), GetTexture("white"));
        GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), GetTexture("white"));
    }

    void OnDestroy()
    {
        if (FundsManager.Instance != null)
        {
            FundsManager.Instance.OnTransactionComplete -= OnTransaction;
        }

        foreach (var tex in textureCache.Values)
        {
            if (tex != null) Destroy(tex);
        }
        textureCache.Clear();
    }
}
