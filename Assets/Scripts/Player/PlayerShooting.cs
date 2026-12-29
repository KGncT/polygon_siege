using UnityEngine;
using System.Collections;
using TMPro;

public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private OnScreenJoystick aimJoystick;
    // [SerializeField] private PlayerProjectile projectilePrefab;
    [SerializeField] private WeaponDataSO weaponData;
    // [SerializeField] private ProjectileDataSO projectileData;
    // [SerializeField] private GameObject muzzleEffectPrefab;
    [SerializeField] private Transform shootingPoint;
    [SerializeField] private Transform model; 
    [SerializeField] private float fireRate = 0.15f;
    [SerializeField] private int prewarmCount = 20;
    [SerializeField] private float spreadStep = 8f; // angles between multiple projectiles;
    [SerializeField] private TMP_Text ammoText;


    private ParticleSystem muzzleEffect;
    private ObjectPool<PlayerProjectile> projectilePool;
    private Coroutine fireRoutine;
    private bool isFiring = false;
    private Animator animator;
    private PlayerStats stats;
    private CameraRelativeInput cameraRelative;
    private int currentAmmo;
    

    private void Awake()
    {
        projectilePool = new ObjectPool<PlayerProjectile>(weaponData.projectilePrefab, prewarmCount);
        animator = GetComponent<Animator>();
        GameObject muzzleEffectObj = Instantiate(weaponData.muzzleEffectPrefab, shootingPoint.position, shootingPoint.rotation, shootingPoint);
        muzzleEffect = muzzleEffectObj.GetComponent<ParticleSystem>();
    }

    private void Start()
    {
        stats = GetComponent<PlayerStats>();
        cameraRelative = GetComponent<CameraRelativeInput>();
    }

    private void Update()
    {
        if (aimJoystick.IsPressed && aimJoystick.Direction != Vector2.zero)
        {
            RotateTowardsAim(aimJoystick.Direction);

            animator.SetBool("isShooting", true);

            if (!isFiring)
                StartFiring();
        }
        else
        {
            animator.SetBool("isShooting", false);
            if (isFiring)
                StopFiring();
        }
    }

    public Vector3 AimDirection => cameraRelative.Convert(aimJoystick.Direction);

    private void RotateTowardsAim(Vector2 dir)
    {
        Vector3 aimDir = cameraRelative.Convert(dir);
        if (aimDir.sqrMagnitude < 0.0001f)
            return;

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
        if (fireRoutine != null)
            StopCoroutine(fireRoutine);
        
        if(muzzleEffect.isPlaying)
                muzzleEffect.Stop();
    }

    private IEnumerator FireLoop()
    {
        while (isFiring)
        {
            SpawnProjectile();
            if(!muzzleEffect.isPlaying)
                muzzleEffect.Play();
            
            int rnd = Random.Range(0, weaponData.audio.shoot.Length);
            AudioManager.Instance.Play(weaponData.audio.shoot[rnd]);

            float rateMultiplier = stats != null ? stats.FireRateMultiplier : 1f;
            float rndFireRate = Random.Range(fireRate, fireRate * 1.15f) / rateMultiplier;
            // float rndFireRate = Random.Range(fireRate, fireRate * 1.15f) ;
            yield return new WaitForSeconds(rndFireRate);
        }
    }

    private void SpawnProjectile()
    {
        int count = 1 + (stats != null ? stats.ExtraProjectiles : 0);
        float damageMult = stats!= null ? stats.DamageMultiplier : 1f;
        float speedMult = stats!= null ? stats.ProjectileSpeedMultiplier : 1f;
        float rangeMult = stats!= null ? stats.RangeMultiplier : 1f;
        int pierce = stats!= null ? stats.ExtraPierce : 0;

        for(int i=0; i < count; i++)
        {
            float angle = (i- (count - 1) * 0.5f) * spreadStep;
            Quaternion rot = shootingPoint.rotation * Quaternion.Euler(0, angle, 0);

            PlayerProjectile proj = projectilePool.Get(shootingPoint.position, rot);
            proj.Init(ReturnProjectile, damageMult, speedMult, rangeMult, pierce);

        }

    }

    private void ReturnProjectile(PlayerProjectile proj)
    {
        projectilePool.Return(proj);
    }

    public void AssignShootingPoint(GameObject obj)
    {
        shootingPoint = obj.transform.Find("ShootingPoint");
    }

    private void AmmoTextUpdate(int ammoCurrent, int ammoMax)
    {
        ammoText.text = $"{ammoCurrent}/{ammoMax}";
    }
}
