using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[System.Serializable]
public class FishData
{
    public string id;
    public string fishName;
    public Rarity rarity;
    public int coinValue;
    public float weight;
    public Color fishColor;

    // Special fish properties
    public bool isSpecialFish = false;      // Can't be BBQ'd, goes to special inventory
    public int sellToNPC = 0;               // Sell value to Wetsuit Pete
    public int xpValue = 0;                 // Custom XP override (0 = use default)
    public HealthBuffType healthBuff = HealthBuffType.None;
    public float healthBuffDuration = 0f;   // Duration in seconds (0 = instant)
    public float glowIntensity = 0f;        // 0 = no glow, higher = brighter
    public Color glowColor = Color.white;
}

public enum Rarity { Common, Uncommon, Rare, Epic, Legendary, Mythic }

public enum HealthBuffType
{
    None,
    InstantFullHealth,      // Rare fish - instant full health
    MaxHealthTimed          // Epic/Legendary - max health for duration
}

public class FishingSystem : MonoBehaviour
{
    public static FishingSystem Instance { get; private set; }

    public List<FishData> fishDatabase = new List<FishData>();

    private bool isFishing = false;
    private bool canFish = true;

    // Catch popup display
    private bool showingCatchPopup = false;
    private FishData catchPopupFish = null;
    private float catchPopupTimer = 0f;
    private const float CATCH_POPUP_DURATION = 3f;

    // Bottle event display
    private bool showingBottlePopup = false;
    private string bottleRewardText = "";
    private Color bottleRewardColor = Color.white;
    private float bottlePopupTimer = 0f;
    private const float BOTTLE_POPUP_DURATION = 4f;

    // Audio for rare fish catches
    private AudioSource rareFishAudioSource;
    private AudioClip rareChimeClip;
    private AudioClip legendaryChimeClip;

    // Jackpot system
    private bool showingJackpot = false;
    private float jackpotTimer = 0f;
    private const float JACKPOT_DURATION = 5f;
    private AudioSource jackpotAudioSource;

    // Casino gold system - dynamic value for current catch
    private int currentCasinoGoldValue = 0;
    private float currentMultiplier = 1f;
    private bool currentWasJackpot = false;

    // Cached textures for OnGUI performance
    private Texture2D popupBgTex;
    private Texture2D bottleBgTex;
    private Texture2D bottleBorderTex;
    private int guiFrameSkip = 0;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        InitializeFish();
        InitializeRareFishAudio();
        InitializeJackpotAudio();
        InitializeCachedTextures();
    }

    void InitializeCachedTextures()
    {
        // Create cached textures once instead of recreating every frame
        popupBgTex = new Texture2D(1, 1);
        popupBgTex.SetPixel(0, 0, new Color(0.1f, 0.1f, 0.15f, 0.9f));
        popupBgTex.Apply();

        bottleBgTex = new Texture2D(1, 1);
        bottleBgTex.SetPixel(0, 0, new Color(0.05f, 0.15f, 0.25f, 0.95f));
        bottleBgTex.Apply();

        bottleBorderTex = new Texture2D(1, 1);
        bottleBorderTex.SetPixel(0, 0, new Color(0.4f, 0.8f, 1f));
        bottleBorderTex.Apply();
    }

    void InitializeRareFishAudio()
    {
        // Create audio source for rare fish chimes
        rareFishAudioSource = gameObject.AddComponent<AudioSource>();
        rareFishAudioSource.playOnAwake = false;
        rareFishAudioSource.spatialBlend = 0f; // 2D sound
        rareFishAudioSource.volume = 0.7f;

        // Generate epic chime (ascending notes)
        rareChimeClip = GenerateChimeSound(false);

        // Generate legendary chime (more elaborate, magical)
        legendaryChimeClip = GenerateChimeSound(true);
    }

    AudioClip GenerateChimeSound(bool isLegendary)
    {
        int sampleRate = 44100;
        float duration = isLegendary ? 3.0f : 1.2f; // Extended duration for legendary
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        // Musical notes (frequencies in Hz)
        float[] epicNotes = { 523.25f, 659.25f, 783.99f, 1046.50f }; // C5, E5, G5, C6
        // Extended triumphant fanfare for legendary
        float[] legendaryNotes = {
            523.25f, 659.25f, 783.99f,     // C5, E5, G5 (ascending)
            1046.50f, 987.77f, 1046.50f,   // C6, B5, C6 (triumphant peak)
            1174.66f, 1318.51f, 1567.98f,  // D6, E6, G6 (magical ascent)
            2093.00f                        // C7 (glorious finale)
        };

        float[] notes = isLegendary ? legendaryNotes : epicNotes;
        float noteLength = duration / notes.Length;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = Mathf.Min((int)(t / noteLength), notes.Length - 1);
            float noteT = (t - noteIndex * noteLength) / noteLength;

            float freq = notes[noteIndex];

            // Bell-like envelope
            float attack = Mathf.Min(noteT * 10f, 1f);
            float decay = Mathf.Exp(-noteT * 4f);
            float envelope = attack * decay;

            // Main tone with harmonics for bell sound
            float sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f;
            sample += Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f; // 2nd harmonic
            sample += Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.125f; // 3rd harmonic
            sample += Mathf.Sin(2f * Mathf.PI * freq * 4.2f * t) * 0.1f; // Inharmonic for bell character

            // Enhanced magical effects for legendary
            if (isLegendary)
            {
                // Sparkling shimmer effect
                float shimmer = Mathf.Sin(2f * Mathf.PI * 8f * t) * 0.15f;
                sample *= (1f + shimmer);

                // Magical overtones
                sample += Mathf.Sin(2f * Mathf.PI * freq * 5f * t) * 0.08f * envelope;
                sample += Mathf.Sin(2f * Mathf.PI * freq * 7f * t) * 0.05f * envelope;

                // Ethereal chorus effect (slightly detuned copies)
                sample += Mathf.Sin(2f * Mathf.PI * freq * 1.01f * t) * 0.2f * envelope;
                sample += Mathf.Sin(2f * Mathf.PI * freq * 0.99f * t) * 0.2f * envelope;

                // Triumphant fanfare undertone
                float fanfare = Mathf.Sin(2f * Mathf.PI * freq * 0.5f * t) * 0.15f * envelope;
                sample += fanfare;
            }

            samples[i] = sample * envelope * 0.4f;
        }

        // Fade out
        int fadeLength = sampleRate / 4;
        for (int i = 0; i < fadeLength && i < sampleCount; i++)
        {
            float fadeOut = 1f - ((float)i / fadeLength);
            samples[sampleCount - 1 - i] *= fadeOut;
        }

        AudioClip clip = AudioClip.Create(isLegendary ? "LegendaryChime" : "EpicChime", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public void PlayRareFishChime(Rarity rarity)
    {
        // Play celebration sound via IslandSoundManager for ALL catches
        if (IslandSoundManager.Instance != null)
        {
            int rarityLevel = 0;
            switch (rarity)
            {
                case Rarity.Common: rarityLevel = 0; break;  // Simple chime
                case Rarity.Uncommon: rarityLevel = 1; break;
                case Rarity.Rare: rarityLevel = 2; break;
                case Rarity.Epic: rarityLevel = 3; break;
                case Rarity.Legendary: rarityLevel = 4; break;
                case Rarity.Mythic: rarityLevel = 5; break;
            }
            // Play celebration for ALL fish (including common)
            IslandSoundManager.Instance.PlayCelebration(rarityLevel);
        }

        // Also play existing procedural chime for Epic+ (layered sound)
        if (rareFishAudioSource == null) return;

        if (rarity == Rarity.Legendary || rarity == Rarity.Mythic)
        {
            rareFishAudioSource.clip = legendaryChimeClip;
            rareFishAudioSource.volume = 0.85f;
        }
        else if (rarity == Rarity.Epic)
        {
            rareFishAudioSource.clip = rareChimeClip;
            rareFishAudioSource.volume = 0.7f;
        }
        else
        {
            return; // No procedural chime for lower rarities (but IslandSoundManager handles them)
        }

        rareFishAudioSource.Play();
    }

    void InitializeJackpotAudio()
    {
        // Create dedicated audio source for jackpot celebration
        jackpotAudioSource = gameObject.AddComponent<AudioSource>();
        jackpotAudioSource.playOnAwake = false;
        jackpotAudioSource.spatialBlend = 0f; // 2D sound
        jackpotAudioSource.volume = 1.0f;
    }

    void TriggerMillionGoldJackpot()
    {
        Debug.Log("JACKPOT! 1,000,000 GOLD COINS!");

        // Add 1 million gold to player
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCoins(1000000);
        }

        // Show massive UI notification
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowLootNotification("JACKPOT! 1,000,000 GOLD!", new Color(1f, 0.85f, 0f));
        }

        // Start jackpot celebration
        showingJackpot = true;
        jackpotTimer = JACKPOT_DURATION;

        // Start all celebration effects
        StartCoroutine(JackpotCelebration());

        // Reset fishing state
        isFishing = false;
        StartCoroutine(ResetCooldown());
    }

    IEnumerator JackpotCelebration()
    {
        // Spawn massive confetti burst
        SpawnConfetti(200);

        // Play celebration sounds in sequence
        yield return StartCoroutine(PlayJackpotSounds());

        // Shake camera for impact
        StartCoroutine(ShakeCamera());

        // Spawn massive gold coin explosion
        if (GameCache.IsPlayerValid())
        {
            Vector3 spawnPos = GameCache.Player.position + GameCache.Player.forward * 3f;
            spawnPos.y = 2f;
            SpawnGoldCoins(spawnPos, 100); // Massive coin shower
        }
    }

    IEnumerator PlayJackpotSounds()
    {
        if (jackpotAudioSource == null) yield break;

        // 1. Party popper burst
        AudioClip popperClip = GeneratePartyPopperSound();
        jackpotAudioSource.PlayOneShot(popperClip, 0.8f);

        yield return new WaitForSeconds(0.3f);

        // 2. Coin crash avalanche
        AudioClip coinClip = GenerateCoinCrashSound();
        jackpotAudioSource.PlayOneShot(coinClip, 0.9f);

        yield return new WaitForSeconds(0.2f);

        // 3. Triumphant fanfare
        AudioClip fanfareClip = GenerateFanfareSound();
        jackpotAudioSource.PlayOneShot(fanfareClip, 1.0f);

        yield return new WaitForSeconds(0.5f);

        // 4. Crowd cheer
        AudioClip cheerClip = GenerateCrowdCheerSound();
        jackpotAudioSource.PlayOneShot(cheerClip, 0.7f);
    }

    AudioClip GeneratePartyPopperSound()
    {
        int sampleRate = 44100;
        float duration = 0.6f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;

            // Sharp pop at start
            float pop = Mathf.Exp(-t * 40f) * Random.Range(-1f, 1f);

            // Fizzy streamer whoosh
            float fizz = Mathf.Sin(2f * Mathf.PI * Random.Range(800f, 2000f) * t) * Mathf.Exp(-t * 3f);

            samples[i] = (pop * 0.7f + fizz * 0.3f) * 0.5f;
        }

        AudioClip clip = AudioClip.Create("PartyPopper", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip GenerateCoinCrashSound()
    {
        int sampleRate = 44100;
        float duration = 1.5f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        // Layer multiple metallic impacts for avalanche effect
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float sample = 0;

            // Multiple coin impacts at random intervals
            for (int c = 0; c < 50; c++)
            {
                float coinTime = c * 0.03f;
                if (t >= coinTime && t < coinTime + 0.1f)
                {
                    float coinT = t - coinTime;
                    float freq = Random.Range(2000f, 4000f);
                    float impact = Mathf.Sin(2f * Mathf.PI * freq * coinT) * Mathf.Exp(-coinT * 15f);
                    sample += impact;
                }
            }

            samples[i] = Mathf.Clamp(sample * 0.3f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("CoinCrash", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip GenerateFanfareSound()
    {
        int sampleRate = 44100;
        float duration = 2.0f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        // Triumphant ascending fanfare: C-E-G-C
        float[] notes = { 261.63f, 329.63f, 392.00f, 523.25f }; // C4, E4, G4, C5
        float noteLength = duration / notes.Length;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = Mathf.Min((int)(t / noteLength), notes.Length - 1);
            float noteT = (t - noteIndex * noteLength) / noteLength;
            float freq = notes[noteIndex];

            // Brass-like tone
            float envelope = Mathf.Min(noteT * 20f, 1f) * (1f - noteT * 0.3f);
            float sample = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f;
            sample += Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.3f;
            sample += Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.15f;

            samples[i] = sample * envelope * 0.4f;
        }

        AudioClip clip = AudioClip.Create("Fanfare", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    AudioClip GenerateCrowdCheerSound()
    {
        int sampleRate = 44100;
        float duration = 1.0f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        // Filtered noise burst for crowd effect
        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Sin(Mathf.PI * t / duration); // Rise and fall

            // Band-passed noise (human voice range)
            float noise = Random.Range(-1f, 1f);
            samples[i] = noise * envelope * 0.3f;
        }

        AudioClip clip = AudioClip.Create("CrowdCheer", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    void SpawnConfetti(int count)
    {
        if (!GameCache.IsPlayerValid()) return;

        Vector3 centerPos = GameCache.Player.position + GameCache.Player.forward * 5f;
        centerPos.y = 8f; // Spawn high in the sky

        for (int i = 0; i < count; i++)
        {
            GameObject confetti = GameObject.CreatePrimitive(PrimitiveType.Cube);
            confetti.name = "Confetti";
            confetti.transform.localScale = new Vector3(0.1f, 0.1f, 0.01f);

            // Random spawn position in a wide area
            Vector3 spawnPos = centerPos;
            spawnPos.x += Random.Range(-5f, 5f);
            spawnPos.z += Random.Range(-5f, 5f);
            spawnPos.y += Random.Range(0f, 3f);
            confetti.transform.position = spawnPos;

            // Remove collider
            Object.Destroy(confetti.GetComponent<Collider>());

            // Random bright colors
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = new Color(Random.value, Random.value, Random.value);
            confetti.GetComponent<Renderer>().material = mat;

            // Start falling animation
            StartCoroutine(ConfettiAnimation(confetti));
        }
    }

    IEnumerator ConfettiAnimation(GameObject confetti)
    {
        float lifetime = 5f;
        float fallSpeed = Random.Range(1f, 3f);
        Vector3 rotation = new Vector3(Random.Range(-500f, 500f), Random.Range(-500f, 500f), Random.Range(-500f, 500f));

        float t = 0;
        while (t < lifetime && confetti != null)
        {
            t += Time.deltaTime;

            // Fall down with random drift
            confetti.transform.position += Vector3.down * fallSpeed * Time.deltaTime;
            confetti.transform.position += new Vector3(
                Mathf.Sin(t * 2f) * 0.02f,
                0,
                Mathf.Cos(t * 2f) * 0.02f
            );

            // Spin wildly
            confetti.transform.Rotate(rotation * Time.deltaTime);

            yield return null;
        }

        if (confetti != null)
        {
            Object.Destroy(confetti);
        }
    }

    IEnumerator ShakeCamera()
    {
        if (!GameCache.IsPlayerValid()) yield break;

        Transform cameraTransform = Camera.main.transform;
        Vector3 originalPos = cameraTransform.localPosition;
        float duration = 0.8f;
        float magnitude = 0.15f;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            float x = Random.Range(-1f, 1f) * magnitude;
            float y = Random.Range(-1f, 1f) * magnitude;

            cameraTransform.localPosition = originalPos + new Vector3(x, y, 0);

            elapsed += Time.deltaTime;
            magnitude *= 0.95f; // Decay shake
            yield return null;
        }

        cameraTransform.localPosition = originalPos;
    }

    void InitializeFish()
    {
        // ============ NORMAL FISH WITH BALANCED RARITY WEIGHTS ============
        // Weight distribution for ~94.5% of catches (after special fish checks):
        // COMMON: 55% of normal pool (~52% overall)
        // UNCOMMON: 28% of normal pool (~26.5% overall)
        // RARE: 12% of normal pool (~11.3% overall)
        // EPIC: 4% of normal pool (~3.8% overall)
        // DROP RATES:
        // Common: ~55%, Uncommon: ~28%, Rare: ~12%, Epic: ~4%, Legendary: 0.1%
        // ULTIMATE (Golden Starfish): 0.01% - Separate roll!
        // Using base weight of 1000 for calculations

        // ============ COMMON FISH (55% total) ============
        // 4 fish at 137.5 weight each = 550 total
        fishDatabase.Add(new FishData { id = "sardine", fishName = "Sardine", rarity = Rarity.Common, coinValue = 5, weight = 137.5f, fishColor = Color.gray });
        fishDatabase.Add(new FishData { id = "anchovy", fishName = "Anchovy", rarity = Rarity.Common, coinValue = 5, weight = 137.5f, fishColor = new Color(0.6f, 0.6f, 0.7f) });
        fishDatabase.Add(new FishData { id = "minnow", fishName = "Minnow", rarity = Rarity.Common, coinValue = 3, weight = 137.5f, fishColor = new Color(0.7f, 0.75f, 0.8f) });
        fishDatabase.Add(new FishData { id = "cod", fishName = "Cod", rarity = Rarity.Common, coinValue = 8, weight = 137.5f, fishColor = new Color(0.6f, 0.55f, 0.4f) });

        // ============ UNCOMMON FISH (28% total) ============
        // 4 fish at 70 weight each = 280 total
        fishDatabase.Add(new FishData { id = "bass", fishName = "Bass", rarity = Rarity.Uncommon, coinValue = 20, weight = 70f, fishColor = new Color(0.3f, 0.5f, 0.3f) });
        fishDatabase.Add(new FishData { id = "salmon", fishName = "Salmon", rarity = Rarity.Uncommon, coinValue = 30, weight = 70f, fishColor = new Color(0.9f, 0.5f, 0.4f) });
        fishDatabase.Add(new FishData { id = "baby_turtle", fishName = "Baby Sea Turtle", rarity = Rarity.Uncommon, coinValue = 50, weight = 70f, fishColor = new Color(0.2f, 0.5f, 0.3f) });
        fishDatabase.Add(new FishData { id = "jellyfish", fishName = "Jellyfish", rarity = Rarity.Uncommon, coinValue = 35, weight = 70f, fishColor = new Color(0.8f, 0.6f, 0.9f) });

        // ============ RARE FISH (12% total) ============
        // 9 fish at ~13.3 weight each = 120 total
        // Original rare fish
        fishDatabase.Add(new FishData { id = "tuna", fishName = "Tuna", rarity = Rarity.Rare, coinValue = 75, weight = 13.3f, fishColor = new Color(0.2f, 0.3f, 0.6f) });
        fishDatabase.Add(new FishData { id = "swordfish", fishName = "Swordfish", rarity = Rarity.Rare, coinValue = 100, weight = 13.3f, fishColor = new Color(0.4f, 0.4f, 0.8f) });
        fishDatabase.Add(new FishData { id = "hammerhead", fishName = "Hammerhead", rarity = Rarity.Rare, coinValue = 120, weight = 13.3f, fishColor = new Color(0.45f, 0.45f, 0.5f) });
        fishDatabase.Add(new FishData { id = "ocean_eel", fishName = "Ocean Sprinter Eel", rarity = Rarity.Rare, coinValue = 90, weight = 13.3f, fishColor = new Color(0.2f, 0.25f, 0.3f) });
        // Former special rare fish - now in main pool with buff abilities
        fishDatabase.Add(new FishData { id = "red_snapper", fishName = "Red Snapper", rarity = Rarity.Rare, coinValue = 100, weight = 13.3f, fishColor = new Color(0.9f, 0.3f, 0.3f), healthBuff = HealthBuffType.InstantFullHealth });
        fishDatabase.Add(new FishData { id = "blue_marlin", fishName = "Blue Marlin", rarity = Rarity.Rare, coinValue = 100, weight = 13.3f, fishColor = new Color(0.2f, 0.4f, 0.9f), healthBuff = HealthBuffType.InstantFullHealth });
        fishDatabase.Add(new FishData { id = "rainbow_trout", fishName = "Rainbow Trout", rarity = Rarity.Rare, coinValue = 100, weight = 13.3f, fishColor = new Color(0.9f, 0.5f, 0.7f), healthBuff = HealthBuffType.InstantFullHealth });
        fishDatabase.Add(new FishData { id = "sunshore_od", fishName = "Sunshore Cod", rarity = Rarity.Rare, coinValue = 100, weight = 13.3f, fishColor = new Color(1f, 0.8f, 0.3f), healthBuff = HealthBuffType.InstantFullHealth });
        fishDatabase.Add(new FishData { id = "icelandic_snubnose", fishName = "Icelandic Grey Finned Snubnose", rarity = Rarity.Rare, coinValue = 100, weight = 13.4f, fishColor = new Color(0.6f, 0.65f, 0.7f), healthBuff = HealthBuffType.InstantFullHealth });

        // ============ EPIC FISH (4% total) - 1000 GOLD EACH! ============
        // 8 fish at 5 weight each = 40 total
        // Original epic fish
        fishDatabase.Add(new FishData { id = "shark", fishName = "Shark", rarity = Rarity.Epic, coinValue = 1000, weight = 5f, fishColor = new Color(0.5f, 0.5f, 0.6f) });
        fishDatabase.Add(new FishData { id = "vampire_sealfish", fishName = "Vampire Sealfish", rarity = Rarity.Epic, coinValue = 1000, weight = 5f, fishColor = new Color(0.3f, 0.1f, 0.15f) });
        fishDatabase.Add(new FishData { id = "icelandic_sunscale", fishName = "Icelandic Sunscale", rarity = Rarity.Epic, coinValue = 1000, weight = 5f, fishColor = new Color(0.9f, 0.8f, 0.3f) });
        // Former special epic fish - now in main pool with buff abilities
        fishDatabase.Add(new FishData { id = "sting_ray", fishName = "Sting Ray", rarity = Rarity.Epic, coinValue = 1000, weight = 5f, fishColor = new Color(0.5f, 0.4f, 0.6f), healthBuff = HealthBuffType.MaxHealthTimed, healthBuffDuration = 600f });
        fishDatabase.Add(new FishData { id = "rainbow_fish", fishName = "Rainbow Fish", rarity = Rarity.Epic, coinValue = 1000, weight = 5f, fishColor = new Color(1f, 0.5f, 0.8f), healthBuff = HealthBuffType.MaxHealthTimed, healthBuffDuration = 600f });
        fishDatabase.Add(new FishData { id = "hammerhead_shark", fishName = "Giant Hammerhead", rarity = Rarity.Epic, coinValue = 1000, weight = 5f, fishColor = new Color(0.4f, 0.45f, 0.5f), healthBuff = HealthBuffType.MaxHealthTimed, healthBuffDuration = 600f });
        fishDatabase.Add(new FishData { id = "whale_baby", fishName = "Whale Baby", rarity = Rarity.Epic, coinValue = 1000, weight = 5f, fishColor = new Color(0.35f, 0.45f, 0.7f), healthBuff = HealthBuffType.MaxHealthTimed, healthBuffDuration = 600f });
        fishDatabase.Add(new FishData { id = "seahorse", fishName = "Seahorse", rarity = Rarity.Epic, coinValue = 1000, weight = 5f, fishColor = new Color(1f, 0.6f, 0.3f), healthBuff = HealthBuffType.MaxHealthTimed, healthBuffDuration = 600f });

        // ============ LEGENDARY FISH (0.1% total) ============
        // 3 fish at ~0.33 weight each = 1 total (0.1% of 1000)
        fishDatabase.Add(new FishData { id = "whale", fishName = "Whale", rarity = Rarity.Legendary, coinValue = 5000, weight = 0.33f, fishColor = new Color(0.3f, 0.4f, 0.7f) });
        fishDatabase.Add(new FishData { id = "dorgush_wrangler", fishName = "Dorgush Cross-Eyed Wrangler", rarity = Rarity.Legendary, coinValue = 5000, weight = 0.33f, fishColor = new Color(0.6f, 0.4f, 0.2f) });
        fishDatabase.Add(new FishData { id = "danish_warblecock", fishName = "Danish Warblecock", rarity = Rarity.Legendary, coinValue = 5000, weight = 0.34f, fishColor = new Color(0.8f, 0.2f, 0.4f) });

        // ============ ULTIMATE FISH (0.01% - Separate roll!) ============
        // Golden Starfish is NOT in the weighted pool - checked separately!
        // Stored here for reference but weight = 0 (uses ultimateFishChance instead)
        Color legendaryGlow = new Color(1f, 0.9f, 0.3f);
        fishDatabase.Add(new FishData {
            id = "golden_starfish", fishName = "GOLDEN STARFISH", rarity = Rarity.Mythic,
            coinValue = 100000, weight = 0, fishColor = new Color(1f, 0.85f, 0.2f),
            isSpecialFish = true, sellToNPC = 100000, xpValue = 100000,
            healthBuff = HealthBuffType.MaxHealthTimed, healthBuffDuration = 3600f,
            glowIntensity = 2f, glowColor = legendaryGlow
        });
    }

    // Ultimate fish chance (0.01%)
    private const float ULTIMATE_FISH_CHANCE = 0.01f;

    // Special fish inventory (for rare/epic/legendary that can't be BBQ'd)
    public List<FishData> specialFishInventory = new List<FishData>();

    public void AddSpecialFish(FishData fish)
    {
        specialFishInventory.Add(fish);
        Debug.Log($"Added {fish.fishName} to special fish inventory!");
    }

    public bool SellSpecialFish(int index)
    {
        if (index < 0 || index >= specialFishInventory.Count) return false;

        FishData fish = specialFishInventory[index];
        if (fish.sellToNPC > 0 && GameManager.Instance != null)
        {
            GameManager.Instance.AddCoins(fish.sellToNPC);
            specialFishInventory.RemoveAt(index);
            Debug.Log($"Sold {fish.fishName} for {fish.sellToNPC} gold!");
            return true;
        }
        return false;
    }

    public FishData GetFishById(string fishId)
    {
        foreach (FishData fish in fishDatabase)
        {
            if (fish.id == fishId) return fish;
        }
        return null;
    }

    public bool CanFish()
    {
        return canFish && !isFishing;
    }

    // Check if player is on a dock or bridge
    public bool IsOnDock()
    {
        // Use cached player reference for performance
        if (!GameCache.IsPlayerValid()) return false;

        Vector3 pos = GameCache.Player.position;

        // Main dock (Tropical): centered at x=-12, from z=8 to z=58, at y=2.5 (surface)
        // Player can be slightly above the dock surface
        bool onMainDock = pos.x > -15f && pos.x < -9f && pos.z > 5f && pos.z < 60f && pos.y > 2f && pos.y < 4f;

        // Bridge to Goldie's island: X around 25, Z from 27 to 77, Y around 1.8
        bool onBridge = pos.x > 22f && pos.x < 28f && pos.z > 25f && pos.z < 80f && pos.y > 1.5f && pos.y < 3f;

        // Ice Realm dock: positioned at X=500, Z from 25 to 65, Y around 2.25
        bool onIceDock = pos.x > 497f && pos.x < 503f && pos.z > 22f && pos.z < 70f && pos.y > 1.5f && pos.y < 4f;

        // Jungle Realm dock: positioned at X=1000-12=988, Z from 8 to 58, Y around 2.5
        bool onJungleDock = pos.x > 985f && pos.x < 991f && pos.z > 5f && pos.z < 60f && pos.y > 2f && pos.y < 4f;

        return onMainDock || onBridge || onIceDock || onJungleDock;
    }

    // Check if player can fish - only allowed on docks
    public bool IsNearWater()
    {
        return IsOnDock();
    }

    public void StartFishing()
    {
        if (!CanFish()) return;

        // If weapon is equipped, don't try to fish at all (no message needed)
        if (WeaponSystem.Instance != null && WeaponSystem.Instance.IsWeaponMode())
        {
            return; // Silently skip - player is in combat mode, not fishing mode
        }

        // Check if player is on the dock
        if (!IsNearWater())
        {
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowLootNotification("You can only fish from the dock!", new Color(0.9f, 0.6f, 0.2f));
            }
            Debug.Log("Cannot fish here - must be on the dock!");
            return;
        }

        // Find the player's rod animator and tell it to cast
        // Use cached player reference for performance
        if (GameCache.IsPlayerValid())
        {
            FishingRodAnimator rodAnimator = GameCache.PlayerObject.GetComponent<FishingRodAnimator>();
            // Don't start if already charging, line is out, or rod is broken
            if (rodAnimator != null && !rodAnimator.IsLineOut() && !rodAnimator.IsCharging() && !rodAnimator.IsRodBroken())
            {
                isFishing = true;
                canFish = false;
                rodAnimator.CastLine();
                Debug.Log("Casting line...");

                // 1% chance to find a bottle when casting!
                if (Random.Range(0f, 100f) < 1f)
                {
                    TriggerBottleEvent();
                }
            }
        }
    }

    void TriggerBottleEvent()
    {
        Debug.Log("BOTTLE FOUND! Rolling for rewards...");

        float roll = Random.Range(0f, 100f);

        if (roll < 0.05f)
        {
            // 0.05% - 1 MILLION COINS!!!
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(1000000);
            }
            bottleRewardText = "JACKPOT!!! 1,000,000 GOLD!!!";
            bottleRewardColor = new Color(1f, 0.85f, 0.2f);
            Debug.Log("!!! JACKPOT - 1 MILLION COINS !!!");
        }
        else if (roll < 5.05f)
        {
            // 5% - Golden Fishing Hat (special clothing item)
            bottleRewardText = "Golden Fishing Hat unlocked!";
            bottleRewardColor = new Color(1f, 0.9f, 0.3f);
            // Give special hat via clothing system
            if (ClothingShopNPC.Instance != null)
            {
                ClothingShopNPC.Instance.UnlockSpecialItem("golden_fishing_hat");
            }
            Debug.Log("Golden Fishing Hat unlocked!");
        }
        else if (roll < 6.05f)
        {
            // 1% - Legendary Treasure (rod upgrade system removed)
            int treasureCoins = 75000;
            bottleRewardText = $"LEGENDARY TREASURE! +{treasureCoins} coins!";
            bottleRewardColor = new Color(1f, 0.5f, 0f);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(treasureCoins);
            }
            Debug.Log($"LEGENDARY TREASURE - {treasureCoins} coins!");
        }
        else if (roll < 16.05f)
        {
            // 10% - Groovy Marlin Ring (+10 levels!)
            bottleRewardText = "Groovy Marlin Ring! +10 LEVELS!";
            bottleRewardColor = new Color(0.5f, 1f, 0.5f);
            if (LevelingSystem.Instance != null)
            {
                // Give enough XP to level up 10 times
                for (int i = 0; i < 10; i++)
                {
                    long xpNeeded = LevelingSystem.Instance.GetXPToNextLevel();
                    if (xpNeeded > 0)
                    {
                        LevelingSystem.Instance.AddXP((int)xpNeeded + 1);
                    }
                }
            }
            Debug.Log("+10 LEVELS from Groovy Marlin Ring!");
        }
        else
        {
            // Rest - Random gold and XP
            int goldAmount = Random.Range(50, 501);
            int xpAmount = Random.Range(25, 201);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddCoins(goldAmount);
            }
            if (LevelingSystem.Instance != null)
            {
                LevelingSystem.Instance.AddXP(xpAmount);
            }

            bottleRewardText = $"Bottle: +{goldAmount}g, +{xpAmount} XP!";
            bottleRewardColor = new Color(0.7f, 0.9f, 1f);
            Debug.Log($"Bottle reward: {goldAmount} gold, {xpAmount} XP");
        }

        // Show popup
        showingBottlePopup = true;
        bottlePopupTimer = BOTTLE_POPUP_DURATION;
        StartCoroutine(BottlePopupCountdown());

        // Show UI notification too
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowLootNotification("You found a bottle!", new Color(0.6f, 0.8f, 1f));
        }
    }

    IEnumerator BottlePopupCountdown()
    {
        while (bottlePopupTimer > 0)
        {
            bottlePopupTimer -= Time.deltaTime;
            yield return null;
        }
        showingBottlePopup = false;
    }

    // Called by FishingRodAnimator when player successfully reels in during a bite
    public void CompleteCatch()
    {
        // CASINO SYSTEM: Check if player can afford entry fee
        if (CasinoOddsManager.Instance != null)
        {
            if (!CasinoOddsManager.Instance.CanAffordToFish())
            {
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowLootNotification("Not enough gold! Need " + CasinoOddsManager.ENTRY_COST_GOLD + "g", Color.red);
                }
                isFishing = false;
                StartCoroutine(ResetCooldown());
                return;
            }
            // Pay the entry fee
            CasinoOddsManager.Instance.PayEntryFee();
        }

        // Check for JACKPOT - 1 in 100,000 chance to win 1 MILLION GOLD!
        if (Random.Range(0, 100000) == 0)
        {
            TriggerMillionGoldJackpot();
            return; // Skip normal fish
        }

        FishData fish = GetRandomFish();

        // ========== CASINO GOLD CALCULATION ==========
        // Calculate dynamic gold value with scratch-card style variance
        if (CasinoOddsManager.Instance != null)
        {
            currentCasinoGoldValue = CasinoOddsManager.Instance.CalculateCasinoGoldValue(fish);
            currentMultiplier = CasinoOddsManager.Instance.GetLastCatchMultiplier();
            currentWasJackpot = CasinoOddsManager.Instance.WasLastCatchJackpot();
        }
        else
        {
            // Fallback to base value if casino manager not available
            currentCasinoGoldValue = fish.coinValue;
            currentMultiplier = 1f;
            currentWasJackpot = false;
        }

        // ========== SPECIAL FISH HANDLING ==========
        if (fish.isSpecialFish)
        {
            // Add to special inventory (can't be BBQ'd, sell to NPCs for gold)
            AddSpecialFish(fish);

            // Apply health buff
            if (PlayerHealth.Instance != null)
            {
                if (fish.healthBuff == HealthBuffType.InstantFullHealth)
                {
                    PlayerHealth.Instance.HealToFull();
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowLootNotification("FULL HEALTH RESTORED!", new Color(0.3f, 1f, 0.5f));
                    }
                }
                else if (fish.healthBuff == HealthBuffType.MaxHealthTimed)
                {
                    PlayerHealth.Instance.ApplyMaxHealthBuff(fish.healthBuffDuration);
                    string duration = fish.healthBuffDuration >= 3600 ? "1 HOUR" :
                                     fish.healthBuffDuration >= 60 ? $"{fish.healthBuffDuration / 60f:F0} MINS" :
                                     $"{fish.healthBuffDuration}s";
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowLootNotification($"MAX HEALTH FOR {duration}!", new Color(1f, 0.8f, 0.3f));
                    }
                }
            }

            // Give custom XP
            if (LevelingSystem.Instance != null && fish.xpValue > 0)
            {
                LevelingSystem.Instance.AddXP(fish.xpValue);
            }

            // Special effects for legendary fish
            if (fish.id == "golden_starfish")
            {
                SpawnGoldenStarfishEffect(fish);
            }
            else
            {
                SpawnSpecialFishEffects(fish);
            }

            Debug.Log($"SPECIAL CATCH: {fish.fishName} - {fish.xpValue} XP! Sell to Pete for {fish.sellToNPC}g!");
            isFishing = false;
            StartCoroutine(ResetCooldown());
            return;
        }

        // ========== NORMAL FISH HANDLING ==========
        // Fish goes to inventory - sell to NPCs for gold!
        GameManager.Instance.AddFish(fish);

        // Fish popup shown via ShowCatchPopup - no duplicate notification needed

        // Add fish to food inventory for cooking
        if (FoodInventory.Instance != null)
        {
            FoodInventory.Instance.AddRawFish(fish);
        }

        // ========== PARROT BONUS FISH ==========
        // 50% chance for bonus fish if parrot is equipped
        if (ShoulderParrot.Instance != null && ShoulderParrot.Instance.IsEquipped())
        {
            if (Random.Range(0f, 100f) < 50f)
            {
                // Add duplicate fish to inventory
                GameManager.Instance.AddFish(fish);

                // Add duplicate to food inventory
                if (FoodInventory.Instance != null)
                {
                    FoodInventory.Instance.AddRawFish(fish);
                }

                // Show parrot's bonus message
                ShoulderParrot.Instance.ShowBonusFishMessage();

                Debug.Log($"PARROT BONUS! Extra {fish.fishName} added!");
            }
        }

        // ========== SEAHORSE'S BOUNTY - DOUBLE CATCH ==========
        if (FishBuffSystem.Instance != null && FishBuffSystem.Instance.HasDoubleCatch())
        {
            // Guaranteed double catch when buff is active
            GameManager.Instance.AddFish(fish);

            if (FoodInventory.Instance != null)
            {
                FoodInventory.Instance.AddRawFish(fish);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowLootNotification($"DOUBLE CATCH! +1 {fish.fishName}!", new Color(0.3f, 0.9f, 0.5f));
            }

            Debug.Log($"SEAHORSE BUFF! Double {fish.fishName}!");
        }

        // Give XP based on fish rarity
        if (LevelingSystem.Instance != null)
        {
            int xp = LevelingSystem.GetFishXP(fish.rarity);
            LevelingSystem.Instance.AddXP(xp);
        }

        // ========== CASINO GOLD REWARDS ==========
        // Award the dynamically calculated casino gold value
        if (GameManager.Instance != null && currentCasinoGoldValue > 0)
        {
            GameManager.Instance.AddCoins(currentCasinoGoldValue);
            Debug.Log($"Casino gold reward: {currentCasinoGoldValue}g (x{currentMultiplier:F1})");

            // Show jackpot notification for big multipliers
            if (currentWasJackpot && UIManager.Instance != null)
            {
                UIManager.Instance.ShowLootNotification($"JACKPOT! x{currentMultiplier:F1}!", new Color(1f, 0.85f, 0.2f));
            }
        }

        // Spawn fish visual from water
        SpawnCatchEffects(fish);

        Debug.Log("Caught: " + fish.fishName + " (" + fish.rarity + ") - Worth " + currentCasinoGoldValue + " gold (x" + currentMultiplier.ToString("F1") + ")!");

        isFishing = false;
        StartCoroutine(ResetCooldown());
    }

    void SpawnTackleBoxEffect()
    {
        // Use cached player reference for performance
        if (!GameCache.IsPlayerValid()) return;

        Vector3 spawnPos = GameCache.Player.position + GameCache.Player.forward * 3f;
        spawnPos.y = 1.5f;

        // Create tackle box with golden glow
        GameObject tackleBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tackleBox.name = "TackleBox";
        tackleBox.transform.position = spawnPos;
        tackleBox.transform.localScale = new Vector3(0.5f, 0.3f, 0.35f);
        Object.Destroy(tackleBox.GetComponent<Collider>());

        Material boxMat = new Material(Shader.Find("Standard"));
        boxMat.color = new Color(0.5f, 0.35f, 0.15f);
        boxMat.EnableKeyword("_EMISSION");
        boxMat.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.2f) * 2f); // Golden glow
        tackleBox.GetComponent<Renderer>().material = boxMat;

        // Add handle
        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "Handle";
        handle.transform.SetParent(tackleBox.transform);
        handle.transform.localPosition = new Vector3(0, 0.25f, 0);
        handle.transform.localScale = new Vector3(0.4f, 0.15f, 0.15f);
        handle.transform.localRotation = Quaternion.Euler(0, 0, 90);
        Object.Destroy(handle.GetComponent<Collider>());
        Material handleMat = new Material(Shader.Find("Standard"));
        handleMat.color = new Color(0.3f, 0.3f, 0.35f);
        handle.GetComponent<Renderer>().material = handleMat;

        StartCoroutine(TackleBoxAnimation(tackleBox));
    }

    IEnumerator TackleBoxAnimation(GameObject box)
    {
        Vector3 startPos = box.transform.position;
        float t = 0;

        // Float up with golden sparkle
        while (t < 2f)
        {
            t += Time.deltaTime;
            box.transform.position = startPos + Vector3.up * (t * 0.5f);
            box.transform.Rotate(Vector3.up * 90 * Time.deltaTime);

            // Pulse the glow
            float pulse = 1.5f + Mathf.Sin(t * 8f) * 0.5f;
            box.GetComponent<Renderer>().material.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.2f) * pulse);

            yield return null;
        }

        // Fade out
        Material mat = box.GetComponent<Renderer>().material;
        mat.SetFloat("_Mode", 3);
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.renderQueue = 3000;

        Color c = mat.color;
        t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            c.a = 1 - t;
            mat.color = c;
            yield return null;
        }

        Destroy(box);
    }

    IEnumerator RodBreakSequence()
    {
        Debug.Log("THE HUMPBACK WHALE WAS TOO POWERFUL! YOUR FISHING ROD SNAPPED!");

        // Show UI notification
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowLootNotification("YOUR ROD SNAPPED!", Color.red);
        }

        // Get player's rod animator and trigger break effect
        // Use cached player reference for performance
        if (GameCache.IsPlayerValid())
        {
            FishingRodAnimator rodAnimator = GameCache.PlayerObject.GetComponent<FishingRodAnimator>();
            if (rodAnimator != null)
            {
                rodAnimator.BreakRod();
            }
        }

        yield return new WaitForSeconds(2f);

        // Show message about getting a new rod
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowLootNotification("The whale got away... Find a new rod!", new Color(1f, 0.8f, 0.3f));
        }

        StartCoroutine(ResetCooldown());
    }

    // Called when player reels in without a fish
    public void ResetFishing()
    {
        isFishing = false;
        StartCoroutine(ResetCooldown());
    }

    void SpawnCatchEffects(FishData fish)
    {
        // Use cached player reference for performance
        if (!GameCache.IsPlayerValid()) return;

        Vector3 spawnPos = GameCache.Player.position + GameCache.Player.forward * 3f;
        spawnPos.y = 1.5f;

        // Spawn gold coins based on fish rarity
        int coinCount = GetCoinCountForRarity(fish.rarity);
        SpawnGoldCoins(spawnPos, coinCount);

        // Play celebration sounds for ALL fish catches
        PlayRareFishChime(fish.rarity);

        // Play casino win sound based on rarity
        if (CasinoAudioManager.Instance != null)
        {
            CasinoAudioManager.Instance.PlayWinSound(fish.rarity);
        }

        // Spawn gold particle burst for Epic, Legendary, and Mythic fish
        if (fish.rarity >= Rarity.Epic && GoldParticleSystem.Instance != null)
        {
            GoldParticleSystem.Instance.SpawnCoinBurst(spawnPos, fish.rarity);
        }

        // Check if epic or legendary - show special glowing golden fish
        if (fish.rarity == Rarity.Epic || fish.rarity == Rarity.Legendary || fish.rarity == Rarity.Mythic)
        {

            // Create glowing golden fish model
            GameObject fishObj = CreateGlowingRareFish(fish);
            fishObj.name = "RareCaughtFish";
            fishObj.transform.position = spawnPos;
            fishObj.transform.rotation = Quaternion.Euler(0, 90, 0);

            StartCoroutine(RareFishCaughtAnimation(fishObj, fish));
        }
        else
        {
            // Create normal detailed fish model
            GameObject fishObj = CreateDetailedFish(fish);
            fishObj.name = "CaughtFish";
            fishObj.transform.position = spawnPos;
            fishObj.transform.rotation = Quaternion.Euler(0, 90, 0);

            StartCoroutine(FishCaughtAnimation(fishObj, fish));
        }
    }

    int GetCoinCountForRarity(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Common:
                return Random.Range(2, 4); // 2-3 coins
            case Rarity.Uncommon:
                return Random.Range(4, 7); // 4-6 coins
            case Rarity.Rare:
                return Random.Range(8, 13); // 8-12 coins
            case Rarity.Epic:
                return Random.Range(12, 18); // 12-17 coins
            case Rarity.Legendary:
                return Random.Range(15, 26); // 15-25 coins
            case Rarity.Mythic:
                return Random.Range(20, 31); // 20-30 coins
            default:
                return 3;
        }
    }

    void SpawnGoldCoins(Vector3 position, int coinCount)
    {
        for (int i = 0; i < coinCount; i++)
        {
            // Create coin as a cylinder (disc shape)
            GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coin.name = "GoldCoin";
            coin.transform.position = position;
            coin.transform.localScale = new Vector3(0.15f, 0.03f, 0.15f); // Flat disc shape

            // Remove collider to avoid physics interference
            Object.Destroy(coin.GetComponent<Collider>());

            // Create golden material with emission
            Material coinMat = new Material(Shader.Find("Standard"));
            coinMat.color = new Color(1f, 0.85f, 0.2f); // Golden color
            coinMat.SetFloat("_Metallic", 0.9f);
            coinMat.SetFloat("_Glossiness", 0.8f);
            coinMat.EnableKeyword("_EMISSION");
            coinMat.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.2f) * 0.8f); // Golden glow
            coin.GetComponent<Renderer>().material = coinMat;

            // Start animation with slight delay for staggered effect
            StartCoroutine(GoldCoinAnimation(coin, i * 0.05f));
        }
    }

    IEnumerator GoldCoinAnimation(GameObject coin, float delay)
    {
        // Wait for staggered start
        if (delay > 0)
        {
            yield return new WaitForSeconds(delay);
        }

        Vector3 startPos = coin.transform.position;

        // Random spread for variety
        float randomAngle = Random.Range(0f, 360f);
        float randomDistance = Random.Range(0.5f, 1.5f);
        Vector3 randomOffset = new Vector3(
            Mathf.Cos(randomAngle * Mathf.Deg2Rad) * randomDistance,
            0,
            Mathf.Sin(randomAngle * Mathf.Deg2Rad) * randomDistance
        );

        // Arc parameters
        float arcHeight = Random.Range(2f, 3.5f);
        float duration = Random.Range(1.2f, 1.8f);
        float fadeStartTime = duration * 0.7f; // Start fading at 70% of duration

        float t = 0;
        while (t < duration)
        {
            t += Time.deltaTime;
            float progress = t / duration;

            // Arc motion (parabola)
            float heightFactor = 4f * progress * (1f - progress); // Parabola: peaks at 0.5
            Vector3 currentPos = startPos + randomOffset * progress;
            currentPos.y = startPos.y + arcHeight * heightFactor;
            coin.transform.position = currentPos;

            // Spin the coin
            coin.transform.Rotate(Vector3.up, Time.deltaTime * 720f); // 2 rotations per second

            // Fade out in the last 30% of the animation
            if (t > fadeStartTime)
            {
                float fadeProgress = (t - fadeStartTime) / (duration - fadeStartTime);
                float alpha = 1f - fadeProgress;

                Material mat = coin.GetComponent<Renderer>().material;
                Color color = mat.color;
                color.a = alpha;
                mat.color = color;

                // Fade emission too
                Color emissionColor = mat.GetColor("_EmissionColor");
                mat.SetColor("_EmissionColor", emissionColor * alpha);

                // Make material transparent
                mat.SetFloat("_Mode", 3); // Transparent mode
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
            }

            yield return null;
        }

        // Destroy the coin
        Destroy(coin);
    }

    GameObject CreateGlowingRareFish(FishData fish)
    {
        GameObject fishObj = new GameObject("GlowingRareFish");

        // Determine glow color based on rarity
        Color glowColor;
        float glowIntensity;
        if (fish.rarity == Rarity.Legendary || fish.rarity == Rarity.Mythic)
        {
            glowColor = new Color(1f, 0.85f, 0.3f); // Golden glow
            glowIntensity = 3f;
        }
        else // Epic
        {
            glowColor = new Color(0.7f, 0.3f, 1f); // Purple glow
            glowIntensity = 2f;
        }

        // Create glowing material
        Material glowMat = new Material(Shader.Find("Standard"));
        glowMat.color = glowColor;
        glowMat.EnableKeyword("_EMISSION");
        glowMat.SetColor("_EmissionColor", glowColor * glowIntensity);

        // Fish body - larger for rare fish
        float scale = fish.rarity == Rarity.Legendary ? 1.5f : 1.2f;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        body.transform.SetParent(fishObj.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.3f * scale, 0.5f * scale, 0.25f * scale);
        body.transform.localRotation = Quaternion.Euler(0, 0, 90);
        body.GetComponent<Renderer>().material = glowMat;
        Object.Destroy(body.GetComponent<Collider>());

        // Tail fin
        GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tail.name = "Tail";
        tail.transform.SetParent(fishObj.transform);
        tail.transform.localPosition = new Vector3(-0.45f * scale, 0, 0);
        tail.transform.localScale = new Vector3(0.25f * scale, 0.35f * scale, 0.05f * scale);
        tail.transform.localRotation = Quaternion.Euler(0, 0, 30);
        tail.GetComponent<Renderer>().material = glowMat;
        Object.Destroy(tail.GetComponent<Collider>());

        // Dorsal fin
        GameObject dorsal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dorsal.name = "DorsalFin";
        dorsal.transform.SetParent(fishObj.transform);
        dorsal.transform.localPosition = new Vector3(0, 0.2f * scale, 0);
        dorsal.transform.localScale = new Vector3(0.3f * scale, 0.2f * scale, 0.03f * scale);
        dorsal.GetComponent<Renderer>().material = glowMat;
        Object.Destroy(dorsal.GetComponent<Collider>());

        // Eyes (dark)
        Material eyeMat = new Material(Shader.Find("Standard"));
        eyeMat.color = Color.black;

        GameObject leftEye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leftEye.name = "LeftEye";
        leftEye.transform.SetParent(fishObj.transform);
        leftEye.transform.localPosition = new Vector3(0.35f * scale, 0.05f * scale, 0.1f * scale);
        leftEye.transform.localScale = Vector3.one * 0.08f * scale;
        leftEye.GetComponent<Renderer>().material = eyeMat;
        Object.Destroy(leftEye.GetComponent<Collider>());

        GameObject rightEye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rightEye.name = "RightEye";
        rightEye.transform.SetParent(fishObj.transform);
        rightEye.transform.localPosition = new Vector3(0.35f * scale, 0.05f * scale, -0.1f * scale);
        rightEye.transform.localScale = Vector3.one * 0.08f * scale;
        rightEye.GetComponent<Renderer>().material = eyeMat;
        Object.Destroy(rightEye.GetComponent<Collider>());

        // Add sparkle particles around the fish
        for (int i = 0; i < 8; i++)
        {
            GameObject sparkle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sparkle.name = "Sparkle" + i;
            sparkle.transform.SetParent(fishObj.transform);
            float angle = i * 45f * Mathf.Deg2Rad;
            sparkle.transform.localPosition = new Vector3(
                Mathf.Cos(angle) * 0.5f,
                Mathf.Sin(angle) * 0.3f,
                0
            );
            sparkle.transform.localScale = Vector3.one * 0.06f;

            Material sparkleMat = new Material(Shader.Find("Standard"));
            sparkleMat.color = Color.white;
            sparkleMat.EnableKeyword("_EMISSION");
            sparkleMat.SetColor("_EmissionColor", Color.white * 2f);
            sparkle.GetComponent<Renderer>().material = sparkleMat;
            Object.Destroy(sparkle.GetComponent<Collider>());
        }

        return fishObj;
    }

    IEnumerator RareFishCaughtAnimation(GameObject fishObj, FishData fish)
    {
        // Play special rare fish caught sound
        if (FishingRodAnimator.Instance != null)
        {
            FishingRodAnimator.Instance.PlayFishCaughtSound(true);
        }

        // Show fish name popup for rare fish too!
        StartCoroutine(ShowCatchPopup(fish));

        Vector3 startPos = fishObj.transform.position;
        float t = 0f;
        float duration = 4f; // Longer display for rare fish

        // Get all sparkles for animation
        Transform[] sparkles = new Transform[8];
        for (int i = 0; i < 8; i++)
        {
            Transform sparkle = fishObj.transform.Find("Sparkle" + i);
            if (sparkle != null) sparkles[i] = sparkle;
        }

        while (t < duration)
        {
            t += Time.deltaTime;
            float progress = t / duration;

            // Fish floats up and rotates slowly with slight bob
            float bobAmount = Mathf.Sin(t * 3f) * 0.1f;
            fishObj.transform.position = startPos + Vector3.up * (progress * 1.5f + bobAmount);
            fishObj.transform.Rotate(Vector3.up * 60f * Time.deltaTime);

            // Sparkles orbit around the fish
            for (int i = 0; i < sparkles.Length; i++)
            {
                if (sparkles[i] != null)
                {
                    float angle = (i * 45f + t * 120f) * Mathf.Deg2Rad;
                    float radius = 0.5f + Mathf.Sin(t * 2f + i) * 0.1f;
                    sparkles[i].localPosition = new Vector3(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle * 0.5f) * 0.3f,
                        Mathf.Sin(angle) * radius * 0.5f
                    );

                    // Pulse sparkle size
                    float pulse = 0.06f + Mathf.Sin(t * 8f + i) * 0.02f;
                    sparkles[i].localScale = Vector3.one * pulse;
                }
            }

            // Pulse the glow intensity
            float glowPulse = 1f + Mathf.Sin(t * 4f) * 0.3f;
            foreach (Renderer rend in fishObj.GetComponentsInChildren<Renderer>())
            {
                if (rend.name != "LeftEye" && rend.name != "RightEye" && !rend.name.StartsWith("Sparkle"))
                {
                    Color baseColor = fish.rarity == Rarity.Legendary ? new Color(1f, 0.85f, 0.3f) : new Color(0.7f, 0.3f, 1f);
                    rend.material.SetColor("_EmissionColor", baseColor * (fish.rarity == Rarity.Legendary ? 3f : 2f) * glowPulse);
                }
            }

            // Fade out in last second
            if (progress > 0.75f)
            {
                float fade = 1f - ((progress - 0.75f) / 0.25f);
                foreach (Renderer rend in fishObj.GetComponentsInChildren<Renderer>())
                {
                    Color c = rend.material.color;
                    c.a = fade;
                    rend.material.color = c;
                }
            }

            yield return null;
        }

        Destroy(fishObj);
    }

    void SpawnSpecialFishEffects(FishData fish)
    {
        // Use cached player reference for performance
        if (!GameCache.IsPlayerValid()) return;

        Vector3 spawnPos = GameCache.Player.position + GameCache.Player.forward * 3f;
        spawnPos.y = 1.5f;

        // Create glowing fish model
        GameObject fishObj = CreateDetailedFish(fish);
        fishObj.name = "SpecialFish";
        fishObj.transform.position = spawnPos;
        fishObj.transform.rotation = Quaternion.Euler(0, 90, 0);

        // Add glow to all parts
        foreach (Renderer rend in fishObj.GetComponentsInChildren<Renderer>())
        {
            rend.material.EnableKeyword("_EMISSION");
            rend.material.SetColor("_EmissionColor", fish.glowColor * fish.glowIntensity);
        }

        StartCoroutine(SpecialFishAnimation(fishObj, fish));
    }

    void SpawnGoldenStarfishEffect(FishData fish)
    {
        // Use cached player reference for performance
        if (!GameCache.IsPlayerValid()) return;

        Vector3 spawnPos = GameCache.Player.position + GameCache.Player.forward * 4f;
        spawnPos.y = 1f; // In water

        // Create golden starfish
        GameObject starfish = new GameObject("GoldenStarfish");
        starfish.transform.position = spawnPos;

        // Create star shape with 5 arms
        Material starMat = new Material(Shader.Find("Standard"));
        starMat.color = fish.fishColor;
        starMat.EnableKeyword("_EMISSION");
        starMat.SetColor("_EmissionColor", fish.glowColor * fish.glowIntensity);

        // Center
        GameObject center = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        center.name = "Center";
        center.transform.SetParent(starfish.transform);
        center.transform.localPosition = Vector3.zero;
        center.transform.localScale = new Vector3(0.25f, 0.08f, 0.25f);
        center.GetComponent<Renderer>().material = starMat;
        Object.Destroy(center.GetComponent<Collider>());

        // 5 arms
        for (int i = 0; i < 5; i++)
        {
            float angle = i * 72f * Mathf.Deg2Rad;
            Vector3 armDir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

            GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.name = "Arm" + i;
            arm.transform.SetParent(starfish.transform);
            arm.transform.localPosition = armDir * 0.2f;
            arm.transform.localScale = new Vector3(0.08f, 0.05f, 0.25f);
            arm.transform.localRotation = Quaternion.LookRotation(armDir) * Quaternion.Euler(0, 90, 0);
            arm.GetComponent<Renderer>().material = starMat;
            Object.Destroy(arm.GetComponent<Collider>());

            // Arm tip
            GameObject tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tip.name = "Tip" + i;
            tip.transform.SetParent(starfish.transform);
            tip.transform.localPosition = armDir * 0.35f;
            tip.transform.localScale = new Vector3(0.06f, 0.04f, 0.08f);
            tip.GetComponent<Renderer>().material = starMat;
            Object.Destroy(tip.GetComponent<Collider>());
        }

        StartCoroutine(GoldenStarfishAnimation(starfish, fish));
    }

    IEnumerator SpecialFishAnimation(GameObject fishObj, FishData fish)
    {
        // Play special fish caught sound
        if (FishingRodAnimator.Instance != null)
        {
            FishingRodAnimator.Instance.PlayFishCaughtSound(true);
        }

        // Show popup
        if (UIManager.Instance != null)
        {
            Color rarityColor = GetRarityColor(fish.rarity);
            UIManager.Instance.ShowLootNotification($"SPECIAL: {fish.fishName}!", rarityColor);
        }

        Vector3 startPos = fishObj.transform.position;
        float t = 0;

        // Glowing, floating animation
        while (t < 2.5f)
        {
            t += Time.deltaTime;
            float floatY = Mathf.Sin(t * 3f) * 0.3f;
            fishObj.transform.position = startPos + new Vector3(0, floatY + t * 0.3f, 0);
            fishObj.transform.Rotate(Vector3.up * 120 * Time.deltaTime);

            // Pulse glow
            float pulse = 1f + Mathf.Sin(t * 6f) * 0.3f;
            foreach (Renderer rend in fishObj.GetComponentsInChildren<Renderer>())
            {
                rend.material.SetColor("_EmissionColor", fish.glowColor * fish.glowIntensity * pulse);
            }

            yield return null;
        }

        // Fade out
        Renderer[] renderers = fishObj.GetComponentsInChildren<Renderer>();
        foreach (Renderer rend in renderers)
        {
            Material mat = rend.material;
            mat.SetFloat("_Mode", 3);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
        }

        t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            foreach (Renderer rend in renderers)
            {
                Color c = rend.material.color;
                c.a = 1 - t;
                rend.material.color = c;
            }
            yield return null;
        }

        Destroy(fishObj);
    }

    IEnumerator GoldenStarfishAnimation(GameObject starfish, FishData fish)
    {
        // Play legendary fish caught sound
        if (FishingRodAnimator.Instance != null)
        {
            FishingRodAnimator.Instance.PlayFishCaughtSound(true);
        }

        // Epic announcement
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowLootNotification("!!! LEGENDARY: GOLDEN STARFISH !!!", new Color(1f, 0.85f, 0.2f));
        }

        Vector3 startPos = starfish.transform.position;
        float t = 0;

        // Float in water with sunshine beams
        List<GameObject> sunBeams = new List<GameObject>();

        // Create sun beams
        for (int i = 0; i < 8; i++)
        {
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = "SunBeam" + i;
            beam.transform.SetParent(starfish.transform);
            float angle = i * 45f * Mathf.Deg2Rad;
            beam.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.1f, 0.05f, Mathf.Sin(angle) * 0.1f);
            beam.transform.localScale = new Vector3(0.02f, 0.8f, 0.02f);
            beam.transform.localRotation = Quaternion.Euler(Mathf.Cos(angle) * 30, 0, Mathf.Sin(angle) * 30);

            Material beamMat = new Material(Shader.Find("Standard"));
            beamMat.color = new Color(1f, 0.95f, 0.6f, 0.5f);
            beamMat.EnableKeyword("_EMISSION");
            beamMat.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.4f) * 3f);
            beamMat.SetFloat("_Mode", 3);
            beamMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            beamMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            beamMat.EnableKeyword("_ALPHABLEND_ON");
            beamMat.renderQueue = 3000;
            beam.GetComponent<Renderer>().material = beamMat;
            Object.Destroy(beam.GetComponent<Collider>());

            sunBeams.Add(beam);
        }

        // Float and glow in water for 3 seconds
        while (t < 3f)
        {
            t += Time.deltaTime;
            float floatY = Mathf.Sin(t * 2f) * 0.2f;
            starfish.transform.position = startPos + new Vector3(0, floatY + 0.5f, 0);
            starfish.transform.Rotate(Vector3.up * 60 * Time.deltaTime);

            // Animate sun beams
            for (int i = 0; i < sunBeams.Count; i++)
            {
                float beamPulse = 0.5f + Mathf.Sin(t * 4f + i) * 0.3f;
                sunBeams[i].transform.localScale = new Vector3(0.02f, 0.8f + beamPulse * 0.3f, 0.02f);
            }

            // Pulse main glow
            float pulse = 2f + Mathf.Sin(t * 8f) * 1f;
            foreach (Renderer rend in starfish.GetComponentsInChildren<Renderer>())
            {
                if (!rend.name.Contains("SunBeam"))
                {
                    rend.material.SetColor("_EmissionColor", fish.glowColor * pulse);
                }
            }

            yield return null;
        }

        // Rise up into player inventory
        Vector3 endPos = startPos + Vector3.up * 3f;
        t = 0;
        while (t < 1.5f)
        {
            t += Time.deltaTime;
            float progress = t / 1.5f;
            starfish.transform.position = Vector3.Lerp(startPos + Vector3.up * 0.5f, endPos, progress);
            starfish.transform.Rotate(Vector3.up * 180 * Time.deltaTime);

            // Scale down and brighten
            float scale = 1f - progress * 0.5f;
            starfish.transform.localScale = Vector3.one * scale;

            yield return null;
        }

        Destroy(starfish);
    }

    void SpawnLegendaryConfetti()
    {
        // Use cached player reference for performance
        if (!GameCache.IsPlayerValid()) return;

        // Spawn confetti from dock/player area
        Vector3 spawnPos = GameCache.Player.position + GameCache.Player.forward * 2f;
        spawnPos.y = GameCache.Player.position.y + 2f; // Above player

        GameObject confettiSystem = new GameObject("LegendaryConfetti");
        confettiSystem.transform.position = spawnPos;

        StartCoroutine(JackpotConfettiAnimation(confettiSystem));
    }

    IEnumerator JackpotConfettiAnimation(GameObject confettiSystem)
    {
        List<GameObject> confettiPieces = new List<GameObject>();

        // Create colorful confetti materials
        Color[] confettiColors = {
            new Color(1f, 0.2f, 0.2f),     // Red
            new Color(1f, 0.8f, 0.2f),     // Gold
            new Color(0.2f, 1f, 0.3f),     // Green
            new Color(0.3f, 0.5f, 1f),     // Blue
            new Color(1f, 0.4f, 0.9f),     // Pink
            new Color(0.9f, 0.5f, 0.1f),   // Orange
            new Color(0.6f, 0.3f, 1f),     // Purple
            new Color(1f, 1f, 0.3f)        // Yellow
        };

        // Spawn 50 confetti pieces
        for (int i = 0; i < 50; i++)
        {
            GameObject confetti = GameObject.CreatePrimitive(PrimitiveType.Quad);
            confetti.name = "Confetti" + i;
            confetti.transform.SetParent(confettiSystem.transform);
            confetti.transform.position = confettiSystem.transform.position;
            confetti.transform.localScale = new Vector3(0.1f, 0.15f, 0.01f) * Random.Range(0.7f, 1.3f);

            // Random rotation
            confetti.transform.rotation = Quaternion.Euler(
                Random.Range(0f, 360f),
                Random.Range(0f, 360f),
                Random.Range(0f, 360f)
            );

            // Random color
            Material confettiMat = new Material(Shader.Find("Standard"));
            confettiMat.color = confettiColors[Random.Range(0, confettiColors.Length)];
            confettiMat.SetFloat("_Metallic", 0.5f);
            confettiMat.SetFloat("_Glossiness", 0.8f);
            confetti.GetComponent<Renderer>().material = confettiMat;
            Object.Destroy(confetti.GetComponent<Collider>());

            // Give each confetti random velocity
            Vector3 velocity = new Vector3(
                Random.Range(-3f, 3f),
                Random.Range(5f, 10f),
                Random.Range(-3f, 3f)
            );

            confettiPieces.Add(confetti);

            // Store velocity as custom data (we'll use a component)
            ConfettiData data = confetti.AddComponent<ConfettiData>();
            data.velocity = velocity;
            data.rotationSpeed = new Vector3(
                Random.Range(-500f, 500f),
                Random.Range(-500f, 500f),
                Random.Range(-500f, 500f)
            );
        }

        // Animate confetti for 3 seconds
        float t = 0;
        float gravity = -9.8f;

        while (t < 3f)
        {
            t += Time.deltaTime;

            foreach (GameObject piece in confettiPieces)
            {
                if (piece == null) continue;

                ConfettiData data = piece.GetComponent<ConfettiData>();
                if (data == null) continue;

                // Apply gravity
                data.velocity.y += gravity * Time.deltaTime;

                // Apply air resistance
                data.velocity *= 0.98f;

                // Update position
                piece.transform.position += data.velocity * Time.deltaTime;

                // Rotate
                piece.transform.Rotate(data.rotationSpeed * Time.deltaTime);

                // Fade out near the end
                if (t > 2f)
                {
                    float fadeProgress = (t - 2f) / 1f;
                    Renderer rend = piece.GetComponent<Renderer>();
                    if (rend != null)
                    {
                        Material mat = rend.material;
                        mat.SetFloat("_Mode", 3);
                        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        mat.EnableKeyword("_ALPHABLEND_ON");
                        mat.renderQueue = 3000;
                        Color c = mat.color;
                        c.a = 1f - fadeProgress;
                        mat.color = c;
                    }
                }
            }

            yield return null;
        }

        // Clean up
        Destroy(confettiSystem);
    }

    GameObject CreateDetailedFish(FishData fish)
    {
        // Size based on rarity
        float sizeMultiplier = 1f + (int)fish.rarity * 0.2f;

        // Root object
        GameObject fishRoot = new GameObject("DetailedFish");

        // Create materials
        Material bodyMat = new Material(Shader.Find("Standard"));
        bodyMat.color = fish.fishColor;
        bodyMat.SetFloat("_Metallic", 0.3f);
        bodyMat.SetFloat("_Glossiness", 0.7f); // Shiny wet fish

        Material bellyMat = new Material(Shader.Find("Standard"));
        bellyMat.color = Color.Lerp(fish.fishColor, Color.white, 0.7f); // Lighter belly
        bellyMat.SetFloat("_Glossiness", 0.8f);

        Material finMat = new Material(Shader.Find("Standard"));
        finMat.color = Color.Lerp(fish.fishColor, new Color(0.3f, 0.3f, 0.3f), 0.3f);
        finMat.SetFloat("_Glossiness", 0.5f);

        Material eyeMat = new Material(Shader.Find("Standard"));
        eyeMat.color = Color.white;
        eyeMat.SetFloat("_Glossiness", 0.95f);

        Material pupilMat = new Material(Shader.Find("Standard"));
        pupilMat.color = Color.black;

        // === MAIN BODY (elongated ellipsoid using scaled sphere) ===
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "Body";
        body.transform.SetParent(fishRoot.transform);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.5f, 0.25f, 0.2f) * sizeMultiplier;
        Object.Destroy(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().material = bodyMat;

        // === BELLY (lighter underside) ===
        GameObject belly = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        belly.name = "Belly";
        belly.transform.SetParent(fishRoot.transform);
        belly.transform.localPosition = new Vector3(0, -0.03f, 0) * sizeMultiplier;
        belly.transform.localScale = new Vector3(0.4f, 0.15f, 0.15f) * sizeMultiplier;
        Object.Destroy(belly.GetComponent<Collider>());
        belly.GetComponent<Renderer>().material = bellyMat;

        // === HEAD (slightly larger front) ===
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(fishRoot.transform);
        head.transform.localPosition = new Vector3(0.22f, 0.02f, 0) * sizeMultiplier;
        head.transform.localScale = new Vector3(0.18f, 0.18f, 0.16f) * sizeMultiplier;
        Object.Destroy(head.GetComponent<Collider>());
        head.GetComponent<Renderer>().material = bodyMat;

        // === SNOUT ===
        GameObject snout = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        snout.name = "Snout";
        snout.transform.SetParent(fishRoot.transform);
        snout.transform.localPosition = new Vector3(0.32f, 0, 0) * sizeMultiplier;
        snout.transform.localScale = new Vector3(0.1f, 0.08f, 0.08f) * sizeMultiplier;
        Object.Destroy(snout.GetComponent<Collider>());
        snout.GetComponent<Renderer>().material = bodyMat;

        // === MOUTH (darker opening) ===
        GameObject mouth = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mouth.name = "Mouth";
        mouth.transform.SetParent(fishRoot.transform);
        mouth.transform.localPosition = new Vector3(0.36f, -0.01f, 0) * sizeMultiplier;
        mouth.transform.localScale = new Vector3(0.03f, 0.04f, 0.05f) * sizeMultiplier;
        Object.Destroy(mouth.GetComponent<Collider>());
        Material mouthMat = new Material(Shader.Find("Standard"));
        mouthMat.color = new Color(0.2f, 0.1f, 0.1f);
        mouth.GetComponent<Renderer>().material = mouthMat;

        // === EYES ===
        // Right eye
        GameObject rightEye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rightEye.name = "RightEye";
        rightEye.transform.SetParent(fishRoot.transform);
        rightEye.transform.localPosition = new Vector3(0.22f, 0.05f, 0.08f) * sizeMultiplier;
        rightEye.transform.localScale = new Vector3(0.05f, 0.05f, 0.03f) * sizeMultiplier;
        Object.Destroy(rightEye.GetComponent<Collider>());
        rightEye.GetComponent<Renderer>().material = eyeMat;

        // Right pupil
        GameObject rightPupil = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rightPupil.name = "RightPupil";
        rightPupil.transform.SetParent(fishRoot.transform);
        rightPupil.transform.localPosition = new Vector3(0.23f, 0.05f, 0.095f) * sizeMultiplier;
        rightPupil.transform.localScale = new Vector3(0.025f, 0.025f, 0.015f) * sizeMultiplier;
        Object.Destroy(rightPupil.GetComponent<Collider>());
        rightPupil.GetComponent<Renderer>().material = pupilMat;

        // Left eye
        GameObject leftEye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leftEye.name = "LeftEye";
        leftEye.transform.SetParent(fishRoot.transform);
        leftEye.transform.localPosition = new Vector3(0.22f, 0.05f, -0.08f) * sizeMultiplier;
        leftEye.transform.localScale = new Vector3(0.05f, 0.05f, 0.03f) * sizeMultiplier;
        Object.Destroy(leftEye.GetComponent<Collider>());
        leftEye.GetComponent<Renderer>().material = eyeMat;

        // Left pupil
        GameObject leftPupil = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leftPupil.name = "LeftPupil";
        leftPupil.transform.SetParent(fishRoot.transform);
        leftPupil.transform.localPosition = new Vector3(0.23f, 0.05f, -0.095f) * sizeMultiplier;
        leftPupil.transform.localScale = new Vector3(0.025f, 0.025f, 0.015f) * sizeMultiplier;
        Object.Destroy(leftPupil.GetComponent<Collider>());
        leftPupil.GetComponent<Renderer>().material = pupilMat;

        // === TAIL FIN (forked tail) ===
        // Upper tail lobe
        GameObject tailUpper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tailUpper.name = "TailUpper";
        tailUpper.transform.SetParent(fishRoot.transform);
        tailUpper.transform.localPosition = new Vector3(-0.32f, 0.06f, 0) * sizeMultiplier;
        tailUpper.transform.localScale = new Vector3(0.15f, 0.08f, 0.02f) * sizeMultiplier;
        tailUpper.transform.localRotation = Quaternion.Euler(0, 0, 30);
        Object.Destroy(tailUpper.GetComponent<Collider>());
        tailUpper.GetComponent<Renderer>().material = finMat;

        // Lower tail lobe
        GameObject tailLower = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tailLower.name = "TailLower";
        tailLower.transform.SetParent(fishRoot.transform);
        tailLower.transform.localPosition = new Vector3(-0.32f, -0.06f, 0) * sizeMultiplier;
        tailLower.transform.localScale = new Vector3(0.15f, 0.08f, 0.02f) * sizeMultiplier;
        tailLower.transform.localRotation = Quaternion.Euler(0, 0, -30);
        Object.Destroy(tailLower.GetComponent<Collider>());
        tailLower.GetComponent<Renderer>().material = finMat;

        // Tail base
        GameObject tailBase = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        tailBase.name = "TailBase";
        tailBase.transform.SetParent(fishRoot.transform);
        tailBase.transform.localPosition = new Vector3(-0.22f, 0, 0) * sizeMultiplier;
        tailBase.transform.localScale = new Vector3(0.12f, 0.1f, 0.08f) * sizeMultiplier;
        Object.Destroy(tailBase.GetComponent<Collider>());
        tailBase.GetComponent<Renderer>().material = bodyMat;

        // === DORSAL FIN (top fin) ===
        GameObject dorsalFin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dorsalFin.name = "DorsalFin";
        dorsalFin.transform.SetParent(fishRoot.transform);
        dorsalFin.transform.localPosition = new Vector3(0, 0.15f, 0) * sizeMultiplier;
        dorsalFin.transform.localScale = new Vector3(0.2f, 0.1f, 0.015f) * sizeMultiplier;
        Object.Destroy(dorsalFin.GetComponent<Collider>());
        dorsalFin.GetComponent<Renderer>().material = finMat;

        // Dorsal fin spike
        GameObject dorsalSpike = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dorsalSpike.name = "DorsalSpike";
        dorsalSpike.transform.SetParent(fishRoot.transform);
        dorsalSpike.transform.localPosition = new Vector3(0.05f, 0.2f, 0) * sizeMultiplier;
        dorsalSpike.transform.localScale = new Vector3(0.08f, 0.06f, 0.01f) * sizeMultiplier;
        dorsalSpike.transform.localRotation = Quaternion.Euler(0, 0, 15);
        Object.Destroy(dorsalSpike.GetComponent<Collider>());
        dorsalSpike.GetComponent<Renderer>().material = finMat;

        // === ANAL FIN (bottom rear fin) ===
        GameObject analFin = GameObject.CreatePrimitive(PrimitiveType.Cube);
        analFin.name = "AnalFin";
        analFin.transform.SetParent(fishRoot.transform);
        analFin.transform.localPosition = new Vector3(-0.1f, -0.12f, 0) * sizeMultiplier;
        analFin.transform.localScale = new Vector3(0.1f, 0.06f, 0.015f) * sizeMultiplier;
        Object.Destroy(analFin.GetComponent<Collider>());
        analFin.GetComponent<Renderer>().material = finMat;

        // === PECTORAL FINS (side fins) ===
        // Right pectoral
        GameObject pectoralRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pectoralRight.name = "PectoralRight";
        pectoralRight.transform.SetParent(fishRoot.transform);
        pectoralRight.transform.localPosition = new Vector3(0.12f, -0.02f, 0.1f) * sizeMultiplier;
        pectoralRight.transform.localScale = new Vector3(0.08f, 0.02f, 0.12f) * sizeMultiplier;
        pectoralRight.transform.localRotation = Quaternion.Euler(0, -20, 15);
        Object.Destroy(pectoralRight.GetComponent<Collider>());
        pectoralRight.GetComponent<Renderer>().material = finMat;

        // Left pectoral
        GameObject pectoralLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pectoralLeft.name = "PectoralLeft";
        pectoralLeft.transform.SetParent(fishRoot.transform);
        pectoralLeft.transform.localPosition = new Vector3(0.12f, -0.02f, -0.1f) * sizeMultiplier;
        pectoralLeft.transform.localScale = new Vector3(0.08f, 0.02f, 0.12f) * sizeMultiplier;
        pectoralLeft.transform.localRotation = Quaternion.Euler(0, 20, -15);
        Object.Destroy(pectoralLeft.GetComponent<Collider>());
        pectoralLeft.GetComponent<Renderer>().material = finMat;

        // === PELVIC FINS (bottom front fins) ===
        // Right pelvic
        GameObject pelvicRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pelvicRight.name = "PelvicRight";
        pelvicRight.transform.SetParent(fishRoot.transform);
        pelvicRight.transform.localPosition = new Vector3(0.05f, -0.1f, 0.05f) * sizeMultiplier;
        pelvicRight.transform.localScale = new Vector3(0.05f, 0.02f, 0.06f) * sizeMultiplier;
        pelvicRight.transform.localRotation = Quaternion.Euler(0, -10, 20);
        Object.Destroy(pelvicRight.GetComponent<Collider>());
        pelvicRight.GetComponent<Renderer>().material = finMat;

        // Left pelvic
        GameObject pelvicLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pelvicLeft.name = "PelvicLeft";
        pelvicLeft.transform.SetParent(fishRoot.transform);
        pelvicLeft.transform.localPosition = new Vector3(0.05f, -0.1f, -0.05f) * sizeMultiplier;
        pelvicLeft.transform.localScale = new Vector3(0.05f, 0.02f, 0.06f) * sizeMultiplier;
        pelvicLeft.transform.localRotation = Quaternion.Euler(0, 10, -20);
        Object.Destroy(pelvicLeft.GetComponent<Collider>());
        pelvicLeft.GetComponent<Renderer>().material = finMat;

        // === GILL LINES ===
        GameObject gillRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gillRight.name = "GillRight";
        gillRight.transform.SetParent(fishRoot.transform);
        gillRight.transform.localPosition = new Vector3(0.17f, 0, 0.085f) * sizeMultiplier;
        gillRight.transform.localScale = new Vector3(0.02f, 0.08f, 0.005f) * sizeMultiplier;
        gillRight.transform.localRotation = Quaternion.Euler(0, 20, 0);
        Object.Destroy(gillRight.GetComponent<Collider>());
        Material gillMat = new Material(Shader.Find("Standard"));
        gillMat.color = Color.Lerp(fish.fishColor, Color.red, 0.3f);
        gillRight.GetComponent<Renderer>().material = gillMat;

        GameObject gillLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gillLeft.name = "GillLeft";
        gillLeft.transform.SetParent(fishRoot.transform);
        gillLeft.transform.localPosition = new Vector3(0.17f, 0, -0.085f) * sizeMultiplier;
        gillLeft.transform.localScale = new Vector3(0.02f, 0.08f, 0.005f) * sizeMultiplier;
        gillLeft.transform.localRotation = Quaternion.Euler(0, -20, 0);
        Object.Destroy(gillLeft.GetComponent<Collider>());
        gillLeft.GetComponent<Renderer>().material = gillMat;

        // === SCALE PATTERN (decorative stripes for larger fish) ===
        if (fish.rarity >= Rarity.Uncommon)
        {
            Material stripeMat = new Material(Shader.Find("Standard"));
            stripeMat.color = Color.Lerp(fish.fishColor, Color.black, 0.3f);
            stripeMat.SetFloat("_Glossiness", 0.6f);

            for (int i = 0; i < 3; i++)
            {
                GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = "Stripe" + i;
                stripe.transform.SetParent(fishRoot.transform);
                float xPos = -0.05f + i * 0.08f;
                stripe.transform.localPosition = new Vector3(xPos, 0.05f, 0) * sizeMultiplier;
                stripe.transform.localScale = new Vector3(0.015f, 0.15f, 0.22f) * sizeMultiplier;
                stripe.transform.localRotation = Quaternion.Euler(0, 0, 5 - i * 5);
                Object.Destroy(stripe.GetComponent<Collider>());
                stripe.GetComponent<Renderer>().material = stripeMat;
            }
        }

        // === SPECIAL FEATURES FOR RARE FISH ===
        if (fish.rarity >= Rarity.Epic)
        {
            // Add glow effect for epic+ fish
            Material glowMat = new Material(Shader.Find("Standard"));
            glowMat.color = fish.fishColor;
            glowMat.EnableKeyword("_EMISSION");
            glowMat.SetColor("_EmissionColor", fish.fishColor * 0.5f);
            body.GetComponent<Renderer>().material = glowMat;
        }

        // Special features for specific fish types
        if (fish.id == "swordfish")
        {
            // Add sword/bill
            GameObject sword = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sword.name = "Sword";
            sword.transform.SetParent(fishRoot.transform);
            sword.transform.localPosition = new Vector3(0.5f, 0, 0) * sizeMultiplier;
            sword.transform.localScale = new Vector3(0.02f, 0.2f, 0.02f) * sizeMultiplier;
            sword.transform.localRotation = Quaternion.Euler(0, 0, 90);
            Object.Destroy(sword.GetComponent<Collider>());
            Material swordMat = new Material(Shader.Find("Standard"));
            swordMat.color = new Color(0.4f, 0.35f, 0.3f);
            sword.GetComponent<Renderer>().material = swordMat;
        }
        else if (fish.id == "shark")
        {
            // More prominent dorsal fin for shark
            dorsalFin.transform.localScale = new Vector3(0.25f, 0.18f, 0.02f) * sizeMultiplier;
            dorsalFin.transform.localPosition = new Vector3(-0.02f, 0.18f, 0) * sizeMultiplier;
            dorsalSpike.transform.localScale = new Vector3(0.12f, 0.1f, 0.015f) * sizeMultiplier;
        }

        return fishRoot;
    }

    IEnumerator FishCaughtAnimation(GameObject fish, FishData fishData)
    {
        // Play fish caught splash sound
        if (FishingRodAnimator.Instance != null)
        {
            FishingRodAnimator.Instance.PlayFishCaughtSound(false);
        }

        // Show fish name popup
        StartCoroutine(ShowCatchPopup(fishData));

        Vector3 startPos = fish.transform.position;
        float t = 0;

        // Fish flops around
        while (t < 1.5f)
        {
            t += Time.deltaTime;

            // Flopping motion
            float flopHeight = Mathf.Sin(t * 15f) * 0.2f * (1.5f - t);
            float wobble = Mathf.Sin(t * 20f) * 15f;

            fish.transform.position = startPos + new Vector3(0, flopHeight + 0.5f, 0);
            fish.transform.rotation = Quaternion.Euler(wobble, t * 180f, wobble * 0.5f);

            yield return null;
        }

        // Get all renderers in the fish hierarchy
        Renderer[] renderers = fish.GetComponentsInChildren<Renderer>();
        List<Material> materials = new List<Material>();
        List<Color> originalColors = new List<Color>();

        // Setup transparency on all materials
        foreach (Renderer rend in renderers)
        {
            Material mat = rend.material;
            materials.Add(mat);
            originalColors.Add(mat.color);

            mat.SetFloat("_Mode", 3);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
        }

        // Fade out all parts
        t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            for (int i = 0; i < materials.Count; i++)
            {
                Color c = originalColors[i];
                c.a = 1 - t;
                materials[i].color = c;
            }
            yield return null;
        }

        Destroy(fish);
    }

    IEnumerator ShowCatchPopup(FishData fish)
    {
        // Show the catch popup with fish sprite
        showingCatchPopup = true;
        catchPopupFish = fish;
        catchPopupTimer = CATCH_POPUP_DURATION;

        // Spawn UI sparkles around the popup for rare+ catches
        if (fish.rarity >= Rarity.Rare && GoldParticleSystem.Instance != null)
        {
            // Calculate popup rect for sparkles (center of screen, approximately)
            float popupWidth = 200;
            float popupHeight = 110;
            float popupX = (Screen.width - popupWidth) / 2;
            float popupY = Screen.height * 0.35f;
            Rect popupRect = new Rect(popupX, popupY, popupWidth, popupHeight);
            GoldParticleSystem.Instance.SpawnUISparkles(popupRect, fish.rarity);
        }

        while (catchPopupTimer > 0)
        {
            catchPopupTimer -= Time.deltaTime;
            yield return null;
        }

        showingCatchPopup = false;
        catchPopupFish = null;
    }

    void OnGUI()
    {
        // Draw jackpot popup if active (highest priority)
        if (showingJackpot)
        {
            DrawJackpotPopup();
        }

        // Always draw casino session tracker (top-left corner)
        DrawCasinoSessionTracker();

        // Performance: Skip frames when not actively needed
        if (!showingCatchPopup && !showingBottlePopup)
        {
            guiFrameSkip++;
            if (guiFrameSkip % 3 != 0) return;
        }

        if (!showingCatchPopup || catchPopupFish == null)
        {
            if (showingBottlePopup)
            {
                DrawBottlePopup();
            }
            return;
        }
        if (!MainMenu.GameStarted) return;

        // Popup dimensions - larger to fit all info
        float popupWidth = 240;
        float popupHeight = 145;
        float popupX = (Screen.width - popupWidth) / 2;
        float popupY = Screen.height * 0.22f;

        // Fade based on remaining time
        float alpha = Mathf.Clamp01(catchPopupTimer / 0.5f);
        GUI.color = new Color(1, 1, 1, alpha);

        // Background (use cached texture)
        GUI.DrawTexture(new Rect(popupX, popupY, popupWidth, popupHeight), popupBgTex);

        // Border color based on rarity (dynamically created per rarity - can't cache easily)
        Color rarityCol = GetRarityColor(catchPopupFish.rarity);
        Texture2D borderTex = new Texture2D(1, 1);
        borderTex.SetPixel(0, 0, rarityCol);
        borderTex.Apply();
        // Thicker border for visibility
        GUI.DrawTexture(new Rect(popupX, popupY, popupWidth, 4), borderTex);
        GUI.DrawTexture(new Rect(popupX, popupY + popupHeight - 4, popupWidth, 4), borderTex);
        GUI.DrawTexture(new Rect(popupX, popupY, 4, popupHeight), borderTex);
        GUI.DrawTexture(new Rect(popupX + popupWidth - 4, popupY, 4, popupHeight), borderTex);

        // Fish sprite
        float spriteSize = 56;
        Texture2D fishSprite = null;
        if (FishSprites.Instance != null)
            fishSprite = FishSprites.Instance.GetFishTexture(catchPopupFish.id);

        if (fishSprite != null)
        {
            GUI.DrawTexture(new Rect(popupX + 12, popupY + (popupHeight - spriteSize) / 2, spriteSize, spriteSize), fishSprite);
        }

        GUI.color = new Color(1, 1, 1, alpha);

        float textX = popupX + 78;

        // Rarity label at top
        GUIStyle rarityStyle = new GUIStyle();
        rarityStyle.fontSize = 11;
        rarityStyle.fontStyle = FontStyle.Bold;
        rarityStyle.normal.textColor = rarityCol;
        string rarityName = catchPopupFish.rarity.ToString().ToUpper();
        GUI.Label(new Rect(textX, popupY + 10, 150, 16), rarityName, rarityStyle);

        // Fish name - larger and bolder
        GUIStyle nameStyle = new GUIStyle();
        nameStyle.fontSize = 16;
        nameStyle.fontStyle = FontStyle.Bold;
        nameStyle.normal.textColor = Color.white;
        nameStyle.wordWrap = true;
        GUI.Label(new Rect(textX, popupY + 28, 150, 36), catchPopupFish.fishName, nameStyle);

        // Get XP value for this fish
        int xpValue = LevelingSystem.GetFishXP(catchPopupFish.rarity);

        // Gold value with casino multiplier
        GUIStyle goldStyle = new GUIStyle();
        goldStyle.fontSize = 13;
        goldStyle.fontStyle = FontStyle.Bold;
        // Color based on multiplier (green for profit, red for loss)
        if (currentMultiplier >= 2.0f)
            goldStyle.normal.textColor = new Color(1f, 0.85f, 0.2f); // Golden for big wins
        else if (currentMultiplier >= 1.0f)
            goldStyle.normal.textColor = new Color(0.5f, 0.9f, 0.5f); // Green for profit
        else
            goldStyle.normal.textColor = new Color(0.9f, 0.6f, 0.4f); // Orange for loss
        GUI.Label(new Rect(textX, popupY + 72, 85, 20), $"+{currentCasinoGoldValue}g", goldStyle);

        // Multiplier display
        GUIStyle multStyle = new GUIStyle();
        multStyle.fontSize = 11;
        multStyle.fontStyle = FontStyle.Bold;
        if (currentWasJackpot)
            multStyle.normal.textColor = new Color(1f, 0.85f, 0.2f); // Golden for jackpot
        else if (currentMultiplier >= 1.0f)
            multStyle.normal.textColor = new Color(0.5f, 0.9f, 0.5f);
        else
            multStyle.normal.textColor = new Color(0.8f, 0.5f, 0.4f);
        string multText = currentWasJackpot ? $"{currentMultiplier:F1}x!" : $"{currentMultiplier:F1}x";
        GUI.Label(new Rect(textX + 75, popupY + 74, 50, 16), multText, multStyle);

        // XP value
        GUIStyle xpStyle = new GUIStyle();
        xpStyle.fontSize = 13;
        xpStyle.fontStyle = FontStyle.Bold;
        xpStyle.normal.textColor = new Color(0.4f, 0.9f, 1f);
        GUI.Label(new Rect(textX, popupY + 90, 75, 20), $"+{xpValue} XP", xpStyle);

        // "CAUGHT!" banner - show JACKPOT for big multipliers
        GUIStyle caughtStyle = new GUIStyle();
        caughtStyle.fontSize = 12;
        caughtStyle.fontStyle = FontStyle.Bold;
        caughtStyle.alignment = TextAnchor.MiddleCenter;
        if (currentWasJackpot)
        {
            caughtStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
            GUI.Label(new Rect(popupX, popupY + 110, popupWidth, 20), "JACKPOT!", caughtStyle);
        }
        else
        {
            caughtStyle.normal.textColor = new Color(0.6f, 0.8f, 0.6f);
            GUI.Label(new Rect(popupX, popupY + 110, popupWidth, 20), "~ CAUGHT! ~", caughtStyle);
        }

        GUI.color = Color.white;

        // Clean up only the dynamically created border texture
        Object.Destroy(borderTex);

        // Draw bottle popup if active
        DrawBottlePopup();
    }

    void DrawCasinoSessionTracker()
    {
        if (CasinoOddsManager.Instance == null) return;
        if (!MainMenu.GameStarted) return;

        // Session tracker in top-left corner
        float panelWidth = 160;
        float panelHeight = 85;
        float panelX = 10;
        float panelY = 10;

        // Semi-transparent background
        Texture2D bgTex = new Texture2D(1, 1);
        bgTex.SetPixel(0, 0, new Color(0.05f, 0.08f, 0.12f, 0.75f));
        bgTex.Apply();
        GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, panelHeight), bgTex);

        // Border
        Texture2D borderTex = new Texture2D(1, 1);
        borderTex.SetPixel(0, 0, new Color(0.3f, 0.5f, 0.3f));
        borderTex.Apply();
        GUI.DrawTexture(new Rect(panelX, panelY, panelWidth, 2), borderTex);
        GUI.DrawTexture(new Rect(panelX, panelY + panelHeight - 2, panelWidth, 2), borderTex);
        GUI.DrawTexture(new Rect(panelX, panelY, 2, panelHeight), borderTex);
        GUI.DrawTexture(new Rect(panelX + panelWidth - 2, panelY, 2, panelHeight), borderTex);

        // Title
        GUIStyle titleStyle = new GUIStyle();
        titleStyle.fontSize = 11;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(0.8f, 0.9f, 0.8f);
        titleStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(panelX, panelY + 4, panelWidth, 16), "CASINO SESSION", titleStyle);

        // Stats
        GUIStyle statStyle = new GUIStyle();
        statStyle.fontSize = 10;
        statStyle.normal.textColor = Color.white;

        int spent = CasinoOddsManager.Instance.GetSessionGoldSpent();
        int earned = CasinoOddsManager.Instance.GetSessionGoldEarned();
        int netPL = CasinoOddsManager.Instance.GetNetProfitLoss();
        int catches = CasinoOddsManager.Instance.GetSessionCatchCount();

        // Entry cost display
        statStyle.normal.textColor = new Color(0.8f, 0.6f, 0.4f);
        GUI.Label(new Rect(panelX + 8, panelY + 22, panelWidth - 16, 14), $"Spent: {spent}g", statStyle);

        // Earned display
        statStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);
        GUI.Label(new Rect(panelX + 8, panelY + 36, panelWidth - 16, 14), $"Earned: {earned}g", statStyle);

        // Net profit/loss - green for profit, red for loss
        if (netPL >= 0)
            statStyle.normal.textColor = new Color(0.4f, 0.9f, 0.4f);
        else
            statStyle.normal.textColor = new Color(0.9f, 0.4f, 0.4f);
        string sign = netPL >= 0 ? "+" : "";
        GUI.Label(new Rect(panelX + 8, panelY + 50, panelWidth - 16, 14), $"Net: {sign}{netPL}g", statStyle);

        // Catches and jackpots
        statStyle.normal.textColor = new Color(0.7f, 0.8f, 0.9f);
        int jackpots = CasinoOddsManager.Instance.GetJackpotCount();
        GUI.Label(new Rect(panelX + 8, panelY + 64, panelWidth - 16, 14), $"Catches: {catches} | Jackpots: {jackpots}", statStyle);

        // Cleanup
        Object.Destroy(bgTex);
        Object.Destroy(borderTex);
    }

    void DrawBottlePopup()
    {
        if (!showingBottlePopup || string.IsNullOrEmpty(bottleRewardText)) return;

        // Bottle popup at top-center of screen
        float popupWidth = 300;
        float popupHeight = 80;
        float popupX = (Screen.width - popupWidth) / 2;
        float popupY = 50;

        // Fade based on remaining time
        float alpha = Mathf.Clamp01(bottlePopupTimer / 0.5f);
        GUI.color = new Color(1, 1, 1, alpha);

        // Background (use cached texture)
        GUI.DrawTexture(new Rect(popupX, popupY, popupWidth, popupHeight), bottleBgTex);

        // Border with bottle color (use cached texture)
        Texture2D borderTex = bottleBorderTex;
        GUI.DrawTexture(new Rect(popupX, popupY, popupWidth, 4), borderTex);
        GUI.DrawTexture(new Rect(popupX, popupY + popupHeight - 4, popupWidth, 4), borderTex);
        GUI.DrawTexture(new Rect(popupX, popupY, 4, popupHeight), borderTex);
        GUI.DrawTexture(new Rect(popupX + popupWidth - 4, popupY, 4, popupHeight), borderTex);

        // "BOTTLE FOUND!" header
        GUIStyle headerStyle = new GUIStyle();
        headerStyle.fontSize = 16;
        headerStyle.fontStyle = FontStyle.Bold;
        headerStyle.normal.textColor = new Color(0.4f, 0.9f, 1f);
        headerStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(popupX, popupY + 10, popupWidth, 25), "BOTTLE FOUND!", headerStyle);

        // Reward text
        GUIStyle rewardStyle = new GUIStyle();
        rewardStyle.fontSize = 14;
        rewardStyle.fontStyle = FontStyle.Bold;
        rewardStyle.normal.textColor = bottleRewardColor;
        rewardStyle.alignment = TextAnchor.MiddleCenter;
        rewardStyle.wordWrap = true;
        GUI.Label(new Rect(popupX + 10, popupY + 38, popupWidth - 20, 35), bottleRewardText, rewardStyle);

        GUI.color = Color.white;

        // No cleanup needed - using cached textures
    }

    void DrawJackpotPopup()
    {
        if (!showingJackpot) return;

        // MASSIVE full-screen jackpot announcement
        float popupWidth = 600;
        float popupHeight = 250;
        float popupX = (Screen.width - popupWidth) / 2;
        float popupY = (Screen.height - popupHeight) / 2;

        // Pulsing effect based on time
        float pulseScale = 1f + Mathf.Sin(Time.time * 8f) * 0.1f;
        float alpha = Mathf.Clamp01(jackpotTimer / 0.5f);

        // Outer glow effect
        GUI.color = new Color(1f, 0.85f, 0f, alpha * 0.3f);
        float glowSize = 30f;
        GUI.DrawTexture(new Rect(popupX - glowSize, popupY - glowSize, popupWidth + glowSize * 2, popupHeight + glowSize * 2), Texture2D.whiteTexture);

        // Main background
        GUI.color = new Color(0.1f, 0.05f, 0.05f, alpha * 0.95f);
        GUI.DrawTexture(new Rect(popupX, popupY, popupWidth, popupHeight), Texture2D.whiteTexture);

        // Golden border with pulse
        GUI.color = new Color(1f, 0.85f, 0f, alpha);
        float borderWidth = 8f * pulseScale;
        GUI.DrawTexture(new Rect(popupX, popupY, popupWidth, borderWidth), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(popupX, popupY + popupHeight - borderWidth, popupWidth, borderWidth), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(popupX, popupY, borderWidth, popupHeight), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(popupX + popupWidth - borderWidth, popupY, borderWidth, popupHeight), Texture2D.whiteTexture);

        // JACKPOT header with massive pulsing text
        GUIStyle jackpotStyle = new GUIStyle();
        jackpotStyle.fontSize = (int)(72 * pulseScale);
        jackpotStyle.fontStyle = FontStyle.Bold;
        jackpotStyle.normal.textColor = new Color(1f, 0.85f, 0f, alpha);
        jackpotStyle.alignment = TextAnchor.MiddleCenter;

        // Shadow effect for header
        GUI.color = new Color(0, 0, 0, alpha * 0.5f);
        GUI.Label(new Rect(popupX + 5, popupY + 25, popupWidth, 80), "JACKPOT!", jackpotStyle);
        GUI.color = new Color(1f, 0.85f, 0f, alpha);
        GUI.Label(new Rect(popupX, popupY + 20, popupWidth, 80), "JACKPOT!", jackpotStyle);

        // 1,000,000 GOLD text
        GUIStyle goldStyle = new GUIStyle();
        goldStyle.fontSize = (int)(48 * pulseScale);
        goldStyle.fontStyle = FontStyle.Bold;
        goldStyle.normal.textColor = new Color(1f, 1f, 0.5f, alpha);
        goldStyle.alignment = TextAnchor.MiddleCenter;

        // Shadow for gold amount
        GUI.color = new Color(0, 0, 0, alpha * 0.5f);
        GUI.Label(new Rect(popupX + 3, popupY + 108, popupWidth, 60), "1,000,000 GOLD!", goldStyle);
        GUI.color = new Color(1f, 1f, 0.5f, alpha);
        GUI.Label(new Rect(popupX, popupY + 105, popupWidth, 60), "1,000,000 GOLD!", goldStyle);

        // Congratulations message
        GUIStyle congrats = new GUIStyle();
        congrats.fontSize = 24;
        congrats.fontStyle = FontStyle.Bold;
        congrats.normal.textColor = new Color(0.8f, 0.8f, 1f, alpha);
        congrats.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(popupX, popupY + 175, popupWidth, 40), "YOU WON THE JACKPOT!", congrats);

        // Rarity indicator
        GUIStyle rarityStyle = new GUIStyle();
        rarityStyle.fontSize = 14;
        rarityStyle.normal.textColor = new Color(0.7f, 0.7f, 0.7f, alpha * 0.7f);
        rarityStyle.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(popupX, popupY + 210, popupWidth, 30), "1 in 100,000 chance!", rarityStyle);

        GUI.color = Color.white;

        // Update timer
        jackpotTimer -= Time.deltaTime;
        if (jackpotTimer <= 0)
        {
            showingJackpot = false;
        }
    }

    IEnumerator SpawnCoin(Vector3 basePos, float delay)
    {
        yield return new WaitForSeconds(delay);

        GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        coin.name = "Coin";
        coin.transform.position = basePos + new Vector3(Random.Range(-0.3f, 0.3f), 0, Random.Range(-0.3f, 0.3f));
        coin.transform.localScale = new Vector3(0.2f, 0.03f, 0.2f);
        Object.Destroy(coin.GetComponent<Collider>());

        Material coinMat = new Material(Shader.Find("Standard"));
        coinMat.color = new Color(1f, 0.85f, 0f);
        coinMat.SetFloat("_Metallic", 0.9f);
        coinMat.SetFloat("_Glossiness", 0.8f);
        coin.GetComponent<Renderer>().material = coinMat;

        // Animate coin flying up and towards player
        Vector3 startPos = coin.transform.position;
        // Use cached player reference for performance
        Vector3 endPos = GameCache.IsPlayerValid() ? GameCache.Player.position + Vector3.up * 1.5f : startPos + Vector3.up * 2f;

        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime * 2.5f;

            Vector3 pos = Vector3.Lerp(startPos, endPos, t);
            pos.y += Mathf.Sin(t * Mathf.PI) * 1.5f;
            coin.transform.position = pos;

            coin.transform.Rotate(Vector3.up * 720 * Time.deltaTime);
            coin.transform.Rotate(Vector3.right * 360 * Time.deltaTime);

            yield return null;
        }

        Destroy(coin);
    }

    IEnumerator ResetCooldown()
    {
        yield return new WaitForSeconds(0.5f);
        canFish = true;
    }

    // Get rod tier bonus for special fish chances
    // Rod upgrade system removed - always returns 0
    float GetRodTierBonus()
    {
        return 0f; // No rod bonuses - only Basic Rod exists
    }

    FishData GetRandomFish()
    {
        float rodBonus = GetRodTierBonus();

        // Marlin's Luck buff - +50% rare fish chance
        float buffBonus = 0f;
        if (FishBuffSystem.Instance != null)
        {
            buffBonus = FishBuffSystem.Instance.GetRareFishBonus();
        }

        // Fishing Pool bonus - +50% for rare fish when bobber is in pool
        float poolBonus = 0f;
        if (FishingPoolSystem.Instance != null && GameCache.IsPlayerValid())
        {
            FishingRodAnimator rodAnimator = GameCache.PlayerObject.GetComponent<FishingRodAnimator>();
            if (rodAnimator != null && rodAnimator.IsLineOut())
            {
                Vector3 bobberPos = rodAnimator.GetBobberPosition();
                if (FishingPoolSystem.Instance.IsInFishingPool(bobberPos))
                {
                    poolBonus = 0.5f; // +50% bonus
                    Debug.Log("FISHING POOL BONUS ACTIVE! +50% rare fish chance!");
                }
            }
        }

        // Combine all bonuses
        float totalRareBonus = rodBonus + buffBonus + poolBonus;

        // ========== ULTIMATE LOOT TABLE: GOLDEN STARFISH (0.01% chance) ==========
        // This is checked separately from the main pool!
        float ultimateChance = ULTIMATE_FISH_CHANCE * (1f + totalRareBonus);
        if (Random.Range(0f, 100f) < ultimateChance)
        {
            FishData starfish = fishDatabase.Find(f => f.id == "golden_starfish");
            if (starfish != null)
            {
                Debug.Log("!!! ULTIMATE CATCH - GOLDEN STARFISH !!! (0.01% chance!)");
                return starfish;
            }
        }

        // ========== MAIN FISH SELECTION (Weighted Pool) ==========
        // All fish including Rare/Epic buff fish are in the weighted pool now

        // Apply luck bonus - increases rare fish chances
        float luckBonus = UIManager.Instance != null ? UIManager.Instance.GetLuckBonus() : 0f;

        // Get cast distance bonus - longer casts = better fish
        float distanceBonus = 0f;
        // Use cached player reference for performance
        if (GameCache.IsPlayerValid())
        {
            FishingRodAnimator rodAnimator = GameCache.PlayerObject.GetComponent<FishingRodAnimator>();
            if (rodAnimator != null)
            {
                // Cast distance ranges from ~6 to ~25
                // Convert to bonus: 0 at 6m, 0.5 at 25m
                float castDist = rodAnimator.LastCastDistance;
                distanceBonus = Mathf.Clamp01((castDist - 6f) / 38f) * 0.5f;
            }
        }

        float totalBonus = luckBonus + distanceBonus;

        // Adjust weights based on luck and distance
        float totalWeight = 0f;
        List<float> adjustedWeights = new List<float>();

        foreach (var fish in fishDatabase)
        {
            // Skip special items (tackle box has 0 weight)
            if (fish.weight <= 0f)
            {
                adjustedWeights.Add(0f);
                continue;
            }

            float adjustedWeight = fish.weight;

            if (fish.rarity == Rarity.Common)
                adjustedWeight *= (1f - totalBonus * 0.8f); // Much less common fish with good casts
            else if (fish.rarity == Rarity.Uncommon)
                adjustedWeight *= (1f - totalBonus * 0.3f);
            else if (fish.rarity == Rarity.Rare || fish.rarity == Rarity.Epic)
                adjustedWeight *= (1f + totalBonus * 3f + poolBonus * 1.5f); // Pool bonus for rare+
            else if (fish.rarity == Rarity.Legendary || fish.rarity == Rarity.Mythic)
                adjustedWeight *= (1f + totalBonus * 5f + poolBonus * 2f); // Extra pool bonus for legendary

            adjustedWeights.Add(adjustedWeight);
            totalWeight += adjustedWeight;
        }

        float random = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        for (int i = 0; i < fishDatabase.Count; i++)
        {
            cumulative += adjustedWeights[i];
            if (random <= cumulative) return fishDatabase[i];
        }
        return fishDatabase[0];
    }

    public Color GetRarityColor(Rarity rarity)
    {
        switch (rarity)
        {
            case Rarity.Common: return Color.gray;
            case Rarity.Uncommon: return Color.green;
            case Rarity.Rare: return Color.blue;
            case Rarity.Epic: return new Color(0.6f, 0.2f, 0.8f);
            case Rarity.Legendary: return new Color(1f, 0.8f, 0f);
            case Rarity.Mythic: return new Color(1f, 0.3f, 0.3f);
            default: return Color.white;
        }
    }
}

// Helper component to store confetti velocity data
public class ConfettiData : MonoBehaviour
{
    public Vector3 velocity;
    public Vector3 rotationSpeed;
}
