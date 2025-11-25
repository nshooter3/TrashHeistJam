using System;
using System.Collections.Generic;

using Quantum;

using UnityEngine;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Utilities;

public enum THAudioType
{
    None = 0,
    BackgroundMusic = 1,
    VoiceOver = 2,
    SoundEffect = 3,
}

[CreateAssetMenu(fileName = "AudioDataSO", menuName = "Trash Heist/Scriptable Objects/Audio/Audio Data", order = 1)]
public class AudioDataSO : ScriptableObject
{
    public THAudioSO defaultAudioPlayerSettings;
    
    public SerializedDictionary<string, THAudioSO> THAudioByID;

    public bool TryGetAudioDataFromID(string id, out THAudioSO audioSO) 
        => THAudioByID.TryGetValue(id, out audioSO);
}
