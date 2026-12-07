using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerAttackTest : MonoBehaviour
{
    public enum ChargeMode
    {
        Projectile,
        LaserBeam
    }

    private struct LaserSegment
    {
        public Vector2 start;
        public Vector2 end;
        public float length;
        public Vector2 direction;
    }

    [Header("--- Debug & OnGUI Settings (เปิด/ปิด UI บนจอ) ---")]
    [Tooltip("ติ๊กออก = ซ่อนข้อความและปุ่ม OnGUI ทั้งหมดบนหน้าจอ | ติ๊กถูก = เปิดแสดงผลสำหรับทดสอบ")]
    public bool showDebugGUI = false;

    [Header("Gun & Aiming Settings")]
    public Transform gunPivot;
    public float gunRotationOffset = -90f;
    
    [Header("Mobile Joystick Settings")]
    public MobileAttackJoystick mobileJoystick;

    [Header("Shooting Animation")]
    public Animator gunAnimator;
    public string fireAnimationName = "fire";

    [Header("Shooting Settings (ยิงปกติ)")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    [Tooltip("ความถี่ในการยิงรัวเมื่อกดคลิกซ้ายค้าง (ยิ่งน้อยยิ่งยิงเร็ว เช่น 0.1 - 0.25)")]
    public float fireRate = 0.18f;
    public float firePointDistance = 0.7f;
    public float normalBulletSpeed = 12f;

    [Header("Aim Angle Clamp (จำกัดมุมชี้ด้านหน้า)")]
    [Range(0f, 360f)]
    public float maxAimAngle = 80f;

    [Header("Charge Attack Settings (ระบบชาร์จยิง - คลิกขวาค้าง)")]
    public bool enableChargeAttack = true;
    public ChargeMode chargeMode = ChargeMode.Projectile;
    public float chargeTimeRequired = 1.0f;
    public int normalDamage = 25;
    public int chargedDamage = 100;

    [Header("--- UI Mode Switch Settings (สลับโหมดการยิง) ---")]
    public Key toggleModeKey = Key.Q;
    public Button switchModeButton;
    public TextMeshProUGUI modeDisplayText;
    public bool showOnScreenToggleButton = true;

    [Header("--- Mode 1: Projectile Settings (ชาร์จยิงแบบกระสุน) ---")]
    public GameObject chargedBulletPrefab;
    public float chargedBulletScale = 1.0f;
    public int chargedBulletBounces = 3;
    public float chargedBulletSpeed = 18f;
    public float projectileChargeCooldown = 3.5f;

    [Header("--- Mode 2: Laser Beam Settings (ชาร์จยิงแบบลำแสงเลเซอร์) ---")]
    public float laserRange = 35f;
    public float laserBeamWidth = 0.45f;
    public float laserDuration = 0.6f;
    public Color laserColor = new Color(1f, 0.2f, 0.2f, 0.95f);
    public int laserBounces = 2;
    public float laserChargeCooldown = 6.0f;

    [Tooltip("⭐ ติ๊กถูก = ให้เลเซอร์ยิงทำลาย Missile ได้ | ติ๊กออก = เลเซอร์ไม่ทำลาย Missile")]
    public bool laserCanDestroyMissile = true;

    [Header("Gun Scale Settings (เอฟเฟกต์ปืนใหญ่ขึ้นตอนชาร์จ 100%)")]
    public bool enableGunScale = true;
    public Transform gunVisual;
    public float chargedGunScale = 1.5f;
    public float gunScaleSmoothSpeed = 14f;

    [Header("Slow Motion Settings (สโลว์เกมขณะชาร์จ)")]
    public bool enableSlowMotion = true;
    [Range(0.05f, 1f)]
    public float slowMotionTimeScale = 0.25f;
    public float slowMotionDelay = 0.3f;

    [Header("Bounce Settings (การเด้งกำแพงของกระสุนธรรมดา)")]
    public int normalBulletBounces = 0;

    [Header("Trajectory Preview Settings (เส้นเล็งนำวิถี)")]
    public bool enableTrajectory = true;
    public bool showOnlyAtFullCharge = true;
    public LineRenderer trajectoryLine;
    public LayerMask wallLayer = ~0;
    public float maxTrajectoryDistance = 35f;
    public float trajectoryWidth = 0.08f;
    public Color bulletTrajectoryColor = new Color(0f, 1f, 1f, 0.85f);
    public Color laserTrajectoryColor = new Color(1f, 0.35f, 0.05f, 0.9f);

    [Header("--- Charge Sound Settings ---")]
    public AudioClip chargeSound;
    [Range(0f, 1f)] public float chargeSoundVolume = 0.6f;
    private AudioSource chargeAudioSource;

    // ==================== Optimized Private Buffers ====================
    private const int MAX_RAYCAST_BUFFER = 16;
    private readonly RaycastHit2D[] raycastHitsBuffer = new RaycastHit2D[MAX_RAYCAST_BUFFER];
    private readonly RaycastHit2D[] circleCastHitsBuffer = new RaycastHit2D[MAX_RAYCAST_BUFFER];

    private ContactFilter2D wallContactFilter;
    private ContactFilter2D laserContactFilter;

    private readonly List<Vector3> trajectoryPointsCache = new List<Vector3>(16);
    private readonly List<Vector3> laserPointsCache = new List<Vector3>(16);
    private readonly List<LaserSegment> laserSegmentsCache = new List<LaserSegment>(16);
    private readonly HashSet<EnemyHealthTest> damagedEnemiesCache = new HashSet<EnemyHealthTest>();
    private readonly HashSet<MissileProjectile> damagedMissilesCache = new HashSet<MissileProjectile>();

    private float nextFireTime = 0f;
    private float currentChargeTimer = 0f;
    private float projectileCooldownTimer = 0f;
    private float laserCooldownTimer = 0f;

    private float ActiveCooldownTimer => (chargeMode == ChargeMode.Projectile) ? projectileCooldownTimer : laserCooldownTimer;

    private bool isCharging = false;
    private bool hasLoggedFullCharge = false;
    private bool isSlowMoActive = false;
    private Vector3 originalGunScale = Vector3.one;

    private Camera mainCamera;
    private Vector2 currentAimDirection = Vector2.right;

    private PlayerHealthTest playerHealthTest;
    private PlayerControllerTest playerController;
    private LineRenderer laserLineRenderer;
    private Coroutine activeLaserCoroutine;
    private AudioManger cachedAudioManager;

    private GUIStyle cachedTextStyle;
    private GUIStyle cachedBtnStyle;
    private bool guiStylesInitialized = false;

    private void Start()
    {
        mainCamera = Camera.main;
        playerHealthTest = GetComponent<PlayerHealthTest>();
        playerController = GetComponent<PlayerControllerTest>();

        GameObject audioObj = GameObject.FindGameObjectWithTag("Audio");
        if (audioObj != null)
        {
            cachedAudioManager = audioObj.GetComponent<AudioManger>();
        }

        wallContactFilter = new ContactFilter2D();
        wallContactFilter.SetLayerMask(wallLayer);
        wallContactFilter.useTriggers = true;

        laserContactFilter = new ContactFilter2D();
        laserContactFilter.SetLayerMask(~0);
        laserContactFilter.useTriggers = true;

        if (gunVisual == null)
        {
            if (gunPivot != null)
            {
                Transform childGun = gunPivot.Find("Gun");
                gunVisual = (childGun != null) ? childGun : gunPivot;
            }
            else
            {
                gunVisual = transform;
            }
        }

        if (gunVisual != null)
        {
            originalGunScale = gunVisual.localScale;
        }

        if (gunAnimator == null)
        {
            if (gunPivot != null)
            {
                gunAnimator = gunPivot.GetComponent<Animator>();
                if (gunAnimator == null)
                {
                    gunAnimator = gunPivot.GetComponentInChildren<Animator>();
                }
            }

            if (gunAnimator == null)
            {
                gunAnimator = GetComponentInChildren<Animator>();
            }
        }

        SetupTrajectoryLineRenderer();
        SetupLaserLineRenderer();

        if (switchModeButton != null)
        {
            switchModeButton.onClick.AddListener(ToggleChargeMode);
        }

        UpdateModeUI();

        chargeAudioSource = gameObject.AddComponent<AudioSource>();
        chargeAudioSource.playOnAwake = false;
        chargeAudioSource.loop = true;
    }

    private void SetupTrajectoryLineRenderer()
    {
        if (trajectoryLine == null)
        {
            GameObject lineObj = new GameObject("ChargeTrajectoryLine");
            lineObj.transform.SetParent(transform);
            trajectoryLine = lineObj.AddComponent<LineRenderer>();

            Shader defaultShader = Shader.Find("Sprites/Default");
            if (defaultShader != null)
            {
                trajectoryLine.material = new Material(defaultShader);
            }

            trajectoryLine.startWidth = trajectoryWidth;
            trajectoryLine.endWidth = trajectoryWidth;
            trajectoryLine.useWorldSpace = true;
            trajectoryLine.sortingOrder = 15;
            trajectoryLine.positionCount = 0;
            trajectoryLine.enabled = false;
        }
        else
        {
            trajectoryLine.useWorldSpace = true;
            trajectoryLine.enabled = false;
        }
    }

    private void SetupLaserLineRenderer()
    {
        GameObject laserObj = new GameObject("LaserBeamRenderer");
        laserLineRenderer = laserObj.AddComponent<LineRenderer>();

        Shader defaultShader = Shader.Find("Sprites/Default");
        if (defaultShader != null)
        {
            laserLineRenderer.material = new Material(defaultShader);
        }

        laserLineRenderer.startColor = laserColor;
        laserLineRenderer.endColor = laserColor;
        laserLineRenderer.startWidth = laserBeamWidth;
        laserLineRenderer.endWidth = laserBeamWidth;
        laserLineRenderer.useWorldSpace = true;
        laserLineRenderer.sortingOrder = 20;
        laserLineRenderer.positionCount = 0;
        laserLineRenderer.enabled = false;
    }

    private void StopChargeSound()
    {
        if (chargeAudioSource != null && chargeAudioSource.isPlaying)
        {
            chargeAudioSource.Stop();
        }
    }

    private void Update()
    {
        if (PauseMenuManager.isGamePaused || Time.timeScale <= 0f)
        {
            StopChargeSound();
            isSlowMoActive = false;
            isCharging = false;
            currentChargeTimer = 0f;
            hasLoggedFullCharge = false;
            ResetGunScale();
            HideTrajectory();
            return;
        }

        if (IsPlayerDead() || (playerController != null && !playerController.CanShootAndControl))
        {
            StopChargeSound();
            ResetSlowMotion();
            ResetGunScale();
            HideTrajectory();
            currentChargeTimer = 0f;
            isCharging = false;
            return;
        }

        CheckModeSwitchInput();
        UpdateCooldown();
        HandleMouseAiming();
        HandleShootingInput();
        UpdateGunScale();
        UpdateTrajectoryPreview();
    }

    private void CheckModeSwitchInput()
    {
        if (Keyboard.current != null && Keyboard.current[toggleModeKey].wasPressedThisFrame)
        {
            ToggleChargeMode();
        }
    }

    public void ToggleChargeMode()
    {
        chargeMode = (chargeMode == ChargeMode.Projectile) ? ChargeMode.LaserBeam : ChargeMode.Projectile;
        UpdateModeUI();

        if (ActiveCooldownTimer > 0f)
        {
            if (isSlowMoActive)
            {
                ResetSlowMotion();
            }
            StopChargeSound();
            HideTrajectory();
            ResetGunScale();
        }

        Debug.Log($"<color=yellow>[Weapon Mode] สลับโหมดการยิงเป็น: {chargeMode}</color>");
    }

    private void UpdateModeUI()
    {
        if (modeDisplayText != null)
        {
            string modeName = (chargeMode == ChargeMode.Projectile) ? "Bouncing Bullet" : "Bouncing Laser";
            modeDisplayText.text = $"Mode: {modeName} (Press [{toggleModeKey}])";
            modeDisplayText.color = (chargeMode == ChargeMode.Projectile) ? bulletTrajectoryColor : laserTrajectoryColor;
        }
    }

    private void UpdateCooldown()
    {
        if (projectileCooldownTimer > 0f)
        {
            projectileCooldownTimer -= Time.unscaledDeltaTime;
            if (projectileCooldownTimer < 0f) projectileCooldownTimer = 0f;
        }

        if (laserCooldownTimer > 0f)
        {
            laserCooldownTimer -= Time.unscaledDeltaTime;
            if (laserCooldownTimer < 0f) laserCooldownTimer = 0f;
        }
    }

    private bool IsPlayerDead()
    {
        return playerHealthTest != null && playerHealthTest.currentHealth <= 0f;
    }

    


    
    private void HandleMouseAiming()
    {
        if (gunPivot == null) return;

        Vector2 rawDirection = Vector2.zero;

        // Mobile Joystick
        if (mobileJoystick != null &&
            mobileJoystick.IsHeld &&
            mobileJoystick.Direction.sqrMagnitude > 0.01f)
        {
            rawDirection = mobileJoystick.Direction;
        }
        // PC Mouse
        else if (mainCamera != null && Mouse.current != null)
        {
            Vector2 mouseScreenPos = Mouse.current.position.ReadValue();
            Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);

            rawDirection = (Vector2)mouseWorldPos - (Vector2)gunPivot.position;
        }
        else
        {
            return;
        }

        if (rawDirection.sqrMagnitude < 0.001f) return;

        // คำนวณมุมครบ 360 องศา
        float targetAngle = Mathf.Atan2(
            rawDirection.y,
            rawDirection.x
        ) * Mathf.Rad2Deg;

        currentAimDirection = rawDirection.normalized;

        gunPivot.rotation = Quaternion.Euler(
            0f,
            0f,
            targetAngle + gunRotationOffset
        );

        if (firePoint != null && firePoint.parent != gunPivot)
        {
            firePoint.position =
                (Vector2)gunPivot.position +
                currentAimDirection * firePointDistance;
        }
    }
    
    private void HandleShootingInput()
    {
        
        // Mobile Joystick
        bool mobileFire =
            mobileJoystick != null &&
            mobileJoystick.IsHeld;
        
        // PC Mouse
        bool mouseFire =
            Mouse.current != null &&
            Mouse.current.leftButton.isPressed;
        
        if (mobileJoystick != null && mobileJoystick.IsHeld)
        {
            Debug.Log(
                $"Held: {mobileJoystick.IsHeld} | " +
                $"Direction: {mobileJoystick.Direction} | " +
                $"MobileFire: {mobileFire}"
            );
        }
        
        // ยิงปกติได้ทั้ง PC และ Mobile
        if (mouseFire || mobileFire)
        {
            if (Time.unscaledTime >= nextFireTime)
            {
                FireBullet(
                    bulletPrefab,
                    normalDamage,
                    1.0f,
                    normalBulletSpeed,
                    isPiercing: false,
                    bounces: normalBulletBounces
                );

                nextFireTime = Time.unscaledTime + fireRate;
            }
        }

        // ระบบชาร์จยังใช้ Mouse บน PC เท่านั้น
        if (Mouse.current == null) return;

    if (!enableChargeAttack)
    {
        ResetSlowMotion();
        ResetGunScale();
        HideTrajectory();
        isCharging = false;
        currentChargeTimer = 0f;
        return;
    }

    if (Mouse.current == null)
        return;

    // 2. Charge Attack: Right Mouse Button
    if (Mouse.current.rightButton.wasPressedThisFrame)
    {
        isCharging = true;
        currentChargeTimer = 0f;
        hasLoggedFullCharge = false;

        if (chargeSound != null &&
            chargeAudioSource != null &&
            ActiveCooldownTimer <= 0f)
        {
            chargeAudioSource.clip = chargeSound;
            chargeAudioSource.volume = chargeSoundVolume;
            chargeAudioSource.pitch = 0.8f;
            chargeAudioSource.Play();
        }
    }

    // 3. Charging
    if (Mouse.current.rightButton.isPressed && isCharging)
    {
        currentChargeTimer += Time.unscaledDeltaTime;

        if (chargeAudioSource != null && chargeAudioSource.isPlaying)
        {
            float chargePercent =
                Mathf.Clamp01(currentChargeTimer / chargeTimeRequired);

            chargeAudioSource.pitch =
                Mathf.Lerp(0.8f, 1.5f, chargePercent);
        }

        if (enableSlowMotion &&
            currentChargeTimer >= slowMotionDelay)
        {
            if (!isSlowMoActive && ActiveCooldownTimer <= 0f)
            {
                ApplySlowMotion(true);
                maxAimAngle = 60f;
            }
            else if (isSlowMoActive && ActiveCooldownTimer > 0f)
            {
                ResetSlowMotion();
            }
        }

        if (currentChargeTimer >= chargeTimeRequired &&
            !hasLoggedFullCharge)
        {
            hasLoggedFullCharge = true;

            if (ActiveCooldownTimer <= 0f)
            {
                Debug.Log(
                    "<color=cyan>[Charged Shot] ชาร์จเต็ม 100%!</color>"
                );
            }
            else
            {
                Debug.LogWarning(
                    $"[Charged Shot] ติดคูลดาวน์ เหลือ {ActiveCooldownTimer:F1} วิ"
                );
            }
        }
    }

    // 4. Release Charge
    if (Mouse.current.rightButton.wasReleasedThisFrame && isCharging)
    {
        StopChargeSound();

        ResetSlowMotion();
        HideTrajectory();

        isCharging = false;
        maxAimAngle = 360f;

        if (currentChargeTimer >= chargeTimeRequired)
        {
            if (ActiveCooldownTimer <= 0f)
            {
                if (chargeMode == ChargeMode.Projectile)
                {
                    GameObject spawnPrefab =
                        chargedBulletPrefab != null
                        ? chargedBulletPrefab
                        : bulletPrefab;

                    FireBullet(
                        spawnPrefab,
                        chargedDamage,
                        chargedBulletScale,
                        chargedBulletSpeed,
                        isPiercing: true,
                        bounces: chargedBulletBounces
                    );

                    projectileCooldownTimer = projectileChargeCooldown;
                }
                else if (chargeMode == ChargeMode.LaserBeam)
                {
                    FireLaserBeam();
                    laserCooldownTimer = laserChargeCooldown;
                }
            }
        }

        currentChargeTimer = 0f;
        hasLoggedFullCharge = false;
    }
}

    
    private bool TryGetClosestWallHit(Vector2 origin, Vector2 direction, float distance, out RaycastHit2D closestHit)
    {
        int hitCount = Physics2D.Raycast(origin, direction, wallContactFilter, raycastHitsBuffer, distance);
        float minDistance = float.MaxValue;
        bool hitFound = false;
        closestHit = default;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit2D hit = raycastHitsBuffer[i];
            if (hit.collider == null) continue;
            if (hit.collider.transform.root == transform.root) continue;
            if (hit.collider.CompareTag("Player") || hit.collider.CompareTag("Bullet")) continue;
            if (hit.distance < 0.02f) continue;

            if (hit.collider.CompareTag("Wall"))
            {
                if (hit.distance < minDistance)
                {
                    minDistance = hit.distance;
                    closestHit = hit;
                    hitFound = true;
                }
            }
        }

        return hitFound;
    }

    private void FireLaserBeam()
    {
        Vector2 startPos = (firePoint != null) ? (Vector2)firePoint.position : (Vector2)transform.position;
        Vector2 startDir = currentAimDirection;

        laserPointsCache.Clear();
        laserSegmentsCache.Clear();

        laserPointsCache.Add(startPos);

        Vector2 currentPos = startPos;
        Vector2 currentDir = startDir;
        int bouncesLeft = laserBounces;
        float remainingRange = laserRange;

        for (int i = 0; i <= laserBounces; i++)
        {
            bool hitWall = TryGetClosestWallHit(currentPos, currentDir, remainingRange, out RaycastHit2D wallHit);
            float segmentDist = hitWall ? wallHit.distance : remainingRange;
            Vector2 segmentEnd = hitWall ? wallHit.point : (currentPos + (currentDir * segmentDist));

            laserSegmentsCache.Add(new LaserSegment
            {
                start = currentPos,
                end = segmentEnd,
                length = segmentDist,
                direction = currentDir
            });

            laserPointsCache.Add(segmentEnd);

            if (hitWall)
            {
                remainingRange -= wallHit.distance;

                if (bouncesLeft > 0 && remainingRange > 0.1f)
                {
                    bouncesLeft--;

                    Vector2 normal = wallHit.normal;
                    if (Mathf.Abs(normal.y) > Mathf.Abs(normal.x))
                    {
                        normal = new Vector2(0f, Mathf.Sign(normal.y));
                    }
                    else
                    {
                        normal = new Vector2(Mathf.Sign(normal.x), 0f);
                    }

                    currentDir = Vector2.Reflect(currentDir, normal).normalized;
                    currentPos = wallHit.point + (normal * 0.02f);
                }
                else
                {
                    break;
                }
            }
            else
            {
                break;
            }
        }

        if (activeLaserCoroutine != null)
        {
            StopCoroutine(activeLaserCoroutine);
        }
        activeLaserCoroutine = StartCoroutine(StaticLaserRoutine());

        PlayShootAnimation();

        if (cachedAudioManager != null && cachedAudioManager.Shoot != null)
        {
            cachedAudioManager.PlaySFX(cachedAudioManager.Shoot);
        }
    }

    private IEnumerator StaticLaserRoutine()
    {
        laserLineRenderer.positionCount = laserPointsCache.Count;
        for (int i = 0; i < laserPointsCache.Count; i++)
        {
            laserLineRenderer.SetPosition(i, laserPointsCache[i]);
        }
        laserLineRenderer.enabled = true;

        damagedEnemiesCache.Clear();
        damagedMissilesCache.Clear();
        float elapsed = 0f;

        while (elapsed < laserDuration)
        {
            if (PauseMenuManager.isGamePaused || Time.timeScale <= 0f)
            {
                yield return null;
                continue;
            }

            elapsed += Time.unscaledDeltaTime;

            for (int i = 0; i < laserSegmentsCache.Count; i++)
            {
                LaserSegment seg = laserSegmentsCache[i];
                int enemyHitCount = Physics2D.CircleCast(seg.start, laserBeamWidth * 0.5f, seg.direction, laserContactFilter, circleCastHitsBuffer, seg.length);

                for (int h = 0; h < enemyHitCount; h++)
                {
                    RaycastHit2D hit = circleCastHitsBuffer[h];
                    if (hit.collider == null) continue;

                    if (hit.collider.CompareTag("Enemy") || hit.collider.transform.root.CompareTag("Enemy"))
                    {
                        EnemyHealthTest enemy = hit.collider.GetComponentInParent<EnemyHealthTest>();
                        if (enemy != null && !enemy.isInvulnerable && !damagedEnemiesCache.Contains(enemy))
                        {
                            damagedEnemiesCache.Add(enemy);
                            enemy.TakeDamage(chargedDamage);
                        }
                    }

                    if (laserCanDestroyMissile)
                    {
                        MissileProjectile missile = hit.collider.GetComponentInParent<MissileProjectile>();
                        if (missile != null && !damagedMissilesCache.Contains(missile))
                        {
                            damagedMissilesCache.Add(missile);
                            missile.DestroyByLaser();
                        }
                    }
                }
            }

            float progress = elapsed / laserDuration;
            float currentWidth = Mathf.Lerp(laserBeamWidth, 0.03f, progress);
            laserLineRenderer.startWidth = currentWidth;
            laserLineRenderer.endWidth = currentWidth;

            yield return null;
        }

        laserLineRenderer.enabled = false;
        laserLineRenderer.positionCount = 0;
        activeLaserCoroutine = null;
    }

    private void UpdateGunScale()
    {
        if (gunVisual == null) return;

        if (!enableGunScale || !enableChargeAttack)
        {
            gunVisual.localScale = originalGunScale;
            return;
        }

        bool isFullyCharged = isCharging && (currentChargeTimer >= chargeTimeRequired) && (ActiveCooldownTimer <= 0f);
        Vector3 targetScale = isFullyCharged ? (originalGunScale * chargedGunScale) : originalGunScale;

        gunVisual.localScale = Vector3.Lerp(gunVisual.localScale, targetScale, Time.unscaledDeltaTime * gunScaleSmoothSpeed);
    }

    private void ResetGunScale()
    {
        if (gunVisual != null)
        {
            gunVisual.localScale = originalGunScale;
        }
    }

    private void UpdateTrajectoryPreview()
    {
        if (!enableTrajectory || !enableChargeAttack)
        {
            HideTrajectory();
            return;
        }

        bool canShow = false;
        if (isCharging && ActiveCooldownTimer <= 0f)
        {
            canShow = showOnlyAtFullCharge ? (currentChargeTimer >= chargeTimeRequired) : true;
        }

        if (canShow)
        {
            if (chargeMode == ChargeMode.Projectile)
            {
                ApplyTrajectoryColor(bulletTrajectoryColor);
                DrawBounceTrajectory(chargedBulletBounces, maxTrajectoryDistance);
            }
            else if (chargeMode == ChargeMode.LaserBeam)
            {
                ApplyTrajectoryColor(laserTrajectoryColor);
                DrawBounceTrajectory(laserBounces, laserRange);
            }
        }
        else
        {
            HideTrajectory();
        }
    }

    private void ApplyTrajectoryColor(Color col)
    {
        if (trajectoryLine != null)
        {
            trajectoryLine.startColor = col;
            trajectoryLine.endColor = col;
        }
    }

    private void DrawBounceTrajectory(int maxBounces, float totalDistance)
    {
        if (trajectoryLine == null) return;

        Vector2 currentPos = (firePoint != null) ? (Vector2)firePoint.position : (Vector2)transform.position;
        Vector2 currentDir = currentAimDirection;

        trajectoryPointsCache.Clear();
        trajectoryPointsCache.Add(currentPos);

        int bouncesLeft = maxBounces;
        float remainingRange = totalDistance;

        for (int i = 0; i <= maxBounces; i++)
        {
            bool hitWall = TryGetClosestWallHit(currentPos, currentDir, remainingRange, out RaycastHit2D wallHit);

            if (hitWall)
            {
                trajectoryPointsCache.Add(wallHit.point);
                remainingRange -= wallHit.distance;

                if (bouncesLeft > 0 && remainingRange > 0.1f)
                {
                    bouncesLeft--;

                    Vector2 normal = wallHit.normal;
                    if (Mathf.Abs(normal.y) > Mathf.Abs(normal.x))
                    {
                        normal = new Vector2(0f, Mathf.Sign(normal.y));
                    }
                    else
                    {
                        normal = new Vector2(Mathf.Sign(normal.x), 0f);
                    }

                    currentDir = Vector2.Reflect(currentDir, normal).normalized;
                    currentPos = wallHit.point + (normal * 0.02f);
                }
                else
                {
                    break;
                }
            }
            else
            {
                trajectoryPointsCache.Add(currentPos + (currentDir * remainingRange));
                break;
            }
        }

        trajectoryLine.positionCount = trajectoryPointsCache.Count;
        for (int i = 0; i < trajectoryPointsCache.Count; i++)
        {
            trajectoryLine.SetPosition(i, trajectoryPointsCache[i]);
        }
        trajectoryLine.enabled = true;
    }

    private void HideTrajectory()
    {
        if (trajectoryLine != null && trajectoryLine.enabled)
        {
            trajectoryLine.positionCount = 0;
            trajectoryLine.enabled = false;
        }
    }

    private void FireBullet(GameObject prefabToSpawn, int damage, float scale, float bulletSpeed, bool isPiercing = false, int bounces = 0)
    {
        if (prefabToSpawn == null || firePoint == null) return;

        GameObject newBullet = Instantiate(prefabToSpawn, firePoint.position, Quaternion.identity);
        BulletTest bulletScript = newBullet.GetComponent<BulletTest>();
        if (bulletScript != null)
        {
            bulletScript.Setup(currentAimDirection, damage, scale, isPiercing, bounces, bulletSpeed);
        }

        PlayShootAnimation();

        if (cachedAudioManager != null && cachedAudioManager.Shoot != null)
        {
            cachedAudioManager.PlaySFX(cachedAudioManager.Shoot);
        }
    }

    private void PlayShootAnimation()
    {
        if (gunAnimator != null)
        {
            gunAnimator.Play(fireAnimationName, 0, 0f);
        }
    }

    private void ApplySlowMotion(bool enable)
    {
        if (PauseMenuManager.isGamePaused || Time.timeScale <= 0f) return;

        if (enable)
        {
            Time.timeScale = slowMotionTimeScale;
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            isSlowMoActive = true;
        }
        else
        {
            ResetSlowMotion();
        }
    }

    private void ResetSlowMotion()
    {
        if (isSlowMoActive)
        {
            isSlowMoActive = false;

            if (!PauseMenuManager.isGamePaused && Time.timeScale > 0f)
            {
                Time.timeScale = 1.0f;
                Time.fixedDeltaTime = 0.02f;
            }
        }
    }

    private void OnDisable()
    {
        StopChargeSound();
        ResetSlowMotion();
        ResetGunScale();
        HideTrajectory();
        if (laserLineRenderer != null) laserLineRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        StopChargeSound();
        ResetSlowMotion();
        ResetGunScale();
        HideTrajectory();
        if (laserLineRenderer != null && laserLineRenderer.gameObject != null)
        {
            Destroy(laserLineRenderer.gameObject);
        }
    }

    private void InitGUIStyles()
    {
        if (guiStylesInitialized) return;

        cachedTextStyle = new GUIStyle();
        cachedTextStyle.fontSize = 18;
        cachedTextStyle.fontStyle = FontStyle.Bold;

        cachedBtnStyle = new GUIStyle(GUI.skin.button);
        cachedBtnStyle.fontSize = 14;
        cachedBtnStyle.fontStyle = FontStyle.Bold;

        guiStylesInitialized = true;
    }

    private void OnGUI()
    {
        if (!showDebugGUI) return;

        if (PauseMenuManager.isGamePaused) return;
        if (playerController != null && !playerController.CanShootAndControl) return;
        if (!enableChargeAttack) return;

        InitGUIStyles();

        string modeName = (chargeMode == ChargeMode.Projectile) ? "BULLET" : "LASER";

        if (ActiveCooldownTimer > 0f)
        {
            cachedTextStyle.normal.textColor = Color.red;
            GUI.Label(new Rect(20, 20, 400, 30), $"Charged [{modeName}] CD: {ActiveCooldownTimer:F1}s", cachedTextStyle);
        }
        else
        {
            cachedTextStyle.normal.textColor = Color.green;
            GUI.Label(new Rect(20, 20, 400, 30), $"Charged [{modeName}]: READY", cachedTextStyle);
        }

        if (isCharging)
        {
            cachedTextStyle.normal.textColor = Color.yellow;
            float chargePercent = Mathf.Clamp01(currentChargeTimer / chargeTimeRequired) * 100f;
            string status = (chargePercent >= 100f) ? "FULL (100%)" : $"{chargePercent:F0}%";
            string slowMoStatus = isSlowMoActive ? "[Slow-Mo]" : "[Normal Speed]";
            GUI.Label(new Rect(20, 50, 450, 30), $"Charging [{modeName}] {slowMoStatus}: {status}", cachedTextStyle);
        }

        if (showOnScreenToggleButton)
        {
            float btnWidth = 210f;
            float btnHeight = 48f;
            float btnX = Screen.width - btnWidth - 20f;
            float btnY = Screen.height - btnHeight - 20f;

            string btnText = (chargeMode == ChargeMode.Projectile)
                ? "[Q] Mode: Bullet\n(คลิกสลับเป็น Laser)"
                : "[Q] Mode: Laser\n(คลิกสลับเป็น Bullet)";

            if (GUI.Button(new Rect(btnX, btnY, btnWidth, btnHeight), btnText, cachedBtnStyle))
            {
                ToggleChargeMode();
            }
        }
    }

    public void ReduceChargeCooldown(float reductionTime)
    {
        if (projectileCooldownTimer > 0f)
        {
            projectileCooldownTimer = Mathf.Max(0f, projectileCooldownTimer - reductionTime);
        }

        if (laserCooldownTimer > 0f)
        {
            laserCooldownTimer = Mathf.Max(0f, laserCooldownTimer - reductionTime);
        }

        Debug.Log($"<color=green>[Item] ลดคูลดาวน์ชาร์จยิงทั้งสองโหมดลง {reductionTime}s!</color>");
    }
}