using UnityEngine;
using System.Collections;

/// <summary>
/// Wetsuit Pete NPC - Fish selling and future gold deposits
/// Quest functionality has been removed - NPC structure kept for repurposing
/// </summary>
public class WetsuitPeteQuests : MonoBehaviour
{
    public static WetsuitPeteQuests Instance { get; private set; }

    // UI State
    private bool playerNearby = false;
    private bool dialogOpen = false;
    private float interactionDistance = 5f;
    private float dialogTimer = 0f;
    private float dialogDuration = 10f;

    // Textures
    private Texture2D bubbleTexture;
    private Texture2D borderTexture;
    private bool stylesInitialized = false;

    // Audio
    private AudioSource audioSource;
    private float hummTimer = 0f;
    private float nextHummTime = 3f;
    private bool isHumming = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        SetupAudio();
        Invoke("InitializeStyles", 0.5f);
    }

    void SetupAudio()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 1f;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 12f;
        audioSource.volume = 0.4f;
        audioSource.playOnAwake = false;
    }

    void InitializeStyles()
    {
        bubbleTexture = new Texture2D(1, 1);
        bubbleTexture.SetPixel(0, 0, new Color(0.95f, 0.98f, 1f, 0.98f)); // Slight blue tint
        bubbleTexture.Apply();

        borderTexture = new Texture2D(1, 1);
        borderTexture.SetPixel(0, 0, new Color(0.1f, 0.2f, 0.3f, 1f)); // Dark blue border
        borderTexture.Apply();

        stylesInitialized = true;
    }

    void Update()
    {
        if (!MainMenu.GameStarted) return;

        if (GameCache.IsPlayerValid())
        {
            float distance = Vector3.Distance(transform.position, GameCache.Player.position);
            bool wasNearby = playerNearby;
            playerNearby = distance < interactionDistance;

            // Auto-close dialog when player wanders too far
            if (dialogOpen && distance > interactionDistance * 1.5f)
            {
                dialogOpen = false;
                Debug.Log("Dialog closed - player walked away");
            }

            // Face the player when nearby
            if (playerNearby)
            {
                Vector3 dirToPlayer = GameCache.Player.position - transform.position;
                dirToPlayer.y = 0;
                if (dirToPlayer.magnitude > 0.1f)
                {
                    transform.rotation = Quaternion.Lerp(
                        transform.rotation,
                        Quaternion.LookRotation(dirToPlayer),
                        Time.deltaTime * 3f
                    );
                }
            }

            // Open dialog when E is pressed
            if (playerNearby && !dialogOpen && Input.GetKeyDown(KeyCode.E))
            {
                dialogOpen = true;
                dialogTimer = dialogDuration;
                PlayHumm();
                // Enable fish selling
                if (FishInventoryPanel.Instance != null)
                {
                    FishInventoryPanel.Instance.EnableSellMode("Wetsuit Pete");
                }
            }
        }

        // Handle dialog timer and close inputs
        if (dialogOpen)
        {
            dialogTimer -= Time.deltaTime;
            if (dialogTimer <= 0 || Input.GetKeyDown(KeyCode.Escape))
            {
                dialogOpen = false;
                // Disable fish selling
                if (FishInventoryPanel.Instance != null)
                {
                    FishInventoryPanel.Instance.DisableSellMode();
                }
            }
        }

        // Idle humming
        if (playerNearby && !dialogOpen)
        {
            hummTimer += Time.deltaTime;
            if (hummTimer >= nextHummTime)
            {
                PlayHumm();
                hummTimer = 0f;
                nextHummTime = Random.Range(4f, 8f);
            }
        }
        else
        {
            hummTimer = 0f;
        }
    }

    void PlayHumm()
    {
        if (audioSource == null || isHumming) return;
        StartCoroutine(GenerateHummSound());
    }

    IEnumerator GenerateHummSound()
    {
        isHumming = true;

        int sampleRate = 44100;
        float duration = Random.Range(0.5f, 0.9f);
        int sampleCount = (int)(sampleRate * duration);
        AudioClip hummClip = AudioClip.Create("PeteHumm", sampleCount, 1, sampleRate, false);

        float[] samples = new float[sampleCount];
        float baseFreq = Random.Range(140f, 180f); // Lower humm for Pete

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float progress = (float)i / sampleCount;
            float envelope = Mathf.Sin(progress * Mathf.PI);

            float wave = 0f;
            wave += Mathf.Sin(2 * Mathf.PI * baseFreq * t) * 0.5f;
            wave += Mathf.Sin(2 * Mathf.PI * baseFreq * 2f * t) * 0.2f;
            wave += Mathf.Sin(2 * Mathf.PI * baseFreq * 3f * t) * 0.1f;

            float vibrato = Mathf.Sin(2 * Mathf.PI * 4f * t) * 0.03f;
            wave *= (1f + vibrato);

            samples[i] = wave * envelope * 0.25f;
        }

        hummClip.SetData(samples, 0);
        audioSource.clip = hummClip;
        audioSource.pitch = Random.Range(0.85f, 1.05f);
        audioSource.Play();

        yield return new WaitForSeconds(duration);
        isHumming = false;
    }

    void OnGUI()
    {
        if (!MainMenu.GameStarted || !stylesInitialized) return;

        if (dialogOpen)
        {
            DrawSpeechBubble();
        }
        else if (playerNearby)
        {
            DrawInteractionPrompt();
        }
    }

    void DrawSpeechBubble()
    {
        float bubbleWidth = 480;
        float bubbleHeight = 140;
        float bubbleX = (Screen.width - bubbleWidth) / 2;
        float bubbleY = Screen.height * 0.15f;
        float borderWidth = 4;
        float pointerSize = 20;

        // Border
        GUI.DrawTexture(new Rect(bubbleX - borderWidth, bubbleY - borderWidth,
            bubbleWidth + borderWidth * 2, bubbleHeight + borderWidth * 2), borderTexture);

        // Bubble
        GUI.DrawTexture(new Rect(bubbleX, bubbleY, bubbleWidth, bubbleHeight), bubbleTexture);

        // Pointer
        GUI.DrawTexture(new Rect(bubbleX + bubbleWidth / 2 - borderWidth, bubbleY + bubbleHeight,
            borderWidth * 2, pointerSize), borderTexture);
        GUI.DrawTexture(new Rect(bubbleX + bubbleWidth / 2 - borderWidth + 2, bubbleY + bubbleHeight,
            borderWidth * 2 - 4, pointerSize - 2), bubbleTexture);

        // Name style
        GUIStyle nameStyle = new GUIStyle();
        nameStyle.fontSize = 14;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.normal.textColor = new Color(0.1f, 0.3f, 0.5f);
        nameStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(bubbleX, bubbleY + 8, bubbleWidth, 20), "~ Wetsuit Pete ~", nameStyle);

        // Dialog text style
        GUIStyle textStyle = new GUIStyle();
        textStyle.fontSize = 16;
        textStyle.fontStyle = FontStyle.Italic;
        textStyle.normal.textColor = new Color(0.1f, 0.1f, 0.15f);
        textStyle.alignment = TextAnchor.UpperCenter;
        textStyle.wordWrap = true;
        textStyle.padding = new RectOffset(20, 20, 0, 0);

        // Simple greeting - no quests
        string dialogText = "\"Ahoy mate! Looking to sell some fish? I'll give you a fair price for your catch!\"";

        GUI.Label(new Rect(bubbleX, bubbleY + 30, bubbleWidth, 70), dialogText, textStyle);

        // Close hint
        GUIStyle hintStyle = new GUIStyle();
        hintStyle.fontSize = 11;
        hintStyle.normal.textColor = new Color(0.4f, 0.4f, 0.5f);
        hintStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(bubbleX, bubbleY + bubbleHeight + pointerSize + 5, bubbleWidth, 18),
            "Press ESC to close", hintStyle);

        // Draw fish selling panel if player has special fish
        DrawFishSellingPanel(bubbleX, bubbleY + bubbleHeight + pointerSize + 30, bubbleWidth);
    }

    void DrawFishSellingPanel(float x, float y, float width)
    {
        if (FishingSystem.Instance == null) return;
        if (FishingSystem.Instance.specialFishInventory.Count == 0) return;

        float panelHeight = 120;

        // Panel background
        GUI.color = new Color(0.15f, 0.2f, 0.3f, 0.95f);
        GUI.DrawTexture(new Rect(x, y, width, panelHeight), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Border
        GUI.color = new Color(0.3f, 0.5f, 0.7f, 1f);
        GUI.DrawTexture(new Rect(x - 2, y - 2, width + 4, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x - 2, y + panelHeight, width + 4, 2), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x - 2, y, 2, panelHeight), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(x + width, y, 2, panelHeight), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Title
        GUIStyle titleStyle = new GUIStyle();
        titleStyle.fontSize = 14;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
        GUI.Label(new Rect(x, y + 5, width, 20), "SELL SPECIAL FISH", titleStyle);

        // Fish list with sell buttons
        GUIStyle fishStyle = new GUIStyle();
        fishStyle.fontSize = 12;
        fishStyle.normal.textColor = Color.white;

        GUIStyle priceStyle = new GUIStyle();
        priceStyle.fontSize = 12;
        priceStyle.fontStyle = FontStyle.Bold;
        priceStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);

        float listY = y + 30;
        float itemHeight = 22;
        int maxDisplay = 3;
        int toRemove = -1;

        for (int i = 0; i < Mathf.Min(FishingSystem.Instance.specialFishInventory.Count, maxDisplay); i++)
        {
            FishData fish = FishingSystem.Instance.specialFishInventory[i];

            // Rarity color indicator
            Color rarityColor = FishingSystem.Instance.GetRarityColor(fish.rarity);
            GUI.color = rarityColor;
            GUI.DrawTexture(new Rect(x + 10, listY + 4, 8, itemHeight - 8), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // Fish name
            GUI.Label(new Rect(x + 25, listY, 180, itemHeight), fish.fishName, fishStyle);

            // Price
            GUI.Label(new Rect(x + 220, listY, 80, itemHeight), $"{fish.sellToNPC}g", priceStyle);

            // Sell button
            if (GUI.Button(new Rect(x + width - 70, listY, 60, itemHeight - 2), "SELL"))
            {
                toRemove = i;
            }

            listY += itemHeight;
        }

        // Handle sell after loop to avoid collection modification
        if (toRemove >= 0)
        {
            FishData soldFish = FishingSystem.Instance.specialFishInventory[toRemove];
            FishingSystem.Instance.SellSpecialFish(toRemove);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowLootNotification($"Sold {soldFish.fishName} for {soldFish.sellToNPC}g!", new Color(1f, 0.85f, 0.3f));
            }
        }

        // Show count if more fish
        if (FishingSystem.Instance.specialFishInventory.Count > maxDisplay)
        {
            GUIStyle moreStyle = new GUIStyle();
            moreStyle.fontSize = 10;
            moreStyle.alignment = TextAnchor.MiddleCenter;
            moreStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
            int more = FishingSystem.Instance.specialFishInventory.Count - maxDisplay;
            GUI.Label(new Rect(x, y + panelHeight - 18, width, 16), $"+ {more} more fish...", moreStyle);
        }
    }

    void DrawInteractionPrompt()
    {
        GUIStyle promptStyle = new GUIStyle();
        promptStyle.fontSize = 18;
        promptStyle.fontStyle = FontStyle.Bold;
        promptStyle.normal.textColor = new Color(0.7f, 0.9f, 1f);
        promptStyle.alignment = TextAnchor.MiddleCenter;

        GUIStyle shadowStyle = new GUIStyle(promptStyle);
        shadowStyle.normal.textColor = new Color(0, 0, 0, 0.7f);

        float promptY = Screen.height * 0.6f;
        string text = "[E] Talk to Pete";

        GUI.Label(new Rect(2, promptY + 2, Screen.width, 30), text, shadowStyle);
        GUI.Label(new Rect(0, promptY, Screen.width, 30), text, promptStyle);
    }

    public bool IsDialogueOpen() => dialogOpen;

    void OnDestroy()
    {
        if (bubbleTexture != null) Destroy(bubbleTexture);
        if (borderTexture != null) Destroy(borderTexture);
    }
}
