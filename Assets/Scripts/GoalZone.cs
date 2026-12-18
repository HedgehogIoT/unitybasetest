using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class GoalZone : MonoBehaviour
{
    [SerializeField] private MissionManager missionManager;
    [SerializeField] private bool requirePreviousTasks = false;

    private bool triggered;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        if (missionManager == null)
            missionManager = FindObjectOfType<MissionManager>();
    }

    private void OnTriggerEnter(Collider other)
    {
        TryComplete(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryComplete(other);
    }

    private void TryComplete(Collider other)
    {
        if (triggered) return;

        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;

        if (missionManager == null)
        {
            Debug.LogWarning("GoalZone: MissionManager is not assigned.", this);
            return;
        }

        if (requirePreviousTasks && !missionManager.ArePreviousTasksDone())
            return;

        triggered = true;
        missionManager.CompleteMission();
    }
}