using Unity.Netcode;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;
    [System.Serializable]
    public class Stage
    {
        public string name;
        public Slot[] requiredSlots;      // all of these must hold the correct item
        public UnityEvent onComplete;     // runs on the server (open a door, spawn the next item...)
    }
    public Stage[] stages;
    public NetworkVariable<int> CurrentStage = new(0);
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

    public void ServerSlotChanged(Slot slot, bool solved)
    {
        if (!IsServer) return;
        Debug.Log($"[GameManager] '{slot.name}' solved={solved}");

        // Loop in case the next stage's slots were already solved
        while (CurrentStage.Value < stages.Length && StageSolved(stages[CurrentStage.Value]))
        {
            var done = stages[CurrentStage.Value];
            Debug.Log($"[GameManager] Stage '{done.name}' complete");
            CurrentStage.Value++;
            done.onComplete.Invoke();
        }
    }

    bool StageSolved(Stage stage)
    {
        if (stage.requiredSlots == null || stage.requiredSlots.Length == 0) return false;
        foreach (var s in stage.requiredSlots)
            if (s == null || !s.IsSolved.Value) return false;
        return true;
    }
}
