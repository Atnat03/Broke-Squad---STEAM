using System;
using System.Collections;
using Bus;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

public class CameraShake : NetworkBusListener
{
    private Coroutine _currentShake;
    public Vector3 CurrentOffset { get; private set; }

    
    public void Awake()
    {
        ListenToEvent<OnCameraShakeEvent>(Shake);
    }

    void Shake(OnCameraShakeEvent data)
    {
        if (data.PlayerClientId != OwnerClientId && !data.Everyone) return;
        
        if (_currentShake != null)
            StopCoroutine(_currentShake);
        
        _currentShake = StartCoroutine(Shaking(data.Duration, data.Magnitude));
    }

    IEnumerator Shaking(float duration, float magnitude)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            float falloff = 1f - (elapsed / duration);
            float m = magnitude * falloff;

            CurrentOffset = new Vector3(Random.Range(-1f, 1f) * m, Random.Range(-1f, 1f) * m, 0f);
            elapsed += Time.deltaTime;
            yield return null;
        }

        CurrentOffset = Vector3.zero;
        _currentShake = null;
    }
}

public struct OnCameraShakeEvent
{
    public ulong PlayerClientId;
    public float Duration;
    public float Magnitude;
    public bool Everyone;
}