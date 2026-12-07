using System;
using Bus;
using MyPrint;
using UnityEngine;

namespace Gameplay.Other
{
    public class MissionReport : MonoBusListener
    {
        private void OnEnable()
        {
            ListenToEvent<DisplayMissionReport_EVENT>(DisplayMissionReport);
        }

        private void DisplayMissionReport(DisplayMissionReport_EVENT data)
        {
            ABPrint.Print(data.EventInGameList.Count.ToString(), ABColor.Red);
            
            foreach (var report in data.EventInGameList)
            {
                ABPrint.Print(report.ID + " : " + report.Message.Value, ABColor.Orange);
            }
        }
    }
}