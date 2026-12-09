using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Third-person controller for a model placed on the procedural ocean.</summary>
[RequireComponent(typeof(CharacterController))]
public sealed partial class ThirdPersonPlayerController : MonoBehaviour
{
    [Header("Movement")]
    [Min(0.1f)] public float moveSpeed = 7f;
    [Min(1f)] public float sprintMultiplier = 1.65f;
    [Min(0.1f)] public float rotationSpeed = 14f;
    [Min(0.1f)] public float jumpHeight = 2.25f;
    [Min(0.1f)] public float gravity = 32f;
    [Min(0.1f)] public float acceleration = 26f;
    [Min(0.1f)] public float deceleration = 34f;
    [Range(0.1f, 1f)] public float backwardsSpeedMultiplier = 0.72f;
    [Min(30f)] public float turnSpeedDegrees = 720f;
    [Min(0f)] public float groundStickSpeed = 5f;
    [Tooltip("Restore the pre-attack heading after the animation finishes, without changing its authored travel.")]
    [Range(0.05f, 0.3f)] public float attackFacingRecoveryTime = 0.14f;
      [Tooltip("Original source root-position curves, normalized to each combo slice's playback phase.")]
      [HideInInspector] public AnimationCurve[] comboSourceX;
      [HideInInspector] public AnimationCurve[] comboSourceZ;
      [Tooltip("Scales the sword animation's long lunges to suit Sahur's stick attacks.")]
      [Range(0.1f, 1f)] public float comboTravelScale = 0.65f;
    [Range(0f, 0.3f)] public float coyoteTime = 0.10f;
    [Range(0f, 0.3f)] public float jumpBufferTime = 0.15f;
    public float seaLevel = 0f;

    [Header("Evasion")]
    [Min(0.15f)] public float rollDuration = 0.792793f;
    [Min(0.1f)] public float rollSpeed = 6.5f;
    [Min(0f)] public float rollCooldown = 0.18f;
    [Tooltip("Exits before the source clip's held recovery pose, so the dodge does not visibly freeze on its final frame.")]
    [Range(0.75f, 0.98f)] public float rollAnimationExitPhase = 0.90f;
    [Range(0.01f, 0.16f)] public float rollExitBlend = 0.065f;

    [Header("Air flip")]
    [Tooltip("Tap Dodge in the air to flip and descend quickly. Releasing the key does not cancel it.")]
    [Min(0.2f)] public float airFlipDuration = 0.43f;
    [Tooltip("Minimum downward speed when an airborne dodge begins.")]
    [Min(1f)] public float airFlipFastFallSpeed = 16f;
    // Retain the legacy serialized value in existing scenes and prefabs.
    [HideInInspector] public float airFlipExtraHeight = 1.25f;

    [Header("Water contact")]
    [Tooltip("Spawn lightweight procedural droplets while the character is moving through the sea.")]
    public bool waterSplashes = false;
    [Min(0.1f)] public float splashMinSpeed = 1.15f;
    [Range(0.05f, 0.5f)] public float splashInterval = 0.16f;

    [Header("Swimming")]
    [Min(0.1f)] public float swimSpeed = 7.5f;
    [Min(0.1f)] public float swimAcceleration = 20f;
    [Range(0.2f, 1.2f)] public float swimSubmergeDepth = 0.66f;
    [Min(0.1f)] public float swimBuoyancy = 8f;
    [Min(0.5f)] public float swimStartDepth = 1.15f;
    [Range(0.05f, 0.5f)] public float swimShoreHysteresis = 0.25f;
    [Min(1f)] public float fastSwimMultiplier = 1.75f;
    [Min(0f)] public float fastSwimDrainPerSecond = 3f;
    [Range(0.05f, 0.6f)] public float swimHeadFreeboard = 0.25f;
    [Range(0.3f, 1f)] public float wadingSpeedMultiplier = 0.7f;

    [Header("Underwater presentation")]
    [Tooltip("How far below the surface the third-person camera settles while Sahur is swimming.")]
    [Range(0.15f, 1.2f)] public float underwaterCameraDepth = 0.46f;
    [Range(0.15f, 1f)] public float underwaterOverlayStrength = 0.68f;
    [Tooltip("Show particle bubbles while Sahur is swimming.")]
    public bool underwaterBubbleParticles = false;
    [Range(0.08f, 0.8f)] public float underwaterBubbleInterval = 0.24f;

    [Header("Third-person camera")]
    public const float MinimumCameraDistance = 2.5f;
    public const float MaximumCameraDistance = 16f;
    public const float DefaultCameraDistance = 14f;
    [Min(1f)] public float cameraDistance = DefaultCameraDistance;
    [Tooltip("Camera focus height above the calibrated soles, in authored world units.")]
    [Min(0.5f)] public float cameraHeight = 0.85f;
    [Min(0.1f)] public float cameraFollowSharpness = 20f;
    public bool cameraCollision = true;
    [Min(0.01f)] public float mouseSensitivity = 0.12f;
    public bool invertLookY;
    [Range(-75f, 10f)] public float minPitch = -48f;
    [Range(10f, 85f)] public float maxPitch = 78f;
    [Tooltip("Magnifies the view while aiming the rifle. 1.45 makes distant targets 1.45 times larger.")]
    [Range(1.15f, 2f)] public float rifleAimMagnification = 1.45f;

    CharacterController characterController;
    MarshmallowTraversal marshmallow;
    public void BindMarshmallowTraversal() => marshmallow = GetComponent<MarshmallowTraversal>();
    SecondIslandChocolateContact chocolateContact;
    bool SoftTraversal => marshmallow != null && marshmallow.LowGravityActive;
    float TraversalGravity => SoftTraversal ? marshmallow.gravity : gravity;
    float TraversalJumpHeight => SoftTraversal ? marshmallow.jumpHeight : jumpHeight;
    Animator animator;
    Transform visualTransform;
    Vector3 visualBasePosition;
    Quaternion visualBaseRotation;
    struct ComboMotionSample { public int hash; public float phase; public bool valid; }
    ComboMotionSample comboCurrentSample;
    ComboMotionSample comboNextSample;
    Mavis.SahurAttack combat;
    Mavis.PlayerStamina playerStamina;
    Camera playerCamera;
    Mavis.EnemyLockOn enemyLock;
    Mavis.SahurWeaponLoadout rifleLoadout;
    Mavis.SahurRifleCombat rifleCombat;
    float rifleCameraShoulder;
    PigRoninBoss cameraRonin;
    float nextRoninCameraSearch, roninCameraBlend;
    float rifleAimZoomBlend;
    float rifleRestFov = -1f;
    float rifleAppliedFov = -1f;
    float yaw;
    float pitch = 10f;
    float verticalSpeed;
    float authoredAttackHeight;
    float unsupportedAttackSpeed;
    bool trackingAttackRoot;
    bool hasAttackFacing;
    bool recoveringAttackFacing;
    Quaternion attackFacing;
    Quaternion comboAim;
    bool comboAimPending;
    Quaternion attackRecoveryStart;
    float attackRecoveryElapsed;
    readonly RaycastHit[] attackGroundHits = new RaycastHit[16];
    readonly RaycastHit[] cameraObstacles = new RaycastHit[96];
    float visualBaseOffset;
    float coyoteTimer;
    float jumpBufferTimer;
    float rollTimer;
    float dodgeBufferUntil = -1;
    public bool IsDodging => rollTimer > 0f;
    // A bounded middle portion of the dodge is protected; startup and recovery remain vulnerable.
    public bool DodgeInvulnerable => enabled && gameObject.activeInHierarchy && !ExternalControlLock &&
        rollTimer > 0f && ActiveDodgeDuration > 0f && (perfectStep ||
        1f - rollTimer / ActiveDodgeDuration >= Mavis.CombatFeelProfile.Default.dodgeProtectionStart &&
        1f - rollTimer / ActiveDodgeDuration <= Mavis.CombatFeelProfile.Default.dodgeProtectionEnd);
    float rollCooldownTimer;
    float rollInheritedSpeed;
    float airFlipTimer;
    float airFlipPlaybackDuration;
    readonly RaycastHit[] airFlipGroundHits = new RaycastHit[16];
    bool airFlipUsed;
    Quaternion airFlipVisualSpin = Quaternion.identity;
    Vector3 planarVelocity;
    Vector3 combatPush;
    float combatPushUntil;
    float combatPushDuration;
    Vector3 platformCarryVelocity;
    Vector3 rollDirection;
    bool cameraInitialized;
    bool continuingCinematicCamera;
    float cinematicCameraBlendAge;
    Vector3 cinematicCameraVelocity;
    int motionState;
    float airborneTime;
    float landingTimer;
    float landingImpactSpeed;
    float splashTimer;
    float underwaterBubbleTimer;
    float underwaterBlend;
    bool wasAtSeaSurface;
    bool wasSwimming;
    OceanWorld swimmingOcean;
    SahurMovementPose movementPose;
    float swimExitJumpTimer;
    float swimRippleTimer;
    readonly RaycastHit[] waterGroundHits = new RaycastHit[32];
    public bool Swimming => IsSwimming();
    public float VerticalSpeed => verticalSpeed;
    public Animator CharacterAnimator => animator;
    public SahurMotionContext Motion { get; private set; }
    public bool RifleLocomotionAllowed => enabled && characterController && characterController.enabled && motionState == 0 && rollTimer <= 0 && airFlipTimer <= 0 && IsGroundedOrOnSea() && !Swimming && !ExternalControlLock && !ExternalMovementLock;
    public bool IsSprinting { get; private set; }
    public bool RifleAimRequested => rifleLoadout && rifleLoadout.UsesRifle && !IsSprinting &&
        !(RequestedMoveDirection.sqrMagnitude > .01f && GameInputSettings.Pressed(GameInputSettings.Action.Sprint)) &&
        GameControls.Held(GameControls.Command.Charge) && Cursor.lockState == CursorLockMode.Locked &&
        !PauseSettingsMenu.IsOpen && !Mavis.SahurLoadoutUI.BlocksInput && RifleLocomotionAllowed;
    Vector3 CombatPushVelocity => combatPush*Mathf.Clamp01((combatPushUntil-Time.time)/Mathf.Max(.05f,combatPushDuration));
    public Vector3 WorldVelocity => planarVelocity+platformCarryVelocity+CombatPushVelocity+Vector3.up*verticalSpeed;
    public Vector3 RequestedMoveDirection
    {
        get
        {
            if(ExternalControlLock || Cursor.lockState!=CursorLockMode.Locked)return Vector3.zero;
            Vector2 intent=GameControls.Move;float z=intent.y,x=intent.x;
            return Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(x,0,z),1);
        }
    }
    public bool FastSwimming { get; private set; }
    internal bool CanPoseWaterTransition(SahurMovementPose.WaterTransition transition)
    {
        if (!characterController || !characterController.enabled || ExternalMovementLock ||
            OnFloatingWreckDeck || Motion.Scripted || rollTimer > 0f || airFlipTimer > 0f ||
            (combat != null && combat.IsCombatMotionActive)) return false;

        return transition switch
        {
            SahurMovementPose.WaterTransition.Enter => wasSwimming,
            SahurMovementPose.WaterTransition.WadeOut => !wasSwimming && motionState is 0 or 3 or 4,
            SahurMovementPose.WaterTransition.Breach => swimExitJumpTimer > 0f && motionState is 2 or 3,
            _ => false
        };
    }
    // Story cinematics can keep buoyancy, animation and the camera running while withholding input.
    bool externalControlLock;
    public bool NarrativeControlLock => externalControlLock || SecondIslandAwakening.BlocksInputFor(this);
    public bool ExternalControlLock
    {
        get => NarrativeControlLock;
        set => externalControlLock = value;
    }
    [System.NonSerialized] public bool OnFloatingWreckDeck;
    public bool ExternalMovementLock { get; set; }
    // Owned only by the walking tutorial; normal traversal leaves this null.
    public System.Func<Vector3, Vector3> WalkingTutorialConstraint { get; set; }
    public string ExternalMovementAnimation { get; set; }
    public Transform ExternalCameraFocus { get; set; }
    public bool KeepCameraAboveWater { get; set; }

    // Leave a moving deck through the usual jump, stamina and gravity code.
    public void ApplyCombatPush(Vector3 direction, float speed, float seconds)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < .0001f || speed <= 0f || seconds <= 0f) return;
        combatPush = direction.normalized * speed;
        combatPushDuration = seconds;
        combatPushUntil = Time.time + seconds;
    }

    public void LeaveMovingPlatform(Vector3 velocity, bool jumping = false)
    {
        platformCarryVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
        planarVelocity = Vector3.zero;
        verticalSpeed = -groundStickSpeed;
        coyoteTimer = coyoteTime;
        // The rider releases its deck flag before this controller samples water.
        // Protect a deliberate jump from a wave crest during that handoff.
        if (jumping) swimExitJumpTimer = Mathf.Max(swimExitJumpTimer, .6f);
    }
    public float LowestFootWorldOffset => GetLowestFootOffset();
    public int DodgesPerformed { get; private set; }
    public void NotifyPlatformLanding()
    {
        platformCarryVelocity=Vector3.zero;airborneTime=0;verticalSpeed=-groundStickSpeed;
        landingImpactSpeed=0;landingTimer=.42f;SetMotion(4,"Land",.06f);
    }
    // A candy spring uses the same gravity and airborne animation as a jump.
    public bool TryCandySpring(float height)
    {
        if (!enabled || !characterController || !characterController.enabled || height <= 0f ||
            ExternalControlLock || ExternalMovementLock || Swimming ||
            rollTimer > 0f || airFlipTimer > 0f || GameUITheme.ModalOpen ||
            (combat && combat.IsJumpSlashActive)) return false;
        float launchSpeed = Mathf.Sqrt(2f * TraversalGravity * height);
        if (verticalSpeed >= launchSpeed) return false;
        verticalSpeed = launchSpeed;
        if (SoftTraversal) marshmallow.CancelSpacewalk();
        coyoteTimer = jumpBufferTimer = 0f;
        airborneTime = landingTimer = 0f;
        SetMotion(2, "Jump Start", .1f);
        return true;
    }
    ParticleSystem waterRipples;
    ParticleSystem waterDroplets;
    ParticleSystem underwaterBubbles;
    Material waterVfxMaterial;
    Material underwaterOverlayMaterial;
    Material underwaterBubbleMaterial;
    Mesh waterDropletMesh;
    Mesh waterRippleMesh;
    Renderer underwaterOverlayRenderer;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int LocomotionId = Animator.StringToHash("Base Layer.Locomotion");

    public bool CanUseGroundAttack => characterController != null && verticalSpeed <= 0f && rollTimer <= 0f &&
                                      IsGroundedOrOnSea() && !IsSwimming();
    // Use the same brief ground grace as locomotion across slopes and steps.
    // A jump, dodge, swim, fall or external owner still ends a charge immediately.
    public bool CanMaintainGroundCharge => enabled && characterController && characterController.enabled &&
        verticalSpeed <= 0 && rollTimer <= 0 && airFlipTimer <= 0 &&
        (motionState == 0 || motionState == 3 || motionState == 4) &&
        (IsGroundedOrOnSea() || coyoteTimer > 0 || HasChargeFooting()) && !Swimming && !ExternalControlLock && !ExternalMovementLock;
    readonly RaycastHit[] chargeFootingHits=new RaycastHit[16];
    bool HasChargeFooting()
    {
        // A tiny physical step-down can outlast coyote time when running over
        // uneven terrain. Admit only a nearby walkable surface, never open air.
        if(!characterController || !characterController.enabled || verticalSpeed>0)return false;
        var bounds=characterController.bounds;
        float radius=Mathf.Max(.03f,Mathf.Min(bounds.extents.x,bounds.extents.z)*.7f);
        float tolerance=Mathf.Min(.25f,characterController.stepOffset*Mathf.Abs(transform.lossyScale.y));
        Vector3 origin=new Vector3(bounds.center.x,bounds.min.y+radius+.02f,bounds.center.z);
        int count=Physics.SphereCastNonAlloc(origin,radius,Vector3.down,chargeFootingHits,tolerance+.04f,~0,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++)
        {
            var h=chargeFootingHits[i];
            if(h.collider.transform.IsChildOf(transform)||Mavis.CombatBodyCollision.IsActor(h.collider))continue;
            if(Vector3.Angle(h.normal,Vector3.up)<=characterController.slopeLimit)return true;
        }
        return false;
    }
    public bool CanUseAirAttack => characterController != null && rollTimer <= 0f && airFlipTimer <= 0f &&
                                   (verticalSpeed > 0f || !IsGroundedOrOnSea()) && !IsSwimming();

    public void RestoreSavedPose(Vector3 position, Quaternion rotation) => RestorePose(position,rotation,false);

    // A completed story blend already has a valid idle pose. Keep its phase
    // instead of restarting that same idle on the control-handoff frame.
    public void FinishCinematicPose(Vector3 position, Quaternion rotation) => RestorePose(position,rotation,true);

    void RestorePose(Vector3 position, Quaternion rotation,bool preserveLocomotionPose)
    {
        enemyLock?.Clear();
        if (marshmallow != null) marshmallow.CancelSpacewalk();
        if (characterController == null)
            characterController = GetComponent<CharacterController>();

        bool restoreController = characterController != null && characterController.enabled;
        if (restoreController)
            characterController.enabled = false;

        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));

        if (restoreController)
            characterController.enabled = true;

        yaw = transform.eulerAngles.y;
        pitch = 10f;
        verticalSpeed = 0f;
        planarVelocity = Vector3.zero;
        platformCarryVelocity = Vector3.zero;
        rollTimer = 0f;
        dodgeBufferUntil = -1;
        rollCooldownTimer = 0f;
        airFlipTimer = 0f;airFlipUsed=false;
        cameraInitialized = false;
        continuingCinematicCamera=false;cinematicCameraVelocity=Vector3.zero;
        wasSwimming = FastSwimming = wasAtSeaSurface = false;
        movementPose?.ClearWaterTransition();
        swimExitJumpTimer = swimRippleTimer = 0f;
        airborneTime = landingTimer = landingImpactSpeed = 0f;
        // Loading or respawning on land must not retain a previous swimming state.
        motionState = 0;
        combatPush=Vector3.zero;combatPushUntil=combatPushDuration=0;
        if (animator != null)
        {
            bool alreadyLocomotion=animator.GetCurrentAnimatorStateInfo(0).fullPathHash==LocomotionId ||
                animator.IsInTransition(0)&&animator.GetNextAnimatorStateInfo(0).fullPathHash==LocomotionId;
            if(!preserveLocomotionPose || !alreadyLocomotion)
                animator.CrossFadeInFixedTime("Locomotion", .10f, 0, 0f);
            if(preserveLocomotionPose)animator.SetFloat(SpeedId,0);
        }
        playerStamina?.StopSprinting();
    }

    void Awake()
    {
        if (Application.isPlaying && gameObject.scene.path == "Assets/Scenes/First Island/Gameplay.unity" &&
            GetComponent<Mavis.FirstIslandObjectives>() == null) gameObject.AddComponent<Mavis.FirstIslandObjectives>();
        if (Application.isPlaying && gameObject.scene.path == "Assets/Scenes/Second Island/Second Island.unity" &&
            GetComponent<SecondIslandObjectives>() == null) gameObject.AddComponent<SecondIslandObjectives>();
        if (Application.isPlaying && gameObject.scene.path == "Assets/Scenes/Second Island/Second Island.unity" &&
            GetComponent<SecondIslandSaveState>() == null) gameObject.AddComponent<SecondIslandSaveState>();
        // Shared enemy attacks and targeting identify the player root.
        if(CompareTag("Untagged"))gameObject.tag="Player";
        if(GetComponent<Mavis.WeaknessGlasses>()==null)gameObject.AddComponent<Mavis.WeaknessGlasses>();
        Motion=GetComponent<SahurMotionContext>();if(Motion==null)Motion=gameObject.AddComponent<SahurMotionContext>();
        characterController = GetComponent<CharacterController>();
        combat = GetComponent<Mavis.SahurAttack>();
        marshmallow = GetComponent<MarshmallowTraversal>();
        chocolateContact = GetComponent<SecondIslandChocolateContact>();
        swimmingOcean = FindFirstObjectByType<OceanWorld>();
        playerStamina = GetComponent<Mavis.PlayerStamina>();
        Animator rootAnimator = GetComponent<Animator>();
        var revised=Resources.Load<RuntimeAnimatorController>("Encounter/v006/SahurGameplay");
        if(rootAnimator!=null && rootAnimator.runtimeAnimatorController!=null && rootAnimator.runtimeAnimatorController.name=="SahurGrounded" && revised!=null)
            rootAnimator.runtimeAnimatorController=revised;
        coyoteTime=.10f;jumpBufferTime=.15f;
        visualTransform = transform.Find("Pbr Sahur Visual");
        Animator visualAnimator = visualTransform != null ? visualTransform.GetComponent<Animator>() : null;
        if (rootAnimator != null && visualAnimator != null)
        {
            // Animate the model, not the CharacterController root. Imported FBX
            // root curves otherwise reset the player's world position each frame.
            visualAnimator.enabled = false;
            visualAnimator.runtimeAnimatorController = rootAnimator.runtimeAnimatorController;
            visualAnimator.avatar = rootAnimator.avatar;
            visualAnimator.applyRootMotion = true;
            visualAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            rootAnimator.enabled = false;
            visualAnimator.enabled = true;
            // Assigning a controller/avatar while the visual Animator is disabled can
            // leave its playable graph stale. Rebind now so gameplay triggers such as
            // Attack are handled immediately after the hand-off.
            visualAnimator.Rebind();
            visualAnimator.Update(0f);
            animator = visualAnimator;

            Mavis.SahurAttack attack = GetComponent<Mavis.SahurAttack>();
            if (attack != null) attack.animator = animator;
        }
        else
        {
            animator = visualAnimator != null ? visualAnimator : rootAnimator;
        }
        if (animator != null)
        {
            var rootMotion = animator.GetComponent<SahurRootMotionRelay>();
            if (rootMotion == null) rootMotion = animator.gameObject.AddComponent<SahurRootMotionRelay>();
            rootMotion.Initialize(this, combat);
            animator.applyRootMotion = true;
        }
        ConfigureColliderToModel();
        Vector3 rotation = transform.eulerAngles;
        yaw = rotation.y;
        LockCursor();
        if (GetComponent<Mavis.PlayerHealth>() == null) gameObject.AddComponent<Mavis.PlayerHealth>();
        if (GetComponent<Mavis.SahurHealingPacks>() == null) gameObject.AddComponent<Mavis.SahurHealingPacks>();
        if (GetComponent<Mavis.PlayerDeathRespawn>() == null) gameObject.AddComponent<Mavis.PlayerDeathRespawn>();
        if (GetComponent<Mavis.IslandMapUI>() == null) gameObject.AddComponent<Mavis.IslandMapUI>();
        enemyLock = GetComponent<Mavis.EnemyLockOn>();
        if (enemyLock == null) enemyLock = gameObject.AddComponent<Mavis.EnemyLockOn>();
        movementPose = GetComponent<SahurMovementPose>();
        if (movementPose == null) movementPose = gameObject.AddComponent<SahurMovementPose>();
        if (GetComponent<Mavis.EquipmentInventory>() == null)
            gameObject.AddComponent<Mavis.EquipmentInventory>();
        if (GetComponent<Mavis.SahurWeaponLoadout>() == null)
            gameObject.AddComponent<Mavis.SahurWeaponLoadout>();
        if (GetComponent<Mavis.SahurLoadoutUI>() == null)
            gameObject.AddComponent<Mavis.SahurLoadoutUI>();
    }

    bool runtimePrepared;
    void Start()
    {
        PrepareRuntime();
    }
    public void PrepareRuntime()
    {
        if(runtimePrepared)return;
        runtimePrepared=true;
        playerCamera = Camera.main;
        if (animator != null) { animator.applyRootMotion = true; animator.Play("Locomotion", 0, 0f); animator.Update(0f); }
        ConfigureColliderToModel();
        if (visualTransform != null)
        {
            visualBasePosition = visualTransform.localPosition;
            visualBaseRotation = visualTransform.localRotation;
        }
        CreateWaterSplashEffect();
        CreateUnderwaterPresentation();
    }

    public void ContinueCameraFromCurrentView(Camera view,Vector3 velocity=default,Vector3? faceDirection=null)
    {
        if(view==null)return;
        playerCamera=view;
        Vector3 angles=view.transform.rotation.eulerAngles;
        yaw=angles.y;
        pitch=Mathf.Clamp(Mathf.DeltaAngle(0,angles.x),minPitch,maxPitch);
        if(faceDirection.HasValue)
        {
            var direction=Vector3.ProjectOnPlane(faceDirection.Value,Vector3.up);
            if(direction.sqrMagnitude>.01f)
            {
                yaw=Quaternion.LookRotation(direction).eulerAngles.y;
                pitch=Mathf.Clamp(10f,minPitch,maxPitch);
            }
        }
        cameraInitialized=true;
        continuingCinematicCamera=true;cinematicCameraBlendAge=0;cinematicCameraVelocity=velocity;
    }

    void Update()
    {
        RefreshPerfectCounter();
        IsSprinting = false;
        if (characterController == null)
            return;

        if (Time.timeScale <= 0 || PauseSettingsMenu.IsOpen || Mavis.SahurLoadoutUI.BlocksInput)
        { dodgeBufferUntil=-1; jumpBufferTimer=0; return; }
        if (swimmingOcean == null) swimmingOcean = FindFirstObjectByType<OceanWorld>();
        if (swimmingOcean != null) seaLevel = swimmingOcean.oceanHeight;
        swimExitJumpTimer = Mathf.Max(0f, swimExitJumpTimer - Time.deltaTime);
        if (GameControls.Down(GameControls.Command.Attack) && Cursor.lockState != CursorLockMode.Locked)
            LockCursor();
        bool acceptInput = Cursor.lockState == CursorLockMode.Locked && !ExternalControlLock;

        Vector2 look = acceptInput ? GameControls.LookDelta(mouseSensitivity,Time.deltaTime) * RifleAimLookScale() : Vector2.zero;
        if(TunedControls && look.sqrMagnitude>.0001f)manualCameraLookUntil=Time.time+Response.manualLookGrace;
        yaw += look.x;
        pitch = Mathf.Clamp(pitch + (invertLookY ? look.y : -look.y), minPitch, maxPitch);
        if (acceptInput && Mouse.current!=null && !GameControls.UsingGamepad)
        cameraDistance = Mathf.Clamp(cameraDistance - Mouse.current.scroll.ReadValue().y * 0.004f, MinimumCameraDistance, MaximumCameraDistance);

        // Mounted controls leave camera input available while the platform owns movement.
        if (ExternalMovementLock)
        {
            planarVelocity = Vector3.zero;
            verticalSpeed = rollTimer = rollCooldownTimer = rollInheritedSpeed = 0f;
            airFlipTimer = coyoteTimer = jumpBufferTimer = airborneTime = landingTimer = 0f;
            authoredAttackHeight = unsupportedAttackSpeed = 0f;
            trackingAttackRoot = wasSwimming = FastSwimming = false;
            playerStamina?.StopSprinting();
            if (string.IsNullOrEmpty(ExternalMovementAnimation)) SetMotion(0, "Locomotion", .12f);
            else if (animator != null && (combat == null || !combat.IsCombatMotionActive))
            {
                motionState = 9;
                if (!animator.GetCurrentAnimatorStateInfo(0).IsName(ExternalMovementAnimation) &&
                    !(animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName(ExternalMovementAnimation)))
                    animator.CrossFadeInFixedTime(ExternalMovementAnimation, .12f, 0, 0f);
            }
            if (animator != null) animator.SetFloat(SpeedId, 0f);
            return;
        }

        // Cutscenes and pose restoration can temporarily disable the capsule.
        // Keep mounted camera/animation handling above, but never move an inactive controller.
        if (!characterController.enabled || !characterController.gameObject.activeInHierarchy) return;

        bool hasChocolate = chocolateContact && chocolateContact.isActiveAndEnabled;
        if (hasChocolate) chocolateContact.SampleBeforeMovement();
        bool inChocolate = hasChocolate && chocolateContact.Depth > 0;
        Vector2 moveInput=GameControls.Move;
        Vector3 input = new Vector3(moveInput.x,0,moveInput.y);
        if (input.sqrMagnitude > 1f)
            input.Normalize();
        if (!acceptInput) input = Vector3.zero;

        if (acceptInput) combat?.TryCancelForMovementInput();

        // Running is direction-agnostic: any held WASD direction can sprint.
        bool wantsSprint = input.sqrMagnitude > 0.01f &&
                           GameInputSettings.Pressed(GameInputSettings.Action.Sprint);
        if (!rifleLoadout) rifleLoadout = GetComponent<Mavis.SahurWeaponLoadout>();
        bool holdingRifle = rifleLoadout && rifleLoadout.UsesRifle;
        float groundMoveSpeed = moveSpeed * (holdingRifle ? .5f : 1f);
        float sprintMoveSpeed = moveSpeed * sprintMultiplier * (holdingRifle ? .85f : 1f);
        Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
        Vector3 cameraForward = heading * Vector3.forward;
        Vector3 cameraRight = heading * Vector3.right;
        Vector3 moveDirection = cameraForward * input.z + cameraRight * input.x;
        UpdateComboFacing(moveDirection, look.x, Time.deltaTime);
        Vector3 desiredVelocity = moveDirection * (wantsSprint ? sprintMoveSpeed : groundMoveSpeed);
        Motion.Locomotion(IsSwimming(),IsGroundedOrOnSea());
        if (!acceptInput) dodgeBufferUntil = -1;
        else if (GameInputSettings.PressedThisFrame(GameInputSettings.Action.Dodge)) dodgeBufferUntil = Time.time + Mavis.CombatFeelProfile.Default.inputBuffer;
        // Root-authored grounded cuts can leave a tiny capsule/floor gap for
        // one frame. Reuse the existing bounded footing probe, so a ground
        // dodge does not turn into an instantly-landed air flip.
        bool dodgeGrounded=verticalSpeed<=0 && (IsGroundedOrOnSea() ||
            combat!=null && combat.IsCombatMotionActive && HasChargeFooting());
        bool dodgeReady = dodgeGrounded && rollCooldownTimer <= 0 &&
                          (playerStamina == null || playerStamina.CanSpend(playerStamina.rollCost));
        // Authored attack steps can briefly lift both feet. Retain the press
        // through recovery and allow the existing once-per-jump flip, instead
        // of silently discarding Ctrl until the character lands.
        bool airDodgeReady = !dodgeGrounded && !airFlipUsed && airFlipTimer<=0 && rollCooldownTimer<=0 &&
                            (playerStamina==null || playerStamina.CanSpend(playerStamina.airFlipCost));
        // Combat owns this press's lifetime; passing the movement buffer here
        // would renew its deadline every frame after the key was released.
        bool combatDodge = acceptInput && combat != null && combat.TryConsumeDodgeCancel(
            GameInputSettings.PressedThisFrame(GameInputSettings.Action.Dodge), dodgeReady || airDodgeReady);
        if (combatDodge) dodgeBufferUntil = -1;
        bool combatLocked = combat != null && combat.IsCombatMotionActive;
        bool armCombatMovementAllowed = combat != null && combat.CanTranslateDuringCombat;
        bool movementLocked = combatLocked && !armCombatMovementAllowed;
        bool attackRootMotion = combat != null && combat.UsesAnimationRootMotion;
        if (!attackRootMotion)
        {
            trackingAttackRoot = false;
            authoredAttackHeight = 0f;
            comboCurrentSample = comboNextSample = default;
        }
        if (movementLocked)
            desiredVelocity = Vector3.zero;

        UpdateAttackFacingRecovery(!movementLocked && desiredVelocity.sqrMagnitude > 0.01f);

        if (IsSwimming())
        {
            // Water takes priority over an in-flight attack or dodge.
            combat?.SuspendForSwimming();
            UpdateSwimming(input, moveDirection, wantsSprint, acceptInput &&
                GameInputSettings.PressedThisFrame(GameInputSettings.Action.Jump));
            return;
        }
        FastSwimming = false;

        bool canSprint = wantsSprint && !movementLocked && moveDirection.sqrMagnitude > 0.01f;
        bool sprinting = canSprint &&
                         (playerStamina == null || playerStamina.TickSprint(Time.deltaTime));
        IsSprinting = sprinting;
        if (!sprinting)
        {
            if (!canSprint) playerStamina?.StopSprinting();
            desiredVelocity = movementLocked ? Vector3.zero : moveDirection * groundMoveSpeed;
        }
        bool exitedSwimming = wasSwimming;
        wasSwimming = false;
        if (exitedSwimming)
        {
            // Water movement uses its own state and velocity.  As soon as an
            // island collider takes over, return to the ground blend tree at
            // walking speed before sprint input can accelerate it again.
            Vector3 walkVelocity = (cameraForward * input.z + cameraRight * input.x) * groundMoveSpeed;
            planarVelocity = walkVelocity;
            playerStamina?.StopSprinting();
            if (swimExitJumpTimer <= 0f) verticalSpeed = -groundStickSpeed;
            airborneTime = landingTimer = 0f;
            if (swimExitJumpTimer <= 0f)
            {
                if (!OnFloatingWreckDeck) movementPose?.BeginWaterTransition(SahurMovementPose.WaterTransition.WadeOut);
                SetMotion(0, "Locomotion", OnFloatingWreckDeck ? 0.10f : 0.22f);
            }
        }
        float waterDepth = GetWaterDepth();
        bool wading = swimmingOcean != null && IsAtSeaSurface() && waterDepth > 0f && !exitedSwimming;
        if (wading)
            desiredVelocity *= Mathf.Lerp(1f, wadingSpeedMultiplier, Mathf.Clamp01(waterDepth / swimStartDepth));

        bool grounded = verticalSpeed <= 0f && (IsGroundedOrOnSea() || combatDodge && dodgeGrounded);
        if(grounded && coyoteTimer<=0)platformCarryVelocity=Vector3.zero;
        bool isRolling = rollTimer > 0f;
        bool dodgePressed = WalkingTutorialConstraint == null && acceptInput && !combatLocked && (combatDodge || Time.time <= dodgeBufferUntil);
        bool jumpPressed = WalkingTutorialConstraint == null && acceptInput && !combatLocked &&
                           GameInputSettings.PressedThisFrame(GameInputSettings.Action.Jump);
        if (grounded) airFlipUsed = false;
        rollCooldownTimer = Mathf.Max(0f, rollCooldownTimer - Time.deltaTime);
        if (acceptInput && !combatLocked && !isRolling && grounded && rollCooldownTimer <= 0f &&
            dodgePressed && !jumpPressed &&
            (playerStamina == null || playerStamina.TrySpend(playerStamina.rollCost)))
        {
            // Without WASD, dodge forward in the direction Sahur is facing.
            // Directional dodges still follow the camera-relative input.
            Vector3 dodgeIntent = desiredVelocity.sqrMagnitude > 0.01f
                ? desiredVelocity : transform.forward;
            rollDirection = Vector3.ProjectOnPlane(dodgeIntent, Vector3.up).normalized;
            // Carry the current movement speed into a directional dodge, but
            // never turn leftover braking momentum into a stationary boost.
            rollInheritedSpeed = GetRollInheritedSpeed(planarVelocity, desiredVelocity);
            TryStartPerfectDodge();
            sampledRollDuration=ConfiguredRollDuration;
            ConfigureDodgePlayback();
            TraceControl("Dodge","Action started");
            rollTimer = ActiveDodgeDuration;
            DodgesPerformed++;
            dodgeBufferUntil = -1;
            Mavis.GameplayAudio.Play(Mavis.GameplayAudio.Cue.Dodge, transform.position);
            recoveringAttackFacing = false;
            rollCooldownTimer = ActiveDodgeDuration*(perfectStep?1:Mathf.Clamp(rollAnimationExitPhase,.75f,.98f)) + rollCooldown;
            planarVelocity = rollDirection * (rollSpeed + rollInheritedSpeed);
            isRolling = true;
            jumpBufferTimer = 0f;
            transform.rotation = perfectStep?perfectStepFacing:Quaternion.LookRotation(rollDirection, Vector3.up);
            SetMotion(1, perfectStep ? "Perfect Step" : "Roll", perfectStep ? .04f : .075f);
        }

        coyoteTimer = grounded ? coyoteTime : Mathf.Max(0f, coyoteTimer - Time.deltaTime);
        if (jumpPressed && (!isRolling || DodgeTimeRemaining<=jumpBufferTime))
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
        if (combatLocked)
            jumpBufferTimer = 0f;

        if (grounded && verticalSpeed < 0f && !attackRootMotion)
            verticalSpeed = -groundStickSpeed;
        if (!isRolling && jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            if (playerStamina != null && !playerStamina.TrySpend(playerStamina.jumpCost))
            {
                jumpBufferTimer = 0f;
            }
            else
            {
                verticalSpeed = Mathf.Sqrt(TraversalJumpHeight * 2f * TraversalGravity);
                if(SoftTraversal)marshmallow.CancelSpacewalk();
                // A wet floating deck can lie below a passing crest. Let its jump
                // clear the water before the swimming system can cancel ascent.
                if(OnFloatingWreckDeck)swimExitJumpTimer=Mathf.Max(swimExitJumpTimer,.6f);
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
                grounded = false;
                airborneTime = 0f;
                TraceControl("Jump","Action started");
                SetMotion(2, "Jump Start", 0.10f);
            }
        }

        // A soft surface returns a little energy while walking. Manual jumps,
        // combat, dodges and external movement owners keep their existing priority.
        if (SoftTraversal && marshmallow.WantsBound(grounded, moveDirection.sqrMagnitude > .01f,
            acceptInput && !combatLocked && !isRolling && !ExternalMovementLock && !inChocolate &&
            WalkingTutorialConstraint == null && !OnFloatingWreckDeck && jumpBufferTimer <= 0f, Time.deltaTime))
        {
            verticalSpeed = Mathf.Sqrt(2f * TraversalGravity *
                (sprinting ? marshmallow.sprintingBoundHeight : marshmallow.walkingBoundHeight));
            verticalSpeed += marshmallow.UphillLift(characterController, planarVelocity);
            marshmallow.BeginSpacewalk(verticalSpeed, walking: !sprinting);
            coyoteTimer = jumpBufferTimer = 0f;
            grounded = false;
            airborneTime = 0f;
            SetMotion(2, "Jump Start", .10f);
        }

        // One airborne dodge per flight. Cancel upward momentum immediately,
        // while preserving an already faster fall and the normal collision path.
        if (acceptInput && !combatLocked && !isRolling && !grounded && !airFlipUsed &&
            airFlipTimer <= 0f && rollCooldownTimer <= 0f && dodgePressed &&
            (playerStamina == null || playerStamina.TrySpend(playerStamina.airFlipCost)))
        {
            airFlipUsed = true;
            if(SoftTraversal)marshmallow.CancelSpacewalk();
            verticalSpeed = Mathf.Min(verticalSpeed, -Mathf.Max(1f, airFlipFastFallSpeed));
            airFlipPlaybackDuration = AirFlipDurationBeforeLanding(-verticalSpeed);
            airFlipTimer = airFlipPlaybackDuration;
            rollCooldownTimer = airFlipPlaybackDuration + rollCooldown;
            jumpBufferTimer = 0f;
            dodgeBufferUntil = -1f;
            SetMotion(7, "Air Flip", 0.06f);
        }
        // Preserve the second island's own low-gravity flight. In ordinary
        // gravity, briefly soften descent only while a queued aerial chain is
        // actually in progress; a single chop keeps the normal jump arc.
        bool sustainAirCombo = !grounded && !SoftTraversal && combat != null && combat.SustainAirComboFall;
        if (sustainAirCombo) verticalSpeed = Mathf.Max(verticalSpeed, -2f);
        float verticalDisplacement = verticalSpeed * Time.deltaTime;
        if (attackRootMotion)
            verticalSpeed = unsupportedAttackSpeed; // Source lift plus gravity only when there is no floor.
        else
        {
            // Integrate the ballistic displacement before gravity changes the
            // end velocity. Semi-implicit Euler cut jump height at low FPS.
            verticalDisplacement -= .5f * TraversalGravity * Time.deltaTime * Time.deltaTime;
            verticalSpeed -= TraversalGravity * Time.deltaTime;
            if (sustainAirCombo) verticalSpeed = Mathf.Max(verticalSpeed, -2f);
        }

        bool rollFinishedThisFrame = false;
        if (isRolling)
        {
            // Roll uses code-driven movement so the same animation works for
            // forward, backward, left and right input without root-motion drift.
            float previousRollTimer=rollTimer;
            rollTimer = Mathf.Max(0f, rollTimer - Time.deltaTime);
            float phase = 1f - rollTimer / ActiveDodgeDuration;
            float exitPhase = perfectStep ? 1 : Mathf.Clamp(rollAnimationExitPhase, 0.75f, 0.98f);
            // Never blend into the new input direction while the model is still
            // visibly rolling. That was the source of the sideways skating.
            float brakePhase = Mathf.InverseLerp(0.42f, exitPhase, phase);
            float rollWeight = 1f - Mathf.SmoothStep(0f, 1f, brakePhase);
            // Only the dodge boost brakes. Normal movement keeps its own
            // speed, so walking/running + rolling really is an additive sum.
            // Keep the roll heading fixed until its animation exits.
            float inheritedTarget = desiredVelocity.magnitude;
            float inheritedRate = inheritedTarget > rollInheritedSpeed ? acceleration : deceleration;
            rollInheritedSpeed = Mathf.MoveTowards(rollInheritedSpeed, inheritedTarget, inheritedRate * Time.deltaTime);
            planarVelocity = rollDirection * (rollInheritedSpeed + rollSpeed * (perfectStep?1f:rollDuration/ActiveDodgeDuration) * rollWeight);
            if(perfectStep)
            {
                // Integrate the same 2m ease curve at every frame rate. World
                // collision remains owned by the existing CharacterController.
                float now=Mathf.Clamp01(phase),before=Mathf.Clamp01(1-previousRollTimer/ActiveDodgeDuration);
                float a=Mathf.SmoothStep(0,1,before),b=Mathf.SmoothStep(0,1,now);
                planarVelocity=rollDirection*(perfectStepDistance*(b-a)/Mathf.Max(.00001f,Time.deltaTime));
            }

            // The imported 44-frame clip pauses in its recovery pose. Fade out
            // just before that tail, and hand both animation and movement over
            // on this same frame.
            rollFinishedThisFrame = phase >= exitPhase || rollTimer <= 0f;
            if (rollFinishedThisFrame)
            {
                Vector3 exitVelocity=rollDirection*rollInheritedSpeed;
                rollTimer = 0f;
                rollInheritedSpeed = 0f;
                if(perfectStep&&perfectAttacker)perfectCounterUntil=Time.time+perfectCounterWindow;
                if(!perfectStep)planarVelocity = TunedControls ? Vector3.MoveTowards(exitVelocity,
                    desiredVelocity,acceleration*Response.acceleration*Response.redirect*Time.deltaTime) : desiredVelocity;
            }
        }
        else
        {
            if (attackRootMotion)
                planarVelocity = Vector3.zero;
            // Keep airborne chop momentum through its movement lock. Landing and
            // external control restore normal braking; gravity/collision stay live.
            else if (grounded || combat == null || !combat.IsJumpSlashActive || ExternalControlLock)
            {
                planarVelocity = AdvanceLocomotion(desiredVelocity, grounded, Time.deltaTime);
            }
        }
        // Hostile displacement is independent of voluntary locomotion. Adding it
        // into planarVelocity every frame compounded one hit into lasting momentum.
        float pushEnd=Mathf.Clamp(combatPushUntil-Time.time,0,combatPushDuration);
        float pushStart=Mathf.Clamp(combatPushUntil-Time.time+Time.deltaTime,0,combatPushDuration);
        Vector3 pushVelocity=combatPush*((pushStart*pushStart-pushEnd*pushEnd)/
            Mathf.Max(.00001f,2*combatPushDuration*Time.deltaTime));
        float downwardSpeedBeforeMove = verticalSpeed;
        Vector3 movementStart=transform.position;
        float walkStrideScale = 1f;
        Vector3 chocolateDrift = Vector3.zero;
        if (!attackRootMotion)
        {
            if (!isRolling && !sprinting && !combatLocked && !holdingRifle && !wading && !exitedSwimming &&
                !OnFloatingWreckDeck && WalkingTutorialConstraint == null && (!enemyLock || !enemyLock.IsLocked) &&
                moveDirection.sqrMagnitude > .01f)
            {
                if (SoftTraversal)
                {
                    if (!grounded)
                        walkStrideScale = marshmallow.WalkBoundStrideScale(verticalSpeed + TraversalGravity * .5f * Time.deltaTime);
                }
                else if (grounded && verticalSpeed <= 0f)
                    walkStrideScale = WalkStrideScale(groundMoveSpeed, Time.deltaTime);
            }

            Vector3 locomotion = planarVelocity * walkStrideScale;
            if (inChocolate && grounded && acceptInput && !isRolling && !combatLocked)
            {
                chocolateDrift = chocolateContact.Current;
                locomotion = locomotion * chocolateContact.SpeedFactor + chocolateDrift;
            }
            Vector3 movementDelta = (locomotion + platformCarryVelocity + pushVelocity) * Time.deltaTime
                + Vector3.up * verticalDisplacement;
            movementDelta=FollowWalkableGround(movementDelta,grounded);
            if (WalkingTutorialConstraint != null) movementDelta = WalkingTutorialConstraint(movementDelta);
            Vector3 beforeMove=transform.position;
            bool lowStep = grounded && verticalDisplacement <= 0f && motionState == 0 && !isRolling &&
                airFlipTimer <= 0f && !ExternalControlLock && !OnFloatingWreckDeck && !SoftTraversal &&
                (combat == null || !combat.IsCombatMotionActive);
            CollisionFlags collisions = MoveWithLowStep(characterController, movementDelta, lowStep);
            if(playerStamina && acceptInput && !movementLocked && !sprinting && !isRolling && airFlipTimer<=0f &&
                moveDirection.sqrMagnitude>.01f && groundMoveSpeed>.01f && Time.deltaTime>0f)
            {
                Vector3 travel=Vector3.ProjectOnPlane(transform.position-beforeMove,Vector3.up);
                float directed=Mathf.Max(0f,Vector3.Dot(travel,moveDirection.normalized));
                playerStamina.TickWalking(Time.deltaTime,directed/(groundMoveSpeed*Time.deltaTime));
            }
            if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;
            if ((collisions & CollisionFlags.Below) != 0 && verticalSpeed < 0f)
                verticalSpeed = -groundStickSpeed;
        }
        UpdateWaterSplash(Mathf.Max(0f, -downwardSpeedBeforeMove));

        // The exit velocity was already blended above, before the controller
        // moved.  Only change the animation state here; changing velocity at
        // this point would create a one-frame delay after the dodge.
        if (rollFinishedThisFrame)
        {
            SetMotion(0, "Locomotion", rollExitBlend);
        }

        bool onGround = verticalSpeed <= 0f && IsGroundedOrOnSea();
        if (hasChocolate) chocolateContact.AfterMovement(onGround, Mathf.Max(0f, -downwardSpeedBeforeMove));
        if(onGround)platformCarryVelocity=Vector3.zero;
        if (airFlipTimer > 0f)
            airFlipTimer = onGround ? 0f : Mathf.Max(0f, airFlipTimer - Time.deltaTime);
        if (!onGround && !isRolling)
        {
            airborneTime += Time.deltaTime;
            bool chargingOnStep = combat != null && combat.IsCharging && CanMaintainGroundCharge;
            if (!chargingOnStep && airFlipTimer <= 0f && (airborneTime > 0.18f || motionState == 0 || motionState == 7))
                SetMotion(3, "Jump Loop", 0.12f);
        }
        else if (onGround && (motionState == 2 || motionState == 3 || motionState == 7))
        {
            if (SoftTraversal) marshmallow.Land(Mathf.Max(0f,-downwardSpeedBeforeMove));
            landingTimer = 0.42f;
            landingImpactSpeed=Mathf.Max(0,-downwardSpeedBeforeMove);
            SetMotion(4, "Land", 0.09f);
        }
        float actualPlanarSpeed=attackRootMotion ? planarVelocity.magnitude :
            Vector3.ProjectOnPlane((transform.position-movementStart)/Mathf.Max(.0001f,Time.deltaTime),Vector3.up).magnitude;
        if (motionState == 4)
        {
            // Moving landings keep the contact compression but give the legs
            // back before a planted recovery can skate several metres.
            if(onGround && !movementLocked && desiredVelocity.sqrMagnitude>.01f && actualPlanarSpeed>moveSpeed*.15f)
                landingTimer=Mathf.Min(landingTimer,Mathf.Lerp(TunedControls?Response.movingLanding:.14f,
                    TunedControls?Response.movingLanding+.08f:.24f,Mathf.InverseLerp(14,24,landingImpactSpeed)));
            landingTimer -= Time.deltaTime;
            if (landingTimer <= 0f) SetMotion(0, "Locomotion", 0.12f);
        }

        if (animator != null)
        {
            // rollTimer is now authoritative: it avoids retaining the stale
            // pre-update isRolling value on the frame that the roll finishes.
            // Drive the blend tree with the underlying speed so the step pulse
            // does not blend the animation in and out of a walk on each step.
            float strideSpeed = actualPlanarSpeed;
            if (chocolateDrift.sqrMagnitude > 0f)
            {
                // Advection can move a planted Sahur. Only his own travel drives the legs.
                Vector3 travel = (transform.position - movementStart) / Mathf.Max(.0001f, Time.deltaTime);
                strideSpeed = Mathf.Min(planarVelocity.magnitude * walkStrideScale,
                    Vector3.ProjectOnPlane(travel - chocolateDrift, Vector3.up).magnitude);
            }
            float animationSpeed=rollTimer>0 ? 0 : strideSpeed / walkStrideScale;
            float damping=animationSpeed>animator.GetFloat(SpeedId) ? (TunedControls ? Response.animationAcceleration : .065f) : (TunedControls ? Response.animationBraking : .085f);
            animator.SetFloat(SpeedId,animationSpeed,damping,Time.deltaTime);
            MatchLocomotionStride(animationSpeed);
            UpdateLockFootwork();
            if(animationSpeed<.03f && animator.GetFloat(SpeedId)<.05f)animator.SetFloat(SpeedId,0);
        }

        if (!rifleLoadout) rifleLoadout = GetComponent<Mavis.SahurWeaponLoadout>();
        if (!rifleCombat) rifleCombat = GetComponent<Mavis.SahurRifleCombat>();
        bool rifleFacing = rifleLoadout && rifleLoadout.UsesRifle && RifleLocomotionAllowed &&
            (!IsSprinting || rifleCombat && rifleCombat.FirePoseActive);
        // A short sidestep displaces the capsule without turning away from the
        // fight. Ordinary rolls retain their original direction-facing behavior.
        if(perfectStep && isRolling)transform.rotation=perfectStepFacing;
        else if (!movementLocked && !recoveringAttackFacing && (rifleFacing ||
            TunedControls && enemyLock && enemyLock.IsLocked && !IsSprinting && rollTimer<=0 && onGround))
        {
            Quaternion aim = enemyLock && enemyLock.IsLocked ? enemyLock.FacingRotation() : Quaternion.Euler(0, yaw, 0);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, aim, turnSpeedDegrees * Time.deltaTime);
        }
        else if (!movementLocked && !recoveringAttackFacing && planarVelocity.sqrMagnitude > 0.01f)
        {
            Vector3 facingIntent=TunedControls && !isRolling && moveDirection.sqrMagnitude>.01f ? moveDirection : planarVelocity;
            Quaternion desired = Quaternion.LookRotation(new Vector3(facingIntent.x, 0f, facingIntent.z), Vector3.up);
            float turnRate = isRolling ? turnSpeedDegrees * 1.8f : turnSpeedDegrees * (TunedControls ? Response.turning : 1f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnRate * Time.deltaTime);
        }
        if (armCombatMovementAllowed && hasAttackFacing)
            attackFacing = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
    }

    public void BeginAttackFacing()
    {
        // Keep the gameplay heading (which can be steered between hits), never
        // capture the imported body's local animation twist as a new heading.
        if (hasAttackFacing) return;
        if (enemyLock != null && enemyLock.IsLocked) transform.rotation = enemyLock.FacingRotation();
        else if (recoveringAttackFacing) transform.rotation = attackFacing;
        recoveringAttackFacing = false;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        attackFacing = forward.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(forward.normalized, Vector3.up)
            : Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        hasAttackFacing = true;
    }

    void UpdateComboFacing(Vector3 moveDirection, float horizontalLook, float deltaTime)
    {
        if (combat == null || !combat.IsGroundComboActive)
        {
            comboAimPending = false;
            return;
        }
        // Remember input during the hit; apply it when recovery/windup opens.
        if (enemyLock != null && enemyLock.IsLocked)
        {
            comboAim = enemyLock.FacingRotation();
            comboAimPending = true;
        }
        else if (moveDirection.sqrMagnitude > .01f)
        {
            comboAim = Quaternion.LookRotation(Vector3.ProjectOnPlane(moveDirection, Vector3.up), Vector3.up);
            comboAimPending = true;
        }
        else if (Mathf.Abs(horizontalLook) > .0001f)
        {
            comboAim = Quaternion.Euler(0, yaw, 0);
            comboAimPending = true;
        }
        if (!hasAttackFacing || !combat.CanSteerGroundCombo || !comboAimPending) return;
        attackFacing = Quaternion.RotateTowards(attackFacing, comboAim, turnSpeedDegrees * Mathf.Max(0, deltaTime));
        transform.rotation = attackFacing;
        recoveringAttackFacing = false;
    }

    public void EndAttackFacing(bool immediate = false)
    {
        if (!hasAttackFacing && !recoveringAttackFacing) return;
        hasAttackFacing = false;
        comboAimPending = false;
        trackingAttackRoot = false;
        authoredAttackHeight = 0f;
        comboCurrentSample = comboNextSample = default;
        attackRecoveryStart = transform.rotation;
        attackRecoveryElapsed = 0f;
        recoveringAttackFacing = !immediate;
        if (immediate)
        {
            transform.rotation = attackFacing;
            if (visualTransform != null) visualTransform.localRotation = visualBaseRotation;
        }
    }

    void UpdateAttackFacingRecovery(bool movementRequested)
    {
        if (!recoveringAttackFacing) return;
        // Intentional movement/dodging takes priority over recovery. Merely
        // orbiting the camera does not change the remembered attack heading.
        if (movementRequested || rollTimer > 0f)
        {
            recoveringAttackFacing = false;
            return;
        }
        attackRecoveryElapsed += Time.deltaTime;
        float phase = Mathf.Clamp01(attackRecoveryElapsed / Mathf.Max(0.05f, attackFacingRecoveryTime));
        transform.rotation = Quaternion.Slerp(attackRecoveryStart, attackFacing, Mathf.SmoothStep(0f, 1f, phase));
        if (phase >= 1f) recoveringAttackFacing = false;
    }

    public void ApplyAttackRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
    {
        if (!isActiveAndEnabled || ExternalMovementLock || characterController == null || !characterController.enabled || combat == null || !combat.UsesAnimationRootMotion ||
            PauseSettingsMenu.IsOpen)
            return;

        // Unity supplies the imported clip's world-space root delta after
        // humanoid retargeting and transition blending. The controller only
        // resolves that delta against real collision; it never invents a step.
        if (!trackingAttackRoot)
        {
            trackingAttackRoot = true;
            authoredAttackHeight = 0f;
            unsupportedAttackSpeed = 0f;
        }
        if (combat.IsGroundComboActive && visualTransform != null)
        {
            // Separating body yaw changes X/Z root projection during blends.
            // Read the original positional curves in their original frame;
            // keep native feet-based Y for the source jump.
            if (TryGetComboSourceTravel(out Vector3 sourceTravel))
            {
                Vector3 worldTravel = (transform.rotation * visualBaseRotation) * sourceTravel;
                deltaPosition.x = worldTravel.x;
                deltaPosition.z = worldTravel.z;
            }
        }
        if (combat.IsHeavyAttackActive && hasAttackFacing)
        {
            // This imported strike travels sideways and turns almost 180
            // degrees. Retain its authored distance, timing, and vertical
            // lift, but carry the charge along the direction Sahur aimed.
            float authoredPlanarDistance = Vector3.ProjectOnPlane(deltaPosition, Vector3.up).magnitude;
            Vector3 forward = attackFacing * Vector3.forward;
            deltaPosition.x = forward.x * authoredPlanarDistance;
            deltaPosition.z = forward.z * authoredPlanarDistance;
        }
        authoredAttackHeight += deltaPosition.y;
        characterController.Move(deltaPosition);
        // Each hit keeps its aimed heading during the damaging arc. The
        // natural local spine/hips twists remain in the imported pose, but its
        // extracted trajectory yaw must not change the gameplay heading.
        if ((combat.IsGroundComboActive || combat.IsHeavyAttackActive) && hasAttackFacing)
            transform.rotation = attackFacing;
        else
            transform.rotation = transform.rotation * deltaRotation;
        FollowAttackGroundSupport();
    }

    void FollowAttackGroundSupport()
    {
        float scaleY = transform.lossyScale.y;
        float contactTolerance = characterController.skinWidth * scaleY + 0.02f;

        // Root motion is authored on a flat floor. Follow a descending physical
        // surface only while the source's feet are at floor level; keep its
        // actual jump height untouched. This changes no X/Z travel or timing.
        Vector3 foot = transform.TransformPoint(characterController.center -
            Vector3.up * (characterController.height * 0.5f));
        float sourceLift = Mathf.Max(0f, authoredAttackHeight);
        float probeHeight = characterController.stepOffset * scaleY;
        int count = Physics.RaycastNonAlloc(foot - Vector3.up * sourceLift + Vector3.up * probeHeight,
            Vector3.down, attackGroundHits, probeHeight * 2f + contactTolerance,
            ~0, QueryTriggerInteraction.Ignore);
        float supportY = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = attackGroundHits[i];
            if (hit.collider.transform.IsChildOf(transform) || Mavis.CombatBodyCollision.IsActor(hit.collider)) continue;
            if (Vector3.Angle(hit.normal, Vector3.up) > characterController.slopeLimit) continue;
            supportY = Mathf.Max(supportY, hit.point.y);
        }

        // Keep the source jump relative to its floor, but never use root motion
        // to suspend the actor after that floor ends. Carry the falling speed
        // into normal movement if the attack ends before the actor lands.
        float drop = foot.y - sourceLift - supportY;
        if (float.IsNegativeInfinity(supportY) || drop > probeHeight)
        {
            unsupportedAttackSpeed -= TraversalGravity * Time.deltaTime;
            var flags = characterController.Move(Vector3.up * unsupportedAttackSpeed * Time.deltaTime);
            if ((flags & CollisionFlags.Below) != 0) unsupportedAttackSpeed = 0f;
            verticalSpeed = unsupportedAttackSpeed;
            return;
        }

        unsupportedAttackSpeed = 0f;
        verticalSpeed = 0f;
        if (authoredAttackHeight > contactTolerance) return;
        if (drop > characterController.skinWidth * scaleY && drop <= probeHeight)
            characterController.Move(Vector3.down * drop);
    }

    static float GetRollInheritedSpeed(Vector3 currentVelocity, Vector3 desiredVelocity)
    {
        if (desiredVelocity.sqrMagnitude <= 0.01f)
            return 0f;
        return Vector3.ProjectOnPlane(currentVelocity, Vector3.up).magnitude;
    }

    bool TryGetComboSourceTravel(out Vector3 travel)
    {
        travel = Vector3.zero;
        if (animator == null || comboSourceX == null || comboSourceZ == null ||
            comboSourceX.Length != 3 || comboSourceZ.Length != 3) return false;
        bool transitioning = animator.IsInTransition(0);
        Vector3 Delta(AnimatorStateInfo state, ComboMotionSample previous, bool incoming,
            out ComboMotionSample sample)
        {
            sample = default;
            for (int stage = 0; stage < 3; stage++)
            {
                string name = stage == 0 ? combat.comboOneState : stage == 1 ? combat.comboTwoState : combat.comboThreeState;
                if (!state.IsName(name) || comboSourceX[stage] == null || comboSourceZ[stage] == null) continue;
                float phase = Mathf.Clamp01(state.normalizedTime);
                // A completed blend promotes the incoming cache even when a
                // same-state restart advances past the old outgoing phase.
                if (!incoming && (!transitioning || !previous.valid || previous.hash != state.fullPathHash || phase < previous.phase) &&
                    comboNextSample.valid && comboNextSample.hash == state.fullPathHash)
                    previous = comboNextSample;
                float from = previous.valid && previous.hash == state.fullPathHash && phase >= previous.phase
                    ? previous.phase : incoming ? 0f : phase;
                sample = new ComboMotionSample { hash = state.fullPathHash, phase = phase, valid = true };
                return new Vector3(comboSourceX[stage].Evaluate(phase) - comboSourceX[stage].Evaluate(from), 0f,
                    comboSourceZ[stage].Evaluate(phase) - comboSourceZ[stage].Evaluate(from));
            }
            return Vector3.zero;
        }
        Vector3 current = Delta(animator.GetCurrentAnimatorStateInfo(0), comboCurrentSample, false, out var currentSample);
        ComboMotionSample nextSample = default;
        travel = current;
        if (transitioning)
        {
            Vector3 next = Delta(animator.GetNextAnimatorStateInfo(0), comboNextSample, true, out nextSample);
            float weight = Mathf.Clamp01(animator.GetAnimatorTransitionInfo(0).normalizedTime);
            travel = Vector3.Lerp(current, next, weight);
        }
        comboCurrentSample = currentSample;
        comboNextSample = nextSample;
          travel = Vector3.Scale(travel, visualTransform.lossyScale) *
                   (animator.humanScale * comboTravelScale);
        return true;
    }

    public void BeginComboSourceTravel(int stage)
    {
        if (animator == null || combat == null) return;
        // Seed the outgoing pose and incoming clip explicitly. This avoids
        // replaying old displacement on restart or losing it on a slow frame.
        var state = animator.GetCurrentAnimatorStateInfo(0);
        comboCurrentSample = new ComboMotionSample
            { hash = state.fullPathHash, phase = Mathf.Clamp01(state.normalizedTime), valid = true };
        string destination = stage == 0 ? combat.comboOneState : stage == 1 ? combat.comboTwoState : combat.comboThreeState;
        comboNextSample = new ComboMotionSample
            { hash = Animator.StringToHash("Base Layer." + destination), phase = 0f, valid = true };
    }

    void LateUpdate()
    {
        SampleControlDiagnostics();
        UpdateAirFlipVisual();
        if (marshmallow != null && marshmallow.Active && Time.deltaTime > 0f && !PauseSettingsMenu.IsOpen) marshmallow.TickFeedback();
        if (marshmallow != null && Time.deltaTime > 0f && !PauseSettingsMenu.IsOpen)
            marshmallow.ApplyVisual(visualTransform, GetLowestFootOffset(), verticalSpeed,
                !Swimming && !ExternalControlLock && !ExternalMovementLock && rollTimer <= 0f &&
                airFlipTimer <= 0f && (combat == null || !combat.IsCombatMotionActive));
        if(Swimming && !ExternalControlLock && !ExternalMovementLock && characterController.enabled &&
            animator!=null && animator.isHuman && Time.deltaTime>0 && !PauseSettingsMenu.IsOpen)
        {
            // Swimming Update uses the preceding animation pose. Check the
            // actual breathing point after this frame's stroke/body roll too;
            // a rising crest must not cover his face during that pose change.
            var breathing=animator.GetBoneTransform(HumanBodyBones.Head);
            if(breathing!=null)
            {
                float clearance=OceanSurfaceSampler.Height(swimmingOcean,breathing.position,playerCamera)+swimHeadFreeboard-.05f-breathing.position.y;
                if(clearance>0)characterController.Move(Vector3.up*Mathf.Min(clearance,8*Time.deltaTime));
            }
        }
        if (playerCamera == null)
            playerCamera = Camera.main;
        if (playerCamera == null)
            return;

        Quaternion cameraRotation = Quaternion.Euler(pitch, yaw, 0f);
        // The calibrated offset is local; use its existing world-space accessor.
        Vector3 focus = transform.position + Vector3.up * ((TunedControls?GetLowestFootOffset():visualBaseOffset) + cameraHeight);
        if (SoftTraversal) focus.y += marshmallow.CameraOffset;
        if (Swimming && animator != null && animator.isHuman)
        {
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) focus = head.position + Vector3.up * 0.25f;
        }
        if (ExternalCameraFocus != null) focus = ExternalCameraFocus.position + Vector3.up * .25f;
        float followDistance = cameraDistance;
        if (SoftTraversal) followDistance += marshmallow.CameraPullback;
        if (gameObject.scene.path == "Assets/Scenes/Second Island/Second Island.unity" && !cameraRonin && Time.time >= nextRoninCameraSearch)
        { nextRoninCameraSearch=Time.time+2f; cameraRonin=FindFirstObjectByType<PigRoninBoss>(); }
        bool closeRonin=cameraRonin && cameraRonin.FightActive && !Swimming && !ExternalControlLock && !ExternalCameraFocus &&
            Vector3.Distance(transform.position,cameraRonin.transform.position)<12f;
        roninCameraBlend=Mathf.Lerp(roninCameraBlend,closeRonin?1f:0f,1f-Mathf.Exp(-5f*Time.deltaTime));
        followDistance=Mathf.Lerp(followDistance,Mathf.Max(followDistance,8.5f),roninCameraBlend);
        if (enemyLock != null && enemyLock.IsLocked && !Mavis.SahurLoadoutUI.BlocksInput && !PauseSettingsMenu.IsOpen)
        {
            Vector3 toward = enemyLock.AimPoint - focus;
            if (toward.sqrMagnitude > .01f)
            {
                var desiredRotation = Quaternion.LookRotation(toward).eulerAngles;
                float blend = TunedControls && Time.time<manualCameraLookUntil ? 0 : 1f - Mathf.Exp(-8f * Time.deltaTime);
                yaw = Mathf.LerpAngle(yaw, desiredRotation.y, blend);
                float targetPitch = Mathf.DeltaAngle(0f, desiredRotation.x);
                pitch = Mathf.Lerp(pitch, Mathf.Clamp(targetPitch, minPitch, maxPitch), blend);
                cameraRotation = Quaternion.Euler(pitch, yaw, 0f);
                Vector3 lockFocus=Vector3.Lerp(focus,enemyLock.AimPoint,.25f);
                float focusAdvance=TunedControls?Mathf.Max(0,Vector3.Dot(lockFocus-focus,cameraRotation*Vector3.forward)):0;
                focus=lockFocus;
                // Framing both actors must not move the lens several metres
                // closer to Sahur merely because its focus moved toward the foe.
                followDistance = Mathf.Clamp(Mathf.Max(cameraDistance+focusAdvance, toward.magnitude * .45f + 2f), cameraDistance, MaximumCameraDistance);
            }
        }
        bool shoulderView = rifleLoadout && rifleLoadout.UsesRifle && !Swimming && !ExternalControlLock && !ExternalCameraFocus;
        float shoulderTarget = shoulderView ? (RifleAimRequested ? 1.6f : .8f) * Mathf.Abs(transform.lossyScale.y) / 3f : 2.4f*roninCameraBlend;
        rifleCameraShoulder = Mathf.Lerp(rifleCameraShoulder, shoulderTarget, 1f - Mathf.Exp(-12f * Time.deltaTime));
        if (rifleCameraShoulder > .001f)
        {
            Vector3 side = cameraRotation * Vector3.right;
            float shoulder = rifleCameraShoulder;
            if (cameraCollision)
            {
                int count = Physics.SphereCastNonAlloc(focus, .12f, side, cameraObstacles, shoulder, ~0, QueryTriggerInteraction.Ignore);
                var lateralHits = count == cameraObstacles.Length ? Physics.SphereCastAll(focus, .12f, side, shoulder, ~0, QueryTriggerInteraction.Ignore) : cameraObstacles;
                if (lateralHits != cameraObstacles) count = lateralHits.Length;
                for (int i = 0; i < count; i++)
                    if (!lateralHits[i].collider.transform.IsChildOf(transform) && !Mavis.CombatBodyCollision.IsActor(lateralHits[i].collider))
                        shoulder = Mathf.Min(shoulder, Mathf.Max(0, lateralHits[i].distance - .08f));
            }
            focus += side * shoulder;
        }
        Vector3 desiredPosition = focus - cameraRotation * Vector3.forward * followDistance;

        // Pull the camera forward if a solid island/prop stands between it and the player.
        float closest = followDistance;
        if (cameraCollision)
        {
            int count=Physics.SphereCastNonAlloc(focus,0.12f,(desiredPosition-focus).normalized,
                cameraObstacles,followDistance,~0,QueryTriggerInteraction.Ignore);
            // Exceptionally dense foliage uses the full query rather than losing a wall.
            var hits=count==cameraObstacles.Length?Physics.SphereCastAll(focus,.12f,
                (desiredPosition-focus).normalized,followDistance,~0,QueryTriggerInteraction.Ignore):cameraObstacles;
            if(hits!=cameraObstacles)count=hits.Length;
            for(int i=0;i<count;i++)
            {
                var hit=hits[i];
                if (hit.collider.transform.IsChildOf(transform) || Mavis.CombatBodyCollision.IsActor(hit.collider)) continue;
                closest = Mathf.Min(closest, Mathf.Max(0.4f, hit.distance - 0.08f));
            }
        }
        desiredPosition = focus - cameraRotation * Vector3.forward * closest;
        if (KeepCameraAboveWater && swimmingOcean != null)
            desiredPosition.y = Mathf.Max(desiredPosition.y, OceanSurfaceSampler.Height(swimmingOcean, desiredPosition, playerCamera) + .8f);

        if (!cameraInitialized)
        {
            playerCamera.transform.SetPositionAndRotation(desiredPosition, cameraRotation);
            cameraInitialized = true;
            smoothControlFocus=focus;controlCameraDistance=closest;controlFollowValid=true;
            UpdateUnderwaterPresentation(IsCameraUnderwater());
            enemyLock?.RefreshMarker();
            ApplyRifleAimZoom();
            return;
        }

        float smoothFactor = 1f - Mathf.Exp(-cameraFollowSharpness * Time.deltaTime);
        // Obstruction contraction is immediate; easing only on release avoids
        // spending several frames inside the wall while the camera catches up.
        bool cinematicHandoff=continuingCinematicCamera;
        Vector3 followPosition=Vector3.Lerp(playerCamera.transform.position,desiredPosition,smoothFactor);
        bool directControlCamera=TunedControls&&!continuingCinematicCamera&&!Swimming&&!SoftTraversal&&
            !ExternalControlLock&&!ExternalMovementLock&&!ExternalCameraFocus&&!KeepCameraAboveWater;
        if(directControlCamera)
            followPosition=FollowControlCamera(focus,cameraRotation,closest);
        else controlFollowValid=false;
        if(continuingCinematicCamera)
        {
            // Carry the cinematic's velocity into normal follow, then restore
            // its response gradually. The ordinary high sharpness otherwise
            // pulled a distant story camera tens of metres on its first frame.
            cinematicCameraBlendAge+=Time.deltaTime;
            float t=Mathf.Clamp01(cinematicCameraBlendAge/.9f);
            t=t*t*t*(t*(t*6-15)+10);
            float smoothTime=Mathf.Lerp(.4f,2/Mathf.Max(.1f,cameraFollowSharpness),t);
            followPosition=Vector3.SmoothDamp(playerCamera.transform.position,desiredPosition,
                ref cinematicCameraVelocity,smoothTime,Mathf.Infinity,Time.deltaTime);
        }
        Vector3 fromFocus=followPosition-focus;
        if(cameraCollision && !cinematicHandoff && closest<followDistance && fromFocus.magnitude>closest)
            followPosition=focus+fromFocus.normalized*closest;
        if(cameraCollision)
            followPosition=ClampCameraTravel(cinematicHandoff ? playerCamera.transform.position : focus,followPosition);
        if(cinematicHandoff && (cinematicCameraBlendAge>=1.5f && Vector3.Distance(followPosition,desiredPosition)<1.25f ||
            cinematicCameraBlendAge>=.9f && Vector3.Distance(followPosition,desiredPosition)<.05f))
            continuingCinematicCamera=false;
        playerCamera.transform.SetPositionAndRotation(
            followPosition,
            directControlCamera ? cameraRotation : Quaternion.Slerp(playerCamera.transform.rotation, cameraRotation, smoothFactor));
        UpdateUnderwaterPresentation(IsCameraUnderwater());
        enemyLock?.RefreshMarker();
        ApplyRifleAimZoom();
    }

    float RifleAimLookScale()
    {
        if (rifleRestFov < 1f || rifleAppliedFov < 1f) return 1f;
        return Mathf.Clamp(rifleAppliedFov / rifleRestFov, .45f, 1f);
    }

    bool RifleAimZoomHeld()
    {
        if (!rifleLoadout) rifleLoadout = GetComponent<Mavis.SahurWeaponLoadout>();
        if (!rifleCombat) rifleCombat = GetComponent<Mavis.SahurRifleCombat>();
        return rifleCombat && rifleCombat.IsAiming && ExternalCameraFocus == null;
    }

    void ApplyRifleAimZoom()
    {
        if (playerCamera == null) return;
        bool held = RifleAimZoomHeld();
        if (!held && rifleAimZoomBlend <= 0f && rifleAppliedFov < 0f) return;

        float current = playerCamera.fieldOfView;
        if (rifleAppliedFov < 0f || Mathf.Abs(current - rifleAppliedFov) > .25f)
        {
            rifleRestFov = current;
            if (!held) rifleAimZoomBlend = 0f;
        }

        if (!held && Time.timeScale <= 0f) rifleAimZoomBlend = 0f;
        else
        {
            float target = held ? 1f : 0f;
            float rate = held ? 10f : 14f;
            rifleAimZoomBlend += (target - rifleAimZoomBlend) * (1f - Mathf.Exp(-rate * Time.deltaTime));
            if (Mathf.Abs(rifleAimZoomBlend - target) < .001f) rifleAimZoomBlend = target;
        }

        if (!held && rifleAimZoomBlend <= 0f)
        {
            if (rifleRestFov > 1f && rifleAppliedFov >= 0f && Mathf.Abs(current - rifleAppliedFov) <= .25f)
                playerCamera.fieldOfView = rifleRestFov;
            rifleAimZoomBlend = 0f;
            rifleAppliedFov = -1f;
            return;
        }

        if (rifleRestFov < 1f) return;
        float zoomed = rifleRestFov / Mathf.Max(1.05f, rifleAimMagnification);
        float weight = rifleAimZoomBlend * rifleAimZoomBlend * (3f - 2f * rifleAimZoomBlend);
        rifleAppliedFov = Mathf.Lerp(rifleRestFov, zoomed, weight);
        playerCamera.fieldOfView = rifleAppliedFov;
    }

    void ReleaseRifleAimZoom()
    {
        if (playerCamera != null && rifleAppliedFov >= 0f && rifleRestFov > 1f &&
            Mathf.Abs(playerCamera.fieldOfView - rifleAppliedFov) <= .25f)
            playerCamera.fieldOfView = rifleRestFov;
        rifleAimZoomBlend = 0f;
        rifleAppliedFov = -1f;
    }

    Vector3 ClampCameraTravel(Vector3 from,Vector3 destination)
    {
        // Check the actual smoothed camera ray as well as the desired pose.
        // A rotating follow camera can still be beside the player while its
        // desired pose is behind him. A wall on that intermediate ray is not
        // necessarily hit by the desired-pose cast, even after radial clamping.
        // During a cinematic handoff sweep from the previous camera position
        // so the distant view approaches an obstruction without teleporting.
        Vector3 delta=destination-from;float length=delta.magnitude;
        if(length<.0001f)return destination;
        int count=Physics.SphereCastNonAlloc(from,.12f,delta/length,cameraObstacles,length,~0,QueryTriggerInteraction.Ignore);
        var hits=count==cameraObstacles.Length ? Physics.SphereCastAll(from,.12f,delta/length,length,~0,QueryTriggerInteraction.Ignore) : cameraObstacles;
        if(hits!=cameraObstacles)count=hits.Length;
        float distance=length;
        for(int i=0;i<count;i++)
        {
            var hit=hits[i];
            if(hit.collider.transform.IsChildOf(transform) || Mavis.CombatBodyCollision.IsActor(hit.collider))continue;
            distance=Mathf.Min(distance,Mathf.Max(0,hit.distance-.08f));
        }
        return from+delta/length*distance;
    }

    bool IsCameraUnderwater()
    {
        if (swimmingOcean == null || playerCamera == null) return false;
        float surface = OceanSurfaceSampler.Height(swimmingOcean, playerCamera.transform.position, playerCamera);
        // A small dead band keeps the overlay from flickering at the surface.
        return playerCamera.transform.position.y < surface + (underwaterBlend > 0.05f ? 0.08f : -0.12f);
    }

    // Only ordinary grounded movement gets the extra step clearance. Keep the
    // authored setting for jump/dodge/combat and the existing support probes.
    static CollisionFlags MoveWithLowStep(CharacterController motor, Vector3 delta, bool allowLowStep)
    {
        float originalStep = motor.stepOffset;
        try
        {
            if (allowLowStep && Vector3.ProjectOnPlane(delta, Vector3.up).sqrMagnitude > .000001f)
                motor.stepOffset = Mathf.Max(originalStep, Mathf.Min(.45f, motor.height));
            return motor.Move(delta);
        }
        finally { if (motor.stepOffset != originalStep) motor.stepOffset = originalStep; }
    }

    void ConfigureColliderToModel()
    {
        using var measurement=new Unity.Profiling.ProfilerMarker("Sahur.ConfigureCollider").Auto();
        characterController = GetComponent<CharacterController>();
        SkinnedMeshRenderer[] renderers = GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0)
            return;

        Bounds localBounds = new Bounds();
        bool initialized = false;
        var mesh = new Mesh();
        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            // BakeMesh's default already includes the renderer scale. Asking
            // for unscaled vertices prevents TransformPoint from applying it twice.
            renderer.BakeMesh(mesh, true);
            if(TryAlignedSkinBounds(transform,renderer,mesh,out var sampledBounds))
            {
                if(!initialized){localBounds=sampledBounds;initialized=true;}else localBounds.Encapsulate(sampledBounds);
                continue;
            }
            foreach(var vertex in mesh.vertices)
            {
                var point = transform.InverseTransformPoint(renderer.transform.TransformPoint(vertex));
                if (!initialized) { localBounds = new Bounds(point, Vector3.zero); initialized = true; }
                else localBounds.Encapsulate(point);
            }
        }
        if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        if (!initialized) return;

        characterController.height = Mathf.Max(1f, localBounds.size.y);
        // The animated bone colliders describe the limbs and torso. Keep this
        // movement capsule inside the torso so it does not block contact early.
        characterController.radius = Mathf.Clamp(Mathf.Min(localBounds.size.x, localBounds.size.z) * 0.25f, 0.15f, characterController.height * 0.45f);
        characterController.center = new Vector3(0f, localBounds.center.y, 0f);
        visualBaseOffset = localBounds.min.y;
        characterController.skinWidth = 0.015f;
        characterController.stepOffset = 0.22f;
        characterController.minMoveDistance = 0f;
        Mavis.CombatBodyCollision.Ensure(gameObject);
    }

    static bool TryAlignedSkinBounds(Transform owner,SkinnedMeshRenderer skin,Mesh baked,out Bounds bounds)
    {
        bounds=default;
        var matrix=owner.worldToLocalMatrix*skin.transform.localToWorldMatrix;
        // Transforming an AABB is exact for an axis-aligned skin frame.
        // A rotated/sheared skin retains the original per-vertex calculation.
        for(int row=0;row<3;row++)
        {
            int dominant=0;for(int column=1;column<3;column++)
                if(Mathf.Abs(matrix[row,column])>Mathf.Abs(matrix[row,dominant]))dominant=column;
            float scale=Mathf.Abs(matrix[row,dominant]);if(scale<1e-8f)return false;
            for(int column=0;column<3;column++)
                if(column!=dominant && Mathf.Abs(matrix[row,column])>scale*1e-6f)return false;
        }
        // BakeMesh does not refresh its bounds to the sampled animation.
        // Recalculate on the actual baked vertices before using the corners.
        baked.RecalculateBounds();var sample=baked.bounds;bool first=true;
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
        {
            var point=owner.InverseTransformPoint(skin.transform.TransformPoint(sample.center+
                Vector3.Scale(sample.extents,new Vector3(x,y,z))));
            if(first){bounds=new Bounds(point,Vector3.zero);first=false;}else bounds.Encapsulate(point);
        }
        return true;
    }

    void SetMotion(int state, string name, float blend)
    {
        if (combat != null && combat.IsCombatMotionActive && !combat.CanMoveDuringCombat) return;
        if (motionState == state) return;
        motionState = state;
        if (animator != null) animator.CrossFadeInFixedTime(name, blend, 0, 0f);
    }

    // Called only after the aerial cut's damage window. Match the destination to
    // real footing/input instead of blending an airborne body through ground idle.
    public bool BeginJumpSlashRecovery(float blend)
    {
        if (animator == null || combat == null || !combat.IsJumpSlashActive) return false;
        bool grounded = CanUseGroundAttack;
        bool moving = RequestedMoveDirection.sqrMagnitude > .01f;
        string destination = grounded ? moving ? "Locomotion" : "Land" : "Jump Loop";
        int hash = Animator.StringToHash("Base Layer." + destination);
        if (!animator.HasState(0, hash)) return false;
        motionState = grounded ? moving ? 0 : 4 : 3;
        if (grounded && !moving){landingTimer=.42f;landingImpactSpeed=Mathf.Max(0,-verticalSpeed);}
        animator.CrossFadeInFixedTime(hash, Mathf.Max(.05f, blend), 0, 0f);
        return true;
    }
    public void PrepareChargeLocomotion()
    {
        if (animator == null) return;
        // Charge only overrides the arms. The base layer must leave a landing
        // or roll-recovery pose so its Speed blend tree can animate the legs.
        bool transitioning = animator.IsInTransition(0);
        int activeHash = transitioning
            ? animator.GetNextAnimatorStateInfo(0).fullPathHash
            : animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        if (activeHash != LocomotionId)
            animator.CrossFadeInFixedTime(LocomotionId, 0.10f, 0, 0f);
        motionState = 0;
    }

    float AirFlipDurationBeforeLanding(float downwardSpeed)
    {
        // Shorten the visual turn when the floor is close, so the character
        // can recover upright without delaying the requested descent.
        Bounds bounds = characterController.bounds;
        Vector3 origin = new Vector3(bounds.center.x, bounds.min.y + .15f, bounds.center.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, airFlipGroundHits,
            downwardSpeed * airFlipDuration + TraversalGravity * airFlipDuration * airFlipDuration * .5f + .2f,
            ~0, QueryTriggerInteraction.Ignore);
        float distance = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = airFlipGroundHits[i];
            if (hit.collider.transform.IsChildOf(transform) || Mavis.CombatBodyCollision.IsActor(hit.collider)) continue;
            distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - .15f));
        }
        if (float.IsPositiveInfinity(distance)) return airFlipDuration;
        float time = (Mathf.Sqrt(downwardSpeed * downwardSpeed + 2f * TraversalGravity * distance) - downwardSpeed) /
                     Mathf.Max(.1f, TraversalGravity);
        return Mathf.Clamp(time * .85f, .07f, Mathf.Max(.07f, airFlipDuration));
    }

    void UpdateAirFlipVisual()
    {
        if (visualTransform == null) return;

        if (combat != null && combat.IsGroundComboActive)
        {
            airFlipVisualSpin = Quaternion.identity;
            visualTransform.localPosition = visualBasePosition;
            visualTransform.localRotation = visualBaseRotation;
            return;
        }

        // The imported roll stores its full rotation as humanoid root motion.
        // Root motion is not applied during rolls, so rotate only the
        // visual around the movement capsule's centre to show the somersault
        // without tilting or displacing the CharacterController and camera.
        if (airFlipTimer > 0f)
        {
            float phase = Mathf.Clamp01(1f - airFlipTimer / Mathf.Max(.07f, airFlipPlaybackDuration));
            // Keep almost constant angular speed. A full SmoothStep stalls at
            // both ends and makes the middle of this short flip rush past.
            float spinPhase = Mathf.Lerp(phase, Mathf.SmoothStep(0f, 1f, phase), 0.18f);
            airFlipVisualSpin = Quaternion.Euler(360f * spinPhase, 0f, 0f);
        }
        else
        {
            // A landing or collision can end the timer between frames. Blend
            // the remaining tilt back to upright rather than snapping it.
            float recovery = 1f - Mathf.Exp(-Time.deltaTime / 0.06f);
            airFlipVisualSpin = Quaternion.Slerp(airFlipVisualSpin, Quaternion.identity, recovery);
            if (Quaternion.Angle(airFlipVisualSpin, Quaternion.identity) < 0.2f)
                airFlipVisualSpin = Quaternion.identity;
        }

        Vector3 pivot = characterController.center;
        visualTransform.localPosition = pivot + airFlipVisualSpin * (visualBasePosition - pivot);
        visualTransform.localRotation = airFlipVisualSpin * visualBaseRotation;
    }

    bool IsGroundedOrOnSea()
    {
        return characterController != null && (characterController.isGrounded || OnFloatingWreckDeck);
    }

    bool IsAtSeaSurface()
    {
        // Island colliders lift the calibrated soles above sea level.  This keeps
        // water effects off beaches, rocks and props without adding water colliders.
        float surface = wasSwimming && swimmingOcean != null ?
            OceanSurfaceSampler.Height(swimmingOcean, transform.position, playerCamera) : seaLevel;
        return transform.position.y + GetLowestFootOffset() <= surface + 0.045f;
    }

    bool IsSwimming()
    {
        if (ExternalMovementLock) return false;
        // A wave washing over a physical wreck deck does not remove its solid footing.
        if (OnFloatingWreckDeck) return false;
        if (characterController == null || swimmingOcean == null || !swimmingOcean.isActiveAndEnabled ||
            swimExitJumpTimer > 0f || !IsAtSeaSurface()) return false;
        // Grounded does not necessarily mean dry: the new seabed can be far
        // below the water. Use actual water depth and a stable shore dead band.
        float threshold = wasSwimming ? swimStartDepth - swimShoreHysteresis : swimStartDepth;
        return GetWaterDepth() > Mathf.Max(0.5f, threshold);
    }

    float GetWaterDepth()
    {
        if (characterController == null) return 0f;
        float feet = transform.position.y + GetLowestFootOffset();
        Vector3 origin = new Vector3(transform.position.x, feet + 0.5f, transform.position.z);
        int count = Physics.RaycastNonAlloc(origin, Vector3.down, waterGroundHits,
            Mathf.Max(5f, characterController.height + 2f), ~0, QueryTriggerInteraction.Ignore);
        float floor = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = waterGroundHits[i];
            if (hit.collider.transform.IsChildOf(transform) || Mavis.CombatBodyCollision.IsActor(hit.collider) ||
                Vector3.Angle(hit.normal, Vector3.up) > characterController.slopeLimit) continue;
            floor = Mathf.Max(floor, hit.point.y);
        }
        return float.IsNegativeInfinity(floor) ? float.PositiveInfinity : seaLevel - floor;
    }

    void UpdateSwimming(Vector3 input, Vector3 desiredVelocity, bool wantsFastSwim, bool jumpPressed)
    {
        bool enteringWater = !wasSwimming;
        float entryImpact = enteringWater ? Mathf.InverseLerp(1f, 12f, -verticalSpeed) : 0f;
        platformCarryVelocity=Vector3.zero;
        rollTimer = 0f;
        rollInheritedSpeed = 0f;
        rollCooldownTimer = 0f;
        airFlipTimer = 0f;
        airFlipUsed = false;
        airFlipVisualSpin = Quaternion.identity;
        if (visualTransform != null)
        {
            visualTransform.localPosition = visualBasePosition;
            visualTransform.localRotation = visualBaseRotation;
        }
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        verticalSpeed = 0f;
        hasAttackFacing = recoveringAttackFacing = trackingAttackRoot = false;
        authoredAttackHeight = unsupportedAttackSpeed = 0f;

        float movementScale = Mathf.Clamp01(input.magnitude);
        bool canFastSwim = wantsFastSwim && movementScale > 0.01f;
        FastSwimming = canFastSwim && (playerStamina == null ||
            playerStamina.TickSprint(Time.deltaTime, fastSwimDrainPerSecond));
        if (!canFastSwim) playerStamina?.StopSprinting();
        Vector3 swimVelocity = desiredVelocity.sqrMagnitude > 0.001f
            ? desiredVelocity.normalized * swimSpeed * movementScale * (FastSwimming ? fastSwimMultiplier : 1f)
            : Vector3.zero;
        planarVelocity = Vector3.MoveTowards(planarVelocity, swimVelocity, swimAcceleration * Time.deltaTime);

        float surface = OceanSurfaceSampler.Height(swimmingOcean, transform.position, playerCamera);
        float targetY = surface - GetLowestFootOffset() - swimSubmergeDepth * Mathf.Abs(transform.lossyScale.y);
        if (animator != null && animator.isHuman)
        {
            // Idle treading and prone strokes have very different head heights.
            // Float the breathing point, rather than submerging the prone pose.
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) targetY = surface + swimHeadFreeboard - (head.position.y - transform.position.y);
        }
        // Exponential correction cannot overshoot at low frame rates or after a pause.
        float buoyancyVelocity = (targetY - transform.position.y) *
            (1f - Mathf.Exp(-swimBuoyancy * Time.deltaTime)) / Mathf.Max(0.0001f, Time.deltaTime);
        buoyancyVelocity = Mathf.Clamp(buoyancyVelocity, -8f, 8f);
        characterController.Move((planarVelocity + Vector3.up * buoyancyVelocity) * Time.deltaTime);

        bool moving = planarVelocity.sqrMagnitude > 0.12f;
        if (enteringWater)
        {
            movementPose?.BeginWaterTransition(SahurMovementPose.WaterTransition.Enter, entryImpact);
            if (waterSplashes)
            {
                // One quiet breach ripple sells the waterline far better than a
                // continuous fountain of polygon droplets around the swimmer.
                EmitWaterSplash(0.46f, 2);
            }
            wasSwimming = true;
        }
        UpdateUnderwaterBubbles(moving);
        swimRippleTimer -= Time.deltaTime;
        if (moving && waterSplashes && swimRippleTimer <= 0f)
        {
            EmitWaterSplash(FastSwimming ? 0.34f : 0.20f, 0);
            swimRippleTimer = FastSwimming ? 0.25f : 0.4f;
        }
        // Sprint uses its own freestyle stroke; exhaustion immediately returns to the normal swim.
        bool blendedSwim=animator!=null && animator.HasState(0,Animator.StringToHash("Swimming"));
        if(blendedSwim)
        {
            float strokeAmount = Mathf.Clamp01(planarVelocity.magnitude / Mathf.Max(.1f, swimSpeed));
            if (enteringWater)
            {
                animator.SetFloat("SwimAmount", strokeAmount);
                animator.SetFloat("SwimFastBlend", 0f);
            }
            else
            {
                animator.SetFloat("SwimAmount", strokeAmount, .18f, Time.deltaTime);
                animator.SetFloat("SwimFastBlend", FastSwimming ? 1 : 0, .25f, Time.deltaTime);
            }
            SetMotion(5,"Swimming",.18f);
        }
        else SetMotion(!moving ? 6 : FastSwimming ? 8 : 5,
            !moving ? "Swim Idle" : FastSwimming ? "Swim Fast" : "Swim Forward", 0.18f);
        if (animator != null)
            animator.SetFloat(SpeedId, moving ? planarVelocity.magnitude : 0f, 0.08f, Time.deltaTime);
        if (moving)
        {
            Quaternion desired = Quaternion.LookRotation(new Vector3(planarVelocity.x, 0f, planarVelocity.z), Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, turnSpeedDegrees * Time.deltaTime);
        }
        // A short breach helps over shallow shore lips, not an unlimited deep-water jump.
        if (jumpPressed && GetWaterDepth() < characterController.height + 0.35f &&
            (playerStamina == null || playerStamina.TrySpend(playerStamina.jumpCost)))
        {
            swimExitJumpTimer = 0.45f;
            verticalSpeed = Mathf.Sqrt(2f * gravity * (jumpHeight + Mathf.Min(swimSubmergeDepth, 0.8f)));
            playerStamina?.StopSprinting();
            FastSwimming = false;
            movementPose?.BeginWaterTransition(SahurMovementPose.WaterTransition.Breach);
            SetMotion(2, "Jump Start", 0.10f);
        }
    }

    float GetLowestFootOffset()
    {
        // The baked mesh and CharacterController can differ slightly between
        // animation poses.  Taking the lower of both prevents falling through
        // the visual-only ocean after travelling far from island colliders.
        float colliderFoot = characterController != null
            ? characterController.center.y - characterController.height * 0.5f
            : visualBaseOffset;
        return Mathf.Min(visualBaseOffset, colliderFoot) * Mathf.Abs(transform.lossyScale.y);
    }

    void CreateWaterSplashEffect()
    {
        if (!waterSplashes || waterRipples != null)
            return;

        Shader shader = Shader.Find("DarkBrine/Procedural Water VFX");
        if (shader == null)
            return;
        waterVfxMaterial = new Material(shader) { name = "Procedural Water VFX Material" };
        waterVfxMaterial.SetColor("_Tint", new Color(.9f, .94f, .95f));

        waterRippleMesh = CreateRippleMesh();
        waterDropletMesh = CreateDropletMesh();
        waterRipples = CreateWaterParticleSystem("Water Ripple Rings", waterRippleMesh, 12, 0.62f, 0f);
        waterDroplets = CreateWaterParticleSystem("Water Splash Columns", waterDropletMesh, 24, 0.44f, 1.35f);

        var size = waterRipples.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.28f, 1f, 1.9f));
        var ringColor = waterRipples.colorOverLifetime;
        ringColor.enabled = true;
        ringColor.color = new ParticleSystem.MinMaxGradient(CreateFadeGradient(
            new Color(.88f, .93f, .94f, .20f), new Color(.66f, .74f, .77f, 0f)));

        var dropletColor = waterDroplets.colorOverLifetime;
        dropletColor.enabled = true;
        dropletColor.color = new ParticleSystem.MinMaxGradient(CreateFadeGradient(
            new Color(.9f, .94f, .96f, .48f), new Color(.65f, .73f, .77f, 0f)));
    }

    void UpdateWaterSplash(float impactSpeed)
    {
        if (!waterSplashes || waterRipples == null || waterDroplets == null)
            return;

        bool atSeaSurface = IsAtSeaSurface();
        float horizontalSpeed = new Vector2(planarVelocity.x, planarVelocity.z).magnitude;
        if (atSeaSurface && !wasAtSeaSurface && impactSpeed > 3.2f)
            EmitWaterSplash(0.9f, 5);

        if (atSeaSurface && horizontalSpeed >= splashMinSpeed)
        {
            splashTimer -= Time.deltaTime;
            if (splashTimer <= 0f)
            {
                float intensity = Mathf.InverseLerp(splashMinSpeed, rollSpeed, horizontalSpeed);
                EmitWaterSplash(0.30f + intensity * 0.38f, rollTimer > 0f ? 4 : 2);
                splashTimer = Mathf.Lerp(splashInterval * 2.1f, splashInterval * 1.25f, intensity);
            }
        }
        else
        {
            splashTimer = 0f;
        }
        wasAtSeaSurface = atSeaSurface;
    }

    void EmitWaterSplash(float intensity, int count)
    {
        // A swimming character is intentionally below the surface, but the
        // ring and droplets must always emit just above the real water plane.
        float surface = swimmingOcean != null ? OceanSurfaceSampler.Height(swimmingOcean, transform.position, playerCamera) : seaLevel;
        Vector3 contact = new Vector3(transform.position.x, surface + 0.025f, transform.position.z);
        var ripple = new ParticleSystem.EmitParams
        {
            position = contact,
            rotation3D = new Vector3(0f, Random.Range(0f, 360f), 0f),
            startSize = Mathf.Lerp(.45f, 1.1f, intensity),
            startLifetime = Mathf.Lerp(.32f, .60f, intensity),
            startColor = new Color(.9f, .94f, .95f, Mathf.Lerp(.20f, .42f, intensity))
        };
        waterRipples.Emit(ripple, intensity > 0.82f ? 2 : 1);

        for (int index = 0; index < count; index++)
        {
            float angle = (index / (float)count) * Mathf.PI * 2f + Random.Range(-0.22f, 0.22f);
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            var particle = new ParticleSystem.EmitParams
            {
                position = contact + outward * Random.Range(0.06f, 0.30f),
                velocity = outward * Random.Range(.5f, 1.6f) * intensity + Vector3.up * Random.Range(1.2f, 3f) * intensity,
                startSize = Random.Range(.025f, .075f) * Mathf.Lerp(.8f, 1.2f, intensity),
                startLifetime = Random.Range(0.30f, 0.56f),
                startColor = Color.Lerp(new Color(.72f, .8f, .84f, .35f), new Color(.94f, .97f, .98f, .65f), Random.value)
            };
            waterDroplets.Emit(particle, 1);
        }
    }

    ParticleSystem CreateWaterParticleSystem(string name, Mesh mesh, int maxParticles, float lifetime, float gravity)
    {
        var effect = new GameObject(name);
        effect.transform.SetParent(transform, false);
        var particleSystem = effect.AddComponent<ParticleSystem>();
        var main = particleSystem.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;
        main.startLifetime = lifetime;
        main.startSize = 1f;
        main.gravityModifier = gravity;
        var emission = particleSystem.emission;
        emission.enabled = false;
        var renderer = particleSystem.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = mesh;
        renderer.sharedMaterial = waterVfxMaterial;
        renderer.enableGPUInstancing = false;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        particleSystem.Play();
        return particleSystem;
    }

    void CreateUnderwaterPresentation()
    {
        if (playerCamera == null)
            return;

        Shader overlayShader = Shader.Find("DarkBrine/Underwater Overlay");
        if (overlayShader != null)
        {
            underwaterOverlayMaterial = new Material(overlayShader) { name = "Underwater Camera Overlay" };
            var overlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
            overlay.name = "Underwater Camera Overlay";
            overlay.transform.SetParent(playerCamera.transform, false);
            overlay.transform.localPosition = new Vector3(0f, 0f, 0.42f);
            overlay.transform.localRotation = Quaternion.identity;
            overlay.transform.localScale = new Vector3(5f, 5f, 1f);
            Destroy(overlay.GetComponent<Collider>());
            underwaterOverlayRenderer = overlay.GetComponent<Renderer>();
            underwaterOverlayRenderer.sharedMaterial = underwaterOverlayMaterial;
            underwaterOverlayRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            underwaterOverlayRenderer.receiveShadows = false;
            underwaterOverlayRenderer.enabled = false;
        }

        if (!underwaterBubbleParticles)
            return;

        Shader bubbleShader = Shader.Find("DarkBrine/Underwater Bubble");
        if (bubbleShader == null)
            return;

        underwaterBubbleMaterial = new Material(bubbleShader) { name = "Underwater Bubble Material" };
        var effect = new GameObject("Underwater Bubble Trail");
        effect.transform.SetParent(transform, false);
        underwaterBubbles = effect.AddComponent<ParticleSystem>();
        var main = underwaterBubbles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 16;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.13f);
        main.gravityModifier = -0.16f;
        var emission = underwaterBubbles.emission;
        emission.enabled = false;
        var renderer = underwaterBubbles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = underwaterBubbleMaterial;
        renderer.enableGPUInstancing = false;
        underwaterBubbles.Play();
    }

    void UpdateUnderwaterPresentation(bool swimming)
    {
        float targetBlend = swimming ? underwaterOverlayStrength * .65f : 0f;
        underwaterBlend = Mathf.MoveTowards(underwaterBlend, targetBlend, Time.deltaTime * 2.8f);
        if (underwaterOverlayRenderer == null || underwaterOverlayMaterial == null)
            return;

        underwaterOverlayRenderer.enabled = underwaterBlend > 0.005f;
        underwaterOverlayMaterial.SetFloat("_Intensity", underwaterBlend);
    }

    void UpdateUnderwaterBubbles(bool moving)
    {
        if (underwaterBubbles == null)
            return;
        // Staying still at the surface should not create a perpetual bubble fountain.
        if (!moving) { underwaterBubbleTimer = underwaterBubbleInterval; return; }

        underwaterBubbleTimer -= Time.deltaTime;
        float interval = moving ? underwaterBubbleInterval : underwaterBubbleInterval * 2.8f;
        if (underwaterBubbleTimer > 0f)
            return;

        Vector3 trail = planarVelocity.sqrMagnitude > 0.01f ? -planarVelocity.normalized * 0.22f : Vector3.zero;
        var bubble = new ParticleSystem.EmitParams
        {
            position = transform.position + trail + Vector3.up * Random.Range(0.18f, 0.62f),
            velocity = trail * Random.Range(0.45f, 1.0f) + Vector3.up * Random.Range(0.32f, 0.72f),
            startSize = Random.Range(.018f, .055f),
            startLifetime = Random.Range(0.82f, 1.45f),
            startColor = new Color(.86f, .91f, .94f, Random.Range(.20f, .36f))
        };
        underwaterBubbles.Emit(bubble, 1);
        underwaterBubbleTimer = interval * 1.8f;
    }

    static Gradient CreateFadeGradient(Color start, Color end)
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
            new[] { new GradientAlphaKey(start.a, 0f), new GradientAlphaKey(start.a * 0.7f, 0.28f), new GradientAlphaKey(0f, 1f) });
        return gradient;
    }

    static Mesh CreateRippleMesh()
    {
        const int segments = 24;
        var vertices = new Vector3[segments * 2];
        var triangles = new int[segments * 6];
        for (int index = 0; index < segments; index++)
        {
            float angle = index / (float)segments * Mathf.PI * 2f;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            float radius = 1f + .055f * Mathf.Sin(angle * 5f) + .035f * Mathf.Sin(angle * 9f + 1.4f);
            vertices[index * 2] = direction * (radius - .055f);
            vertices[index * 2 + 1] = direction * radius;
            int next = (index + 1) % segments;
            int tri = index * 6;
            triangles[tri] = index * 2;
            triangles[tri + 1] = next * 2;
            triangles[tri + 2] = index * 2 + 1;
            triangles[tri + 3] = index * 2 + 1;
            triangles[tri + 4] = next * 2;
            triangles[tri + 5] = next * 2 + 1;
        }
        var mesh = new Mesh { name = "Procedural Water Ripple" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh CreateDropletMesh()
    {
        // A tiny 20-triangle icosahedron reads as a water droplet at game
        // distance and avoids a texture, billboard, or imported particle asset.
        const float t = 1.61803398875f;
        Vector3[] vertices =
        {
            new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
            new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
            new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1)
        };
        for (int index = 0; index < vertices.Length; index++)
            vertices[index] = vertices[index].normalized;
        int[] triangles =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
            1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
            4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        var mesh = new Mesh { name = "Procedural Splash Droplet" };
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    void OnDestroy()
    {
        if (waterVfxMaterial != null) Destroy(waterVfxMaterial);
        if (underwaterOverlayMaterial != null) Destroy(underwaterOverlayMaterial);
        if (underwaterBubbleMaterial != null) Destroy(underwaterBubbleMaterial);
        if (waterDropletMesh != null) Destroy(waterDropletMesh);
        if (waterRippleMesh != null) Destroy(waterRippleMesh);
    }

    void OnDisable()
    {
        EndAttackFacing(true);
        ReleaseRifleAimZoom();
        UnlockCursor();
    }

    static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
