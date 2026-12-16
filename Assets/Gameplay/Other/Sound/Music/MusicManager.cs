using System.Collections;
using Bus;
using Gameplay.IA;
using Gameplay.Items;
using MyPrint;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Audio;

namespace Gameplay.Other.Sound.Music
{
    public class MusicManager : NetworkBusListener
    {
        [Header("Music")]
        [SerializeField, Tooltip("0 = musique lockdown / 1 = musique goal / 2+ = musiques normales")] private AudioClip[] _musicList;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioMixerGroup _musicGroup;

        private bool _canChangeMusic = true;
        
        public override void OnNetworkSpawn()
        {
            if (_audioSource != null && _musicGroup != null)
                _audioSource.outputAudioMixerGroup = _musicGroup;
            
            if (!IsServer)
                return;

            

            ListenToEvent<OnGrabGoal_EVENT>(ChangeMusicToDangerous);
            ListenToEvent<OnLockDownStart_EVENT>(ChangeMusicToLockDown);
            ListenToEvent<OnLockDownEnd_EVENT>(_ => ChangeMusicToNormal());
            ListenToEvent<OnStartTheGame>(_ => StartMusic());
        }

        private void StartMusic()
        {
            PlayTheMusicClientRpc(Random.Range(2, _musicList.Length));

            StartCoroutine(MusicLoop());
        }

        private void ChangeMusicToDangerous(OnGrabGoal_EVENT data)
        {
            if (!_canChangeMusic) return;
            
            PlayTheMusicClientRpc(1);
            
            StartCoroutine(BufferingMusicChange());
        }

        private void ChangeMusicToNormal()
        {
            if (!_canChangeMusic) return;
            
            PlayTheMusicClientRpc(Random.Range(2, _musicList.Length));
            
            StartCoroutine(BufferingMusicChange());
        }

        private void ChangeMusicToLockDown(OnLockDownStart_EVENT data)
        {
            if (!_canChangeMusic) return;
            if (data.isGoal) return;
            
            PlayTheMusicClientRpc(0);

            StartCoroutine(BufferingMusicChange());
        }

        private IEnumerator BufferingMusicChange()
        {
            _canChangeMusic = false;
            
            yield return new WaitForSeconds(0.2f);

            _canChangeMusic = true;
        }

        [Rpc(SendTo.Everyone)]
        private void PlayTheMusicClientRpc(int idClip)
        {
            if (_musicList == null ||
                idClip < 0 ||
                idClip >= _musicList.Length)
                return;

            AudioClip clip = _musicList[idClip];

            if (clip == null || _audioSource == null)
                return;

            if (_audioSource.clip == clip && _audioSource.isPlaying)
                return;

            _audioSource.clip = clip;
            _audioSource.loop = idClip > 1;
            _audioSource.Play();
        }
        
        private IEnumerator MusicLoop()
        {
            while (true)
            {
                yield return null;

                if (_audioSource == null || _audioSource.clip == null)
                    continue;

                if (!_audioSource.isPlaying)
                {
                    if (System.Array.IndexOf(_musicList, _audioSource.clip) < 2)
                    {
                        int randomId = Random.Range(2, _musicList.Length);
                        PlayTheMusicClientRpc(randomId);
                    }
                }
            }
        }
    }
}