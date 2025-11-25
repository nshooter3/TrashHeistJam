using System.Reflection;

using Photon.Deterministic;

using Quantum;

using UnityEngine;

using Devhouse.Tools.Utilities;
using Devhouse.Tools.Logging;
using Photon.Realtime;

public static class TrashHeistCommandDispatcher
{
    public static string loggingPrefix = "CMD_DISPATCH | Running Command ";
    public static bool enableLogging = true;
    
    #region Game Flow
    
    public static void SendStartGameCommand(PlayerRef callingPlayer, bool forceStart = false)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new StartGameCommand()
        {
            player = callingPlayer,
            forceStart = forceStart
        });
    }
    
    public static void SendLoadedGameSceneCommand(PlayerRef readyPlayer)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new LoadedGameSceneCommand()
        {
            playerWhoIsReady = readyPlayer
        });
    }

    public static void SendVanSeatCount(int totalSeats)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new SendVanSeatCountCommand()
        {
            totalSeatsInVan = totalSeats
        });
    }

    public static void SendHeistIntroCompletedCommand(TrashHeistHeist heist)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new HeistIntroCompleteCommand()
        {
            heistIndex = (int)heist
        });
    }

    public static void SendMissionIntroCompletedCommand(TrashHeistMission mission)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new MissionIntroCompleteCommand()
        {
            missionIndex = (int)mission
        });
    }
    
    public static void SendMissionLoadedCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new MissionLoadedCommand()
        {
        });
    }
    
    public static void SendRoundResultsSequenceCompleteCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new RoundResultsSequenceCompleteCommand()
        {
        });
    }
    
    public static void SendMissionResultsSequenceCompleteCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new MissionResultsSequenceCompleteCommand()
        {
        });
    }
    
    public static void SendHeistResultsSequenceCompleteCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new HeistResultsSequenceCompleteCommand()
        {
        });
    }
    
    public static void SendCompleteMissionCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new CompleteMissionCommand()
        {
        });
    }
    
    #endregion
    #region Objectives
    
    public static void SendTriggerObjectiveCommand(PlayerRef triggeringPlayer)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new TriggerObjectiveCommand()
        {
            player = triggeringPlayer,
        });
    }
    
    public static void SendCompleteObjectiveCommand(PlayerRef completingPlayer)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new CompleteObjectiveCommand()
        {
            player = completingPlayer,
        });
    }
    
    public static void StealObjectiveFromPlayerCommand(PlayerRef gainingPlayer, PlayerRef losingPlayer)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new StealObjectiveFromPlayerCommand()
        {
            gainingPlayer = gainingPlayer,
            losingPlayer = losingPlayer
        });
    }

    #endregion
    #region NamingItem
    public static void SendPlayerItemNameCommand(PlayerRef player, string itemName, int itemIndex, int itemEnum)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new PlayerItemNameCommand()
        {
            player = player,
            itemName = itemName,
            itemIndex = itemIndex,
            itemEnum = itemEnum,
        });
    }

    public static void SendNamingItemCompletedCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new NamingItemsCompleteCommand()
        {
        });
    }

    public static void SendNamingItemCountdownStartCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new NamingItemCountdownStartCommand() 
        { 
        });
    }
    #endregion
    #region Minigames

    public static void SendTriggerMinigameCommand(PlayerRef triggeringPlayer, int[] minigames)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new TriggerMinigameCommand()
        {
            player = triggeringPlayer,
            availableMinigames = minigames,
        });
    }
    
    public static void SendPlayerCompletedMinigameCommand(PlayerRef completingPlayer)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new PlayerCompletedMinigameCommand()
        {
            player = completingPlayer,
        });
    }
    
    public static void SendUpdatePlayerMinigameScoreCommand(PlayerRef player, FP scoreChange)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new UpdatePlayerMinigameScoreCommand()
        {
            player = player,
            change = scoreChange,
        });
    }
    
    #endregion
    #region Escape
    
    public static void SendPlayerEscapedCommand(PlayerRef escapedPlayer)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new PlayerEscapedCommand()
        {
            player = escapedPlayer,
        });
    }

    public static void SendPlayerVanInteractionCommand(PlayerRef player, VanInteractionType interactionType)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new PlayerVanInteractionCommand()
        {
            player = player,
            interactionType = (int)interactionType
        });
    }

    public static void VanIsOutOfSeatsCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new VanOutOfSeatsCommand());
    }

    #endregion
    #region Animal Launching
    
    public static void SendConfirmLaunchCommand(PlayerRef launchingPlayer)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new ConfirmLaunchCommand()
        {
            player = launchingPlayer,
        });
    }
    
    public static void SendChangePlayerClassCommand(PlayerRef player, AnimalClasses aClass)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new ChangePlayerClassCommand()
        {
            player = player,
            classIndex = (int)aClass
        });
    }
    
    public static void SendChangePlayerSelectedClassCommand(PlayerRef player, AnimalClasses aClass)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new ChangePlayerSelectedClassCommand()
        {
            player = player,
            classIndex = (int)aClass
        });
    }

    #endregion

    #region Ability

    public static void SendChangePlayerAbilityCommand(PlayerRef player, Ability abilityEffect)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new ChangePlayerAbilityCommand()
        {
            player = player,
            abilityIndex = abilityEffect
        });
    }

    #endregion

    #region Playback

    public static void SendTurnPlaybackCompleteCommand()
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new TurnPlaybackCompleteCommand()
        {
        });
    }
    
    #endregion
    #region Debug

    public static void SendTryChangeGameStateCommand(TrashHeistGameState newState)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new TryChangeGameStateCommand()
        {
            newStateIndex = (int)newState
        });
    }
    
    public static void SendTryChangeMapCommand(AssetRef<Map> map)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new TryChangeMapCommand()
        {
            newMap = map
        });
    }
    
    public static void SendUpdatePlayerObjectivesCommand(PlayerRef player, int amountToIncrement, bool totalStars, bool levelStars, bool isObjective)
    {
        if (enableLogging) ConsoleLog.Log(loggingPrefix + MethodBase.GetCurrentMethod().Name);
        QuantumHelper.CurrentGame.SendCommand(new UpdatePlayerObjectivesCommand()
        {
            player = player,
            amountToIncrement = amountToIncrement,
            totalStars = totalStars,
            levelStars = levelStars,
            isObjective = isObjective
        });
    }

    #endregion
}
