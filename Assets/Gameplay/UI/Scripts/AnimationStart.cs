using Bus;
using Gameplay.Other;
using MyPrint;
using UnityEngine;

namespace Gameplay.UI.Scripts
{
    public class AnimationStart : MonoBusListener
    {
        [SerializeField] private GameObject _animationUIForStart;
        
        public void OnEnable()
        {
            ListenToEvent<OnStartAnimationStart>(_ =>
            {
                _animationUIForStart.SetActive(true);
            });
            ListenToEvent<OnStartTheGame>(_ => _animationUIForStart.SetActive(false));
        }
    }
}