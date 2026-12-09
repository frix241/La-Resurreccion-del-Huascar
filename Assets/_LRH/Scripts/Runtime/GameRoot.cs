using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LRH.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LRH.Runtime
{
    public sealed class GameRoot : MonoBehaviour
    {
        public const float WorldMinX = -48f;
        public const float WorldMaxX = 48f;
        public const float WorldMinY = -32f;
        public const float WorldMaxY = 32f;
        private readonly List<CombatEvent> events = new List<CombatEvent>();
        private readonly List<ShipActor> hostiles = new List<ShipActor>();
        private Registry<ShipActor> actors = new Registry<ShipActor>();
        private IProgressRepository repository;
        private Progress progress;
        private Mission mission;
        private GameUi ui;
        private PatrolFactory patrolFactory;
        private GunboatFactory gunboatFactory;
        private CancellationTokenSource reportCancellation;
        private ShipActor player;
        private ShipActor convoy;

        public Transform Arena { get; private set; }
        public Camera GameCamera { get; private set; }
        public ProjectilePool Pool { get; private set; }
        public SoundFx Sounds { get; private set; }
        public bool IsPaused { get; private set; }
        public Difficulty SelectedDifficulty { get; private set; } = Difficulty.Easy;
        public DifficultySettings CurrentSettings { get; private set; } = DifficultySettings.For(Difficulty.Easy);
        public double RemainingSeconds => mission == null ? 0 : mission.RemainingSeconds;
        public MissionFailure FailureReason => mission == null ? MissionFailure.None : mission.FailureReason;
        public ShipActor Player => player;
        public ShipActor Convoy => convoy;
        public int MissionNumber => mission == null ? 0 : mission.Number;
        public ShipActor NavigationTarget
        {
            get
            {
                if (player == null) return null;
                ShipActor closest = convoy != null && convoy.Alive ? convoy : null;
                float best = closest == null ? float.PositiveInfinity :
                    (closest.transform.position - player.transform.position).sqrMagnitude;
                foreach (var actor in hostiles)
                {
                    if (actor == null || !actor.Alive) continue;
                    float distance = (actor.transform.position - player.transform.position).sqrMagnitude;
                    if (distance < best) { closest = actor; best = distance; }
                }
                return closest;
            }
        }
        private Vector3 cameraVelocity;
        private Vector3 cameraPosition;
        public MissionState CurrentState => mission == null ? MissionState.Defeat : mission.State;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Entry()
        {
            if (FindAnyObjectByType<GameRoot>() == null)
                new GameObject("LRH / Director").AddComponent<GameRoot>();
        }

        // Configure on an inactive GameObject before Awake; normal scenes use disk storage.
        public void ConfigureRepository(IProgressRepository progressRepository)
        {
            if (ui != null) throw new InvalidOperationException("El director ya está inicializado.");
            repository = progressRepository ?? throw new ArgumentNullException(nameof(progressRepository));
        }

        private void Awake()
        {
            Time.timeScale = 1;
            if (repository == null)
                repository = new JsonProgressRepository(Application.persistentDataPath);
            progress = repository.Load();
            AudioListener.volume = progress.MasterVolume;
            patrolFactory = gameObject.AddComponent<PatrolFactory>();
            gunboatFactory = gameObject.AddComponent<GunboatFactory>();
            var cameraObject = new GameObject("Ocean Camera");
            cameraObject.tag = "MainCamera";
            GameCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<PixelPresentation>();
            GameCamera.orthographic = true;
            GameCamera.orthographicSize = 7.5f;
            GameCamera.transform.position = new Vector3(0, 0, -20);
            GameCamera.backgroundColor = new Color(.012f, .045f, .07f);
            GameCamera.clearFlags = CameraClearFlags.SolidColor;
            Sounds = gameObject.AddComponent<SoundFx>();
            ui = new GameObject("LRH / Interface").AddComponent<GameUi>();
            ui.Initialize(this);
            ui.MissionPreviewRequested += PreviewMission;
            ui.MissionDifficultyRequested += ChangePreviewDifficulty;
            ui.MissionStartRequested += StartMission;
            ui.MissionRetryRequested += Retry;
            ui.MenuRequested += ReturnMenu;
            ReturnMenu();
        }

        private void Update()
        {
            if (mission == null || mission.State != MissionState.Playing) return;
#if ENABLE_INPUT_SYSTEM
            bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (escape)
            {
                if (IsPaused) Resume();
                else Pause();
            }
        }

        private void LateUpdate()
        {
            if (mission != null && !IsPaused) mission.Resolve();
            if (player != null && player.Alive && !IsPaused)
            {
                float halfHeight = GameCamera.orthographicSize;
                float halfWidth = halfHeight * GameCamera.aspect;
                var destination = new Vector3(
                    Mathf.Clamp(player.transform.position.x, WorldMinX+halfWidth, WorldMaxX-halfWidth),
                    Mathf.Clamp(player.transform.position.y, WorldMinY+halfHeight, WorldMaxY-halfHeight), -20);
                cameraPosition = Vector3.SmoothDamp(cameraPosition,
                    destination, ref cameraVelocity, .22f);
                var snapped=cameraPosition;
                snapped.x=Mathf.Round(snapped.x*36)/36;snapped.y=Mathf.Round(snapped.y*36)/36;
                GameCamera.transform.position=snapped;
            }
        }

        private void FixedUpdate()
        {
            if (mission != null && !IsPaused) mission.AdvanceTime(Time.fixedDeltaTime);
        }

        private void ClearArena()
        {
            if (mission != null) mission.Finished -= OnFinished;
            mission = null;
            if (Arena != null)
            {
                Arena.gameObject.SetActive(false);
                Destroy(Arena.gameObject);
            }
            Arena = null;
            Pool = null;
            player = null;
            convoy = null;
            hostiles.Clear();
            actors = new Registry<ShipActor>();
        }

        public void ReturnMenu()
        {
            reportCancellation?.Cancel();
            reportCancellation?.Dispose();
            reportCancellation = null;
            Time.timeScale = 1;
            IsPaused = false;
            ClearArena();
            Sounds.Menu();
            ui.ShowMenu(progress);
        }

        public void StartMission(int number)
        {
            if (!progress.CanPlay(number)) return;
            reportCancellation?.Cancel();
            reportCancellation?.Dispose();
            reportCancellation = null;
            var definition = Campaign.Get(number);
            ClearArena();
            CurrentSettings = DifficultySettings.For(SelectedDifficulty);
            mission = new Mission(number, definition.CreateObjective(), CurrentSettings.TimeLimitFor(number));
            Time.timeScale = 1;
            IsPaused = false;
            events.Clear();
            Arena = new GameObject("Mission " + number + " / Arena").transform;
            var sea = new GameObject("Océano abierto").AddComponent<OpenSea>();
            sea.transform.SetParent(Arena, false);
            sea.Initialize(GameCamera);
            Pool = new GameObject("Projectiles").AddComponent<ProjectilePool>();
            Pool.transform.SetParent(Arena, false);
            Pool.Sounds=Sounds;
            var scenario = MissionSpawner.Spawn(this, number, patrolFactory, gunboatFactory);
            player = scenario.Player;
            convoy = scenario.Convoy;
            hostiles.AddRange(scenario.Hostiles);
            cameraVelocity = Vector3.zero;
            cameraPosition = player.transform.position + new Vector3(0, 0, -20);
            GameCamera.transform.position = cameraPosition;
            mission.Finished += OnFinished;
            Sounds.Battle();
            ui.ShowHud(number, player, player.Health, convoy, convoy == null ? null : convoy.Health, hostiles);
        }

        public void PreviewMission(int number)
        {
            if (!progress.CanPlay(number)) return;
            IsPaused = true;
            Time.timeScale = 0;
            ui.ShowIntro(Campaign.Get(number), DifficultySettings.For(SelectedDifficulty));
        }

        private void ChangePreviewDifficulty(int number, Difficulty difficulty)
        {
            if (!progress.CanPlay(number)) return;
            SelectDifficulty(difficulty);
            ui.ShowIntro(Campaign.Get(number), DifficultySettings.For(SelectedDifficulty));
        }

        public void SelectDifficulty(Difficulty difficulty)
        {
            DifficultySettings.For(difficulty); // Reject invalid selections before changing state.
            SelectedDifficulty = difficulty;
        }

        public void Destroyed(string id, bool isPlayer)
        {
            if (mission == null || !actors.Remove(id)) return;
            if (isPlayer) mission.KillPlayer();
            else mission.Destroy(id);
        }
        internal void Register(ShipActor actor)
        {
            if (!actors.Register(actor.Id, actor))
                throw new InvalidOperationException("ID de entidad repetido: " + actor.Id);
        }
        public void Arrive(string id) { if (mission != null) mission.Arrive(id); }
        public void Record(CombatEvent entry) { if (mission != null) events.Add(entry); }

        public void SetVolume(float value)
        {
            progress.SetVolume(value);
            AudioListener.volume = value;
            if (!repository.Save(progress)) Debug.LogWarning("No se guardó el ajuste de volumen.");
        }

        public void Pause()
        {
            if (mission == null || mission.State != MissionState.Playing || IsPaused) return;
            IsPaused = true;
            Time.timeScale = 0;
            Sounds.Pause(true);
            ui.ShowPause();
        }

        public void Resume()
        {
            if (!IsPaused || mission == null) return;
            IsPaused = false;
            Time.timeScale = 1;
            Sounds.Pause(false);
            ui.ShowHud(mission.Number, player, player.Health, convoy, convoy == null ? null : convoy.Health, hostiles);
        }

        public void Retry()
        {
            if (mission == null) return;
            SelectedDifficulty = CurrentSettings.Level;
            StartMission(mission.Number);
        }

        private void OnFinished(MissionState result)
        {
            if (result == MissionState.Victory)
            {
                progress.Complete(mission.Number);
                if (!repository.Save(progress)) Debug.LogWarning("Progreso no guardado; revisa permisos de disco.");
            }
            Time.timeScale = 0;
            Sounds.Result(result==MissionState.Victory);
            int? nextMission = null;
            if (result == MissionState.Victory && progress.CanPlay(mission.Number + 1))
                nextMission = mission.Number + 1;
            ui.ShowResult(Campaign.Get(mission.Number), CurrentSettings, result, mission.FailureReason, nextMission);
            reportCancellation = new CancellationTokenSource();
            ShowReportAsync(mission, events.ToArray(), reportCancellation.Token);
        }

        private async void ShowReportAsync(Mission source, CombatEvent[] snapshot, CancellationToken token)
        {
            try
            {
                var report = await CombatReporter.AnalyzeAsync(snapshot, token);
                if (this != null && !token.IsCancellationRequested && mission == source)
                    ui.UpdateReport("Daño total: " + report.TotalDamage + "  ·  Destruidos: " + report.Destroyed +
                        (report.TopSource.Length == 0 ? "" : "  ·  Más impactos: " + report.TopSource));
            }
            catch (OperationCanceledException) { /* Leaving a mission cancels obsolete results. */ }
            catch (Exception e) { if (this != null) Debug.LogWarning("Informe de combate: " + e.Message); }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1;
            reportCancellation?.Cancel();
            reportCancellation?.Dispose();
            if (ui != null)
            {
                ui.MissionPreviewRequested -= PreviewMission;
                ui.MissionDifficultyRequested -= ChangePreviewDifficulty;
                ui.MissionStartRequested -= StartMission;
                ui.MissionRetryRequested -= Retry;
                ui.MenuRequested -= ReturnMenu;
                Destroy(ui.gameObject);
            }
            if (GameCamera != null) Destroy(GameCamera.gameObject);
        }
    }
}
