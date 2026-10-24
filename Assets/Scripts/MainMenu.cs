using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public void StartPlaying()
    {
        SceneManager.LoadScene("Combined2");
    }
}
