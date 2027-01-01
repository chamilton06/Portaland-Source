using System.Collections.Generic;
using UnityEngine;

// one list of entries, every scene uses the same one
[CreateAssetMenu(fileName = "JournalDatabase", menuName = "Journal Database")]
public class JournalDatabase : ScriptableObject
{
    public List<JournalEntry> entries = new List<JournalEntry>();
}