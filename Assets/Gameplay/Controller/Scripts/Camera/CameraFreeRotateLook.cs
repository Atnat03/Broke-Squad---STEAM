using Gameplay.Controller;
using Gameplay.PlayerData;
using UnityEngine;

public class CameraFreeRotateLook : MonoBehaviour
{
    public const string Key = "MouseSensitivity";
    
    [SerializeField] PlayerInput _playerInput;
    
    void OnEnable()
    {
        _playerInput.OnMouseMovement += UpdateRotation;
    }
    
    void OnDisable()
    {
        _playerInput.OnMouseMovement -= UpdateRotation;
    }


    private void UpdateRotation(Vector2 input)
    {
        float rotationY = input.x * PlayerSettingsStoring.Data.mouseSensitivity;

        transform.Rotate(0f, rotationY, 0f, Space.Self);
    }
}
