using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class MissionStepTrigger : MonoBehaviour
{
    [SerializeField] private MissionManager missionManager;
    [SerializeField] private int taskIndex = 1;

    private bool triggered;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        if (missionManager == null)
            missionManager = FindObjectOfType<MissionManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;

        if (missionManager != null)
        {
            triggered = true;
            missionManager.CompleteTask(taskIndex);
        }
    }
}