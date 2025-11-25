using System;

using UnityEngine;
using UnityEngine.Audio;

[Serializable]
public class AudioSourceSettings
{
    public AudioClip audioClip;
    public AudioMixerGroup audioMixerGroup;
    
    public bool bypassEffects;
    public bool bypassListenerEffects;
    public bool bypassReverbZones;
    public bool playOnAwake;
    public bool loop;
    
    [Range(0, 256)]
    public int priority;
    [Range(0f, 1f)]
    public float volume;
    [Range(-3f, 3f)]
    public float pitch;
    [Range(-1f, 1f)]
    public float stereoPan;
    [Range(0f, 1f)]
    public float spatialBlend;
    [Range(0f, 1.1f)]
    public float reverbZoneMix;
}

[CreateAssetMenu(fileName = "THAudioSO", menuName = "Trash Heist/Scriptable Objects/Audio/TH Audio", order = 2)]
public class THAudioSO : ScriptableObject
{
    public string audioID;
    
    public THAudioType audioType;
    
    public AudioSourceSettings sourceSettings;

    public bool releaseAfterPlay = true;
}
