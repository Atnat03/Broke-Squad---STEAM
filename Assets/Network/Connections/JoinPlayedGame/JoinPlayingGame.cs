using System;
using MyPrint;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Network.Connections.JoinPlayedGame
{
    public class JoinPlayingGame : MonoBehaviour
    {
        [SerializeField] private TMP_InputField inputField;
        
        public async void JoinAGame()
        {
            if (RelayManager.IsJoining) return;
            
            bool ok = await RelayManager.instance.JoinRelay(inputField.text);

            if (!ok)
            {
                ABPrint.Print("Can't join this game", ABColor.Red);
            }
        }
    }
}