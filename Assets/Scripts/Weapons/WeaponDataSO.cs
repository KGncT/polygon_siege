using UnityEngine;

[System.Serializable]
public class WeaponAudioSet
{
    public SoundDataSO[] shoot;
    public SoundDataSO reload;
    public SoundDataSO empty;
}

[CreateAssetMenu(fileName = "WeaponData", menuName = "Weapons/WeaponDataSO")]
public class WeaponDataSO : ScriptableObject
{
    [Header("Stats")]
    public float fireRate;
    public int ammoCapacity;
    public int ammoBackpackCapacity;
    public int ammoMax;
    public GameObject muzzleEffectPrefab;
    public PlayerProjectile projectilePrefab;
    // ...diğer weapon özellikleri

    [Header("Audio")]
    public WeaponAudioSet audio;
}