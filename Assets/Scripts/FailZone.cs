using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public class FailZone : MonoBehaviour
{
    
    [SerializeField] private GameObject failPanel;
    [SerializeField] private float failDelay = 1.5f;
    [SerializeField] private bool autoReloadScene = false;
    [SerializeField] private UnityEvent onPlayerDied;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;

        if (failPanel != null)
            failPanel.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryKillPlayer(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryKillPlayer(other);
    }

    private void TryKillPlayer(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDead) return;

        player.TriggerDeath();
        onPlayerDied?.Invoke();

        if (failPanel != null || autoReloadScene)
            StartCoroutine(PostDeathRoutine());
    }

    private IEnumerator PostDeathRoutine()
    {
        if (failDelay > 0f)
            yield return new WaitForSeconds(failDelay);

        if (failPanel != null)
            failPanel.SetActive(true);

        if (autoReloadScene)
        {
            Time.timeScale = 1f;
            int buildIndex = SceneManager.GetActiveScene().buildIndex;
            if (buildIndex >= 0)
                SceneManager.LoadScene(buildIndex);
            else
                Debug.LogError("Scene File -> Build Settings.");
        }
    }
}