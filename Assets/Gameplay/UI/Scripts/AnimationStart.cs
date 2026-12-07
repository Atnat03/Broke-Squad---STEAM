using Bus;
using Gameplay.Other;
using UnityEngine;

namespace Gameplay.UI.Scripts
{
    public class AnimationStart : MonoBusListener
    {
        [SerializeField] private GameObject _animationUIForStart;
        
        public void OnEnable()
        {
            _animationUIForStart.SetActive(false);
            ListenToEvent<OnStartAnimationStart>(_ => _animationUIForStart.SetActive(true));
            ListenToEvent<OnStartTheGame>(_ => Destroy(gameObject));
        }
    }
}