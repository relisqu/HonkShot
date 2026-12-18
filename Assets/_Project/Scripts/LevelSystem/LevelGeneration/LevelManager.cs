using System;
using Scripts.Other;
using Scripts.Player;
using Scripts.PointSystem;
using UnityEngine;
using System.Collections;
using Scripts.Items;
using Scripts.LevelSystem.LevelGeneration.Factories;
using Scripts.LevelSystem.TechnicalScripts;
using Scripts.Services.Seed;
using Scripts.UI;
using UnityEngine.Serialization;
using Zenject;
using Random = UnityEngine.Random;

namespace Scripts.LevelSystem.LevelGeneration
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance;

        private PlayerMovement _playerMovement;
        private LevelTransitionManager _levelTransitionManager;
        private LevelObjectsFactory _levelObjectsFactory;
        private LevelGenerator _levelGenerator;

        [SerializeField] private Projection _projection;
        [SerializeField] private RunConfigSO _runConfig;


        private int _currentRoomIndex = 0;
        private int _levelsCompleted = 0;
        private Floor _currentFloor;
        private RunProgress _runProgress = new RunProgress();

        public Action EnteredRoom;
        public Action CompletedRoom;
        public Action<FloorConfigSO> FloorEntered;

        // Last floor config that was entered (or null if none yet). Lets late-subscribing listeners
        // catch up to the current floor in their Start without missing the initial FloorEntered event.
        public FloorConfigSO CurrentFloorConfig { get; private set; }

        public RunProgress RunProgress => _runProgress;
        public Room CurrentRoom => _currentFloor?.VisitedRooms[^1];

        [Inject]
        private void Construct(PlayerMovement playerMovement, LevelObjectsFactory levelObjectsFactory,
            LevelGenerator levelGenerator, LevelTransitionManager levelTransitionManager,
            RunSeedService runSeedService)
        {
            _playerMovement = playerMovement;
            _levelGenerator = levelGenerator;
            _levelObjectsFactory = levelObjectsFactory;
            _levelTransitionManager = levelTransitionManager;
            _runProgress.StartRun(runSeedService.BeginRun());
        }

        private void Awake()
        {
            Instance = this;
        }

        public void EnterFloor()
        {
            _currentRoomIndex = 0;

            if (DebugMode.Instance.GeneratingLevels)
            {
                FloorConfigSO floorConfig = null;
                if (_runConfig)
                {
                    floorConfig = _runConfig.GetFloorConfig(_runProgress.CurrentFloorIndex);
                    if (floorConfig)
                    {
                        _currentFloor = _levelGenerator.GenerateFloor(floorConfig, _runProgress.GetFloorSeed());
                    }
                    else
                    {
                        _currentFloor = _levelGenerator.GenerateFloor(_runProgress.GetFloorSeed());
                    }
                }
                else
                {
                    _currentFloor = _levelGenerator.GenerateFloor(_runProgress.GetFloorSeed());
                }

                _runProgress.OnFloorStarted();
                CurrentFloorConfig = floorConfig;
                FloorEntered?.Invoke(floorConfig);
                EnterRoom(_currentFloor.Rooms[0]);
            }
            else
            {
                var rooms = FindObjectsOfType<Room>();
                _currentFloor = _levelGenerator.GenerateFloor(rooms);
                // Fire FloorEntered in this branch too so subscribers (colors, decorations) work
                // even when running without DebugMode.GeneratingLevels.
                var floorConfig = _runConfig ? _runConfig.GetFloorConfig(_runProgress.CurrentFloorIndex) : null;
                CurrentFloorConfig = floorConfig;
                FloorEntered?.Invoke(floorConfig);
                EnterRoom(_currentFloor.Rooms[0]);
            }
        }

        public void Room_CompletedRoom(Room room)
        {
            _runProgress.OnRoomCompleted();

            if (room is BossRoom)
                _runProgress.OnBossDefeated();

            CompletedRoom?.Invoke();
            room.CompletedRoom -= Room_CompletedRoom;
        }

        public void EnterRoom(Room room)
        {
            Debug.Log($"Trying to enter room {room}");
            if (!room) return;
            room.CompletedRoom += Room_CompletedRoom;
            _projection.EnterRoom(room);
            _levelTransitionManager.PrepareRoom(room);
            _currentFloor.EnterRoom(room);
            CurrentRoom.SetActive();

            EnteredRoom?.Invoke();
            _playerMovement.SetPosition(CurrentRoom.SpawnPointTransform.position);

            StartCoroutine(StartLevelCoroutineRoutine());
        }

        private IEnumerator StartLevelCoroutineRoutine()
        {
            TimeManager.Instance.SlowGame(0f);
            if (!CurrentRoom.ExitPortalSpawnPoint)
            {
                CurrentRoom.ExitPortalSpawnPoint = CurrentRoom.SpawnPointTransform;
            }

            yield return _levelTransitionManager.SpawnEnterPortal(CurrentRoom);
            _levelTransitionManager.LevelTransitionFinished?.Invoke();

            TimeManager.Instance.ResumeGame();
#if UNITY_EDITOR
            _canTestTransition = true;
#endif
            yield return null;
        }

#if UNITY_EDITOR
        private bool _canTestTransition;
        private bool _testItemTransition;
        private LevelExitPortal _exitPortal;

        public void TestItemTransition()
        {
            if (!_canTestTransition || _testItemTransition || !CurrentRoom) return;
            _testItemTransition = true;
            if (!_exitPortal) CurrentRoom.UnlockRoom();
            if (_exitPortal) StartCoroutine(EnterTestPortal(_exitPortal));
            else _testItemTransition = false;
        }

        private static IEnumerator EnterTestPortal(LevelExitPortal portal)
        {
            yield return new WaitForSecondsRealtime(1f);
            if (portal) portal.EnterForTest();
        }
#endif

        private IEnumerator EndLevelCoroutine()
        {
            _levelsCompleted++;

            var exitPortal = _levelTransitionManager.SpawnExitPortal(CurrentRoom);
#if UNITY_EDITOR
            _exitPortal = exitPortal;
#endif

            bool portalClosed = false;
            exitPortal.OnPortalTrigger += () =>
            {

               _levelTransitionManager.LevelTransitionStarted?.Invoke();
                //_projection.DestroySimulation();
            };
            exitPortal.OnPortalClosed += () => portalClosed = true;
            while (!portalClosed)
                yield return null;

            // Prepare for next room
            _currentRoomIndex++;
            var nextRoom = _currentFloor.GetRoom(_currentRoomIndex);

            // Destroy previous room if needed
            CurrentRoom.ExitRoom();


            bool forceOffer = false;
#if UNITY_EDITOR
            _canTestTransition = false;
            _exitPortal = null;
            forceOffer = _testItemTransition;
            _testItemTransition = false;
#endif
            yield return _levelTransitionManager.ShowEndLevelTransition(_levelsCompleted, forceOffer);


            if (nextRoom)
            {
                EnterRoom(nextRoom);
            }
            else
            {
                FinishFloor();
            }

            yield return null;
        }

        private void FinishFloor()
        {
            _currentFloor.CleanUp();

            if (_runConfig && _runProgress.AdvanceFloor(_runConfig.Floors.Count))
            {
                EnterFloor();
            }
            else
            {
                HandleRunCompleted();
            }
        }

        private void HandleRunCompleted()
        {
            Debug.Log("Run completed!");
        }

        private void OnCompletedRoom()
        {
            StartCoroutine(EndLevelCoroutine());
        }

        private void OnEnable()
        {
            CompletedRoom += OnCompletedRoom;
        }

        private void OnDisable()
        {
            CompletedRoom -= OnCompletedRoom;
        }
    }
}
