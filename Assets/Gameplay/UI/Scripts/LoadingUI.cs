using System.Collections;
using Bus;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public struct OnLoadingScreenAppear
{
    public bool IsVisible;
}

public class LoadingUI : MonoBusListener
{
    [SerializeField] private GameObject _loadingScreen;
    [SerializeField] private GameObject _cameraLoadingScreen;
    [SerializeField] private Animator _canvaAnimator;

    private NetworkManager _nm;
    private Coroutine _hideRoutine;
    
    private void Awake()
    {
        _loadingScreen.SetActive(false);
        _cameraLoadingScreen.SetActive(false);
        ListenToEvent<OnLoadingScreenAppear>(UpdateLoadingScreen); 
        
        
    }

    private void UpdateLoadingScreen(OnLoadingScreenAppear data)
    {
        if (data.IsVisible) 
            Show(); 
        else 
            Hide();
    }

    private void Show()
    {
        if (_hideRoutine != null)
        {
            StopCoroutine(_hideRoutine); _hideRoutine = null;
        }
        
        if(_canvaAnimator)
            _canvaAnimator.ResetTrigger("Disappear");
        _loadingScreen.SetActive(true);
        _cameraLoadingScreen.SetActive(true);
    }

    private void Hide()
    {
        if (!_loadingScreen.activeSelf || _hideRoutine != null) return;
        
        if(_canvaAnimator)
            _canvaAnimator.SetTrigger("Disappear");
        _hideRoutine = StartCoroutine(WaitBeforeDisable());
    }

    private IEnumerator WaitBeforeDisable()
    {
        yield return new WaitForSecondsRealtime(1);
        _loadingScreen.SetActive(false);
        _cameraLoadingScreen.SetActive(false);
        _hideRoutine = null;
    }
    
    private void Start()
    {
        _nm = NetworkManager.Singleton;
        if (_nm == null) return;

        _nm.OnClientStarted += HookSceneManager;
        _nm.OnClientStopped += UnhookSceneManager;
    }

    protected override void OnDestroy()
    {
        if (_nm == null) return;
        _nm.OnClientStarted -= HookSceneManager;
        _nm.OnClientStopped -= UnhookSceneManager;
        UnhookSceneManager(false);
    }

    private void HookSceneManager()
    {
        if (_nm.SceneManager == null) return;
        _nm.SceneManager.OnLoad -= OnSceneLoadStarted;
        _nm.SceneManager.OnLoad += OnSceneLoadStarted;
    }

    private void UnhookSceneManager(bool _)
    {
        if (_nm != null && _nm.SceneManager != null)
            _nm.SceneManager.OnLoad -= OnSceneLoadStarted;
    }

    private void OnSceneLoadStarted(ulong clientId, string sceneName, LoadSceneMode mode, AsyncOperation op)
    {
        if (clientId != _nm.LocalClientId) return;

        _loadingScreen.SetActive(true);
        _cameraLoadingScreen.SetActive(true);
    }
}