using System.Collections.Generic;
using UnityEngine;
namespace ConversationEngine.GameHelper
{
    public static class DictionaryHelper
    {
        [SerializeField] private static Dictionary<string, string> myDictionary = new Dictionary<string, string>();
        public static string getValueDict(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (myDictionary != null && myDictionary.ContainsKey(name))
            {
                return myDictionary[name];
            }
            return null;
        }
        public static void setValueDict(string name, string value)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            if (myDictionary == null) myDictionary = new Dictionary<string, string>();
            myDictionary[name] = value;
        }
    }
}