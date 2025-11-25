using System;
using System.Collections.Generic;
using System.Linq;
using Devhouse.Tools.Coroutines.TaskRoutines;
using Devhouse.Tools.DataStructures;
using Devhouse.Tools.Logging;
using Photon.Deterministic;
using Quantum;
using Quantum.Collections;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;
using ReadOnly = Sirenix.OdinInspector.ReadOnlyAttribute;

[Serializable]
public class SpawnSettings
{
    public GameObject animalPrefab;
    public Transform spawnedAnimalParent;
}

namespace SomethingSpecial.TrashHeist
{
    public class Host_AnimalSpawner : DevhouseQuantumCallbacks
    {
        #region Variables

        [Title("Settings")] 
        
        [SerializeField] 
        private Host_AnimalDataSO animalDataSO;

        [SerializeField]
        private Shared_AnimalDataSO animalStatsSO;

        [SerializeField] 
        private SpawnSettings spawnSettings;

        [FoldoutGroup("Singleton")]
        public static Host_AnimalSpawner Instance;
        [FoldoutGroup("Singleton")]
        public bool useDDOL;

        [Title("Preview")]
        
        [SerializeField, ReadOnly] 
        private List<Host_AnimalSpawnPoint> spawnPoints;
        
        [SerializeField, ReadOnly]
        private List<Host_AnimalSpawnPoint> usedSpawns;

        [SerializeField, ReadOnly]
        private SerializedDictionary<PlayerRef, Host_SpawnedAnimal> animalByPlayer;

        [SerializeField, ReadOnly] 
        private int totalAnimalsSpawned;
        
        public Host_AnimalDataSO AnimalDataSO => animalDataSO;
        public Shared_AnimalDataSO AnimalStatsSO => animalStatsSO;

        #endregion
        #region Unity Methods

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (useDDOL)
                DontDestroyOnLoad(gameObject);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            
            QuantumEvent.Subscribe<EventOnGameStateChanged>(this, Quantum_OnGameStateChanged);
            
            QuantumEvent.Subscribe<EventOnPlayerRegistered>(this, Quantum_OnPlayerRegistered);
            QuantumEvent.Subscribe<EventOnPlayerDeregistered>(this, Quantum_OnPlayerDeregistered);
            
            QuantumEvent.Subscribe<EventOnPlayerClassChanged>(this, Quantum_OnPlayerClassChanged);
            
            QuantumEvent.Subscribe<EventOnAllPlayerClassesSelected>(this, Quantum_OnAllPlayerClassesSelected);
            //QuantumEvent.Subscribe<EventOnAllPlayerAbilitiesSelected>(this, Quantum_OnAllPlayerAbilitiesSelected);

            QuantumEvent.Subscribe<EventOnPlaybackTurn>(this, Quantum_OnPlaybackTurn);


        }

        protected override void OnDisable()
        {
            base.OnDisable();
            
            QuantumEvent.UnsubscribeListener(this);
        }
        
        #endregion
        #region Quantum Callbacks
        
        public override void OnUpdateView(QuantumGame game)
        {
            Frame f = game.Frames.Verified;

            if (f.TryGetCurrentGameState(out TimedStateSettings state) && state.state != TrashHeistGameState.DecideTurn)
                return;
        
            HandleAimForPlayers(f);
        }
        
        private void Quantum_OnGameStateChanged(EventOnGameStateChanged callback)
        {
            Time.timeScale = 1;

            switch (callback.newState)
            {
                case TrashHeistGameState.LoadMission:
                    DestroyAllAnimals();
                    break;
                
                case TrashHeistGameState.DecideCharacter:
                    TryGetLevelSpawns();
                    break;
                
                case TrashHeistGameState.DecideTurn:
                    //Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.DecideTurn);
                    FadePlayerNames(true);
                    SetYawLockedForAll(false);
                    break;
                
                case TrashHeistGameState.HeistPlayback:
                    Host_ModalToggler.Instance.TryChangeState(Host_ModalToggler.HostUIState.Playback);
                
                    if (!animalDataSO)
                    {
                        LogError($"AnimalDataSO.Instance is null, cannot change game playback speed");
                        return;
                    }

                    Time.timeScale = animalDataSO.playbackSpeedMultiplier;

                    SetYawLockedForAll(true);   // default: lock everyone…
                    break;
                
                default:
                    break;
            }
        }
        
        private void Quantum_OnPlayerRegistered(EventOnPlayerRegistered callback)
        {
            if (!animalByPlayer.TryGetValue(callback.player, out Host_SpawnedAnimal spawnedAnimal))
            {
                LogError($"Unable to get an animal to enable for player {callback.player}.");
                return;
            }

            Frame f = callback.Game.Frames.Verified;

            if (!f.TryGetCurrentGameState(out TimedStateSettings state))
                return;

            if (state.state != TrashHeistGameState.DecideTurn && state.state != TrashHeistGameState.HeistPlayback &&
                state.state != TrashHeistGameState.RoundResults)
            {
                LogError($"Not able to spawn animal for player {callback.player}, not in a valid state. state: {state.state}");
                return;
            }

            Vector3 position = spawnedAnimal.transform.position;
            
            animalByPlayer.Remove(callback.player);
            Destroy(spawnedAnimal.gameObject);
            
            SpawnAnimalForPlayer(f, callback.player, true, position);

            //spawnedAnimal.SetReconnected();
        }
        
        private void Quantum_OnPlayerDeregistered(EventOnPlayerDeregistered callback)
        {
            if (!animalByPlayer.TryGetValue(callback.player, out Host_SpawnedAnimal spawnedAnimal))
            {
                LogError($"Unable to get an animal to disable for player {callback.player}.");
                return;
            }
            
            spawnedAnimal.SetToDisconnected(callback.Game.Frames.Verified);
        }

        private void Quantum_OnPlayerClassChanged(EventOnPlayerClassChanged callback)
        {
            if (!animalByPlayer.TryGetValue(callback.player, out Host_SpawnedAnimal spawnedAnimal))
            {
                Frame f = callback.Game.Frames.Verified;

                if (!f.TryGetCurrentGameState(out TimedStateSettings state))
                    return;
                
                if (state.state != TrashHeistGameState.DecideTurn && state.state != TrashHeistGameState.HeistPlayback && state.state != TrashHeistGameState.RoundResults)
                    return;
                
                SpawnAnimalForPlayer(f, callback.player, false, Vector3.zero);
                
                return;
            }

            spawnedAnimal.ChangeClass(callback.newClass);
        }

        private void Quantum_OnPlaybackTurn(EventOnPlaybackTurn callback)
        {
            if (!animalByPlayer.TryGetValue(callback.turn.player, out Host_SpawnedAnimal spawnedAnimal))
            {
                LogError($"Can not find animal for player {callback.turn.player}, animal will not be launched - auto completing turn");
                TrashHeistCommandDispatcher.SendTurnPlaybackCompleteCommand();
                return;
            }
            
            CheckAllAnimalsForDisconnected();

            spawnedAnimal.PlaybackTurn(callback.turn);
        }

        private void Quantum_OnAllPlayerClassesSelected(EventOnAllPlayerClassesSelected callback)
        {
            if (spawnPoints.Count <= 0)
            {
                LogError($"No spawns available, no animals will be spawned");
                return;
            }

            SpawnRoundOfAnimals(callback.Game.Frames.Verified);

            if (Host_LevelStoryHooks.Instance != null)
                TaskRoutine.Start(Host_LevelStoryHooks.Instance.TryPlayOnLevelStart);
        }

        //private void Quantum_OnAllPlayerAbilitiesSelected(EventOnAllPlayerAbilitiesSelected callback)
        //{
        //    if (spawnPoints.Count <= 0)
        //    {
        //        LogError($"No spawns available, no animals will be spawned");
        //        return;
        //    }

        //    SpawnRoundOfAnimals(callback.Game.Frames.Verified);
        //}

        #endregion
        #region Core Methods

        private void HandleAimForPlayers(Frame f)
        {
            if (!f.TryGetValidNonHostPlayers(out List<PlayerRef> playerList))
            {
                LogError($"Unable to get valid non-hosting player list, cannot assign player aim.");
                return;
            }
            
            if(!f.TryGetSingleton(out TurnManagerSystemData tmSysData))
            {
                LogError($"Unable to get turn manager system data, cannot assign player aim.");
                return;
            }
            
            foreach (PlayerRef player in playerList)
            {
                if (!animalByPlayer.TryGetValue(player, out Host_SpawnedAnimal spawnedAnimal))
                    continue;

                AimData aim = tmSysData.aimByPlayer[player];

                spawnedAnimal.HandleAim(aim);
            }
        }

        private bool TryGetLevelSpawns()
        {
            if (!Host_LevelChangeController.Instance.TryGetLevelSpawns(out List<Host_AnimalSpawnPoint> spawns))
                return false;
            
            spawnPoints = spawns;
            
            return true;
        }

        private void SpawnRoundOfAnimals(Frame f)
        {
            if (!f.TryGetValidNonHostPlayers(out List<PlayerRef> playerList))
            {
                LogError("Unable to get valid non-hosting player list, cannot spawn animals.");
                return;
            }

            if (!f.TryGetSingleton(out AbilityManagerSystemData sysData))
                return;

            foreach (PlayerRef player in playerList)
            {
                GameObject animal = SpawnAnimalForPlayer(f, player, false, Vector3.zero);
                if (!animal || !animal.TryGetComponent(out Host_AnimalAbilityHandler handler))
                {
                    LogError($"Spawned animal missing Host_AnimalAbilityHandler for player {player}.");
                    continue;
                }

                bool appliedAny = false;

                // Apply full cumulative history (persist + stack)
                var hist = sysData.abilityHistoryByPlayer[player];
                if (f.TryResolveList(hist.abilities, out QList<AssetRef<Ability>> histList))
                {
                    foreach (var aref in histList) // foreach avoids Count/Indexer issues
                    {
                        if (!aref.IsValid) continue;
                        if (!f.TryFindAsset(aref, out Ability ability) || ability == null) continue;

                        handler.AddAbility(ability); // OnGranted called inside; duplicates stack via added effects
                        appliedAny = true;
                    }
                }
                else
                {
                    Log($"No ability history list found for player {player} (yet).");
                }

                // Fallback: apply current mission selection if history empty/unavailable
                if (!appliedAny)
                {
                    var chosenRef = sysData.abilityByPlayer[player];
                    if (chosenRef.IsValid && f.TryFindAsset(chosenRef, out Ability chosenAbility) && chosenAbility != null)
                    {
                        handler.AddAbility(chosenAbility);
                        appliedAny = true;
                    }
                }

                if (!appliedAny)
                {
                    Log($"Player {player} has no abilities to apply this round.");
                }
            }
        }

        private GameObject SpawnAnimalForPlayer(Frame f, PlayerRef player, bool overwriteSpawn, Vector3 spawnPos)
        {
            if (animalByPlayer.ContainsKey(player))
                return null;

            Host_AnimalSpawnPoint spawn = GetRandomSpawnAndMarkUsed();

            totalAnimalsSpawned++;

            GameObject animal = Instantiate(spawnSettings.animalPrefab, 
                                            overwriteSpawn ? spawnPos : spawn.spawnLocation.position,
                                            Quaternion.identity, 
                                            spawnSettings.spawnedAnimalParent);
            
            animal.name = $"{player}'s Animal (#{totalAnimalsSpawned})";

            if (!animal.TryGetComponent(out Host_SpawnedAnimal animalScript))
                return animal;
            
            animalScript.AssignPlayer(f, player);

            animalByPlayer.TryAdd(player, animalScript);
            
            Log($"Spawned animal for player {player}: {animal.name}");

            return animal;
        }

        public void DestroyAllAnimals()
        {
            List<PlayerRef> destroyList = new();
            destroyList.AddRange(animalByPlayer.Keys);
            foreach (PlayerRef player in destroyList)
            {
                TryDestroyAnimalForPlayer(player);
            }
        }

        public bool TryDestroyAnimalForPlayer(PlayerRef player)
        {
            if (!animalByPlayer.Remove(player, out Host_SpawnedAnimal spawnedAnimal))
                return false;
            
            Destroy(spawnedAnimal.gameObject);

            return true;
        }

        public bool TryGetAnimalForPlayer(PlayerRef player, out Host_SpawnedAnimal spawnedAnimal)
        {
            if (!animalByPlayer.TryGetValue(player, out spawnedAnimal))
                return false;

            return true;
        }

        public void FadePlayerNames(bool active)
        {
            foreach (Host_SpawnedAnimal animal in animalByPlayer.Values)
            {
                animal.FadeName(active);
            }
        }

        public bool TryGetLastLaunchedAnimal(out Host_SpawnedAnimal spawnedAnimal)
        {
            spawnedAnimal = null;

            if (animalByPlayer.Count <= 0)
                return false;
            
            foreach (Host_SpawnedAnimal animal in animalByPlayer.Values)
            {
                if(spawnedAnimal == null || animal.LastLaunchFrame >= spawnedAnimal.LastLaunchFrame)
                    spawnedAnimal = animal;
            }

            return true;
        }

        #endregion
        #region Helpers

        private Host_AnimalSpawnPoint GetRandomSpawnAndMarkUsed()
        {
            List<Host_AnimalSpawnPoint> spawns = spawnPoints.Except(usedSpawns).ToList();

            if (spawns.Count <= 0)
            {
                Log($"All spawns used, clearing used spawns list");
                usedSpawns.Clear();
                return GetRandomSpawnAndMarkUsed();
            }

            int rand = UnityEngine.Random.Range(0, spawns.Count);

            usedSpawns.Add(spawns[rand]);
            return spawns[rand];
        }
        
        private void ApplyForceToPlayerAnimal(PlayerRef player, float force)
        {
            if(!animalByPlayer.TryGetValue(player, out Host_SpawnedAnimal spawnedAnimal))
                return;
            
            spawnedAnimal.LaunchAnimal(force);
        }

        private void CheckAllAnimalsForDisconnected()
        {
            foreach (Host_SpawnedAnimal animal in animalByPlayer.Values)
            {
                animal.TurnOffIfDisconnected();
            }
        }

        private void SetYawLockedForAll(bool locked)
        {
            foreach (var a in animalByPlayer.Values)
                a.SetYawLocked(locked);
        }

        #endregion
    }
}
