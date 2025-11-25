using System;
using System.Collections;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.Logging;
using Sirenix.OdinInspector;
using UnityEngine;

public class TrashHeistAudioPlayer : MonoBehaviour
{
    #region Variables
    
    [Title("Settings")]
    
    [SerializeField] 
    private AudioDataSO audioDataSO;

    [SerializeField]
    private AudioSource audioSource;

    [Title("Preview")]
    
    [SerializeField] 
    private THAudioSO myData;

    private TaskRoutine waitingCoroutine;

    private TaskRoutine fadeCoroutine;
    //QUERIES

    public string AudioID => myData.audioID;

    #endregion
    #region Core Methods

    public void PlayAudio(THAudioSO audio, float fadeDuration, float volumeOverride)
    {
        if (audio.sourceSettings.audioClip == null)
        {
            ConsoleLog.LogError($"THAudioSO {audio.audioID} does not have an audio clip, audio will not play");
            return;
        }

        MatchAudioSourceSettings(audio);

        audioSource.volume *= volumeOverride;

        audioSource.Play();

        if (fadeCoroutine != null)
            fadeCoroutine.Cancel();

        fadeCoroutine = TaskRoutine.Start(FadeVolume(0f, audioSource.volume, fadeDuration));

        //no reason to listen for end if not doing anything there
        if (myData.releaseAfterPlay)
            waitingCoroutine = TaskRoutine.Start(WaitForAudioComplete());
    }

    public void StopAudio(bool releaseAudioPlayer = true, float fadeDuration = 1.5f)
    {
        if (waitingCoroutine != null)
        {
            waitingCoroutine.Cancel();
            waitingCoroutine = null;
        }

        if (fadeCoroutine != null)
            fadeCoroutine.Cancel();

        fadeCoroutine = TaskRoutine.Start(FadeOutAndStop(fadeDuration, releaseAudioPlayer));
    }

    private void OnAudioComplete()
    {
        if (myData.releaseAfterPlay)
        {
            ResetSettings();
            SetAudioPlayerAsAvaliable();
        }
    }

    #endregion
    #region Helpers

    private IEnumerator FadeVolume(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            audioSource.volume = Mathf.Lerp(from, to, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        audioSource.volume = to;
    }

    private IEnumerator FadeOutAndStop(float duration, bool releaseAudioPlayer)
    {
        yield return FadeVolume(audioSource.volume, 0f, duration);
        
        audioSource.Stop();
        
        ResetSettings();

        if (releaseAudioPlayer)
            SetAudioPlayerAsAvaliable();
    }

    private IEnumerator WaitForAudioComplete()
    {
        yield return new WaitWhile(() => audioSource.isPlaying);

        OnAudioComplete();
    }

    private void ResetSettings()
    {
        if (!audioDataSO)
        {
            ConsoleLog.LogError($"AudioDataSO.Instance is null, audio player will not reset settings");
            return;
        }
        
        MatchAudioSourceSettings(audioDataSO.defaultAudioPlayerSettings);

        audioSource.pitch = 1f;
    }

    private void MatchAudioSourceSettings(THAudioSO audioSO)
    {
        myData = audioSO;
        
        audioSource.clip = audioSO.sourceSettings.audioClip;
        audioSource.volume = audioSO.sourceSettings.volume;
        audioSource.outputAudioMixerGroup = audioSO.sourceSettings.audioMixerGroup;
        audioSource.bypassEffects = audioSO.sourceSettings.bypassEffects;
        audioSource.bypassListenerEffects = audioSO.sourceSettings.bypassListenerEffects;
        audioSource.bypassReverbZones = audioSO.sourceSettings.bypassReverbZones;
        audioSource.playOnAwake = audioSO.sourceSettings.playOnAwake;
        audioSource.loop = audioSO.sourceSettings.loop;
        audioSource.pitch = 1f;
    }

    private void SetAudioPlayerAsAvaliable()
    {
        if (!TrashHeistAudioController.Instance)
        {
            ConsoleLog.LogError($"TrashHeistAudioController.Instance is null, audio player will not be set avaliable");
            return;
        }

        TrashHeistAudioController.Instance.SetAudioPlayerAsAvailable(this);
    }

    public void PlayAudioWithPitch(THAudioSO audioSO, float fadeDuration, float volume, float pitchOverride)
    {
        PlayAudio(audioSO, fadeDuration, volume);

        audioSource.pitch = pitchOverride;
    }

    #endregion
}
