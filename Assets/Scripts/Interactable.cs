using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider))]
public class Interactable : MonoBehaviour
{
    [Header("UI Prompt")]
    [Tooltip("Empty child placed at the center of the door/button where the icon floats.")]
    [SerializeField] private Transform promptAnchor;
    [SerializeField] private InteractionUI interactionUI;

    [Header("Behavior")]
    [SerializeField] private bool oneTimeUse = true;
    [Tooltip("Seconds to wait after starting Interact animation before hiding the door.")]
    [SerializeField] private float actionDelay = 0.2f;
    [SerializeField] private UnityEvent onInteract;

    private PlayerController playerInRange;
    private bool isUsed;
    private bool isActing;

    public Transform PromptAnchor => promptAnchor != null ? promptAnchor : transform;
    public bool CanBeUsed => !isActing && !(oneTimeUse && isUsed);

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        if (interactionUI == null)
            interactionUI = FindObjectOfType<InteractionUI>();
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        playerInRange = player;
        RefreshPrompt();
    }

    private void OnTriggerStay(Collider other)
    {
        if (playerInRange != null) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        playerInRange = player;
        RefreshPrompt();
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || player != playerInRange) return;

        playerInRange = null;
        if (interactionUI != null)
            interactionUI.Hide(this);
    }

    private void RefreshPrompt()
    {
        if (interactionUI == null || playerInRange == null) return;

        if (CanBeUsed && !playerInRange.IsDead)
            interactionUI.Show(this, playerInRange);
        else
            interactionUI.Hide(this);
    }

    public void Interact(PlayerController player)
    {
        if (!CanBeUsed || player == null || !player.CanInteract) return;

        StartCoroutine(InteractRoutine(player));
    }

    private IEnumerator InteractRoutine(PlayerController player)
    {
        isActing = true;
        if (oneTimeUse) isUsed = true;

        if (interactionUI != null)
            interactionUI.Hide(this);

        // Faces the anchor and plays Char9's Interact animation
        player.TriggerInteract(PromptAnchor.position);

        if (actionDelay > 0f)
            yield return new WaitForSeconds(actionDelay);

        onInteract?.Invoke();
        isActing = false;

        if (!oneTimeUse && playerInRange != null && !playerInRange.IsDead)
            RefreshPrompt();
    }

    private void OnDisable()
    {
        if (interactionUI != null)
            interactionUI.Hide(this);
    }
}