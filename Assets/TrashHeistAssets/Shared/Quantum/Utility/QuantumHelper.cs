using System;
using Photon.Realtime;
using Quantum;
using Sirenix.OdinInspector;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;
using UnityEngine;

public class QuantumHelper : QuantumCallbacks
{
    #region Variables

    [ShowInInspector, ReadOnly, PropertyOrder(10000)]
    public static QuantumHelper Instance { get; private set; }

    [field: SerializeField, Tooltip("Will apply DontDestroyOnLoad to ROOT transform")]
    [field: Sirenix.OdinInspector.LabelText("Use DontDestroyOnLoad"), PropertyOrder(10001)]
    public virtual bool UseDontDestroyOnLoad { get; protected set; } = true;
    
    #endregion

    public static QuantumGame CurrentGame => QuantumRunner.Default == null ? null : QuantumRunner.Default.Game;

    public static Frame LatestVerifiedFrame => CurrentGame?.Frames?.Verified;

    public static RuntimePlayer GetLocalRuntimePlayer
    {
        get
        {
            Frame f = LatestVerifiedFrame;
            if (f == null) return null;
            return f.GetPlayerData(LocalHumanPlayerRef);
        }
    }

    protected virtual void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (UseDontDestroyOnLoad)
        {
            DontDestroyOnLoad(transform.root);
        }
    }

    public static PlayerRef LocalHumanPlayerRef
    {
        get
        {
            return CurrentGame?.GetLocalPlayers()[0] ?? PlayerRef.None;
        }
    }

    public static string GetLocalPlayerNickname()
    {
        return GetLocalRuntimePlayer.PlayerNickname;
    }
    
    public static string GetPlayerNickname(PlayerRef player)
    {
        if (LatestVerifiedFrame == null)
            return "PLAYER";
        
        if (player == PlayerRef.None)
            return "PLAYER";
        
        RuntimePlayer playerData = LatestVerifiedFrame.GetPlayerData(player);
        
        if (playerData == null)
            return "PLAYER";
        
        return playerData.PlayerNickname;
    }

    public static DispatchableHandler<T> FilterByPlayer<T>(DispatchableHandler<T> originalCallbackFunction, Func<PlayerRef> getPlayerRef) where T : EventPlayerEvent => (T callback) =>
    {
        if (callback.player == (getPlayerRef?.Invoke() ?? PlayerRef.None)) originalCallbackFunction(callback);
    };
    
    // public static unsafe Quantum.Input* OwningPlayerInput
    // {
    //     get
    //     {
    //         Frame f = QuantumHelper.LatestVerifiedFrame;
    //         if (f == null) return null;
    //         return f.GetPlayerInput(LocalHumanPlayerRef);
    //     }
    // }

    // public static bool IsHost
    // {
    //     get
    //     {
    //         return GetLocalRuntimePlayer?.isHost ?? false;
    //     }
    // }
    
    // public unsafe static bool TryGetPhotonPlayer(PlayerRef quantumPlayerRef, out Player photonPlayer)
    // {
    //     Frame f = LatestVerifiedFrame;
    //     photonPlayer = null;
    //     if (f == null) return false;
    //     int actorIdOfThisPlayer = f.PlayerToActorId(quantumPlayerRef) ?? -1;
    //     if (actorIdOfThisPlayer < 0)
    //     {
    //         Debug.LogError($"{nameof(QuantumHelper)}: Actor id {actorIdOfThisPlayer} not valid (got from playerRef {quantumPlayerRef})");
    //         return false;
    //     }
    //     return PhotonNetworkManager.Instance.Client.CurrentRoom.Players.TryGetValue(actorIdOfThisPlayer, out photonPlayer);
    // }
    //
    // public static unsafe string GetPlayerNickname(Frame f, EntityRef playerRef)
    // {
    //     if (!f.Unsafe.TryGetPointer(playerRef, out PlayerLink* pLink)) return "TryGetPoiner (GetPlayerNickname) failed";
    //     int actorIdOfThisPlayer = f.PlayerToActorId(pLink->Player) ?? -1;
    //     if (actorIdOfThisPlayer < 0)
    //     {
    //         Debug.LogError($"QuantumHelper: Actor id {actorIdOfThisPlayer} not valid (got from player entity {playerRef})");
    //         return "Dungeon Guy";
    //     }
    //     if (!QuantumHelper.TryGetPhotonPlayer(pLink->Player, out Player photonPlayerOfEntity)) return "TryGetPhotonPlayer (GetPlayerNickname) failed";
    //     return photonPlayerOfEntity.NickName;
    // }

    /// <summary>
    /// Returns the local player nickname if connected to a Photon room
    /// </summary>
    /// <returns></returns>
    // public static string? LocalPlayerNickName
    // {
    //     get
    //     {
    //         if (!PhotonNetworkManager.CurrentRoom.LoadBalancingClient.LocalPlayer.IsInactive)
    //         {
    //             return PhotonNetworkManager.CurrentRoom.LoadBalancingClient.NickName;
    //         }
    //         return null;
    //     }
    // }
}
