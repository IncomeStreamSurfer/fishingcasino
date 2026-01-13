using UnityEngine;
using System.Collections;

/// <summary>
/// Wetsuit Pete - Gold Deposit Bank NPC
/// Players can deposit their session gold (at risk) into wallet gold (safe).
/// Wallet gold is protected from death penalty and can be withdrawn as real money.
/// </summary>
public class WetsuitPeteBank : MonoBehaviour
{
    public static WetsuitPeteBank Instance { get; private set; }

    // UI State
    private bool playerNearby = false;
    private bool dialogOpen = false;
    private float interactionDistance = 5f;
    private float dialogTimer = 0f;
    private float dialogDuration = 30f;

    // Deposit state
    private bool showDepositConfirm = false;
    private int lastDepositAmount = 0;
    private float quickDepositCooldown = 0f;
    private const float QUICK_DEPOSIT_COOLDOWN = 1f;

    // Textures
    private Texture2D bubbleTexture;
    private Texture2D borderTexture;
    private bool stylesInitialized = false;

    // Audio
    private AudioSource audioSource;
    private float hummTimer = 0f;
    private float nextHummTime = 3f;
    private bool isHumming = false;

    // Banker dialog lines
    private string[] greetings = new string[]
    {
        "Ahoy there, me hearty! Wetsuit Pete Gold Vault at yer service!",
        "Welcome back, mate! Ready to secure yer hard-earned gold?",
        "Oi oi! The safest vault in all the seven seas, right here!",
        "G day! Let ol Pete keep that shiny stuff safe for ya!",
        "Blimey! That is a fine haul ya got there! Want me to lock it up?",
    };

    private string[] depositConfirmLines = new string[]
    {
        "Yer gold is secure with Wetsuit Pete! Not even Davy Jones could crack me vault!",
        "Locked up tighter than a clam, mate! Rest easy!",
        "Safe and sound! That gold ain't going nowhere!",
        "Done and dusted! Yer treasure is protected, me hearty!",
        "That is it, nice and safe! Death can't touch it now!",
    };

    private string[] noGoldLines = new string[]
    {
        "Yer pockets are empty, mate! Go catch some fish first!",
        "No gold to deposit? Get out there and earn some, ya landlubber!",
        "Can't guard what ya don't have! Go fishing!",
    };

    private int currentGreetingIndex = 0;
    private int currentConfirmIndex = 0;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        SetupAudio();
        Invoke("InitializeStyles", 0.5f);
        currentGreetingIndex = Random.Range(0, greetings.Length);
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
        bubbleTexture.SetPixel(0, 0, new Color(0.12f, 0.15f, 0.1f, 0.98f));
        bubbleTexture.Apply();

        borderTexture = new Texture2D(1, 1);
        borderTexture.SetPixel(0, 0, new Color(0.6f, 0.5f, 0.2f, 1f));
        borderTexture.Apply();

        stylesInitialized = true;
    }

    void Update()
    {
        if (!MainMenu.GameStarted) return;

        if (quickDepositCooldown > 0f)
            quickDepositCooldown -= Time.deltaTime;

        if (GameCache.IsPlayerValid())
        {
            float distance = Vector3.Distance(transform.position, GameCache.Player.position);
            playerNearby = distance < interactionDistance;

            if (dialogOpen && distance > interactionDistance * 1.5f)
            {
                dialogOpen = false;
                showDepositConfirm = false;
            }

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

                if (Input.GetKeyDown(KeyCode.Q) && quickDepositCooldown <= 0f)
                {
                    QuickDeposit();
                }
            }

            if (playerNearby && !dialogOpen && Input.GetKeyDown(KeyCode.E))
            {
                OpenBankDialog();
            }
        }

        if (dialogOpen)
        {
            dialogTimer -= Time.deltaTime;
            if (dialogTimer <= 0 || Input.GetKeyDown(KeyCode.Escape))
            {
                dialogOpen = false;
                showDepositConfirm = false;
            }
        }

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

    void OpenBankDialog()
    {
        dialogOpen = true;
        dialogTimer = dialogDuration;
        showDepositConfirm = false;
        currentGreetingIndex = Random.Range(0, greetings.Length);
        PlayHumm();
    }

    void QuickDeposit()
    {
        if (GoldSystem.Instance == null) return;

        int sessionGold = GoldSystem.Instance.GetSessionGold();
        if (sessionGold <= 0)
        {
            if (UIManager.Instance != null)
                UIManager.Instance.ShowLootNotification("No session gold to deposit!", new Color(0.8f, 0.6f, 0.3f));
            return;
        }

        int deposited = GoldSystem.Instance.DepositAllToWallet();
        if (deposited > 0)
        {
            quickDepositCooldown = QUICK_DEPOSIT_COOLDOWN;
            PlayCoinSound();
            if (UIManager.Instance != null)
                UIManager.Instance.ShowLootNotification("Deposited " + deposited + "g to wallet!", new Color(0.3f, 1f, 0.5f));
            lastDepositAmount = deposited;
        }
    }

    void DepositAll()
    {
        if (GoldSystem.Instance == null) return;

        int sessionGold = GoldSystem.Instance.GetSessionGold();
        if (sessionGold <= 0) return;

        int deposited = GoldSystem.Instance.DepositAllToWallet();
        if (deposited > 0)
        {
            showDepositConfirm = true;
            lastDepositAmount = deposited;
            currentConfirmIndex = Random.Range(0, depositConfirmLines.Length);
            dialogTimer = dialogDuration;
            PlayCoinSound();
            if (UIManager.Instance != null)
                UIManager.Instance.ShowLootNotification("Deposited " + deposited + "g! Safe from death!", new Color(0.3f, 1f, 0.5f));
        }
    }

    void DepositHalf()
    {
        if (GoldSystem.Instance == null) return;

        int sessionGold = GoldSystem.Instance.GetSessionGold();
        if (sessionGold <= 0) return;

        int halfAmount = sessionGold / 2;
        if (halfAmount <= 0) halfAmount = sessionGold;

        int deposited = GoldSystem.Instance.DepositToWallet(halfAmount);
        if (deposited > 0)
        {
            showDepositConfirm = true;
            lastDepositAmount = deposited;
            currentConfirmIndex = Random.Range(0, depositConfirmLines.Length);
            dialogTimer = dialogDuration;
            PlayCoinSound();
            if (UIManager.Instance != null)
                UIManager.Instance.ShowLootNotification("Deposited " + deposited + "g! Safe from death!", new Color(0.3f, 1f, 0.5f));
        }
    }

    void PlayCoinSound()
    {
        if (audioSource == null) return;
        StartCoroutine(GenerateCoinSound());
    }

    IEnumerator GenerateCoinSound()
    {
        int sampleRate = 44100;
        float duration = 0.3f;
        int sampleCount = (int)(sampleRate * duration);
        AudioClip coinClip = AudioClip.Create("CoinDeposit", sampleCount, 1, sampleRate, false);

        float[] samples = new float[sampleCount];
        float freq1 = 800f;
        float freq2 = 1200f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float progress = (float)i / sampleCount;
            float envelope = (1f - progress) * (1f - progress);

            float wave = 0f;
            wave += Mathf.Sin(2 * Mathf.PI * freq1 * t) * 0.5f;
            wave += Mathf.Sin(2 * Mathf.PI * freq2 * t) * 0.3f;
            wave += Mathf.Sin(2 * Mathf.PI * (freq1 + freq2) * t) * 0.2f;

            samples[i] = wave * envelope * 0.4f;
        }

        coinClip.SetData(samples, 0);
        audioSource.PlayOneShot(coinClip, 0.6f);

        yield return new WaitForSeconds(duration);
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
        float baseFreq = Random.Range(140f, 180f);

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
            DrawBankDialog();
        }
        else if (playerNearby)
        {
            DrawInteractionPrompt();
        }
    }

    void DrawBankDialog()
    {
        float bubbleWidth = 520;
        float bubbleHeight = 220;
        float bubbleX = (Screen.width - bubbleWidth) / 2;
        float bubbleY = Screen.height * 0.12f;
        float borderWidth = 4;
        float pointerSize = 20;

        GUI.DrawTexture(new Rect(bubbleX - borderWidth, bubbleY - borderWidth,
            bubbleWidth + borderWidth * 2, bubbleHeight + borderWidth * 2), borderTexture);
        GUI.DrawTexture(new Rect(bubbleX, bubbleY, bubbleWidth, bubbleHeight), bubbleTexture);
        GUI.DrawTexture(new Rect(bubbleX + bubbleWidth / 2 - borderWidth, bubbleY + bubbleHeight,
            borderWidth * 2, pointerSize), borderTexture);

        GUIStyle nameStyle = new GUIStyle();
        nameStyle.fontSize = 16;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
        nameStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(bubbleX, bubbleY + 8, bubbleWidth, 24), "~ WETSUIT PETE GOLD VAULT ~", nameStyle);

        GUIStyle textStyle = new GUIStyle();
        textStyle.fontSize = 14;
        textStyle.fontStyle = FontStyle.Italic;
        textStyle.normal.textColor = new Color(0.9f, 0.9f, 0.85f);
        textStyle.alignment = TextAnchor.UpperCenter;
        textStyle.wordWrap = true;
        textStyle.padding = new RectOffset(20, 20, 0, 0);

        int sessionGold = GoldSystem.Instance != null ? GoldSystem.Instance.GetSessionGold() : 0;
        int walletGold = GoldSystem.Instance != null ? GoldSystem.Instance.GetWalletGold() : 0;

        string dialogText;
        if (showDepositConfirm)
            dialogText = depositConfirmLines[currentConfirmIndex];
        else if (sessionGold <= 0)
            dialogText = noGoldLines[Random.Range(0, noGoldLines.Length)];
        else
            dialogText = greetings[currentGreetingIndex];

        GUI.Label(new Rect(bubbleX, bubbleY + 35, bubbleWidth, 50), dialogText, textStyle);

        float panelY = bubbleY + 85;
        float panelHeight = 50;
        float leftPanelX = bubbleX + 30;
        float panelWidth = 200;

        GUIStyle goldLabelStyle = new GUIStyle();
        goldLabelStyle.fontSize = 12;
        goldLabelStyle.normal.textColor = new Color(0.9f, 0.5f, 0.3f);
        goldLabelStyle.alignment = TextAnchor.MiddleCenter;

        GUIStyle goldValueStyle = new GUIStyle();
        goldValueStyle.fontSize = 18;
        goldValueStyle.fontStyle = FontStyle.Bold;
        goldValueStyle.normal.textColor = new Color(1f, 0.6f, 0.3f);
        goldValueStyle.alignment = TextAnchor.MiddleCenter;

        GUI.color = new Color(0.3f, 0.15f, 0.1f, 0.8f);
        GUI.DrawTexture(new Rect(leftPanelX, panelY, panelWidth, panelHeight), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(leftPanelX, panelY + 5, panelWidth, 18), "SESSION GOLD (AT RISK!)", goldLabelStyle);
        GUI.Label(new Rect(leftPanelX, panelY + 22, panelWidth, 26), sessionGold + "g", goldValueStyle);

        float rightPanelX = bubbleX + bubbleWidth - panelWidth - 30;

        GUIStyle safeLabelStyle = new GUIStyle();
        safeLabelStyle.fontSize = 12;
        safeLabelStyle.normal.textColor = new Color(0.4f, 0.9f, 0.5f);
        safeLabelStyle.alignment = TextAnchor.MiddleCenter;

        GUIStyle safeValueStyle = new GUIStyle();
        safeValueStyle.fontSize = 18;
        safeValueStyle.fontStyle = FontStyle.Bold;
        safeValueStyle.normal.textColor = new Color(0.3f, 1f, 0.5f);
        safeValueStyle.alignment = TextAnchor.MiddleCenter;

        GUI.color = new Color(0.1f, 0.25f, 0.15f, 0.8f);
        GUI.DrawTexture(new Rect(rightPanelX, panelY, panelWidth, panelHeight), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUI.Label(new Rect(rightPanelX, panelY + 5, panelWidth, 18), "WALLET GOLD (SAFE!)", safeLabelStyle);
        GUI.Label(new Rect(rightPanelX, panelY + 22, panelWidth, 26), walletGold + "g", safeValueStyle);

        GUIStyle arrowStyle = new GUIStyle();
        arrowStyle.fontSize = 24;
        arrowStyle.fontStyle = FontStyle.Bold;
        arrowStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
        arrowStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(leftPanelX + panelWidth, panelY, rightPanelX - (leftPanelX + panelWidth), panelHeight), ">>>", arrowStyle);

        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 14;
        buttonStyle.fontStyle = FontStyle.Bold;

        float buttonY = bubbleY + bubbleHeight - 55;
        float buttonWidth = 140;
        float buttonHeight = 32;

        if (sessionGold > 0 && !showDepositConfirm)
        {
            GUI.backgroundColor = new Color(0.3f, 0.8f, 0.4f);
            if (GUI.Button(new Rect(bubbleX + bubbleWidth / 2 - buttonWidth - 10, buttonY, buttonWidth, buttonHeight), "DEPOSIT ALL (" + sessionGold + "g)", buttonStyle))
            {
                DepositAll();
            }

            GUI.backgroundColor = new Color(0.7f, 0.7f, 0.3f);
            if (GUI.Button(new Rect(bubbleX + bubbleWidth / 2 + 10, buttonY, buttonWidth, buttonHeight), "DEPOSIT HALF (" + (sessionGold / 2) + "g)", buttonStyle))
            {
                DepositHalf();
            }
            GUI.backgroundColor = Color.white;
        }
        else if (showDepositConfirm)
        {
            GUIStyle successStyle = new GUIStyle();
            successStyle.fontSize = 16;
            successStyle.fontStyle = FontStyle.Bold;
            successStyle.normal.textColor = new Color(0.3f, 1f, 0.5f);
            successStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(bubbleX, buttonY, bubbleWidth, buttonHeight), "+" + lastDepositAmount + "g deposited to wallet!", successStyle);
        }

        GUIStyle infoStyle = new GUIStyle();
        infoStyle.fontSize = 10;
        infoStyle.normal.textColor = new Color(0.6f, 0.6f, 0.55f);
        infoStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(bubbleX, bubbleY + bubbleHeight - 18, bubbleWidth, 16),
            "Session gold is lost on death! Wallet gold is SAFE and can be withdrawn!", infoStyle);

        GUIStyle hintStyle = new GUIStyle();
        hintStyle.fontSize = 11;
        hintStyle.normal.textColor = new Color(0.5f, 0.5f, 0.45f);
        hintStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(bubbleX, bubbleY + bubbleHeight + pointerSize + 5, bubbleWidth, 18),
            "Press ESC to close | Press Q for quick deposit", hintStyle);
    }

    void DrawInteractionPrompt()
    {
        GUIStyle promptStyle = new GUIStyle();
        promptStyle.fontSize = 18;
        promptStyle.fontStyle = FontStyle.Bold;
        promptStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
        promptStyle.alignment = TextAnchor.MiddleCenter;

        GUIStyle shadowStyle = new GUIStyle(promptStyle);
        shadowStyle.normal.textColor = new Color(0, 0, 0, 0.7f);

        float promptY = Screen.height * 0.6f;

        int sessionGold = GoldSystem.Instance != null ? GoldSystem.Instance.GetSessionGold() : 0;

        string text = "[E] Talk to Pete";
        string subText = "";

        if (sessionGold > 0)
        {
            promptStyle.normal.textColor = new Color(0.3f, 1f, 0.5f);
            text = "[E] Open Gold Vault";
            subText = "[Q] Quick Deposit (" + sessionGold + "g)";
        }

        GUI.Label(new Rect(2, promptY + 2, Screen.width, 30), text, shadowStyle);
        GUI.Label(new Rect(0, promptY, Screen.width, 30), text, promptStyle);

        if (subText != "")
        {
            GUIStyle subStyle = new GUIStyle();
            subStyle.fontSize = 14;
            subStyle.fontStyle = FontStyle.Bold;
            subStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
            subStyle.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(0, promptY + 25, Screen.width, 24), subText, subStyle);
        }
    }

    public bool IsDialogueOpen() => dialogOpen;
    public bool IsPlayerNearby() => playerNearby;

    void OnDestroy()
    {
        if (bubbleTexture != null) Destroy(bubbleTexture);
        if (borderTexture != null) Destroy(borderTexture);
    }
}
