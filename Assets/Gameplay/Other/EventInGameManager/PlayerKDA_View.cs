using Bus;
using MyPrint;
using Unity.Netcode;
using UnityEngine;

namespace Gameplay.Other
{
    public class PlayerKDA_View : MonoBusListener
    {
        [Header("UI")]
        [SerializeField] private PlayerKDA_Element _kdaElementPrefab;
        [SerializeField] private Transform _playerKdaElementParent;
        
        private void OnEnable()
        {
            ListenToEvent<OnDisplayRecapDataPlayer_EVENT>(DisplayKDA);
        }

        private void DisplayKDA(OnDisplayRecapDataPlayer_EVENT data)
        {
            foreach (var player in data.PlayerDataInGameList)
            {
                PlayerKDA_Element kda = Instantiate(_kdaElementPrefab, _playerKdaElementParent);

                string percentage = "0%";

                if (data.MaxParticipation > 0)
                {
                    float percent = (float)player.Participation / data.MaxParticipation * 100f;
                    percentage = $"{percent:F1}%";
                }
                
                kda.SetUp(
                    player.PlayerName.Value, 
                    player.NumberKill.ToString(),
                    player.NumberDeath.ToString(),
                    percentage);
            }
        }
    }
}