using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mavis
{
    /// <summary>Stores the current player and island state between game sessions.</summary>
    public sealed class GameSaveManager : MonoBehaviour
    {
        const int SaveVersion = 2;
        const string SaveFileName = "dark-brine-rot-save.json";
        const string GameplaySceneName = "Gameplay";
        const string SecondIslandScenePath = "Assets/Scenes/Second Island/Second Island.unity";
        const string FirstIslandScenePath = "Assets/Scenes/First Island/Main.unity";
        public const int SlotCount = 3;
        public static int ActiveSlot { get; private set; } = 1;

        public sealed class SlotInfo
        {
            public int number;
            public bool exists, readable;
            public string description;
        }

        static GameSaveManager instance;
        SaveData pendingSave;
        bool restorePending;
        bool restoreRoutineRunning;
        bool autosavePending;
        float nextAutosave, lastAutosave = -10f;

        [Serializable]
        sealed class SaveData
        {
            public int version;
            public Vector3 playerPosition;
            public Quaternion playerRotation;
            public bool hasHealth;
            public float health;
            public bool hasStamina;
            public float stamina;
            public long savedAtUtcTicks;
            public bool hasArrivalState;
            public bool hasLanded;
            public bool hasStick;
            public bool hasHealingPacks;
            public int healingPacksRemaining;
            public string healingCampaign;
            public bool ownsWeaknessGlasses, weaknessGlassesEquipped;
            public float weaknessActiveRemaining, weaknessCooldownRemaining;
            public bool hasWeaponState, ownsTwinBlades, ownsM4A1;
            public int selectedWeapon;
            public bool hasRifleAmmo;
            public int rifleMagazine, rifleReserve;
            public GameWorldProgress.Snapshot world;
            public string scenePath;
        }

#if UNITY_EDITOR
        // Editor verification can use an isolated file without touching a player's save.
        static string editorSavePath;
        public static bool EditorTestSessionActive { get; private set; }
        static string editorTestOriginalCampaign;
        static int editorTestOriginalHealing;

        /// <summary>Keep optional spawn test equipment out of the player's normal save.</summary>
        public static bool BeginEditorTestSession()
        {
            if(EditorTestSessionActive)return true;
            if(IsContinuePending)return false;
            editorTestOriginalCampaign=HealingPackSupply.Campaign;
            editorTestOriginalHealing=HealingPackSupply.Remaining;
            if(string.IsNullOrEmpty(editorSavePath))editorSavePath=Path.GetFullPath("Temp/SecondIslandManualTestSave.json");
            HealingPackSupply.StartNewGame();
            EditorTestSessionActive=true;
            UnityEditor.EditorApplication.playModeStateChanged-=EndEditorTestSession;
            UnityEditor.EditorApplication.playModeStateChanged+=EndEditorTestSession;
            return true;
        }
        static void EndEditorTestSession(UnityEditor.PlayModeStateChange state)
        {
            if(state!=UnityEditor.PlayModeStateChange.ExitingPlayMode)return;
            // Keep the temporary save path until Play stops; shutdown must not
            // write the test inventory back into the real campaign.
            if(EditorTestSessionActive)HealingPackSupply.RestoreCampaign(editorTestOriginalCampaign,editorTestOriginalHealing);
            UnityEditor.EditorApplication.playModeStateChanged-=EndEditorTestSession;
        }
#endif
        static string BaseSavePath =>
#if UNITY_EDITOR
            !string.IsNullOrEmpty(editorSavePath) ? editorSavePath :
#endif
            Path.Combine(Application.persistentDataPath, SaveFileName);

        static string SlotPath(int slot)
        {
            if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            var path = BaseSavePath;
            return slot == 1 ? path : Path.Combine(Path.GetDirectoryName(path),
                Path.GetFileNameWithoutExtension(path) + "-slot-" + slot + ".json");
        }
        static string SavePath => SlotPath(ActiveSlot);
        public static bool HasSave
        {
            get { for (int slot = 1; slot <= SlotCount; slot++) if (ReadSlot(slot, out _)) return true; return false; }
        }
        static bool ReadSlot(int slot, out SaveData data) =>
            TryReadSaveFile(SlotPath(slot), out data) || TryReadSaveFile(SlotPath(slot) + ".bak", out data);

        public static SlotInfo GetSlot(int slot)
        {
            bool readable = ReadSlot(slot, out var data);
            string description = "Empty";
            if (readable)
            {
                string area = data.scenePath == SecondIslandScenePath ? "Second Island" : "First Island";
                string date = data.savedAtUtcTicks > 0 && data.savedAtUtcTicks <= DateTime.MaxValue.Ticks ?
                    new DateTime(data.savedAtUtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "Legacy save";
                description = area + "  /  " + date;
            }
            bool exists = File.Exists(SlotPath(slot)) || File.Exists(SlotPath(slot) + ".bak");
            return new SlotInfo { number = slot, readable = readable, exists = exists,
                description = readable ? description : exists ? "Unreadable save" : description };
        }

        public static bool PrepareNewGame(int slot)
        {
            if (HasSavableGame || IsContinuePending) return false;
            string path = SlotPath(slot), archive = ".previous-" + Guid.NewGuid().ToString("N");
            bool moved = false;
            try
            {
                if (File.Exists(path)) { File.Move(path, path + archive); moved = true; }
                if (File.Exists(path + ".bak")) File.Move(path + ".bak", path + ".bak" + archive);
            }
            catch (Exception exception)
            {
                try { if (moved && !File.Exists(path)) File.Move(path + archive, path); }
                catch (Exception rollback) { Debug.LogError("[Save] Archived progress retained at " + path + archive + ": " + rollback.Message); }
                Debug.LogError("[Save] Could not prepare slot: " + exception.Message);
                return false;
            }
            ActiveSlot = slot;
            CancelPendingContinue();
            GameWorldProgress.Reset();
            HealingPackSupply.StartNewGame();
            return true;
        }
        public static bool IsContinuePending => instance != null && instance.restorePending;
        public static string ContinueScenePath => instance != null && instance.pendingSave != null && instance.pendingSave.scenePath == SecondIslandScenePath ? SecondIslandScenePath : FirstIslandScenePath;
        public static bool HasSavableGame => CanSavePlayer(FindFirstObjectByType<ThirdPersonPlayerController>());

        static bool CanSavePlayer(ThirdPersonPlayerController player)
        {
            if (player == null || (player.gameObject.scene.name != GameplaySceneName && player.gameObject.scene.path != SecondIslandScenePath) ||
                player.GetComponent<GameSaveExcluded>() != null || SkyboardRingRally.IsRacing(player)) return false;
            var health = player.GetComponent<PlayerHealth>();
            var board = player.gameObject.scene.path == SecondIslandScenePath ? FindFirstObjectByType<SkyboardReward>() : null;
            bool savingFlight = board && board.Flying;
            if (IsContinuePending || AdditiveSceneBootstrap.IsLoading || !player.enabled || player.ExternalControlLock || (player.ExternalMovementLock && !savingFlight) ||
                (health != null && health.currentHealth <= 0f) || PlayerDeathRespawn.IsOpen) return false;
            var arrival = player.GetComponent<FirstIslandArrival>();
            return arrival == null || arrival.IsAwake;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            ActiveSlot = 1;
#if UNITY_EDITOR
            editorSavePath=null;EditorTestSessionActive=false;editorTestOriginalCampaign=null;editorTestOriginalHealing=0;
            UnityEditor.EditorApplication.playModeStateChanged-=EndEditorTestSession;
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void CreateManager()
        {
            EnsureManager();
        }

        static GameSaveManager EnsureManager()
        {
            if (instance != null)
                return instance;

            GameSaveManager existing = FindFirstObjectByType<GameSaveManager>();
            if (existing != null)
            {
                instance = existing;
                return instance;
            }

            var managerObject = new GameObject("Game Save Manager");
            instance = managerObject.AddComponent<GameSaveManager>();
            DontDestroyOnLoad(managerObject);
            return instance;
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            if (instance != this)
                return;

            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }

        public static bool QueueContinue() => QueueContinue(ActiveSlot);
        public static bool QueueContinue(int slot)
        {
            if (IsContinuePending || !ReadSlot(slot, out SaveData data))
                return false;

            ActiveSlot = slot;
            GameWorldProgress.Reset();
            GameSaveManager manager = EnsureManager();
            manager.pendingSave = data;
            manager.restorePending = true;
            HealingPackSupply.RestoreCampaign(data.hasHealingPacks ? data.healingCampaign : "legacy",
                data.hasHealingPacks ? data.healingPacksRemaining : HealingPackSupply.Total);
            return true;
        }

        public static void CancelPendingContinue()
        {
            if (instance == null)
                return;

            instance.pendingSave = null;
            instance.restorePending = false;
            instance.restoreRoutineRunning = false;
            instance.autosavePending = false;
        }

        public static bool SaveCurrentGame() => SaveCurrentGame(ActiveSlot);
        public static bool SaveCurrentGame(int slot)
        {
            string destination = SlotPath(slot);
            using var activity=RuntimeStallDiagnostics.Measure("save capture and atomic disk commit");
            ThirdPersonPlayerController player = FindFirstObjectByType<ThirdPersonPlayerController>();
            if (!CanSavePlayer(player)) return false;
            var arrival = player.GetComponent<FirstIslandArrival>();

            try
            {
                var data = new SaveData
                {
                    version = SaveVersion,
                    scenePath = player.gameObject.scene.path == SecondIslandScenePath ? SecondIslandScenePath : FirstIslandScenePath,
                    playerPosition = player.transform.position,
                    playerRotation = player.transform.rotation,
                    savedAtUtcTicks = DateTime.UtcNow.Ticks,
                    hasHealingPacks = true,
                    healingPacksRemaining = HealingPackSupply.Remaining,
                    healingCampaign = HealingPackSupply.Campaign
                };
                if (MarshmallowHollowEntrance.SurfaceSavePose(player, out var surfacePosition, out var surfaceRotation))
                {
                    data.playerPosition = surfacePosition;
                    data.playerRotation = surfaceRotation;
                }
                else if (data.scenePath == SecondIslandScenePath && FindFirstObjectByType<RimExpedition>() is RimExpedition rim &&
                    rim.SafeSavePose(player, out var rimPosition, out var rimRotation))
                {
                    data.playerPosition = rimPosition;
                    data.playerRotation = rimRotation;
                }
                if (arrival != null)
                {
                    data.hasArrivalState = true;
                    data.hasLanded = arrival.HasLanded;
                    data.hasStick = arrival.HasStick;
                }

                PlayerHealth health = player.GetComponent<PlayerHealth>();
                var glasses=player.GetComponent<WeaknessGlasses>();
                if(glasses!=null)
                {
                    data.ownsWeaknessGlasses=glasses.Owned;data.weaknessGlassesEquipped=glasses.Equipped;
                    data.weaknessActiveRemaining=glasses.ActiveRemaining;data.weaknessCooldownRemaining=glasses.CooldownRemaining;
                }
                if (health != null)
                {
                    data.hasHealth = true;
                    data.health = health.currentHealth;
                }

                PlayerStamina stamina = player.GetComponent<PlayerStamina>();
                if (stamina != null)
                {
                    data.hasStamina = true;
                    data.stamina = stamina.currentStamina;
                }

                var weapons = player.GetComponent<SahurWeaponLoadout>();
                if (weapons != null)
                {
                    weapons.Initialize();
                    data.hasWeaponState = true;
                    data.ownsTwinBlades = weapons.HasTwinBlades;
                    data.ownsM4A1 = weapons.HasM4A1;
                    data.selectedWeapon = (int)weapons.CurrentWeapon;
                }

                var rifle = player.GetComponent<SahurRifleCombat>();
                if (rifle != null)
                {
                    data.hasRifleAmmo = true;
                    data.rifleMagazine = rifle.Rounds; data.rifleReserve = rifle.ReserveRounds;
                }

                data.world = GameWorldProgress.Capture(player);
                string directory = Path.GetDirectoryName(destination);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);
                // Commit only a completely written file, preserving the previous save
                // if writing is interrupted or the replacement cannot be completed.
                string temporary = destination + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(destination)) File.Replace(temporary, destination, destination + ".bak");
                else File.Move(temporary, destination);
                ActiveSlot = slot;
                PlayerPrefs.Save();
                Debug.Log("[Save] Game progress saved.");
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Save] Could not save game progress: {exception.Message}");
                return false;
            }
        }

        public static void RequestAutosave()
        {
            if (!Application.isPlaying || IsContinuePending) return;
            var manager = EnsureManager();
            if (!manager.autosavePending)
            {
                manager.autosavePending = true;
                manager.nextAutosave = Mathf.Max(Time.unscaledTime + 1f, manager.lastAutosave + 10f);
            }
        }

        void Update()
        {
            if (!autosavePending || Time.unscaledTime < nextAutosave) return;
            nextAutosave = Time.unscaledTime + 2f;
            if (SaveCurrentGame()) { autosavePending = false; lastAutosave = Time.unscaledTime; }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveCurrentGame();
        }

        void OnApplicationQuit()
        {
            SaveCurrentGame();
            PlayerPrefs.Save();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (restorePending && !restoreRoutineRunning && (scene.name == GameplaySceneName || scene.path == SecondIslandScenePath))
                StartCoroutine(RestoreAfterSceneStarts());
        }

        IEnumerator RestoreAfterSceneStarts()
        {
            restoreRoutineRunning = true;

            // Wait for every additive scene, not an arbitrary number of frames.
            yield return null;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (AdditiveSceneBootstrap.IsLoading && Time.realtimeSinceStartup < deadline) yield return null;
            if (AdditiveSceneBootstrap.IsLoading)
            {
                restoreRoutineRunning = false;
                Debug.LogError("[Save] World loading timed out; continue data retained.");
                yield break;
            }
            yield return null;

            ThirdPersonPlayerController player = null;
            for (int attempt = 0; attempt < 30 && player == null; attempt++)
            {
                player = FindFirstObjectByType<ThirdPersonPlayerController>();
                if (player == null)
                    yield return null;
            }

            try
            {
            if (restorePending && player != null && pendingSave != null)
            {
                SaveData data = pendingSave;
                GameWorldProgress.Restore(data.world, player);
                var chocolate = player.GetComponent<SecondIslandChocolateContact>();
                Vector3 restoredPosition = chocolate ? chocolate.CorrectSavedPosition(data.playerPosition) : data.playerPosition;
                var islandProgress = player.GetComponent<SecondIslandSaveState>();
                var destination = islandProgress ? islandProgress.ResolveSavedPosition(restoredPosition, data.world?.secondIsland) : restoredPosition;
                player.RestoreSavedPose(destination, data.playerRotation);
                islandProgress?.RestoreCoursePosition();
                player.GetComponent<WeaknessGlasses>()?.Restore(data.ownsWeaknessGlasses,data.weaknessGlassesEquipped,data.weaknessActiveRemaining,data.weaknessCooldownRemaining);
                var arrival = player.GetComponent<FirstIslandArrival>();
                if (arrival != null)
                    arrival.RestoreProgress(!data.hasArrivalState || data.hasLanded, !data.hasArrivalState || data.hasStick);

                PlayerHealth health = player.GetComponent<PlayerHealth>();
                if (data.hasHealth && health != null)
                    health.currentHealth = Mathf.Clamp(data.health, 1f, health.maxHealth);
                if (health != null) health.GrantProtection(2f);

                PlayerStamina stamina = player.GetComponent<PlayerStamina>();
                if (data.hasStamina && stamina != null)
                    stamina.currentStamina = Mathf.Clamp(data.stamina, 0f, stamina.maxStamina);

                if (data.hasWeaponState)
                    player.GetComponent<SahurWeaponLoadout>()?.Restore(data.ownsTwinBlades, (SahurWeaponLoadout.Weapon)data.selectedWeapon,data.ownsM4A1);

                if (data.hasRifleAmmo)
                    player.GetComponent<SahurRifleCombat>()?.RestoreAmmo(data.rifleMagazine, data.rifleReserve);

                player.GetComponent<SecondIslandSaveState>()?.RestoreFlight();

                Debug.Log("[Save] Saved game progress restored.");
            }
            else if (restorePending)
            {
                Debug.LogError("[Save] Continue was selected, but the player could not be found in the Gameplay scene.");
                yield break;
            }

            pendingSave = null;
            restorePending = false;
            }
            finally { restoreRoutineRunning = false; }
        }

        static bool TryReadSave(out SaveData data)
        {
            return TryReadSaveFile(SavePath, out data) || TryReadSaveFile(SavePath + ".bak", out data);
        }

        static bool TryReadSaveFile(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path))
                return false;

            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data != null && data.scenePath == "Assets/Scenes/Second Island.unity") data.scenePath = SecondIslandScenePath;
                if (data == null || data.version < 1 || data.version > SaveVersion ||
                    !IsFinite(data.playerPosition.x) || !IsFinite(data.playerPosition.y) ||
                    !IsFinite(data.playerPosition.z) ||
                    !IsFinite(data.playerRotation.x) || !IsFinite(data.playerRotation.y) ||
                    !IsFinite(data.playerRotation.z) || !IsFinite(data.playerRotation.w) ||
                    (data.hasHealth && !IsFinite(data.health)) ||
                    (data.hasStamina && !IsFinite(data.stamina)) ||
                    !IsFinite(data.weaknessActiveRemaining) || !IsFinite(data.weaknessCooldownRemaining) ||
                    (data.hasWeaponState && (data.selectedWeapon < 0 || data.selectedWeapon > 2)))
                {
                    data = null;
                    return false;
                }

                float rotationMagnitude = Mathf.Sqrt(
                    data.playerRotation.x * data.playerRotation.x +
                    data.playerRotation.y * data.playerRotation.y +
                    data.playerRotation.z * data.playerRotation.z +
                    data.playerRotation.w * data.playerRotation.w);
                if (rotationMagnitude < 0.001f)
                {
                    data = null;
                    return false;
                }

                data.playerRotation = data.playerRotation.normalized;
                return true;
            }
            catch (Exception)
            {
                data = null;
                return false;
            }
        }

        static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
