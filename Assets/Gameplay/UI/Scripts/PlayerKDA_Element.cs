using TMPro;
using UnityEngine;

public class PlayerKDA_Element : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TextMeshProUGUI _playerNameText;
    [SerializeField] private TextMeshProUGUI _killCountText;
    [SerializeField] private TextMeshProUGUI _deathCountText;
    [SerializeField] private TextMeshProUGUI _participationText;

    public void SetUp(string playerName, string killCount, string deathCount, string participationText)
    {
        _playerNameText.text = playerName;
        _killCountText.text = killCount;
        _deathCountText.text = deathCount;
        _participationText.text = participationText;
    }
}
