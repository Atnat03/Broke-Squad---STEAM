using System;
using System.Collections;
using Bus;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Gameplay.Items
{
    public class CreamPieModule_View : MonoBusListener
    {
        [SerializeField] private string _keyEvent = "CREAM_PIE_EVENT";

        [Header("UI")] 
        [SerializeField] private UnityEvent _onActivatePie;
        [SerializeField] private UnityEvent _onDesactivatePie;
        [SerializeField] private UnityEvent _onDesactivatePieAfterDelay;
        [SerializeField] private Image _creamPieImage;
        
        Coroutine _cooldownPie;
        
        private void OnEnable()
        {
            ListenToEvent<OnModuleDoAction_EVENT>(ActivatePie);
        }

        private void ActivatePie(OnModuleDoAction_EVENT data)
        {
            if (data.KeyEvent != _keyEvent) return;

            if(_cooldownPie != null)
                StopCoroutine(_cooldownPie);
         
            Color color = new Color(data.Position.x, data.Position.y, data.Position.z);
            
            _creamPieImage.color = color;
            
            _cooldownPie = StartCoroutine(CooldownPie(data.ValueF));
        }

        private IEnumerator CooldownPie(float duration)
        {
            _onActivatePie?.Invoke();
            
            yield return new WaitForSeconds(duration);
            
            _onDesactivatePie?.Invoke();
            
            yield return new WaitForSeconds(0.5f);
            
            _onDesactivatePieAfterDelay?.Invoke();
        }
    }
}