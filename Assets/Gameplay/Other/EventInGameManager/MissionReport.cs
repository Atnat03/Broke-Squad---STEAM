using System;
using System.Collections;
using System.Collections.Generic;
using Bus;
using MyPrint;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Gameplay.Other
{
    public class MissionReport : MonoBusListener
    {
        [Header("UI")]
        [SerializeField] private MissionReportElement _reportPrefab;
        [SerializeField] private Transform _reportParent;

        [Header("Printing")] 
        [SerializeField] private float _printingStep = 0.2f;
        
        [Header("Sound")]
        [SerializeField] private AudioClip[] _audioClipTick;
        [SerializeField] private AudioClip _audioClipEndPrinting;
        [SerializeField] private AudioSource _source;

        public static Action OnFinishPrintingReport;
        
        private void OnEnable()
        {
            ListenToEvent<DisplayMissionReport_EVENT>(DisplayMissionReport);
        }

        private void DisplayMissionReport(DisplayMissionReport_EVENT data)
        {
            StartCoroutine(PrintingReportsRoutine(data.EventInGameList));
        }

        private IEnumerator PrintingReportsRoutine(NetworkList<EventInGame> list)
        {
            foreach (var report in list)
            {
                yield return new WaitForSeconds(_printingStep);
                
                _source.PlayOneShot(_audioClipTick[Random.Range(0, _audioClipTick.Length)]);
                
                MissionReportElement reportInstance = Instantiate(_reportPrefab, _reportParent);

                float minute = report.Time / 60;
                float second = report.Time % 60;
                
                string timerMessage = $"{minute:F0}:{second:F0}";
                
                reportInstance.SetUp(timerMessage, report.Message.Value);
            }
            
            yield return new WaitForSeconds(0.2f);
            
            _source.PlayOneShot(_audioClipEndPrinting);
            
            OnFinishPrintingReport?.Invoke();
        }
    }
}