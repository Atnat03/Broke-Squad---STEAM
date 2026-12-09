using UnityEngine;

namespace Gameplay.Other
{
    public class EventInGame_Utils : MonoBehaviour
    {
        public static string GetPlayerNameWithColor(string playerName, int colorId)
        {
            switch (colorId)
            {
                case 0 : return "<color=red>" + playerName + "</color>";
                case 1 : return "<color=green>" + playerName + "</color>";
                case 2 : return "<color=blue>" + playerName + "</color>";
                case 3 : return "<color=yellow>" + playerName + "</color>";
                case 4 : return "<color=white>" + playerName + "</color>";
                case 5 : return "<color=black>" + playerName + "</color>";
                default: return playerName;
            }
        }
    }
}