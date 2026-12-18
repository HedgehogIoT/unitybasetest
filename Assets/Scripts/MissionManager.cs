using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class MissionTask
{
    public string description;
    public bool isDone;
}

public class MissionManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private InteractionUI interactionUI;
    [SerializeField] private GameObject interactButton;

    [Header("UI Panels")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject missionPanel;
    [SerializeField] private Text missionListText;
    [SerializeField] private bool hideMissionPanelOnWin = true;

    [Header("Task List (put final goal LAST)")]
    [SerializeField] private string listHeader = "MISSION:";
    [SerializeField] private string pendingPrefix = "[ ] ";
    [SerializeField] private string donePrefix = "[x] ";
    [SerializeField] private Color pendingColor = Color.white;
    [SerializeField] private Color doneColor = new Color(0.45f, 0.95f, 0.55f);
    [SerializeField] private List<MissionTask> tasks = new List<MissionTask>();

    private bool isCompleted;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int JumpHash = Animator.StringToHash("Jump");

    public bool IsCompleted => isCompleted;

    private void Awake()
    {
        if (player == null)
            player = FindObjectOfType<PlayerController>();

        if (interactionUI == null)
            interactionUI = FindObjectOfType<InteractionUI>();

        if (winPanel != null)
            winPanel.SetActive(false);

        if (missionPanel != null)
            missionPanel.SetActive(true);

        if (missionListText != null)
            missionListText.supportRichText = true;

        for (int i = 0; i < tasks.Count; i++)
            tasks[i].isDone = false;

        RefreshTaskListUI();
        MovePlayerToSpawn();
    }

    private void MovePlayerToSpawn()
    {
        if (player == null || spawnPoint == null) return;

        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        player.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
        Physics.SyncTransforms();

        if (cc != null) cc.enabled = true;
    }

    // Call from Interactable.OnInteract() or MissionStepTrigger
    public void CompleteTask(int taskIndex)
    {
        if (isCompleted) return;
        if (taskIndex < 0 || taskIndex >= tasks.Count) return;
        if (tasks[taskIndex].isDone) return;

        tasks[taskIndex].isDone = true;
        RefreshTaskListUI();
    }

    public bool ArePreviousTasksDone()
    {
        if (tasks.Count <= 1) return true;

        for (int i = 0; i < tasks.Count - 1; i++)
        {
            if (!tasks[i].isDone)
                return false;
        }

        return true;
    }

    public void CompleteMission()
    {
        if (isCompleted) return;
        if (player != null && player.IsDead) return;

        isCompleted = true;

        // Mark final task (last item in list) as completed
        if (tasks.Count > 0)
        {
            tasks[tasks.Count - 1].isDone = true;
            RefreshTaskListUI();
        }

        if (hideMissionPanelOnWin && missionPanel != null)
            missionPanel.SetActive(false);

        if (interactionUI != null)
            interactionUI.enabled = false;

        if (interactButton != null)
            interactButton.SetActive(false);

        if (player != null)
        {
            Animator anim = player.GetComponent<Animator>();
            if (anim != null)
            {
                anim.ResetTrigger(JumpHash);
                anim.SetFloat(SpeedHash, 0f);
            }

            player.enabled = false;
        }

        if (winPanel != null)
            winPanel.SetActive(true);
    }

    public void RefreshTaskListUI()
    {
        if (missionListText == null) return;

        string pendingHex = ColorUtility.ToHtmlStringRGB(pendingColor);
        string doneHex = ColorUtility.ToHtmlStringRGB(doneColor);

        StringBuilder sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(listHeader))
            sb.AppendLine($"<b>{listHeader}</b>");

        for (int i = 0; i < tasks.Count; i++)
        {
            MissionTask task = tasks[i];
            if (task.isDone)
                sb.AppendLine($"<color=#{doneHex}>{donePrefix}{task.description}</color>");
            else
                sb.AppendLine($"<color=#{pendingHex}>{pendingPrefix}{task.description}</color>");
        }

        missionListText.text = sb.ToString().TrimEnd();
    }

    public void RestartMission()
    {
        Time.timeScale = 1f;

        Scene currentScene = SceneManager.GetActiveScene();
        if (currentScene.buildIndex >= 0)
            SceneManager.LoadScene(currentScene.buildIndex);
        else
            Debug.LogError($"Scene '{currentScene.name}' is missing in File -> Build Settings.");
    }
}