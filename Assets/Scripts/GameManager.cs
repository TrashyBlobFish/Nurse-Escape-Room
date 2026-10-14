using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    private void Awake()
    {
        // Make sure there is no duplicates
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);


    }

    public void StartGame()
    {
        // Add starting-game logic 
    }

    // Change to a scene using its name, used in the UI buttons
    public void ChangeScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // Pause the game, optionally show the pause menu UI, to acess options
    // this doesnt stop the game due to multiplayer but needs to stop input
    public void PauseGame()
    {
        
    }

    // Resume the game, exit the UI, and return control to the player
    public void ResumeGame()
    {
        
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
    Application.Quit();
#endif
    }
}
