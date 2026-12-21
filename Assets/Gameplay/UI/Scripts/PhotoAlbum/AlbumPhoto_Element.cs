using System;
using Bus;
using UnityEngine;
using UnityEngine.UI;

namespace Gameplay.UI
{
    public class AlbumPhoto_Element : MonoBusListener
    {
        [SerializeField] private Image _photo;
        private int _numberPhoto;
        
        Action OnDownloadPhoto;
        
        public void Setup(Sprite sprite, int number, Action onDownloaded)
        {
            _photo.sprite = sprite;
            _numberPhoto = number;

            OnDownloadPhoto = onDownloaded;
        }
        
        public void DownloadPhoto()
        {
            DownloaderUtils.SaveSpriteAsPNG(_photo.sprite, "PhotoAlbum " + _numberPhoto);

            OnDownloadPhoto?.Invoke();
        }
    }
}