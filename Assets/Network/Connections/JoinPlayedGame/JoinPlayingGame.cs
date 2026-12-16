using MyPrint;
using TMPro;
using UnityEngine;

namespace Network.Connections.JoinPlayedGame
{
    public class JoinPlayingGame : MonoBehaviour
    {
        [SerializeField] private TMP_InputField inputField;
        
        public async void JoinAGame()
        {
            if (RelayManager.IsJoining) return;
            
            PlayerLocalData.instance.TypeConnection = ConnectionType.LateJoin;
            
            bool ok = await RelayManager.instance.JoinRelay(inputField.text);

            if (!ok)
            {
                ABPrint.Print("Can't join this game", ABColor.Red);
            }
        }
    }
}