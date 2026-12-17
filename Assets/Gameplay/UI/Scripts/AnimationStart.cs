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
            /*ListenToEvent<OnStartAnimationStart>(_ =>
            {
                ABPrint.Print("Animation Start");
                _animationUIForStart.SetActive(true);
            });
            ListenToEvent<OnStartTheGame>(_ =>
            {
                ABPrint.Print("Start the game");
                _animationUIForStart.SetActive(false);
            });*/
        }
    }
}