using UnityEngine;
using UnityEngine.SceneManagement;

public class ResetSceneButton : MonoBehaviour
{
    public void ResetScene()
    {
        Time.timeScale = 1f;

        Scene currentScene = SceneManager.GetActiveScene();
        if (currentScene.buildIndex < 0)
        {
            Debug.LogError(
                $"Scene File -> Build Settings."
            );
            return;
        }

        SceneManager.LoadScene(currentScene.buildIndex);
    }
}