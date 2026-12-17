using System.Collections.Generic;
using Bus;
using Gameplay.Other;
using MyPrint;
using UnityEngine;

namespace Gameplay.UI
{
    public class PhotoAlbumView : MonoBusListener
    {
        private List<Sprite> _albumsSprites = new();
        
        [Header("UI")]
        [SerializeField] private AlbumPhoto_Element _photoPrefab;
        [SerializeField] private Transform _albumsParent;
        
        [Header("Popup")]
        [SerializeField] private GameObject _popupPrefab;
        [SerializeField] private Transform _popupParent;
        
        void OnEnable()
        {
            ListenToEvent<OnSendPhoto_EVENT>(AddPhoto);
            ListenToEvent<OnGameEnded_EVENT>(CreateAlbum);
        }

        private void CreateAlbum(OnGameEnded_EVENT data)
        {
            int n = 0;
            foreach (Sprite photo in _albumsSprites)
            {
                n++;
                
                AlbumPhoto_Element photoElement = Instantiate(_photoPrefab, _albumsParent);
                photoElement.Setup(photo, n, () =>
                {
                    Destroy(Instantiate(_popupPrefab, _popupParent), 2f);
                });
            }
        }

        private void AddPhoto(OnSendPhoto_EVENT data)
        {
            _albumsSprites.Add(data.Photo);
        }
    }
}