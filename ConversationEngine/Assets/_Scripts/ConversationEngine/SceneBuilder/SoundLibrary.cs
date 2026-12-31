using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace ConversationEngine.SceneBuilder
{
    [System.Serializable]
    public class SoundLibraryEntry
    {
        public string Id;
        public UnityEngine.Object SoundObject;
        public string AudioType;
    }
    public class SoundLibrary : MonoBehaviour
    {
        #region Sound Data
        [SerializeField] private List<SoundLibraryEntry> entries = new List<SoundLibraryEntry>();
        #endregion

        #region Setup
        public void SetEntries(List<SoundLibraryEntry> values)
        {
            entries = values ?? new List<SoundLibraryEntry>();
        }
        #endregion

        #region Access
        public List<SoundLibraryEntry> GetEntries()
        {
            return entries;
        }
        public SoundLibraryEntry GetEntryById(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || entries == null) return null;
            return entries.FirstOrDefault(x => x != null && string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
        }
        #endregion
    }
}
