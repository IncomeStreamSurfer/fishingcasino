using UnityEngine;

public class NPCInteraction : MonoBehaviour
{
    public static NPCInteraction Instance { get; private set; }

    public float interactionRange = 3f;
    public string npcName = "Old Captain";

    private bool isDialogOpen = false;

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
        // Add a collider for click detection if not present
        if (GetComponent<Collider>() == null)
        {
            CapsuleCollider col = gameObject.AddComponent<CapsuleCollider>();
            col.height = 2f;
            col.radius = 0.5f;
            col.center = new Vector3(0, 0, 0);
        }
    }

    void Update()
    {
        if (!MainMenu.GameStarted) return;

        // Check for left click on NPC
        if (Input.GetMouseButtonDown(0) && !isDialogOpen)
        {
            CheckForNPCClick();
        }

        // Close dialog with Escape
        if (Input.GetKeyDown(KeyCode.Escape) && isDialogOpen)
        {
            CloseDialog();
        }
    }

    void CheckForNPCClick()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f))
        {
            // Check if we clicked on this NPC
            if (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform))
            {
                // Check if player is close enough
                if (GameCache.IsPlayerValid())
                {
                    float distance = Vector3.Distance(GameCache.Player.position, transform.position);
                    if (distance <= interactionRange)
                    {
                        OpenDialog();
                    }
                    else
                    {
                        Debug.Log("Too far from NPC. Get closer!");
                        if (UIManager.Instance != null)
                        {
                            UIManager.Instance.ShowLootNotification("Get closer to the NPC!", new Color(1f, 0.8f, 0.3f));
                        }
                    }
                }
            }
        }
    }

    public void OpenDialog()
    {
        isDialogOpen = true;

        // Play NPC greeting voice sound
        if (IslandSoundManager.Instance != null)
        {
            IslandSoundManager.Instance.PlayNPCVoice();
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.OpenNPCDialog(npcName);
        }
        Debug.Log($"Opened dialog with {npcName}");
    }

    public void CloseDialog()
    {
        isDialogOpen = false;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseNPCDialog();
        }
    }

    public bool IsDialogOpen()
    {
        return isDialogOpen;
    }

    // Visual indicator when player is in range
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}
