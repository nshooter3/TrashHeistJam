using System.Collections.Generic;
using System.Linq;
using UnityEngine;

using Sirenix.OdinInspector;

using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Extensions;
using Devhouse.Tools.Logging;
using Devhouse.Tools.Utilities;

public class TrashHeistAudioController : Singleton<TrashHeistAudioController>
{
    #region Variables

    [Title("Settings")] 
    
    [SerializeField] 
    private AudioDataSO audioDataSO;
    
    [SerializeField] 
    private GameObject audioPoolParent;

    [SerializeField, AssetsOnly] 
    private GameObject audioPlayerPrefab;
    
    [SerializeField] 
    private int maxAudioPoolSize;
    
    [Title("Preview")]
    
    [SerializeField, ReadOnly]
    private List<TrashHeistAudioPlayer> allAudioSources;
    
    [SerializeField, ReadOnly]
    private List<TrashHeistAudioPlayer> availableAudioSources;
    
    #endregion
    #region Unity Methods
    
    
    
    #endregion
    #region Core Methods

    [Button("Play Audio by ID")]
    public void PlayAudio(string audioID, float fadeDuration, float volume)
    {
        if (!audioDataSO)
        {
            ConsoleLog.LogError($"AudioDataSO.Instance is null, audio player will not reset settings");
            return;
        }

        if (!audioDataSO.TryGetAudioDataFromID(audioID, out THAudioSO audioSO))
        {
            ConsoleLog.LogError($"Could not find audio data with ID \"{audioID}\", audio will not play");
            return;
        }

        PlayAudio(audioSO, fadeDuration, volume);
    }

    [Button("Play Audio by SO")]
    public void PlayAudio(THAudioSO audioSO, float fadeDuration, float volume)
    {
        if (!TryGetAnAudioSource(out TrashHeistAudioPlayer audioPlayer))
        {
            ConsoleLog.LogError($"Could not find or spawn an audio player, audio will not be played");
            return;
        }

        if(availableAudioSources.Contains(audioPlayer))
            availableAudioSources.Remove(audioPlayer);
        
        audioPlayer.PlayAudio(audioSO, fadeDuration, volume);
    }

    [Button("Stop Audio by ID")]
    public void StopAudio(string audioID, float fadeDuration)
    {
        if (!TryGetAudioPlayerPlayingSoundID(audioID, out TrashHeistAudioPlayer audioPlayer))
        {
            ConsoleLog.LogError($"Could not find audio player playing audio with ID \"{audioID}\", audio will not be stopped");
            return;
        }
        
        audioPlayer.StopAudio(true, fadeDuration);
    }

    public void SetAudioPlayerAsAvailable(TrashHeistAudioPlayer audioPlayer)
    {
        if(!availableAudioSources.Contains(audioPlayer))
            availableAudioSources.Add(audioPlayer);
    }

    #endregion
    #region Helpers

    private bool TryGetAnAudioSource(out TrashHeistAudioPlayer audioPlayer)
    {
        audioPlayer = null;
            
        if (TryGetAPooledAudioSource(out audioPlayer))
        {
            return true;
        }
        
        if (TrySpawnAnAudioSource(out audioPlayer))
        {
            return true;
        }
        
        return false;
    }

    private bool TryGetAPooledAudioSource(out TrashHeistAudioPlayer audioPlayer)
    {
        audioPlayer = null;
        object ap = availableAudioSources.ElementAtOrNull(0);

        if (ap == null)
            return false;
            
        audioPlayer = (TrashHeistAudioPlayer)ap;

        return true;
    }

    private bool TrySpawnAnAudioSource(out TrashHeistAudioPlayer audioPlayer)
    {
        audioPlayer = null;
        
        if(allAudioSources.Count >= maxAudioPoolSize)
        {
            return false;
        }

        audioPlayer = Instantiate(audioPlayerPrefab, audioPoolParent.transform).GetComponent<TrashHeistAudioPlayer>();

        allAudioSources.Add(audioPlayer);
        
        return true;
    }

    private bool TryGetAudioPlayerPlayingSoundID(string audioID, out TrashHeistAudioPlayer audioPlayer)
    {
        audioPlayer = null;

        foreach (TrashHeistAudioPlayer player in allAudioSources)
        {
            if (player.AudioID == audioID)
            {
                audioPlayer = player;
                return true;
            }
        }

        return false;
    }

    [Button("Play Audio by ID (With Pitch)")]
    public void PlayAudioWithPitch(string audioID, float fadeDuration, float volume, float pitch)
    {
        if (!audioDataSO)
        {
            ConsoleLog.LogError($"AudioDataSO.Instance is null, cannot play audio with pitch override");
            return;
        }

        if (!audioDataSO.TryGetAudioDataFromID(audioID, out THAudioSO audioSO))
        {
            ConsoleLog.LogError($"Could not find audio data with ID \"{audioID}\", audio will not play");
            return;
        }

        PlayAudioWithPitch(audioSO, fadeDuration, volume, pitch);
    }

    [Button("Play Audio by SO (With Pitch)")]
    public void PlayAudioWithPitch(THAudioSO audioSO, float fadeDuration, float volume, float pitch)
    {
        if (!TryGetAnAudioSource(out TrashHeistAudioPlayer audioPlayer))
        {
            ConsoleLog.LogError($"Could not find or spawn an audio player, audio will not be played");
            return;
        }

        if (availableAudioSources.Contains(audioPlayer))
            availableAudioSources.Remove(audioPlayer);

        audioPlayer.PlayAudioWithPitch(audioSO, fadeDuration, volume, pitch);
    }

    public bool TryGetAudioDataFromID(string audioID, out THAudioSO audioSO)
    {
        audioSO = null;
        if (!audioDataSO) return false;
        return audioDataSO.TryGetAudioDataFromID(audioID, out audioSO);
    }

    public float GetClipLength(string audioID)
    {
        if (TryGetAudioDataFromID(audioID, out var so) && so.sourceSettings.audioClip != null)
            return so.sourceSettings.audioClip.length;
        return 0f;
    }


    #endregion
}
