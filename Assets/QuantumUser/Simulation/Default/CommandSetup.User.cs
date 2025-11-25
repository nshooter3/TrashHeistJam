namespace Quantum
{
    using System.Collections.Generic;
    using Photon.Deterministic;

    public static partial class DeterministicCommandSetup
    {
        static partial void AddCommandFactoriesUser(ICollection<IDeterministicCommandFactory> factories, RuntimeConfig gameConfig, SimulationConfig simulationConfig)
        {
            // Add or remove commands to the collection.
            // factories.Add(new NavMeshAgentTestSystem.RunTest());
            
            //---------GAME STATE--------
            
            factories.Add(new TryChangeGameStateCommand());
            
            //---------GAME FLOW---------
            
            factories.Add(new StartGameCommand());
            factories.Add(new LoadedGameSceneCommand());
            factories.Add(new MissionLoadedCommand());
            
            //------------MAP------------
            
            factories.Add(new TryChangeMapCommand());
            
            //------PLAYER CONTROLS------
            
            factories.Add(new ChangePlayerClassCommand());
            factories.Add(new ChangePlayerSelectedClassCommand());
            factories.Add(new ConfirmLaunchCommand());

            //-------NAMING ITEM-------
            factories.Add(new NamingItemCountdownStartCommand());
            factories.Add(new PlayerItemNameCommand());
            factories.Add(new NamingItemsCompleteCommand());
            
            //----------INTROS-----------
            
            factories.Add(new HeistIntroCompleteCommand());
            factories.Add(new MissionIntroCompleteCommand());

            //------ABILITY------

            factories.Add(new ChangePlayerAbilityCommand());

            //-----RESULTS SEQUENCE------

            factories.Add(new CompleteMissionCommand());
            factories.Add(new RoundResultsSequenceCompleteCommand());
            factories.Add(new MissionResultsSequenceCompleteCommand());
            factories.Add(new HeistResultsSequenceCompleteCommand());
            
            //---------PLAYBACK----------

            factories.Add(new TurnPlaybackCompleteCommand());
            
            //--------OBJECTIVES---------
            
            factories.Add(new TriggerObjectiveCommand());
            factories.Add(new CompleteObjectiveCommand());
            factories.Add(new StealObjectiveFromPlayerCommand());
            
            factories.Add(new UpdatePlayerObjectivesCommand());
            
            //---------MINIGAMES---------
            
            factories.Add(new TriggerMinigameCommand());
            factories.Add(new PlayerCompletedMinigameCommand());
            factories.Add(new UpdatePlayerMinigameScoreCommand());
            
            //----------ESCAPE-----------
            
            factories.Add(new PlayerEscapedCommand());
            factories.Add(new PlayerVanInteractionCommand());
            factories.Add(new SendVanSeatCountCommand());
        }
    }
}