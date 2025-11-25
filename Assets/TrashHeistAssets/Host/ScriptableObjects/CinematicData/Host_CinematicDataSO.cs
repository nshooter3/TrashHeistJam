using System;
using System.Collections.Generic;
using Quantum;

using UnityEngine;
using UnityEngine.Video;

using Devhouse.Tools.Utilities;
using Devhouse.Tools.DataStructures;

[CreateAssetMenu(fileName = "Host_CinematicDataSO", menuName = "Trash Heist/Scriptable Objects/Host Cinematic Data", order = 1)]
public class Host_CinematicDataSO : ScriptableObject
{
    public SerializedDictionary<TrashHeistHeist, Host_CinematicData> heistCinematicsByID;
    public SerializedDictionary<TrashHeistMission, Host_CinematicData> missionCinematicsByID;
    public SerializedDictionary<THStoryPopups, Host_StoryPopupData> storyCinematicsByID;
    
    public bool TryGetHeistCinematicDataFromID(TrashHeistHeist heistID, out Host_CinematicData data)
        => heistCinematicsByID.TryGetValue(heistID, out data);
    
    public bool TryGetMissionCinematicDataFromID(TrashHeistMission missionID, out Host_CinematicData data)
        => missionCinematicsByID.TryGetValue(missionID, out data);
    
    public bool TryGetStoryPopupFromID(THStoryPopups popup, out Host_StoryPopupData data)
        => storyCinematicsByID.TryGetValue(popup, out data);
}

[Serializable]
public class Host_CinematicData
{
    public VideoClip video;
}

[Serializable]
public class Host_StoryPopupData
{
    public VideoClip topVideo;
    public VideoClip bottomVideo;

    public float firstVideoStartDelay;
    public float delayBetweenVideos;
    public float timeToHoldEndPopup;

    public List<THStoryPopups> popupsRequiredBeforeThis;
}

public enum THStoryPopups
{
    None = 0,
    
    LevelP_SceneOne = 1,
    LevelP_SceneTwo = 2,
    LevelP_SceneThree = 3,
    
    MovingDay_SceneOne = 4,
    MovingDay_SceneTwo = 5,
    MovingDay_SceneThree = 6,
    
    GasStation_SceneOne = 7,
    GasStation_SceneTwo = 8,
    GasStation_SceneThree = 9,
    
    NewHome_SceneOne = 10,
    NewHome_SceneTwo = 11,
    NewHome_SceneThree = 12,
}