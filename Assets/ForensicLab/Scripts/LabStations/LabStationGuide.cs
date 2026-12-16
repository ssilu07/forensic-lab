using System;
using ForensicLab.Core;
using UnityEngine;

namespace ForensicLab.LabStations
{
    public struct LabStationGuideSnapshot
    {
        public LabStationType station;
        public string stationTitle;
        public int activeStepIndex; // 0, 1, 2, or >= 3 when all steps complete
        public string[] stepTitles;
        public string whatIsHappening;
        public string whyDoesThisMatter;
        public Transform targetObject;
        public string targetActionHint;
    }

    public interface ILabStationGuided
    {
        LabStationGuideSnapshot GetGuideSnapshot();
        event Action OnGuideStateChanged;
    }
}
