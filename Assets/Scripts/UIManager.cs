using UnityEngine;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    // UI State
    private bool inventoryOpen = false;
    private bool shopOpen = false;
    private int currentTab = 0; // 0=Equipment, 1=Buffs, 2=Wardrobe, 3=Melee

    // Wardrobe data - tracks owned clothing items
    private List<WardrobeItem> ownedClothing = new List<WardrobeItem>();
    private float wardrobeScrollPos = 0f;

    private List<HighscoreEntry> highscores = new List<HighscoreEntry>();

    // Rod data - Only Basic Rod (upgrade system removed)
    private string[] rodNames = { "Basic Rod" };
    private Color[] rodColors = {
        new Color(0.45f, 0.30f, 0.15f)    // Basic - brown wood
    };
    private float[] rodMetallic = { 0.1f };   // Metallic sheen per rod
    private float[] rodGlossiness = { 0.3f }; // Glossiness per rod
    private bool[] rodHasGlow = { false };    // Whether rod glows
    private bool[] rodHasSmoke = { false };   // Whether rod has smoke effect

    // Shop items
    private ShopItem[] shopItems;

    // Styling
    private GUIStyle frameStyle;
    private GUIStyle headerStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;
    private GUIStyle tabStyle;
    private GUIStyle tabActiveStyle;
    private Texture2D frameTex;
    private Texture2D buttonTex;
    private Texture2D buttonHoverTex;
    private Texture2D tabTex;
    private Texture2D tabActiveTex;
    private bool stylesInitialized = false;

    // Cached textures to avoid creating new ones every frame
    private Dictionary<string, Texture2D> textureCache = new Dictionary<string, Texture2D>();
    private bool initialized = false;

    // Level up notification
    private float levelUpNotificationTime = 0f;
    private int levelUpFrom = 0;
    private int levelUpTo = 0;

    // Loot notification
    private float lootNotificationTime = 0f;
    private string lootNotificationText = "";
    private Color lootNotificationColor = Color.white;


    // NPC Dialog
    private bool npcDialogOpen = false;
    private string currentNPCName = "";


    // Close button style
    private GUIStyle closeButtonStyle;

    // Rod/Weapon dropdown panel
    private bool rodDropdownOpen = false;
    private Rect rodSlotRect; // Cached rod slot position for click detection
    private float equipmentScrollPos = 0f;
    private int equipmentTab = 0; // 0 = RODS, 1 = WEAPONS

    // Cached styles for OnGUI (avoid creating new ones every frame)
    private GUIStyle cachedKeyStyle;
    private GUIStyle cachedPromptTextStyle;
    private GUIStyle cachedSlotLabelStyle;
    private GUIStyle cachedCoinStyle;
    private GUIStyle cachedFishStyle;
    private GUIStyle cachedLvlStyle;
    private GUIStyle cachedXpStyle;

    // NPC proximity for sell prompt
    private bool isNearNPC = false;
    private string nearbyNPCName = "";
    private float npcCheckTimer = 0f;
    private const float NPC_CHECK_INTERVAL = 0.2f;
    private const float NPC_SELL_RANGE = 4f;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializeShopItems();
        }
        else
        {
            Destroy(gameObject);
        }

        highscores.Add(new HighscoreEntry("FishMaster99", 15420));
        highscores.Add(new HighscoreEntry("ProAngler", 12350));
        highscores.Add(new HighscoreEntry("CatchKing", 9870));
        highscores.Add(new HighscoreEntry("ReelDeal", 7650));
        highscores.Add(new HighscoreEntry("HookLine", 5200));
    }

    void Start()
    {
        // Subscribe to level up events
        if (LevelingSystem.Instance != null)
        {
            LevelingSystem.Instance.OnLevelUp += OnLevelUp;
        }

        // Delay initialization to avoid texture creation issues
        Invoke("Initialize", 0.5f);
    }

    void Initialize()
    {
        InitStyles();
        initialized = true;
    }

    void InitializeShopItems()
    {
        // Note: Clothing items moved to Granny's Boutique on the island
        shopItems = new ShopItem[]
        {
            new ShopItem("Bait Pack (10)", "Basic bait for fishing", 50, ShopItemType.Consumable),
            new ShopItem("Premium Bait (10)", "Attracts rare fish", 200, ShopItemType.Consumable),
            new ShopItem("Lucky Charm", "+5% rare fish chance for 10 min", 500, ShopItemType.Consumable),
            new ShopItem("XP Boost (1hr)", "Double XP for 1 hour", 1000, ShopItemType.Consumable),
            new ShopItem("Fish Finder", "Shows fish locations for 5 min", 750, ShopItemType.Consumable),
            new ShopItem("Tackle Box", "Store more bait types", 1500, ShopItemType.Consumable),
        };
    }

    void InitStyles()
    {
        if (stylesInitialized) return;

        // CONSISTENT STYLE: Dark semi-transparent background
        frameTex = MakeTexture(2, 2, new Color(0.1f, 0.1f, 0.12f, 0.95f));
        buttonTex = MakeTexture(2, 2, new Color(0.2f, 0.2f, 0.22f, 0.95f));
        buttonHoverTex = MakeTexture(2, 2, new Color(0.3f, 0.3f, 0.32f, 0.95f));
        tabTex = MakeTexture(2, 2, new Color(0.15f, 0.15f, 0.17f, 0.95f));
        tabActiveTex = MakeTexture(2, 2, new Color(0.25f, 0.25f, 0.27f, 0.95f));

        frameStyle = new GUIStyle();
        frameStyle.normal.background = frameTex;
        frameStyle.padding = new RectOffset(6, 6, 6, 6);

        headerStyle = new GUIStyle();
        headerStyle.normal.background = MakeTexture(2, 2, new Color(0.08f, 0.08f, 0.1f, 0.98f));
        headerStyle.normal.textColor = new Color(1f, 0.85f, 0.4f); // Gold/amber
        headerStyle.fontSize = 14; // Smaller header
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.alignment = TextAnchor.MiddleCenter;
        headerStyle.padding = new RectOffset(4, 4, 4, 4);

        labelStyle = new GUIStyle();
        labelStyle.normal.textColor = new Color(0.9f, 0.85f, 0.7f); // Light gray/cream
        labelStyle.fontSize = 10; // Smaller body text
        labelStyle.alignment = TextAnchor.MiddleLeft;

        buttonStyle = new GUIStyle();
        buttonStyle.normal.background = buttonTex;
        buttonStyle.hover.background = buttonHoverTex;
        buttonStyle.active.background = buttonHoverTex;
        buttonStyle.normal.textColor = new Color(1f, 0.85f, 0.4f); // Gold text
        buttonStyle.hover.textColor = Color.white;
        buttonStyle.fontSize = 10; // Smaller button text
        buttonStyle.fontStyle = FontStyle.Bold;
        buttonStyle.alignment = TextAnchor.MiddleCenter;
        buttonStyle.padding = new RectOffset(4, 4, 3, 3);

        tabStyle = new GUIStyle(buttonStyle);
        tabStyle.normal.background = tabTex;
        tabStyle.fontSize = 9; // Smaller tabs

        tabActiveStyle = new GUIStyle(buttonStyle);
        tabActiveStyle.normal.background = tabActiveTex;
        tabActiveStyle.normal.textColor = new Color(1f, 0.95f, 0.7f);
        tabActiveStyle.fontSize = 9; // Smaller tabs

        // Close button style (X button)
        Texture2D closeTex = MakeTexture(2, 2, new Color(0.6f, 0.15f, 0.1f, 0.9f));
        Texture2D closeHoverTex = MakeTexture(2, 2, new Color(0.8f, 0.2f, 0.15f, 0.95f));
        closeButtonStyle = new GUIStyle();
        closeButtonStyle.normal.background = closeTex;
        closeButtonStyle.hover.background = closeHoverTex;
        closeButtonStyle.active.background = closeHoverTex;
        closeButtonStyle.normal.textColor = Color.white;
        closeButtonStyle.hover.textColor = Color.white;
        closeButtonStyle.fontSize = 10; // Smaller X
        closeButtonStyle.fontStyle = FontStyle.Bold;
        closeButtonStyle.alignment = TextAnchor.MiddleCenter;

        // Initialize cached styles for OnGUI (avoid creating new ones every frame)
        cachedKeyStyle = new GUIStyle();
        cachedKeyStyle.fontSize = 16;
        cachedKeyStyle.fontStyle = FontStyle.Bold;
        cachedKeyStyle.alignment = TextAnchor.MiddleCenter;
        cachedKeyStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);

        cachedPromptTextStyle = new GUIStyle();
        cachedPromptTextStyle.fontSize = 13;
        cachedPromptTextStyle.fontStyle = FontStyle.Bold;
        cachedPromptTextStyle.alignment = TextAnchor.MiddleLeft;
        cachedPromptTextStyle.normal.textColor = new Color(1f, 0.9f, 0.5f);

        cachedSlotLabelStyle = new GUIStyle();
        cachedSlotLabelStyle.normal.textColor = new Color(0.6f, 0.55f, 0.4f);
        cachedSlotLabelStyle.fontSize = 9;
        cachedSlotLabelStyle.alignment = TextAnchor.MiddleCenter;

        cachedCoinStyle = new GUIStyle();
        cachedCoinStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
        cachedCoinStyle.fontSize = 14;
        cachedCoinStyle.fontStyle = FontStyle.Bold;
        cachedCoinStyle.alignment = TextAnchor.MiddleCenter;

        cachedFishStyle = new GUIStyle();
        cachedFishStyle.normal.textColor = new Color(0.5f, 0.8f, 1f);
        cachedFishStyle.fontSize = 14;
        cachedFishStyle.fontStyle = FontStyle.Bold;
        cachedFishStyle.alignment = TextAnchor.MiddleCenter;

        cachedLvlStyle = new GUIStyle();
        cachedLvlStyle.fontSize = 16;
        cachedLvlStyle.fontStyle = FontStyle.Bold;
        cachedLvlStyle.alignment = TextAnchor.MiddleCenter;

        cachedXpStyle = new GUIStyle();
        cachedXpStyle.normal.textColor = Color.white;
        cachedXpStyle.fontSize = 9;
        cachedXpStyle.alignment = TextAnchor.MiddleCenter;

        stylesInitialized = true;
    }

    Texture2D MakeTexture(int width, int height, Color color)
    {
        // Create a cache key from the color
        string key = $"{color.r:F2}_{color.g:F2}_{color.b:F2}_{color.a:F2}";

        if (textureCache.TryGetValue(key, out Texture2D cached))
        {
            return cached;
        }

        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        Texture2D tex = new Texture2D(width, height);
        tex.SetPixels(pixels);
        tex.Apply();

        textureCache[key] = tex;
        return tex;
    }

    void OnDestroy()
    {
        // Clean up cached textures
        foreach (var tex in textureCache.Values)
        {
            if (tex != null) Destroy(tex);
        }
        textureCache.Clear();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Tab))
        {
            inventoryOpen = !inventoryOpen;
            shopOpen = false;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            inventoryOpen = false;
            shopOpen = false;
            rodDropdownOpen = false;
        }

        // Update notification timers
        if (levelUpNotificationTime > 0) levelUpNotificationTime -= Time.deltaTime;
        if (lootNotificationTime > 0) lootNotificationTime -= Time.deltaTime;

        // Check for nearby NPCs periodically
        npcCheckTimer += Time.deltaTime;
        if (npcCheckTimer >= NPC_CHECK_INTERVAL)
        {
            npcCheckTimer = 0f;
            CheckNearbyNPCs();
        }

        // Handle F key press when near NPC to open fish inventory in sell mode
        if (isNearNPC && Input.GetKeyDown(KeyCode.F))
        {
            if (FishInventoryPanel.Instance != null)
            {
                FishInventoryPanel.Instance.EnableSellMode(nearbyNPCName);
                FishInventoryPanel.Instance.OpenPanel(); // Also open the panel!
            }
        }

        // Disable sell mode when player moves away from NPCs
        if (!isNearNPC && FishInventoryPanel.Instance != null && FishInventoryPanel.Instance.sellModeEnabled)
        {
            FishInventoryPanel.Instance.DisableSellMode();
        }
    }

    void CheckNearbyNPCs()
    {
        isNearNPC = false;
        nearbyNPCName = "";

        // Use cached player reference instead of GameObject.Find
        if (!GameCache.IsPlayerValid()) return;

        Vector3 playerPos = GameCache.GetPlayerPosition();

        // Check cached NPC references from GameCache instead of Find() calls
        if (GameCache.ClothingShop != null && GameCache.IsPlayerInRange(GameCache.ClothingShop.transform.position, NPC_SELL_RANGE))
        {
            isNearNPC = true;
            nearbyNPCName = "Clothing Shop";
            return;
        }
        if (GameCache.TutCat != null && GameCache.IsPlayerInRange(GameCache.TutCat.transform.position, NPC_SELL_RANGE))
        {
            isNearNPC = true;
            nearbyNPCName = "Tutorial Cat";
            return;
        }
        // Wetsuit Pete - the main fish selling NPC
        if (GameCache.WetsuitPete != null && GameCache.IsPlayerInRange(GameCache.WetsuitPete.transform.position, NPC_SELL_RANGE))
        {
            isNearNPC = true;
            nearbyNPCName = "Wetsuit Pete";
            return;
        }
    }

    void OnLevelUp(int from, int to)
    {
        levelUpFrom = from;
        levelUpTo = to;
        levelUpNotificationTime = 4f;
    }

    public void ShowLootNotification(string text, Color color)
    {
        lootNotificationText = text;
        lootNotificationColor = color;
        lootNotificationTime = 3f;
    }


    public void OpenNPCDialog(string npcName)
    {
        npcDialogOpen = true;
        currentNPCName = npcName;
        inventoryOpen = false; // Close inventory if open
    }

    public void CloseNPCDialog()
    {
        npcDialogOpen = false;
        if (NPCInteraction.Instance != null)
        {
            NPCInteraction.Instance.CloseDialog();
        }
    }

    public bool IsInventoryOpen()
    {
        return inventoryOpen;
    }

    void OnGUI()
    {
        // CRITICAL HUD - NO FRAME SKIPPING to prevent flickering
        // The main HUD must update every frame for smooth display

        // Don't draw HUD if game hasn't started or not initialized
        if (!MainMenu.GameStarted || !initialized) return;

        DrawHUD();
        DrawNotifications();
        DrawNPCSellPrompt();

        if (npcDialogOpen)
        {
            DrawNPCDialog();
        }
        else if (inventoryOpen)
        {
            DrawInventoryPanel();
        }
    }

    void DrawNPCSellPrompt()
    {
        if (!isNearNPC) return;
        if (PauseMenu.IsPaused) return;

        // Draw "Press F to sell fish!" prompt on left side of screen
        float promptWidth = 180;
        float promptHeight = 38;
        float promptX = 15;
        float promptY = Screen.height / 2 - 20;

        // Pulsing effect
        float pulse = 0.85f + Mathf.Sin(Time.time * 3f) * 0.15f;

        // Background
        GUI.color = new Color(0.1f, 0.15f, 0.1f, 0.9f * pulse);
        GUI.DrawTexture(new Rect(promptX, promptY, promptWidth, promptHeight), Texture2D.whiteTexture);

        // Gold border
        GUI.color = new Color(1f, 0.85f, 0.3f, pulse);
        GUI.DrawTexture(new Rect(promptX, promptY, promptWidth, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(promptX, promptY + promptHeight - 2, promptWidth, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(promptX, promptY, 2, promptHeight), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(promptX + promptWidth - 2, promptY, 2, promptHeight), Texture2D.whiteTexture);

        GUI.color = Color.white;

        // Key indicator - use cached style
        GUI.color = new Color(0.2f, 0.25f, 0.2f, 1f);
        GUI.DrawTexture(new Rect(promptX + 10, promptY + 7, 26, 24), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(promptX + 10, promptY + 7, 26, 24), "F", cachedKeyStyle);

        // Text - use cached style
        GUI.Label(new Rect(promptX + 42, promptY, promptWidth - 50, promptHeight), "Sell fish!", cachedPromptTextStyle);
    }

    void DrawNPCDialog()
    {
        // Darken background
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), MakeTexture(2, 2, new Color(0, 0, 0, 0.7f)));

        // 30% smaller dialog (500 -> 350, 320 -> 224)
        float dialogWidth = 350;
        float dialogHeight = 224;
        float dialogX = (Screen.width - dialogWidth) / 2;
        float dialogY = (Screen.height - dialogHeight) / 2;

        // Dialog background - consistent style
        GUI.DrawTexture(new Rect(dialogX, dialogY, dialogWidth, dialogHeight),
            MakeTexture(2, 2, new Color(0.1f, 0.1f, 0.12f, 0.95f)));

        // Header with NPC name
        GUI.Label(new Rect(dialogX, dialogY, dialogWidth, 24), currentNPCName, headerStyle);

        // X close button (top-right corner)
        if (GUI.Button(new Rect(dialogX + dialogWidth - 22, dialogY + 4, 18, 18), "X", closeButtonStyle))
        {
            CloseNPCDialog();
        }

        // NPC portrait area (left side) - smaller
        GUI.DrawTexture(new Rect(dialogX + 10, dialogY + 30, 56, 56),
            MakeTexture(2, 2, new Color(0.08f, 0.08f, 0.1f, 0.9f)));

        // Draw a simple face icon - smaller
        GUI.DrawTexture(new Rect(dialogX + 20, dialogY + 36, 36, 44),
            MakeTexture(2, 2, new Color(0.85f, 0.70f, 0.55f))); // Face color

        // Dialog text area
        GUIStyle dialogTextStyle = new GUIStyle(labelStyle);
        dialogTextStyle.wordWrap = true;
        dialogTextStyle.fontSize = 10; // Smaller text

        float textX = dialogX + 72;
        float textWidth = dialogWidth - 82;

        // Simple NPC greeting (no quests)
        GUI.Label(new Rect(textX, dialogY + 30, textWidth, 42),
            "\"Hello there! How can I help you today?\"", dialogTextStyle);

        if (GUI.Button(new Rect(dialogX + (dialogWidth - 90) / 2, dialogY + dialogHeight - 42, 90, 28), "CLOSE", buttonStyle))
        {
            CloseNPCDialog();
        }

        // Right-click outside dialog to close
        if (Input.GetMouseButtonDown(1))
        {
            Vector2 mousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            Rect dialogRect = new Rect(dialogX, dialogY, dialogWidth, dialogHeight);
            if (!dialogRect.Contains(mousePos))
            {
                CloseNPCDialog();
            }
        }
    }

    void DrawHUD()
    {
        // Bottom center action bar (scaled down ~85%)
        float barWidth = 320;
        float barHeight = 58;
        float barX = (Screen.width - barWidth) / 2;
        float barY = Screen.height - barHeight - 8;

        GUI.Box(new Rect(barX - 8, barY - 4, barWidth + 16, barHeight + 8), "", frameStyle);

        // Rod slot - cache rect for click detection
        rodSlotRect = new Rect(barX, barY, 46, 46);
        DrawEquipmentSlot(rodSlotRect, "ROD", rodColors[0]); // Always Basic Rod

        // Check for rod slot click
        if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
        {
            Vector2 mousePos = Event.current.mousePosition;
            if (rodSlotRect.Contains(mousePos))
            {
                rodDropdownOpen = !rodDropdownOpen;
                Event.current.Use();
            }
            // Close dropdown if clicking outside
            else if (rodDropdownOpen)
            {
                Rect dropdownRect = GetRodDropdownRect();
                if (!dropdownRect.Contains(mousePos))
                {
                    rodDropdownOpen = false;
                    Event.current.Use();
                }
            }
        }

        // Wallet
        DrawWalletSlot(new Rect(barX + 50, barY, 46, 46));

        // Fish count (clickable to open fish inventory)
        Rect fishSlotRect = new Rect(barX + 100, barY, 46, 46);
        DrawFishCountSlot(fishSlotRect);

        // Check for fish slot click to open fish inventory
        if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
        {
            if (fishSlotRect.Contains(Event.current.mousePosition))
            {
                if (FishInventoryPanel.Instance != null)
                {
                    FishInventoryPanel.Instance.TogglePanel();
                }
                Event.current.Use();
            }
        }

        // Level display
        DrawLevelSlot(new Rect(barX + 150, barY, 58, 46));

        // Buttons
        if (GUI.Button(new Rect(barX + 216, barY + 4, 42, 18), "BAG", buttonStyle))
        {
            inventoryOpen = !inventoryOpen;
            currentTab = 0;
        }
        if (GUI.Button(new Rect(barX + 262, barY + 4, 48, 18), "BUFFS", buttonStyle))
        {
            inventoryOpen = true;
            currentTab = 2;
        }
        if (GUI.Button(new Rect(barX + 216, barY + 26, 46, 18), "QUEST", buttonStyle))
        {
            inventoryOpen = true;
            currentTab = 1;
        }
        if (GUI.Button(new Rect(barX + 266, barY + 26, 44, 18), "CHAR", buttonStyle))
        {
            if (CharacterPanel.Instance != null)
            {
                CharacterPanel.Instance.Toggle();
            }
        }

        // Controls hints removed - now in ESC > Controls menu

        // XP Bar (top center)
        DrawXPBar();

        // Rod/Weapon dropdown (draw after HUD so it overlays)
        if (rodDropdownOpen)
        {
            DrawRodDropdownPanel();
        }
    }

    void DrawEquipmentSlot(Rect rect, string label, Color itemColor)
    {
        GUI.DrawTexture(rect, MakeTexture(2, 2, new Color(0.12f, 0.1f, 0.08f, 0.9f)));

        Rect iconRect = new Rect(rect.x + 6, rect.y + 4, rect.width - 12, rect.height - 16);

        // Draw rod icon if this is the ROD slot
        if (label == "ROD" && RodSprites.Instance != null)
        {
            Texture2D rodIcon = RodSprites.Instance.GetRodTexture(0); // Always Basic Rod
            if (rodIcon != null)
            {
                GUI.DrawTexture(iconRect, rodIcon);
            }
            else
            {
                GUI.DrawTexture(iconRect, MakeTexture(2, 2, itemColor));
            }
        }
        else
        {
            GUI.DrawTexture(iconRect, MakeTexture(2, 2, itemColor));
        }

        GUIStyle slotLabel = new GUIStyle();
        slotLabel.normal.textColor = new Color(0.6f, 0.55f, 0.4f);
        slotLabel.fontSize = 9;
        slotLabel.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(rect.x, rect.y + rect.height - 12, rect.width, 12), label, slotLabel);
    }

    void DrawWalletSlot(Rect rect)
    {
        // Casino-style wallet display - shows Session Gold, Wallet Gold, and Real Balance
        // This is a wider panel that replaces the simple gold display

        // Check if FundsManager is available (casino mode)
        if (FundsManager.Instance != null)
        {
            DrawCasinoWalletSlot(rect);
        }
        else
        {
            // Dual gold display - Session Gold (at risk) and Wallet Gold (safe)
            float panelWidth = 140f;
            float panelX = rect.x - 45f;

            // Background
            GUI.color = new Color(0.08f, 0.05f, 0.03f, 0.95f);
            GUI.DrawTexture(new Rect(panelX, rect.y, panelWidth, rect.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // Get gold values from GoldSystem
            int sessionGold = GoldSystem.Instance != null ? GoldSystem.Instance.GetSessionGold() : 0;
            int walletGold = GoldSystem.Instance != null ? GoldSystem.Instance.GetWalletGold() : 0;

            // Session Gold (orange - at risk)
            GUIStyle sessionStyle = new GUIStyle(GUI.skin.label);
            sessionStyle.fontSize = 11;
            sessionStyle.fontStyle = FontStyle.Bold;
            sessionStyle.alignment = TextAnchor.MiddleCenter;
            sessionStyle.normal.textColor = new Color(1f, 0.6f, 0.2f); // Orange

            GUI.Label(new Rect(panelX, rect.y + 2, panelWidth, 14), "SESSION (AT RISK)", sessionStyle);

            GUIStyle sessionValueStyle = new GUIStyle(sessionStyle);
            sessionValueStyle.fontSize = 14;
            GUI.Label(new Rect(panelX, rect.y + 14, panelWidth, 18), FormatNumber(sessionGold) + "g", sessionValueStyle);

            // Wallet Gold (green - safe)
            GUIStyle walletStyle = new GUIStyle(sessionStyle);
            walletStyle.normal.textColor = new Color(0.3f, 1f, 0.4f); // Green

            GUI.Label(new Rect(panelX, rect.y + 34, panelWidth, 14), "WALLET (SAFE)", walletStyle);

            GUIStyle walletValueStyle = new GUIStyle(walletStyle);
            walletValueStyle.fontSize = 14;
            GUI.Label(new Rect(panelX, rect.y + 46, panelWidth, 18), FormatNumber(walletGold) + "g", walletValueStyle);
        }
    }

    void DrawCasinoWalletSlot(Rect rect)
    {
        // Expanded casino wallet display
        float panelWidth = 140f;
        float panelX = rect.x - 45f; // Shift left to accommodate wider panel

        // Dark background with gold border glow
        float pulse = 0.6f + Mathf.Sin(Time.time * 2f) * 0.2f;

        // Outer glow
        GUI.color = new Color(1f, 0.85f, 0.2f, 0.15f * pulse);
        GUI.DrawTexture(new Rect(panelX - 3, rect.y - 3, panelWidth + 6, rect.height + 6), Texture2D.whiteTexture);

        // Main background
        GUI.color = new Color(0.08f, 0.05f, 0.03f, 0.95f);
        GUI.DrawTexture(new Rect(panelX, rect.y, panelWidth, rect.height), Texture2D.whiteTexture);

        // Gold border
        GUI.color = new Color(1f, 0.85f, 0.2f, 0.7f * pulse);
        DrawThinBorder(new Rect(panelX, rect.y, panelWidth, rect.height), 1);

        GUI.color = Color.white;

        // Get values from FundsManager
        int sessionGold = FundsManager.Instance.GetSessionGold();
        int walletGold = FundsManager.Instance.GetWalletGold();
        float realBalance = FundsManager.Instance.GetRealBalance();

        // Session Gold (at risk) - Red/Orange tint
        GUIStyle sessionStyle = new GUIStyle();
        sessionStyle.fontSize = 10;
        sessionStyle.fontStyle = FontStyle.Bold;
        sessionStyle.alignment = TextAnchor.MiddleLeft;
        sessionStyle.normal.textColor = new Color(1f, 0.6f, 0.3f);

        GUI.Label(new Rect(panelX + 5, rect.y + 2, panelWidth - 10, 14),
            $"Session: {FormatNumber(sessionGold)}g", sessionStyle);

        // Wallet Gold (safe) - Green tint
        GUIStyle walletStyle = new GUIStyle();
        walletStyle.fontSize = 10;
        walletStyle.fontStyle = FontStyle.Bold;
        walletStyle.alignment = TextAnchor.MiddleLeft;
        walletStyle.normal.textColor = new Color(0.4f, 1f, 0.5f);

        GUI.Label(new Rect(panelX + 5, rect.y + 16, panelWidth - 10, 14),
            $"Wallet: {FormatNumber(walletGold)}g", walletStyle);

        // Real Balance (withdrawable) - Bright green
        GUIStyle realStyle = new GUIStyle();
        realStyle.fontSize = 10;
        realStyle.fontStyle = FontStyle.Bold;
        realStyle.alignment = TextAnchor.MiddleLeft;
        realStyle.normal.textColor = new Color(0.3f, 1f, 0.3f);

        GUI.Label(new Rect(panelX + 5, rect.y + 30, panelWidth - 10, 14),
            $"${realBalance:F2}", realStyle);
    }

    void DrawThinBorder(Rect rect, float thickness)
    {
        // Top
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
        // Bottom
        GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), Texture2D.whiteTexture);
        // Left
        GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
        // Right
        GUI.DrawTexture(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
    }

    void DrawFishCountSlot(Rect rect)
    {
        GUI.DrawTexture(rect, MakeTexture(2, 2, new Color(0.12f, 0.1f, 0.08f, 0.9f)));

        int fish = GameManager.Instance != null ? GameManager.Instance.GetTotalFishCaught() : 0;

        // Use cached styles instead of creating new ones
        GUI.Label(new Rect(rect.x, rect.y + 8, rect.width, 25), fish.ToString(), cachedFishStyle);
        GUI.Label(new Rect(rect.x, rect.y + rect.height - 12, rect.width, 12), "FISH", cachedSlotLabelStyle);
    }

    void DrawLevelSlot(Rect rect)
    {
        GUI.DrawTexture(rect, MakeTexture(2, 2, new Color(0.12f, 0.1f, 0.08f, 0.9f)));

        int level = LevelingSystem.Instance != null ? LevelingSystem.Instance.GetEffectiveLevel() : 1;
        int bonus = LevelingSystem.Instance != null ? LevelingSystem.Instance.GetBonusLevels() : 0;

        // Update cached style color based on bonus (cheaper than creating new style)
        cachedLvlStyle.normal.textColor = bonus > 0 ? new Color(0.3f, 1f, 0.8f) : new Color(0.9f, 0.9f, 0.5f);

        string lvlText = bonus > 0 ? $"{level} (+{bonus})" : level.ToString();
        GUI.Label(new Rect(rect.x, rect.y + 5, rect.width, 25), lvlText, cachedLvlStyle);
        GUI.Label(new Rect(rect.x, rect.y + rect.height - 12, rect.width, 12), "LEVEL", cachedSlotLabelStyle);
    }

    void DrawXPBar()
    {
        if (LevelingSystem.Instance == null) return;

        float barWidth = 250;
        float barHeight = 15;
        float barX = (Screen.width - barWidth) / 2;
        float barY = 6;

        // Background
        GUI.DrawTexture(new Rect(barX, barY, barWidth, barHeight), MakeTexture(2, 2, new Color(0.1f, 0.1f, 0.1f, 0.8f)));

        // Progress
        float progress = LevelingSystem.Instance.GetProgressToNextLevel();
        GUI.DrawTexture(new Rect(barX + 2, barY + 2, (barWidth - 4) * progress, barHeight - 4),
            MakeTexture(2, 2, new Color(0.2f, 0.7f, 0.3f, 0.9f)));

        // Text - use cached style
        long currentXP = LevelingSystem.Instance.GetCurrentXP();
        long toNext = LevelingSystem.Instance.GetXPToNextLevel();
        int level = LevelingSystem.Instance.GetLevel();

        string xpText = $"Lv{level} | {FormatNumber(currentXP)} XP | {FormatNumber(toNext)} to next";
        GUI.Label(new Rect(barX, barY, barWidth, barHeight), xpText, cachedXpStyle);
    }

    void DrawNotifications()
    {
        // Level up notification
        if (levelUpNotificationTime > 0)
        {
            float alpha = Mathf.Min(1f, levelUpNotificationTime);
            GUIStyle lvlUpStyle = new GUIStyle();
            lvlUpStyle.normal.textColor = new Color(1f, 0.9f, 0.2f, alpha);
            lvlUpStyle.fontSize = 28;
            lvlUpStyle.fontStyle = FontStyle.Bold;
            lvlUpStyle.alignment = TextAnchor.MiddleCenter;

            float y = Screen.height / 3f - (4f - levelUpNotificationTime) * 20f;
            GUI.Label(new Rect(0, y, Screen.width, 40), $"LEVEL UP! {levelUpFrom} → {levelUpTo}", lvlUpStyle);
        }

        // Loot notification
        if (lootNotificationTime > 0)
        {
            float alpha = Mathf.Min(1f, lootNotificationTime);
            GUIStyle lootStyle = new GUIStyle();
            lootStyle.normal.textColor = new Color(lootNotificationColor.r, lootNotificationColor.g, lootNotificationColor.b, alpha);
            lootStyle.fontSize = 16; // Reduced from 22 to 16
            lootStyle.fontStyle = FontStyle.Bold;
            lootStyle.alignment = TextAnchor.MiddleCenter;

            float y = Screen.height / 2.5f;

            // Draw black outline
            GUIStyle outlineStyle = new GUIStyle(lootStyle);
            outlineStyle.normal.textColor = new Color(0, 0, 0, alpha);

            // Draw outline in 8 directions (up, down, left, right, and diagonals)
            int outlineOffset = 2;
            GUI.Label(new Rect(0, y - outlineOffset, Screen.width, 35), lootNotificationText, outlineStyle); // up
            GUI.Label(new Rect(0, y + outlineOffset, Screen.width, 35), lootNotificationText, outlineStyle); // down
            GUI.Label(new Rect(outlineOffset, y, Screen.width, 35), lootNotificationText, outlineStyle); // right
            GUI.Label(new Rect(-outlineOffset, y, Screen.width, 35), lootNotificationText, outlineStyle); // left
            GUI.Label(new Rect(outlineOffset, y - outlineOffset, Screen.width, 35), lootNotificationText, outlineStyle); // top-right
            GUI.Label(new Rect(-outlineOffset, y - outlineOffset, Screen.width, 35), lootNotificationText, outlineStyle); // top-left
            GUI.Label(new Rect(outlineOffset, y + outlineOffset, Screen.width, 35), lootNotificationText, outlineStyle); // bottom-right
            GUI.Label(new Rect(-outlineOffset, y + outlineOffset, Screen.width, 35), lootNotificationText, outlineStyle); // bottom-left

            // Draw main text on top
            GUI.Label(new Rect(0, y, Screen.width, 35), lootNotificationText, lootStyle);
        }
    }

    void DrawInventoryPanel()
    {
        // Overlay
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), MakeTexture(2, 2, new Color(0, 0, 0, 0.6f)));

        // 30% smaller (520 -> 364, 380 -> 266)
        float panelWidth = 364;
        float panelHeight = 266;
        float panelX = (Screen.width - panelWidth) / 2;
        float panelY = (Screen.height - panelHeight) / 2;

        // Panel background - consistent style
        GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, panelHeight),
            MakeTexture(2, 2, new Color(0.1f, 0.1f, 0.12f, 0.95f)));

        // Close button (top-right)
        if (GUI.Button(new Rect(panelX + panelWidth - 22, panelY + 4, 18, 18), "X", closeButtonStyle))
        {
            inventoryOpen = false;
        }

        // Right-click outside panel to close
        if (Input.GetMouseButtonDown(1))
        {
            Vector2 mousePos = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            Rect panelRect = new Rect(panelX, panelY, panelWidth, panelHeight);
            if (!panelRect.Contains(mousePos))
            {
                inventoryOpen = false;
            }
        }

        // Tabs - smaller (Quests removed)
        string[] tabs = { "Equipment", "Buffs", "Wardrobe", "Melee" };
        for (int i = 0; i < tabs.Length; i++)
        {
            GUIStyle style = (i == currentTab) ? tabActiveStyle : tabStyle;
            if (GUI.Button(new Rect(panelX + 4 + i * 65, panelY + 6, 62, 18), tabs[i], style))
            {
                currentTab = i;
            }
        }

        // Content area - smaller
        Rect contentRect = new Rect(panelX + 6, panelY + 28, panelWidth - 12, panelHeight - 34);

        switch (currentTab)
        {
            case 0: DrawEquipmentTab(contentRect); break;
            case 1: DrawFishBuffsTab(contentRect); break;
            case 2: DrawWardrobeTab(contentRect); break;
            case 3: DrawMeleeWeaponsTab(contentRect); break;
        }
    }

    void DrawEquipmentTab(Rect rect)
    {
        // Left side - Show the single fishing rod
        GUI.Label(new Rect(rect.x, rect.y, 120, 14), "FISHING ROD", headerStyle);

        // Draw the basic rod slot (single rod - no upgrade system)
        Rect rodRect = new Rect(rect.x, rect.y + 16, 154, 26);
        GUI.DrawTexture(rodRect, MakeTexture(2, 2, new Color(0.2f, 0.2f, 0.22f, 0.95f)));

        // Draw rod icon from RodSprites
        Texture2D rodIcon = RodSprites.Instance != null ? RodSprites.Instance.GetRodTexture(0) : null;
        if (rodIcon != null)
        {
            GUI.DrawTexture(new Rect(rodRect.x + 2, rodRect.y + 2, 22, 22), rodIcon);
        }
        else
        {
            GUI.DrawTexture(new Rect(rodRect.x + 3, rodRect.y + 3, 20, 20), MakeTexture(2, 2, rodColors[0]));
        }

        GUIStyle nameStyle = new GUIStyle();
        nameStyle.normal.textColor = rodColors[0];
        nameStyle.fontSize = 9;
        nameStyle.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(rodRect.x + 26, rodRect.y + 2, 120, 12), rodNames[0], nameStyle);

        GUIStyle statStyle2 = new GUIStyle();
        statStyle2.fontSize = 8;
        statStyle2.normal.textColor = new Color(0.4f, 0.8f, 0.4f);
        GUI.Label(new Rect(rodRect.x + 26, rodRect.y + 14, 126, 10), "Your trusty fishing rod", statStyle2);

        // Right side - Stats & Special Items
        float rightX = rect.x + 164;

        GUI.Label(new Rect(rightX, rect.y, 120, 14), "PLAYER STATS", headerStyle);

        GUIStyle statStyle = new GUIStyle(labelStyle);
        statStyle.fontSize = 9; // Smaller

        int level = LevelingSystem.Instance != null ? LevelingSystem.Instance.GetEffectiveLevel() : 1;
        long xp = LevelingSystem.Instance != null ? LevelingSystem.Instance.GetCurrentXP() : 0;

        GUI.Label(new Rect(rightX, rect.y + 22, 250, 14), $"Level: {level}", statStyle);
        GUI.Label(new Rect(rightX, rect.y + 36, 250, 14), $"Total XP: {FormatNumber(xp)}", statStyle);

        // Special Items
        GUI.Label(new Rect(rightX, rect.y + 72, 120, 18), "SPECIAL ITEMS", headerStyle);

        float itemY = rect.y + 94;
        if (BottleEventSystem.Instance != null)
        {
            if (BottleEventSystem.Instance.hasGoldenFishingHat)
            {
                GUI.Label(new Rect(rightX, itemY, 250, 14), "★ Golden Fishing Hat", statStyle);
                itemY += 16;
            }
            if (BottleEventSystem.Instance.hasGroovyMarlinRing)
            {
                statStyle.normal.textColor = new Color(0.3f, 1f, 0.8f);
                GUI.Label(new Rect(rightX, itemY, 250, 14), "★ Groovy Marlin Ring (+10 Levels)", statStyle);
                itemY += 16;
            }
        }

        // Highscores
        GUI.Label(new Rect(rightX, rect.y + 180, 120, 18), "HIGHSCORES", headerStyle);
        DrawHighscores(new Rect(rightX, rect.y + 200, 250, 100));
    }

    // Fish Buffs scroll position
    private float buffScrollPosition = 0f;

    void DrawFishBuffsTab(Rect rect)
    {
        GUI.Label(new Rect(rect.x, rect.y, 160, 18), "FISH BUFFS", headerStyle);

        if (FishBuffSystem.Instance == null)
        {
            GUIStyle errorStyle = new GUIStyle();
            errorStyle.normal.textColor = new Color(0.7f, 0.5f, 0.4f);
            errorStyle.fontSize = 11;
            errorStyle.alignment = TextAnchor.MiddleCenter;
            errorStyle.wordWrap = true;
            GUI.Label(new Rect(rect.x, rect.y + 60, rect.width, 60),
                "Fish Buff System not available.\nTalk to Chef Gusteau to unlock buffs!", errorStyle);
            return;
        }

        // Active buffs section
        GUIStyle activeStyle = new GUIStyle();
        activeStyle.normal.textColor = new Color(0.3f, 1f, 0.5f);
        activeStyle.fontSize = 10;
        activeStyle.fontStyle = FontStyle.Bold;

        float activeY = rect.y + 20;
        if (FishBuffSystem.Instance.activeBuffs.Count > 0)
        {
            GUI.Label(new Rect(rect.x, activeY, 100, 14), "ACTIVE:", activeStyle);
            activeY += 14;

            foreach (var active in FishBuffSystem.Instance.activeBuffs)
            {
                int mins = Mathf.FloorToInt(active.remainingTime / 60f);
                int secs = Mathf.FloorToInt(active.remainingTime % 60f);
                GUI.Label(new Rect(rect.x + 4, activeY, rect.width - 8, 12),
                    $"{active.buffName} - {mins}:{secs:D2}", activeStyle);
                activeY += 13;
            }
            activeY += 5;
        }
        else
        {
            GUIStyle noActiveStyle = new GUIStyle();
            noActiveStyle.normal.textColor = new Color(0.5f, 0.5f, 0.5f);
            noActiveStyle.fontSize = 9;
            GUI.Label(new Rect(rect.x, activeY, rect.width, 14), "No active buffs", noActiveStyle);
            activeY += 18;
        }

        // Inventory section
        GUIStyle invHeader = new GUIStyle();
        invHeader.normal.textColor = new Color(1f, 0.9f, 0.6f);
        invHeader.fontSize = 10;
        invHeader.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(rect.x, activeY, 100, 14), "INVENTORY:", invHeader);
        activeY += 16;

        // Scrollable buff list
        float itemHeight = 38;
        float visibleHeight = rect.height - (activeY - rect.y) - 5;
        float totalHeight = FishBuffSystem.Instance.allBuffs.Count * (itemHeight + 3);
        float maxScroll = Mathf.Max(0, totalHeight - visibleHeight);

        Rect scrollArea = new Rect(rect.x, activeY, rect.width, visibleHeight);
        if (scrollArea.Contains(Event.current.mousePosition))
        {
            if (Event.current.type == EventType.ScrollWheel)
            {
                buffScrollPosition += Event.current.delta.y * 20f;
                buffScrollPosition = Mathf.Clamp(buffScrollPosition, 0, maxScroll);
                Event.current.Use();
            }
        }

        GUI.BeginGroup(scrollArea);

        float itemY = -buffScrollPosition;
        foreach (var buff in FishBuffSystem.Instance.allBuffs)
        {
            if (itemY + itemHeight > 0 && itemY < visibleHeight)
            {
                DrawBuffItem(new Rect(0, itemY, rect.width - 10, itemHeight), buff);
            }
            itemY += itemHeight + 3;
        }

        GUI.EndGroup();

        // Scroll indicator
        if (maxScroll > 0)
        {
            float scrollBarHeight = visibleHeight * (visibleHeight / totalHeight);
            float scrollBarY = (buffScrollPosition / maxScroll) * (visibleHeight - scrollBarHeight);
            GUI.DrawTexture(new Rect(rect.x + rect.width - 6, activeY + scrollBarY, 4, scrollBarHeight),
                MakeTexture(2, 2, new Color(0.5f, 0.4f, 0.3f, 0.7f)));
        }
    }

    void DrawBuffItem(Rect rect, FishBuff buff)
    {
        int count = FishBuffSystem.Instance.GetBuffCount(buff.type);
        bool hasAny = count > 0;
        bool isActive = FishBuffSystem.Instance.IsBuffActive(buff.type);

        // Background
        Color bgColor = isActive ? new Color(0.15f, 0.25f, 0.15f, 0.9f) :
                        hasAny ? new Color(0.12f, 0.1f, 0.08f, 0.9f) :
                        new Color(0.08f, 0.07f, 0.06f, 0.7f);
        GUI.DrawTexture(rect, MakeTexture(2, 2, bgColor));

        // Bowl sprite
        if (FishBuffSprites.Instance != null)
        {
            Texture2D bowlTex = FishBuffSprites.Instance.GetBuffSprite(buff.type);
            if (bowlTex != null)
            {
                GUI.DrawTexture(new Rect(rect.x + 4, rect.y + 3, 32, 32), bowlTex);
            }
        }
        else
        {
            // Fallback colored square
            GUI.DrawTexture(new Rect(rect.x + 4, rect.y + 3, 32, 32), MakeTexture(2, 2, buff.bowlColor));
        }

        // Buff name
        GUIStyle nameStyle = new GUIStyle();
        nameStyle.normal.textColor = hasAny ? new Color(1f, 0.9f, 0.6f) : new Color(0.5f, 0.5f, 0.5f);
        nameStyle.fontSize = 10;
        nameStyle.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(rect.x + 40, rect.y + 2, 160, 14), buff.buffName, nameStyle);

        // Description
        GUIStyle descStyle = new GUIStyle();
        descStyle.normal.textColor = new Color(0.6f, 0.6f, 0.5f);
        descStyle.fontSize = 8;
        GUI.Label(new Rect(rect.x + 40, rect.y + 15, 180, 12), buff.description, descStyle);

        // Count
        GUIStyle countStyle = new GUIStyle();
        countStyle.normal.textColor = hasAny ? new Color(0.9f, 0.9f, 0.9f) : new Color(0.4f, 0.4f, 0.4f);
        countStyle.fontSize = 10;
        countStyle.fontStyle = FontStyle.Bold;
        countStyle.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(rect.x + rect.width - 70, rect.y + 2, 30, 14), $"x{count}", countStyle);

        // Use button
        if (hasAny && !isActive)
        {
            if (GUI.Button(new Rect(rect.x + rect.width - 38, rect.y + 8, 34, 22), "USE", buttonStyle))
            {
                FishBuffSystem.Instance.ActivateBuff(buff.type);
            }
        }
        else if (isActive)
        {
            GUIStyle activeLabel = new GUIStyle();
            activeLabel.normal.textColor = new Color(0.3f, 1f, 0.5f);
            activeLabel.fontSize = 8;
            activeLabel.fontStyle = FontStyle.Bold;
            activeLabel.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(rect.x + rect.width - 45, rect.y + 10, 42, 18), "ACTIVE", activeLabel);
        }
        else
        {
            // Locked/empty indicator
            GUIStyle lockedStyle = new GUIStyle();
            lockedStyle.normal.textColor = new Color(0.4f, 0.35f, 0.3f);
            lockedStyle.fontSize = 7;
            lockedStyle.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(rect.x + 40, rect.y + 26, 180, 10), $"Catch {buff.requiredFishName}", lockedStyle);
        }
    }

    void BuyItem(ShopItem item)
    {
        if (GameManager.Instance == null) return;

        int coins = GameManager.Instance.GetCoins();
        if (coins < item.price) return;

        GameManager.Instance.AddCoins(-item.price);

        Debug.Log($"Purchased: {item.name}");
    }

    void DrawHighscores(Rect rect)
    {
        GUI.DrawTexture(rect, MakeTexture(2, 2, new Color(0.1f, 0.08f, 0.06f, 0.9f)));

        GUIStyle scoreStyle = new GUIStyle();
        scoreStyle.fontSize = 11;

        for (int i = 0; i < highscores.Count && i < 5; i++)
        {
            Color rankColor = i == 0 ? new Color(1f, 0.85f, 0.2f) :
                              i == 1 ? new Color(0.8f, 0.8f, 0.85f) :
                              i == 2 ? new Color(0.8f, 0.5f, 0.2f) :
                              new Color(0.7f, 0.7f, 0.7f);

            scoreStyle.normal.textColor = rankColor;
            GUI.Label(new Rect(rect.x + 8, rect.y + 5 + i * 22, 20, 20), $"{i + 1}.", scoreStyle);

            scoreStyle.normal.textColor = new Color(0.85f, 0.85f, 0.8f);
            GUI.Label(new Rect(rect.x + 30, rect.y + 5 + i * 22, 120, 20), highscores[i].playerName, scoreStyle);

            scoreStyle.normal.textColor = new Color(1f, 0.9f, 0.5f);
            GUI.Label(new Rect(rect.x + 160, rect.y + 5 + i * 22, 80, 20), highscores[i].score.ToString("N0"), scoreStyle);
        }
    }

    string FormatNumber(long num)
    {
        if (num >= 1000000) return $"{num / 1000000f:F1}M";
        if (num >= 1000) return $"{num / 1000f:F1}K";
        return num.ToString();
    }

    public int GetSelectedRodIndex() { return 0; } // Always Basic Rod
    public float GetLuckBonus() { return 0f; }     // No rod bonuses (upgrade system removed)
    public float GetSpeedBonus() { return 0f; }    // No rod bonuses (upgrade system removed)

    // Rod cosmetic data getters for FishingRodAnimator
    public Color GetRodColor(int index) { return index >= 0 && index < rodColors.Length ? rodColors[index] : rodColors[0]; }
    public float GetRodMetallic(int index) { return index >= 0 && index < rodMetallic.Length ? rodMetallic[index] : 0.1f; }
    public float GetRodGlossiness(int index) { return index >= 0 && index < rodGlossiness.Length ? rodGlossiness[index] : 0.3f; }
    public bool GetRodHasGlow(int index) { return index >= 0 && index < rodHasGlow.Length && rodHasGlow[index]; }
    public bool GetRodHasSmoke(int index) { return index >= 0 && index < rodHasSmoke.Length && rodHasSmoke[index]; }
    public string GetRodName(int index) { return index >= 0 && index < rodNames.Length ? rodNames[index] : "Unknown"; }

    // =============== WARDROBE TAB ===============

    void DrawWardrobeTab(Rect rect)
    {
        GUI.Label(new Rect(rect.x, rect.y, 200, 20), "YOUR WARDROBE", headerStyle);

        GUIStyle statStyle = new GUIStyle(labelStyle);
        statStyle.fontSize = 11;

        if (ownedClothing.Count == 0)
        {
            statStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
            GUI.Label(new Rect(rect.x, rect.y + 30, rect.width, 40),
                "You don't own any clothing yet!\nVisit the Old Lady's shop to buy some.", statStyle);
            return;
        }

        // Scrollable content area
        float itemHeight = 55f;
        float contentHeight = ownedClothing.Count * itemHeight;
        float visibleHeight = rect.height - 30;

        // Mouse wheel scrolling
        if (rect.Contains(Event.current.mousePosition))
        {
            if (Event.current.type == EventType.ScrollWheel)
            {
                wardrobeScrollPos += Event.current.delta.y * 20f;
                wardrobeScrollPos = Mathf.Clamp(wardrobeScrollPos, 0, Mathf.Max(0, contentHeight - visibleHeight));
                Event.current.Use();
            }
        }

        // Content area background
        GUI.DrawTexture(new Rect(rect.x, rect.y + 25, rect.width, visibleHeight),
            MakeTexture(2, 2, new Color(0.06f, 0.06f, 0.08f, 0.9f)));

        // Begin scroll area
        GUI.BeginGroup(new Rect(rect.x, rect.y + 25, rect.width, visibleHeight));

        for (int i = 0; i < ownedClothing.Count; i++)
        {
            float itemY = i * itemHeight - wardrobeScrollPos;

            // Skip items outside visible area
            if (itemY + itemHeight < 0 || itemY > visibleHeight) continue;

            WardrobeItem item = ownedClothing[i];
            DrawWardrobeItem(new Rect(5, itemY + 5, rect.width - 30, itemHeight - 10), item);
        }

        GUI.EndGroup();

        // Scrollbar
        if (contentHeight > visibleHeight)
        {
            float scrollBarHeight = visibleHeight * (visibleHeight / contentHeight);
            float scrollBarY = (wardrobeScrollPos / (contentHeight - visibleHeight)) * (visibleHeight - scrollBarHeight);

            GUI.DrawTexture(new Rect(rect.x + rect.width - 12, rect.y + 25, 10, visibleHeight),
                MakeTexture(2, 2, new Color(0.15f, 0.15f, 0.15f, 0.8f)));
            GUI.DrawTexture(new Rect(rect.x + rect.width - 11, rect.y + 25 + scrollBarY, 8, scrollBarHeight),
                MakeTexture(2, 2, new Color(0.4f, 0.35f, 0.2f, 0.9f)));
        }
    }

    void DrawWardrobeItem(Rect rect, WardrobeItem item)
    {
        // Item background
        Color bgColor = item.isEquipped ? new Color(0.2f, 0.25f, 0.15f, 0.95f) : new Color(0.12f, 0.12f, 0.14f, 0.95f);
        GUI.DrawTexture(rect, MakeTexture(2, 2, bgColor));

        // Item icon/image
        Texture2D iconTex = GetClothingIcon(item.itemName, item.slot, item.color);
        GUI.DrawTexture(new Rect(rect.x + 5, rect.y + 5, 35, 35), iconTex);

        // Item name
        GUIStyle nameStyle = new GUIStyle();
        nameStyle.fontSize = 12;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.normal.textColor = GetSlotColor(item.slot);
        GUI.Label(new Rect(rect.x + 48, rect.y + 5, 200, 18), item.itemName, nameStyle);

        // Slot type
        GUIStyle slotStyle = new GUIStyle();
        slotStyle.fontSize = 9;
        slotStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
        GUI.Label(new Rect(rect.x + 48, rect.y + 22, 100, 14), item.slot, slotStyle);

        // Equipped indicator or Equip button
        if (item.isEquipped)
        {
            GUIStyle equippedStyle = new GUIStyle();
            equippedStyle.fontSize = 10;
            equippedStyle.fontStyle = FontStyle.Bold;
            equippedStyle.normal.textColor = new Color(0.4f, 0.9f, 0.4f);
            equippedStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(rect.x + rect.width - 70, rect.y + 10, 60, 25), "EQUIPPED", equippedStyle);
        }
        else
        {
            if (GUI.Button(new Rect(rect.x + rect.width - 70, rect.y + 8, 60, 28), "Equip", buttonStyle))
            {
                EquipWardrobeItem(item);
            }
        }
    }

    Texture2D GetClothingIcon(string itemName, string slot, Color itemColor)
    {
        string key = $"wardrobe_{itemName}";

        if (!textureCache.ContainsKey(key))
        {
            // Create a simple icon texture for the item
            Texture2D icon = new Texture2D(35, 35);
            Color[] pixels = new Color[35 * 35];

            // Background
            Color bg = new Color(0.15f, 0.15f, 0.18f);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            // Draw simple shape based on slot
            Color mainColor = itemColor;

            if (slot == "Head")
            {
                // Hat shape - dome on top
                for (int y = 0; y < 35; y++)
                {
                    for (int x = 0; x < 35; x++)
                    {
                        float dx = x - 17.5f;
                        float dy = y - 20f;
                        if (dy > 0 && dy < 12 && Mathf.Abs(dx) < 15) pixels[y * 35 + x] = mainColor; // Brim
                        if (dy >= 12 && dx * dx + (dy - 12) * (dy - 12) < 100) pixels[y * 35 + x] = mainColor; // Crown
                    }
                }
            }
            else if (slot == "Top")
            {
                // Shirt shape - T shape
                for (int y = 5; y < 30; y++)
                {
                    for (int x = 8; x < 27; x++)
                    {
                        if (y < 12 || (x > 12 && x < 23)) pixels[y * 35 + x] = mainColor;
                    }
                }
            }
            else if (slot == "Legs")
            {
                // Pants shape - two legs
                for (int y = 5; y < 30; y++)
                {
                    for (int x = 8; x < 27; x++)
                    {
                        if (y < 12) pixels[y * 35 + x] = mainColor;
                        else if (x < 16 || x > 19) pixels[y * 35 + x] = mainColor;
                    }
                }
            }
            else if (slot == "Accessory")
            {
                // Accessory - star/circle
                for (int y = 0; y < 35; y++)
                {
                    for (int x = 0; x < 35; x++)
                    {
                        float dx = x - 17.5f;
                        float dy = y - 17.5f;
                        if (dx * dx + dy * dy < 144) pixels[y * 35 + x] = mainColor;
                    }
                }
            }

            // Border
            for (int i = 0; i < 35; i++)
            {
                pixels[i] = Color.gray;
                pixels[34 * 35 + i] = Color.gray;
                pixels[i * 35] = Color.gray;
                pixels[i * 35 + 34] = Color.gray;
            }

            icon.SetPixels(pixels);
            icon.Apply();
            textureCache[key] = icon;
        }

        return textureCache[key];
    }

    Color GetSlotColor(string slot)
    {
        switch (slot)
        {
            case "Head": return new Color(0.9f, 0.7f, 0.3f);
            case "Top": return new Color(0.5f, 0.8f, 1f);
            case "Legs": return new Color(0.6f, 0.9f, 0.6f);
            case "Accessory": return new Color(1f, 0.6f, 0.9f);
            default: return Color.white;
        }
    }

    void EquipWardrobeItem(WardrobeItem itemToEquip)
    {
        // Unequip any item in the same slot
        foreach (WardrobeItem item in ownedClothing)
        {
            if (item.slot == itemToEquip.slot)
            {
                item.isEquipped = false;
            }
        }

        // Equip this item
        itemToEquip.isEquipped = true;

        // Update player visuals
        if (PlayerClothingVisuals.Instance != null)
        {
            PlayerClothingVisuals.Instance.EquipClothing(itemToEquip.slot, itemToEquip.itemName, itemToEquip.color);
        }

        // Update character panel
        if (CharacterPanel.Instance != null)
        {
            int slotIndex = GetSlotIndex(itemToEquip.slot);
            if (slotIndex >= 0)
            {
                CharacterPanel.Instance.SetEquipment(slotIndex, itemToEquip.itemName);
            }
        }

        Debug.Log($"Equipped {itemToEquip.itemName} from wardrobe");
    }

    int GetSlotIndex(string slot)
    {
        switch (slot)
        {
            case "Head": return 0;
            case "Top": return 1;
            case "Legs": return 2;
            case "Accessory": return 3;
            default: return -1;
        }
    }

    // Called by ClothingShopNPC when an item is purchased
    public void AddToWardrobe(string itemName, string slot, Color color)
    {
        // Check if already owned
        foreach (WardrobeItem item in ownedClothing)
        {
            if (item.itemName == itemName && item.slot == slot)
            {
                return; // Already owned
            }
        }

        WardrobeItem newItem = new WardrobeItem(itemName, slot, color);
        ownedClothing.Add(newItem);
        Debug.Log($"Added {itemName} to wardrobe");
    }

    public bool IsInWardrobe(string itemName)
    {
        foreach (WardrobeItem item in ownedClothing)
        {
            if (item.itemName == itemName) return true;
        }
        return false;
    }

    // =============== MELEE WEAPONS TAB ===============

    private float meleeScrollPos = 0f;

    void DrawMeleeWeaponsTab(Rect rect)
    {
        GUI.Label(new Rect(rect.x, rect.y, 200, 20), "MELEE WEAPONS", headerStyle);

        if (WeaponSystem.Instance == null)
        {
            GUIStyle errorStyle = new GUIStyle(labelStyle);
            errorStyle.normal.textColor = new Color(0.8f, 0.3f, 0.3f);
            GUI.Label(new Rect(rect.x, rect.y + 30, rect.width, 40),
                "Weapon system not available.\nVisit a weapon shop to buy melee weapons!", errorStyle);
            return;
        }

        // Controls help
        GUIStyle helpStyle = new GUIStyle();
        helpStyle.normal.textColor = new Color(0.7f, 0.8f, 0.6f);
        helpStyle.fontSize = 9;
        GUI.Label(new Rect(rect.x, rect.y + 18, rect.width, 14), "Press Q to swap Rod/Weapon, 1-4 for weapon slots", helpStyle);

        // Get owned weapons
        List<WeaponData> ownedWeapons = WeaponSystem.Instance.GetOwnedWeapons();

        if (ownedWeapons == null || ownedWeapons.Count == 0)
        {
            GUIStyle emptyStyle = new GUIStyle(labelStyle);
            emptyStyle.alignment = TextAnchor.MiddleCenter;
            emptyStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
            GUI.Label(new Rect(rect.x, rect.y + 60, rect.width, 40),
                "No weapons owned yet.\nVisit a weapon shop in Ice/Jungle realm!", emptyStyle);
            return;
        }

        // Scrollable area
        float itemHeight = 55f;
        float contentHeight = ownedWeapons.Count * itemHeight;
        float visibleHeight = rect.height - 40;

        // Mouse wheel scrolling
        Rect scrollArea = new Rect(rect.x, rect.y + 35, rect.width, visibleHeight);
        if (scrollArea.Contains(Event.current.mousePosition))
        {
            if (Event.current.type == EventType.ScrollWheel)
            {
                meleeScrollPos += Event.current.delta.y * 20f;
                meleeScrollPos = Mathf.Clamp(meleeScrollPos, 0, Mathf.Max(0, contentHeight - visibleHeight));
                Event.current.Use();
            }
        }

        // Content area background
        GUI.DrawTexture(new Rect(rect.x, rect.y + 35, rect.width, visibleHeight),
            MakeTexture(2, 2, new Color(0.06f, 0.06f, 0.08f, 0.9f)));

        // Begin scroll area
        GUI.BeginGroup(scrollArea);

        for (int i = 0; i < ownedWeapons.Count; i++)
        {
            float itemY = i * itemHeight - meleeScrollPos;

            // Skip items outside visible area
            if (itemY + itemHeight < 0 || itemY > visibleHeight) continue;

            DrawMeleeWeaponItem(new Rect(5, itemY + 5, rect.width - 30, itemHeight - 10), ownedWeapons[i], i);
        }

        GUI.EndGroup();

        // Scrollbar
        if (contentHeight > visibleHeight)
        {
            float scrollBarHeight = visibleHeight * (visibleHeight / contentHeight);
            float scrollBarY = (meleeScrollPos / (contentHeight - visibleHeight)) * (visibleHeight - scrollBarHeight);

            GUI.DrawTexture(new Rect(rect.x + rect.width - 12, rect.y + 35, 10, visibleHeight),
                MakeTexture(2, 2, new Color(0.15f, 0.15f, 0.15f, 0.8f)));
            GUI.DrawTexture(new Rect(rect.x + rect.width - 11, rect.y + 35 + scrollBarY, 8, scrollBarHeight),
                MakeTexture(2, 2, new Color(0.4f, 0.35f, 0.2f, 0.9f)));
        }
    }

    void DrawMeleeWeaponItem(Rect rect, WeaponData weapon, int index)
    {
        bool isEquipped = WeaponSystem.Instance.IsWeaponEquipped(weapon);

        // Item background
        Color bgColor = isEquipped ? new Color(0.2f, 0.3f, 0.25f, 0.95f) :
                        new Color(0.12f, 0.12f, 0.14f, 0.95f);
        GUI.DrawTexture(rect, MakeTexture(2, 2, bgColor));

        // Slot number
        GUIStyle slotStyle = new GUIStyle();
        slotStyle.fontSize = 16;
        slotStyle.fontStyle = FontStyle.Bold;
        slotStyle.normal.textColor = new Color(0.5f, 0.6f, 0.7f);
        slotStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(rect.x + 5, rect.y + 5, 25, 35), (index + 1).ToString(), slotStyle);

        // Weapon name
        GUIStyle nameStyle = new GUIStyle();
        nameStyle.fontSize = 12;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.normal.textColor = isEquipped ? new Color(0.5f, 1f, 0.6f) : Color.white;
        GUI.Label(new Rect(rect.x + 35, rect.y + 5, 150, 18), weapon.name, nameStyle);

        // Stats
        GUIStyle statsStyle = new GUIStyle();
        statsStyle.fontSize = 9;
        statsStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        GUI.Label(new Rect(rect.x + 35, rect.y + 22, 200, 14),
            $"DMG: {weapon.damage}  SPD: {weapon.attackSpeed:F1}s  RNG: {weapon.range:F1}", statsStyle);

        // Equip button
        if (isEquipped)
        {
            GUIStyle equippedStyle = new GUIStyle();
            equippedStyle.fontSize = 10;
            equippedStyle.fontStyle = FontStyle.Bold;
            equippedStyle.normal.textColor = new Color(0.4f, 0.9f, 0.4f);
            equippedStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(rect.x + rect.width - 65, rect.y + 10, 60, 25), "ACTIVE", equippedStyle);
        }
        else
        {
            if (GUI.Button(new Rect(rect.x + rect.width - 65, rect.y + 8, 60, 28), "EQUIP", buttonStyle))
            {
                WeaponSystem.Instance.EquipWeapon(weapon);
            }
        }
    }

    // =============== ROD/WEAPON DROPDOWN ===============

    Rect GetRodDropdownRect()
    {
        // Position dropdown above the rod slot
        float panelWidth = 280;
        float panelHeight = 320;
        float panelX = rodSlotRect.x;
        float panelY = rodSlotRect.y - panelHeight - 10;

        return new Rect(panelX, panelY, panelWidth, panelHeight);
    }

    void DrawRodDropdownPanel()
    {
        Rect panelRect = GetRodDropdownRect();

        // Panel background
        GUI.DrawTexture(panelRect, MakeTexture(2, 2, new Color(0.1f, 0.1f, 0.12f, 0.95f)));

        // Border
        GUI.color = new Color(0.6f, 0.7f, 0.8f, 0.9f);
        GUI.DrawTexture(new Rect(panelRect.x, panelRect.y, panelRect.width, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(panelRect.x, panelRect.y + panelRect.height - 2, panelRect.width, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(panelRect.x, panelRect.y, 2, panelRect.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(panelRect.x + panelRect.width - 2, panelRect.y, 2, panelRect.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Header
        GUI.Label(new Rect(panelRect.x, panelRect.y, panelRect.width, 24), "EQUIPMENT SELECTION", headerStyle);

        // Close button
        if (GUI.Button(new Rect(panelRect.x + panelRect.width - 22, panelRect.y + 4, 18, 18), "X", closeButtonStyle))
        {
            rodDropdownOpen = false;
        }

        // Tab buttons
        float tabY = panelRect.y + 28;
        float tabWidth = (panelRect.width - 16) / 2f;
        float tabHeight = 28;

        // RODS tab
        GUIStyle rodsTabStyle = new GUIStyle(buttonStyle);
        rodsTabStyle.fontSize = 10;
        rodsTabStyle.fontStyle = FontStyle.Bold;
        Color rodsTabColor = equipmentTab == 0 ? new Color(0.2f, 0.4f, 0.5f, 0.95f) : new Color(0.12f, 0.12f, 0.14f, 0.9f);
        GUI.DrawTexture(new Rect(panelRect.x + 6, tabY, tabWidth, tabHeight), MakeTexture(2, 2, rodsTabColor));
        if (equipmentTab == 0)
        {
            GUI.color = new Color(0.4f, 0.8f, 1f);
            GUI.DrawTexture(new Rect(panelRect.x + 6, tabY + tabHeight - 2, tabWidth, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (GUI.Button(new Rect(panelRect.x + 6, tabY, tabWidth, tabHeight), "RODS", rodsTabStyle))
        {
            equipmentTab = 0;
            equipmentScrollPos = 0;
        }

        // WEAPONS tab
        GUIStyle weaponsTabStyle = new GUIStyle(buttonStyle);
        weaponsTabStyle.fontSize = 10;
        weaponsTabStyle.fontStyle = FontStyle.Bold;
        Color weaponsTabColor = equipmentTab == 1 ? new Color(0.2f, 0.4f, 0.5f, 0.95f) : new Color(0.12f, 0.12f, 0.14f, 0.9f);
        GUI.DrawTexture(new Rect(panelRect.x + 10 + tabWidth, tabY, tabWidth, tabHeight), MakeTexture(2, 2, weaponsTabColor));
        if (equipmentTab == 1)
        {
            GUI.color = new Color(0.4f, 0.8f, 1f);
            GUI.DrawTexture(new Rect(panelRect.x + 10 + tabWidth, tabY + tabHeight - 2, tabWidth, 2), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (GUI.Button(new Rect(panelRect.x + 10 + tabWidth, tabY, tabWidth, tabHeight), "WEAPONS", weaponsTabStyle))
        {
            equipmentTab = 1;
            equipmentScrollPos = 0;
        }

        // Scrollable content area (starts below tabs)
        Rect contentRect = new Rect(panelRect.x + 6, tabY + tabHeight + 4, panelRect.width - 12, panelRect.height - 66);

        // Calculate total content height based on selected tab
        int rodCount = rodNames.Length;
        int weaponCount = WeaponSystem.Instance != null ? WeaponSystem.Instance.GetOwnedWeapons().Count : 0;
        float itemHeight = 38;
        float totalHeight = equipmentTab == 0 ? rodCount * itemHeight : weaponCount * itemHeight;
        float visibleHeight = contentRect.height;

        // Mouse wheel scrolling
        if (contentRect.Contains(Event.current.mousePosition))
        {
            if (Event.current.type == EventType.ScrollWheel)
            {
                equipmentScrollPos += Event.current.delta.y * 20f;
                equipmentScrollPos = Mathf.Clamp(equipmentScrollPos, 0, Mathf.Max(0, totalHeight - visibleHeight));
                Event.current.Use();
            }
        }

        // Begin scroll area
        GUI.BeginGroup(contentRect);

        float currentY = -equipmentScrollPos;

        // Draw content based on selected tab
        if (equipmentTab == 0)
        {
            // RODS TAB
            for (int i = 0; i < rodNames.Length; i++)
            {
                if (currentY + itemHeight > 0 && currentY < visibleHeight)
                {
                    DrawDropdownRodItem(new Rect(4, currentY, contentRect.width - 8, itemHeight - 4), i);
                }
                currentY += itemHeight;
            }
        }
        else
        {
            // WEAPONS TAB
            if (WeaponSystem.Instance != null)
            {
                List<WeaponData> ownedWeapons = WeaponSystem.Instance.GetOwnedWeapons();

                if (ownedWeapons != null && ownedWeapons.Count > 0)
                {
                    for (int i = 0; i < ownedWeapons.Count; i++)
                    {
                        if (currentY + itemHeight > 0 && currentY < visibleHeight)
                        {
                            DrawDropdownWeaponItem(new Rect(4, currentY, contentRect.width - 8, itemHeight - 4), ownedWeapons[i]);
                        }
                        currentY += itemHeight;
                    }
                }
                else
                {
                    // No weapons owned message
                    GUIStyle noWeaponsStyle = new GUIStyle();
                    noWeaponsStyle.fontSize = 10;
                    noWeaponsStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
                    noWeaponsStyle.alignment = TextAnchor.MiddleCenter;
                    GUI.Label(new Rect(4, 20, contentRect.width - 8, 40), "No weapons owned.\nVisit the Weapons Shop!", noWeaponsStyle);
                }
            }
        }

        GUI.EndGroup();

        // Scrollbar
        if (totalHeight > visibleHeight)
        {
            float scrollBarHeight = visibleHeight * (visibleHeight / totalHeight);
            float scrollBarY = (equipmentScrollPos / (totalHeight - visibleHeight)) * (visibleHeight - scrollBarHeight);

            GUI.DrawTexture(new Rect(contentRect.x + contentRect.width - 8, contentRect.y, 6, visibleHeight),
                MakeTexture(2, 2, new Color(0.15f, 0.15f, 0.15f, 0.8f)));
            GUI.DrawTexture(new Rect(contentRect.x + contentRect.width - 7, contentRect.y + scrollBarY, 4, scrollBarHeight),
                MakeTexture(2, 2, new Color(0.5f, 0.6f, 0.7f, 0.9f)));
        }
    }

    void DrawDropdownRodItem(Rect rect, int rodIndex)
    {
        // Single rod - always selected (no upgrade system)
        bool isSelected = !IsInWeaponMode();

        Color bgColor = isSelected ? new Color(0.2f, 0.3f, 0.25f, 0.95f) :
                        new Color(0.12f, 0.12f, 0.14f, 0.9f);

        GUI.DrawTexture(rect, MakeTexture(2, 2, bgColor));

        // Rod icon
        Texture2D rodIcon = RodSprites.Instance != null ? RodSprites.Instance.GetRodTexture(0) : null;
        if (rodIcon != null)
        {
            GUI.DrawTexture(new Rect(rect.x + 4, rect.y + 4, 26, 26), rodIcon);
        }
        else
        {
            GUI.DrawTexture(new Rect(rect.x + 4, rect.y + 4, 26, 26), MakeTexture(2, 2, rodColors[0]));
        }

        // Rod name
        GUIStyle nameStyle = new GUIStyle();
        nameStyle.normal.textColor = rodColors[0];
        nameStyle.fontSize = 10;
        nameStyle.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(rect.x + 36, rect.y + 4, 140, 14), rodNames[0], nameStyle);

        // Description
        GUIStyle statStyle = new GUIStyle();
        statStyle.fontSize = 8;
        statStyle.normal.textColor = new Color(0.5f, 0.8f, 0.5f);
        GUI.Label(new Rect(rect.x + 36, rect.y + 18, 140, 12), "Your trusty fishing rod", statStyle);

        // Equipped indicator or equip button
        if (isSelected)
        {
            GUIStyle equippedStyle = new GUIStyle();
            equippedStyle.fontSize = 9;
            equippedStyle.fontStyle = FontStyle.Bold;
            equippedStyle.normal.textColor = new Color(0.4f, 0.9f, 0.4f);
            equippedStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(rect.x + rect.width - 60, rect.y + 6, 56, 22), "ACTIVE", equippedStyle);
        }
        else
        {
            // Not selected means we're in weapon mode - show equip button to switch back to rod
            if (GUI.Button(new Rect(rect.x + rect.width - 58, rect.y + 6, 54, 22), "EQUIP", buttonStyle))
            {
                // Switch out of weapon mode
                if (WeaponSystem.Instance != null && WeaponSystem.Instance.IsInWeaponMode())
                {
                    // Get player reference and re-enable fishing rod
                    if (GameCache.IsPlayerValid())
                    {
                        GameObject player = GameCache.Player.gameObject;
                        FishingRodAnimator rodAnim = player.GetComponent<FishingRodAnimator>();
                        if (rodAnim != null)
                        {
                            rodAnim.enabled = true;
                        }
                    }
                }
                rodDropdownOpen = false;
                ShowLootNotification($"Equipped: {rodNames[0]}", rodColors[0]);
            }
        }
    }

    void DrawDropdownWeaponItem(Rect rect, WeaponData weapon)
    {
        bool isEquipped = WeaponSystem.Instance != null && WeaponSystem.Instance.IsWeaponEquipped(weapon);

        Color bgColor = isEquipped ? new Color(0.2f, 0.3f, 0.25f, 0.95f) :
                        new Color(0.12f, 0.12f, 0.14f, 0.9f);

        GUI.DrawTexture(rect, MakeTexture(2, 2, bgColor));

        // Weapon icon (fallback colored square since WeaponShopNPC was removed)
        GUI.DrawTexture(new Rect(rect.x + 4, rect.y + 4, 26, 26),
            MakeTexture(2, 2, new Color(0.6f, 0.4f, 0.3f)));

        // Weapon name
        GUIStyle nameStyle = new GUIStyle();
        nameStyle.fontSize = 10;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.normal.textColor = isEquipped ? new Color(0.5f, 1f, 0.6f) : Color.white;
        GUI.Label(new Rect(rect.x + 36, rect.y + 4, 140, 14), weapon.name, nameStyle);

        // Stats
        GUIStyle statStyle = new GUIStyle();
        statStyle.fontSize = 8;
        statStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
        GUI.Label(new Rect(rect.x + 36, rect.y + 18, 140, 12),
            $"DMG: {weapon.damage} | SPD: {weapon.attackSpeed:F1}s | RNG: {weapon.range:F1}", statStyle);

        // Equipped indicator or button
        if (isEquipped)
        {
            GUIStyle equippedStyle = new GUIStyle();
            equippedStyle.fontSize = 9;
            equippedStyle.fontStyle = FontStyle.Bold;
            equippedStyle.normal.textColor = new Color(0.4f, 0.9f, 0.4f);
            equippedStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(rect.x + rect.width - 60, rect.y + 6, 56, 22), "✓ ACTIVE", equippedStyle);
        }
        else
        {
            if (GUI.Button(new Rect(rect.x + rect.width - 58, rect.y + 6, 54, 22), "EQUIP", buttonStyle))
            {
                if (WeaponSystem.Instance != null)
                {
                    WeaponSystem.Instance.EquipWeapon(weapon);
                }
                rodDropdownOpen = false;
                ShowLootNotification($"Equipped: {weapon.name}", new Color(0.8f, 0.6f, 0.5f));
            }
        }
    }

    bool IsInWeaponMode()
    {
        return WeaponSystem.Instance != null && WeaponSystem.Instance.IsInWeaponMode();
    }
}

[System.Serializable]
public class HighscoreEntry
{
    public string playerName;
    public int score;
    public HighscoreEntry(string name, int s) { playerName = name; score = s; }
}

[System.Serializable]
public class ShopItem
{
    public string name;
    public string description;
    public int price;
    public ShopItemType itemType;

    public ShopItem(string n, string d, int p, ShopItemType t)
    {
        name = n; description = d; price = p; itemType = t;
    }
}

public enum ShopItemType { Consumable, Rod, Cosmetic }

[System.Serializable]
public class WardrobeItem
{
    public string itemName;
    public string slot;       // Head, Top, Legs, Accessory
    public Color color;
    public bool isEquipped;

    public WardrobeItem(string name, string s, Color c)
    {
        itemName = name;
        slot = s;
        color = c;
        isEquipped = false;
    }
}
