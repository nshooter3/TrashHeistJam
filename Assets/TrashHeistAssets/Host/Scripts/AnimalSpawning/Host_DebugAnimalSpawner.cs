using Devhouse.Tools.Coroutines.TaskRoutines;
using Photon.Realtime;
using Quantum;
using Sirenix.OdinInspector;
using SomethingSpecial.TrashHeist;
using System.Collections;
using System.Collections.Generic;
using Unity.Burst.Intrinsics;
using UnityEngine;

public class Host_DebugAnimalSpawner : MonoBehaviour
{
    [SerializeField] 
    private Transform levelHolderParentObject;

    [SerializeField]
    private GameObject animalPrefab;

    [SerializeField]
    private AnimalClasses animalTypeToSpawn = AnimalClasses.Hacker;

    private List<Host_AnimalSpawnPoint> spawnPoints = new List<Host_AnimalSpawnPoint>();
    private Host_SpawnedLevel currentLoadedLevel;
    private Host_BounceTrajectoryRenderer activeAnimaltrajectoryLogic;
    private Rigidbody activeAnimalRB;
    private Host_SpawnedAnimal activeAnimalController;

    private float rotationStep = .5f;
    private float currentAngle = 0f;
    private float launchPower = 1;
    private float powerStep = .01f;

    private bool isLaunched;
    private List<Host_SpawnedAnimal> spawnedAnimals = new List<Host_SpawnedAnimal>();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        initializeLevelTester();
    }

    private void initializeLevelTester()
    {
        GetCurrentLevel();
        GetSpawnPoints();
        SpawnDebugAnimal(1);
    }


    // Update is called once per frame
    void Update()
    {
        KeyboardInputListener();
    }

    private IEnumerator LaunchAllPlayers()
    {
        foreach (var animal in spawnedAnimals)
        {
            activeAnimalController = animal;
            activeAnimaltrajectoryLogic = activeAnimalController.GetTrajectory();

            LaunchAvatar();
            //buffer to ensure playback bool gets set
            yield return new WaitForSeconds(2);
            yield return new WaitUntil(()=> !activeAnimalController.InPlayback);
            activeAnimalController = GetNextAnimal(true);
        }
    }

    private void LaunchAvatar()
    {
        activeAnimaltrajectoryLogic.SetRenderTrajectory(false);

        HeistTurn turn = new HeistTurn()
        {
            animalClass = animalTypeToSpawn,
            launchAngle = currentAngle.ToFP(),
            launchForce = launchPower.ToFP(),
        };
        activeAnimalController.PlaybackTurn(turn);
    }

    private void KeyboardInputListener()
    {
        if (isLaunched)
            return;

        //rotate animal
        if (UnityEngine.Input.GetKey(KeyCode.LeftArrow))
            RotateAvatar(true);
        if (UnityEngine.Input.GetKey(KeyCode.RightArrow))
            RotateAvatar(false);

        //adjust launch power
        if (UnityEngine.Input.GetKey(KeyCode.UpArrow))
            UpdateLaunchPower(true);
        if (UnityEngine.Input.GetKey(KeyCode.DownArrow))
            UpdateLaunchPower(false);

        //launch
        if (UnityEngine.Input.GetKeyDown(KeyCode.Space))
            StartCoroutine(LaunchAllPlayers());

        //Destroy Animal
        if (UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            DestroyCurrentAnimal();

        //cycel active animal
        if (UnityEngine.Input.GetKeyDown(KeyCode.LeftBracket))
        {
            activeAnimalController = GetNextAnimal(false);
            activeAnimaltrajectoryLogic = activeAnimalController.GetTrajectory();
            activeAnimalRB = activeAnimalController.Rigidbody;
        }
        if (UnityEngine.Input.GetKeyDown(KeyCode.RightBracket))
        {
            activeAnimalController = GetNextAnimal(true);
            activeAnimaltrajectoryLogic = activeAnimalController.GetTrajectory();
            activeAnimalRB = activeAnimalController.Rigidbody;
        }

        NumberInputListener();
    }

    private void NumberInputListener()
    {
        for (int i = 1; i <= 8; i++)
        {
            KeyCode alpha = (KeyCode)((int)KeyCode.Alpha0 + i);
            KeyCode keypad = (KeyCode)((int)KeyCode.Keypad0 + i);

            if (UnityEngine.Input.GetKeyDown(alpha) || UnityEngine.Input.GetKeyDown(keypad))
            {
                SpawnDebugAnimal(i);
                break; // handle one press per frame
            }
        }
    }

    private void RotateAvatar(bool left)
    {
        if (left)
            currentAngle -= rotationStep;
        else
            currentAngle += rotationStep;

        currentAngle = Mathf.Repeat(currentAngle, 360f);

        activeAnimalRB.transform.rotation = Quaternion.Euler(0f, currentAngle, 0f);
    }

    private void UpdateLaunchPower(bool increase)
    {
        if (increase)
            launchPower += powerStep;
        else 
            launchPower -= powerStep;

        launchPower = Mathf.Clamp(launchPower, 0f, 1f);
        activeAnimaltrajectoryLogic.SetPower01(Mathf.Clamp01(launchPower));
    }

    private void GetCurrentLevel()
    {
        foreach (Transform child in levelHolderParentObject)
        {
            if (child.GetComponent<Host_SpawnedLevel>() && child.gameObject.activeSelf)
            {
                currentLoadedLevel = child.GetComponent<Host_SpawnedLevel>();
                return;
            }
        }
    }

    private void GetSpawnPoints()
    {
        if (!currentLoadedLevel)
        {
            Debug.LogError("No level loaded, cannot find spawn points");
            return;
        }

        spawnPoints = currentLoadedLevel.SpawnPoints;
    }

    private void SpawnDebugAnimal(int spawnPointPosition)
    {
        Host_AnimalSpawnPoint spawnToUse = spawnPoints[spawnPointPosition - 1];

        GameObject animal = Instantiate(animalPrefab,spawnToUse.spawnLocation.position, Quaternion.identity);

        if (animal.TryGetComponent(out Host_SpawnedAnimal animalScript))
        {
            spawnedAnimals.Add(animalScript);
            animal.name = "Player " + spawnedAnimals.Count.ToString();
            animalScript.ChangeClass(animalTypeToSpawn);
            animalScript.SetUpPlayerInitialPhysics();
            activeAnimalController = animal.GetComponent<Host_SpawnedAnimal>();
            activeAnimalRB = activeAnimalController.Rigidbody;
            activeAnimaltrajectoryLogic = animalScript.GetTrajectory();

            if (Host_AnimalSpawner.Instance.AnimalDataSO.TryGetAnimalTrajectoryFromClass(animalTypeToSpawn, out Host_AnimalTrajectory trajectoryData))
                animalScript.UpdateColors(trajectoryData, spawnedAnimals.Count);

            currentAngle = Mathf.Repeat(activeAnimalRB.rotation.eulerAngles.y, 360f);
            activeAnimalRB.MoveRotation(Quaternion.Euler(0f, currentAngle, 0f));
            //spawnedAnimalRB.isKinematic = true;

            if (activeAnimaltrajectoryLogic != null)
            {
                activeAnimaltrajectoryLogic.SetPower01(1);
                activeAnimaltrajectoryLogic.SetCanRenderTrajectory(true);
                activeAnimaltrajectoryLogic.SetRenderTrajectory(true);
            }

        }
    }

    private int GetActiveAnimalIndex()
    {
        for (int i = 0; i < spawnedAnimals.Count; i++)
        {
            if (spawnedAnimals[i] == activeAnimalController)
                return i;
        }

        return -1;
    }

    private Host_SpawnedAnimal GetNextAnimal(bool cycleRight)
    {
        int activeAnimalIndex = GetActiveAnimalIndex();
        print("Active Animal Index: " + activeAnimalIndex);
        if(activeAnimalIndex == -1) return null;

        if (cycleRight)
        {
            if (activeAnimalIndex < spawnedAnimals.Count - 1)
                activeAnimalIndex++;
            else
                activeAnimalIndex = 0;
        }
        else
        {
            if (activeAnimalIndex > 0)
                activeAnimalIndex--;
            else
                activeAnimalIndex = spawnedAnimals.Count - 1;
        }
        return spawnedAnimals[activeAnimalIndex];
    }

    private void DestroyCurrentAnimal()
    {
        Host_CameraController.Instance.GoToDefaultCamera();
        activeAnimaltrajectoryLogic.SetRenderTrajectory(false);
        isLaunched = false;

        spawnedAnimals.Remove(activeAnimalController);

        if (activeAnimalController)
            Destroy(activeAnimalController.gameObject);

        activeAnimaltrajectoryLogic = null;
        activeAnimalController = null;
        activeAnimalRB = null;
    }
}
