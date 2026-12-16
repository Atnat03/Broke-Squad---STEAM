using Bus;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gameplay.UI
{
    public class MenuManager : MonoBusListener
    {
        [SerializeField] private string _hubSceneName = "HUB";
        
        public void Play()
        {
            SceneManager.LoadScene(_hubSceneName);
        }
        
        public void Quit() => Application.Quit();
    }
}