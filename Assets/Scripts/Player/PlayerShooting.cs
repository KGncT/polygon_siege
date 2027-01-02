using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Random = UnityEngine.Random;

public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private OnScreenJoystick aimJoystick;
    [SerializeField] private WeaponDataSO weaponData;
    [SerializeField] private Transform shootingPoint;
    [SerializeField] private Transform model;
    [SerializeField] private float fireRate = 0.15f;
    [SerializeField] private float spreadStep = 8f;
    [SerializeField] private TMP_Text ammoText;

    [Header("Raycast")]
    [SerializeField] private float baseDamage = 10f;
    [SerializeField] private float baseRange = 20f;
    [SerializeField] private LayerMask hitMask; // Enemy ve duvarlar, Player hariç

    [Header("Mermi İzi")]
    [SerializeField] private LineRenderer tracerPrefab;
    [SerializeField] private int tracerCount = 20;
    [SerializeField] private float tracerDuration = 0.05f;

    private readonly RaycastHit[] hits = new RaycastHit[32];
    private readonly HashSet<Enemy> damaged = new();
    private static readonly Comparison<RaycastHit> ByDistance = (a, b) => a.distance.CompareTo(b.distance);

    private LineRenderer[] tracers;
    private float[] tracerOffTimes;
    private int nextTracer;

    private ParticleSystem muzzleEffect;
    private Coroutine fireRoutine;
    private bool isFiring;
    private Animator animator;
    private PlayerStats stats;
    private CameraRelativeInput cameraRelative;

    private void Awake()
    {
        animator = GetComponent<Animator>();

        tracers = new LineRenderer[tracerCount];
        tracerOffTimes = new float[tracerCount];
        for (int i = 0; i < tracerCount; i++)
        {
            tracers[i] = Instantiate(tracerPrefab);
            tracers[i].positionCount = 2;
            tracers[i].useWorldSpace = true;
            tracers[i].enabled = false;
        }

        EquipWeapon(weaponData, shootingPoint);
    }

    private void Start()
    {
        stats = GetComponent<PlayerStats>();
        cameraRelative = GetComponent<CameraRelativeInput>();
    }

    private void Update()
    {
        for (int i = 0; i < tracers.Length; i++)
            if (tracers[i].enabled && Time.time >= tracerOffTimes[i])
                tracers[i].enabled = false;

        if (aimJoystick.IsPressed && aimJoystick.Direction != Vector2.zero)
        {
            RotateTowardsAim(aimJoystick.Direction);
            animator.SetBool("isShooting", true);
            if (!isFiring) StartFiring();
        }
        else
        {
            animator.SetBool("isShooting", false);
            if (isFiring) StopFiring();
        }
    }

    public Vector3 AimDirection => cameraRelative.Convert(aimJoystick.Direction);

    public void EquipWeapon(WeaponDataSO newWeapon, Transform newShootingPoint)
    {
        if (isFiring) StopFiring();

        weaponData = newWeapon;
        shootingPoint = newShootingPoint;

        if (muzzleEffect != null) Destroy(muzzleEffect.gameObject);
        GameObject fx = Instantiate(weaponData.muzzleEffectPrefab,
            shootingPoint.position, shootingPoint.rotation, shootingPoint);
        muzzleEffect = fx.GetComponent<ParticleSystem>();
    }

    private void RotateTowardsAim(Vector2 dir)
    {
        Vector3 aimDir = cameraRelative.Convert(dir);
        if (aimDir.sqrMagnitude < 0.0001f) return;
        model.rotation = Quaternion.LookRotation(aimDir);
    }

    private void StartFiring()
    {
        isFiring = true;
        fireRoutine = StartCoroutine(FireLoop());
    }

    private void StopFiring()
    {
        isFiring = false;
        if (fireRoutine != null) StopCoroutine(fireRoutine);
        if (muzzleEffect.isPlaying) muzzleEffect.Stop();
    }

    private IEnumerator FireLoop()
    {
        while (isFiring)
        {
            Shoot();
            if (!muzzleEffect.isPlaying) muzzleEffect.Play();

            int rnd = Random.Range(0, weaponData.audio.shoot.Length);
            AudioManager.Instance.Play(weaponData.audio.shoot[rnd]);

            float rateMultiplier = stats != null ? stats.FireRateMultiplier : 1f;
            yield return new WaitForSeconds(Random.Range(fireRate, fireRate * 1.15f) / rateMultiplier);
        }
    }

    private void Shoot()
    {
        int count = 1 + (stats != null ? stats.ExtraProjectiles : 0);
        float damage = baseDamage * (stats != null ? stats.DamageMultiplier : 1f);
        float range = baseRange * (stats != null ? stats.RangeMultiplier : 1f);
        int pierce = stats != null ? stats.ExtraPierce : 0;

        Vector3 forward = model.forward;
        forward.y = 0f;
        forward.Normalize();

        // Işın karakterin merkezinden çıkar, dibindeki düşmanı da vurur
        Vector3 origin = new Vector3(transform.position.x, shootingPoint.position.y, transform.position.z);

        for (int i = 0; i < count; i++)
        {
            float angle = (i - (count - 1) * 0.5f) * spreadStep;
            CastBullet(origin, Quaternion.Euler(0f, angle, 0f) * forward, range, damage, pierce);
        }
    }

    private void CastBullet(Vector3 origin, Vector3 direction, float range, float damage, int pierce)
    {
        int hitCount = Physics.RaycastNonAlloc(origin, direction, hits, range, hitMask,
            QueryTriggerInteraction.Collide);
        Array.Sort(hits, 0, hitCount, Comparer<RaycastHit>.Create(ByDistance));

        Vector3 end = origin + direction * range;
        damaged.Clear();

        for (int i = 0; i < hitCount; i++)
        {
            Enemy enemy = hits[i].collider.GetComponentInParent<Enemy>();

            if (enemy == null)
            {
                if (hits[i].collider.isTrigger) continue;
                end = hits[i].point; // duvar
                break;
            }

            if (!damaged.Add(enemy)) continue; // aynı düşmanın ikinci collider'ı

            enemy.TakeDamage(damage);

            if (damaged.Count > pierce)
            {
                end = hits[i].point;
                break;
            }
        }

        ShowTracer(shootingPoint.position, end);
    }

    private void ShowTracer(Vector3 start, Vector3 end)
    {
        LineRenderer line = tracers[nextTracer];
        line.SetPosition(0, start);
        line.SetPosition(1, end);
        line.enabled = true;
        tracerOffTimes[nextTracer] = Time.time + tracerDuration;
        nextTracer = (nextTracer + 1) % tracers.Length;
    }
}
// using UnityEngine;
// using System.Collections;
// using TMPro;

// public class PlayerShooting : MonoBehaviour
// {
//     [SerializeField] private OnScreenJoystick aimJoystick;
//     // [SerializeField] private PlayerProjectile projectilePrefab;
//     [SerializeField] private WeaponDataSO weaponData;
//     // [SerializeField] private ProjectileDataSO projectileData;
//     // [SerializeField] private GameObject muzzleEffectPrefab;
//     [SerializeField] private Transform shootingPoint;
//     [SerializeField] private Transform model; 
//     [SerializeField] private float fireRate = 0.15f;
//     [SerializeField] private int prewarmCount = 20;
//     [SerializeField] private float spreadStep = 8f; // angles between multiple projectiles;
//     [SerializeField] private TMP_Text ammoText;


//     private ParticleSystem muzzleEffect;
//     private ObjectPool<PlayerProjectile> projectilePool;
//     private Coroutine fireRoutine;
//     private bool isFiring = false;
//     private Animator animator;
//     private PlayerStats stats;
//     private CameraRelativeInput cameraRelative;
//     private int currentAmmo;
    

//     private void Awake()
//     {
//         projectilePool = new ObjectPool<PlayerProjectile>(weaponData.projectilePrefab, prewarmCount);
//         animator = GetComponent<Animator>();
//         GameObject muzzleEffectObj = Instantiate(weaponData.muzzleEffectPrefab, shootingPoint.position, shootingPoint.rotation, shootingPoint);
//         muzzleEffect = muzzleEffectObj.GetComponent<ParticleSystem>();
//     }

//     private void Start()
//     {
//         stats = GetComponent<PlayerStats>();
//         cameraRelative = GetComponent<CameraRelativeInput>();
//     }

//     private void Update()
//     {
//         if (aimJoystick.IsPressed && aimJoystick.Direction != Vector2.zero)
//         {
//             RotateTowardsAim(aimJoystick.Direction);

//             animator.SetBool("isShooting", true);

//             if (!isFiring)
//                 StartFiring();
//         }
//         else
//         {
//             animator.SetBool("isShooting", false);
//             if (isFiring)
//                 StopFiring();
//         }
//     }

//     public Vector3 AimDirection => cameraRelative.Convert(aimJoystick.Direction);

//     private void RotateTowardsAim(Vector2 dir)
//     {
//         Vector3 aimDir = cameraRelative.Convert(dir);
//         if (aimDir.sqrMagnitude < 0.0001f)
//             return;

//         model.rotation = Quaternion.LookRotation(aimDir);
//     }

//     private void StartFiring()
//     {
//         isFiring = true;
//         fireRoutine = StartCoroutine(FireLoop());
//     }

//     private void StopFiring()
//     {
//         isFiring = false;
//         if (fireRoutine != null)
//             StopCoroutine(fireRoutine);
        
//         if(muzzleEffect.isPlaying)
//                 muzzleEffect.Stop();
//     }

//     private IEnumerator FireLoop()
//     {
//         while (isFiring)
//         {
//             SpawnProjectile();
//             if(!muzzleEffect.isPlaying)
//                 muzzleEffect.Play();
            
//             int rnd = Random.Range(0, weaponData.audio.shoot.Length);
//             AudioManager.Instance.Play(weaponData.audio.shoot[rnd]);

//             float rateMultiplier = stats != null ? stats.FireRateMultiplier : 1f;
//             float rndFireRate = Random.Range(fireRate, fireRate * 1.15f) / rateMultiplier;
//             // float rndFireRate = Random.Range(fireRate, fireRate * 1.15f) ;
//             yield return new WaitForSeconds(rndFireRate);
//         }
//     }

//     private void SpawnProjectile()
//     {
//         int count = 1 + (stats != null ? stats.ExtraProjectiles : 0);
//         float damageMult = stats!= null ? stats.DamageMultiplier : 1f;
//         float speedMult = stats!= null ? stats.ProjectileSpeedMultiplier : 1f;
//         float rangeMult = stats!= null ? stats.RangeMultiplier : 1f;
//         int pierce = stats!= null ? stats.ExtraPierce : 0;

//         for(int i=0; i < count; i++)
//         {
//             float angle = (i- (count - 1) * 0.5f) * spreadStep;
//             Quaternion rot = shootingPoint.rotation * Quaternion.Euler(0, angle, 0);

//             PlayerProjectile proj = projectilePool.Get(shootingPoint.position, rot);
//             proj.Init(ReturnProjectile, damageMult, speedMult, rangeMult, pierce);

//         }

//     }

//     private void ReturnProjectile(PlayerProjectile proj)
//     {
//         projectilePool.Return(proj);
//     }

//     public void AssignShootingPoint(GameObject obj)
//     {
//         shootingPoint = obj.transform.Find("ShootingPoint");
//     }

//     private void AmmoTextUpdate(int ammoCurrent, int ammoMax)
//     {
//         ammoText.text = $"{ammoCurrent}/{ammoMax}";
//     }
// }
