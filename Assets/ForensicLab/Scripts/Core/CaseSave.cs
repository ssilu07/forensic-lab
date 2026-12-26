using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForensicLab.Core
{
    /// <summary>A case in progress. Each case has its own save, so the player can switch between cases.</summary>
    [Serializable]
    public class CaseSave
    {
        public string caseId;
        public DifficultyMode mode;
        public int xp;
        public int combo;
        public int wrongAccusations;
        public int wrongGuesses;
        public int hints;
        public int quizCorrect;
        public int quizAttempted;
        public int quizBonusXp;
        public float elapsedSeconds;
        public List<string> collected = new List<string>();
        /// <summary>"evidenceId|suspectId"</summary>
        public List<string> analyzed = new List<string>();
        public List<string> brokenAlibis = new List<string>();
        public List<string> quizzes = new List<string>();
        /// <summary>"evidenceId|suspectId|1 if right"</summary>
        public List<string> links = new List<string>();
        public List<string> askedTopics = new List<string>();
        public List<string> rewardedEvidence = new List<string>();
        public List<string> motives = new List<string>();

        private static string Key(string caseId) => "ForensicLab_Save_" + caseId;

        public static bool Exists(string caseId) => PlayerPrefs.HasKey(Key(caseId));

        public static void Delete(string caseId) => PlayerPrefs.DeleteKey(Key(caseId));

        public void Store()
        {
            PlayerPrefs.SetString(Key(caseId), JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        /// <summary>The saved case, or null if there is none or it cannot be read.</summary>
        public static CaseSave Load(string caseId)
        {
            string json = PlayerPrefs.GetString(Key(caseId), string.Empty);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var save = JsonUtility.FromJson<CaseSave>(json);
                return save != null && save.caseId == caseId ? save : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}
