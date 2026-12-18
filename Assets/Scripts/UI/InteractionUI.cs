using UnityEngine;
using UnityEngine.UI;

public class InteractionUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button interactButton;
    [SerializeField] private Camera targetCamera;

    [Header("Positioning")]
    [SerializeField] private bool followAnchor = true;
    [SerializeField] private Vector3 screenOffset = new Vector3(0f, 35f, 0f);
    [SerializeField] private float edgePadding = 50f;

    private Interactable currentTarget;
    private PlayerController currentPlayer;

    private void Awake()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (interactButton != null)
        {
            interactButton.onClick.AddListener(OnInteractButtonClicked);
            interactButton.gameObject.SetActive(false);
        }
    }

    public void Show(Interactable target, PlayerController player)
    {
        currentTarget = target;
        currentPlayer = player;
        UpdateButtonVisual();
    }

    public void Hide(Interactable target)
    {
        if (currentTarget != target) return;

        currentTarget = null;
        currentPlayer = null;
        if (interactButton != null)
            interactButton.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        UpdateButtonVisual();
    }

    private void UpdateButtonVisual()
    {
        if (interactButton == null) return;

        bool shouldShow = currentTarget != null &&
                          currentTarget.CanBeUsed &&
                          currentPlayer != null &&
                          currentPlayer.CanInteract;

        if (!shouldShow)
        {
            if (interactButton.gameObject.activeSelf)
                interactButton.gameObject.SetActive(false);
            return;
        }

        if (followAnchor && targetCamera != null)
        {
            Vector3 screenPos = targetCamera.WorldToScreenPoint(currentTarget.PromptAnchor.position);
            if (screenPos.z <= 0f)
            {
                if (interactButton.gameObject.activeSelf)
                    interactButton.gameObject.SetActive(false);
                return;
            }

            screenPos += screenOffset;
            screenPos.x = Mathf.Clamp(screenPos.x, edgePadding, Screen.width - edgePadding);
            screenPos.y = Mathf.Clamp(screenPos.y, edgePadding, Screen.height - edgePadding);
            interactButton.transform.position = screenPos;
        }

        if (!interactButton.gameObject.activeSelf)
            interactButton.gameObject.SetActive(true);
    }

    private void OnInteractButtonClicked()
    {
        if (currentTarget == null || currentPlayer == null) return;

        currentTarget.Interact(currentPlayer);
    }

    private void OnDestroy()
    {
        if (interactButton != null)
            interactButton.onClick.RemoveListener(OnInteractButtonClicked);
    }
}