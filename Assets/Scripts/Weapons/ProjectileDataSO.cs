using UnityEngine;

[CreateAssetMenu(fileName = "ProjectileDataSO", menuName = "Weapons/ProjectileDataSO")]
public class ProjectileDataSO : ScriptableObject
{
    public float speed;
    public float damage;
    public float maxRange;
    public GameObject impactEffectPrefab;
    public GameObject trailEffectPrefab;
}
