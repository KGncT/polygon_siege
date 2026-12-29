using UnityEngine;

public class StarEmitter : MonoBehaviour
{
    [SerializeField] private GameObject starPrefab;
    [SerializeField] private float _speedMax = 8f;
    [SerializeField] private float _speedMin = 6f;

    private static StarEmitter _instance;
    private void Awake() => _instance = this;
    public static void EmitStars(Vector3 pos, int count)
    {
        if (_instance == null)
        {
            Debug.LogWarning("No star emitter on scene!");
            return;
        }

        _instance.Emit(pos, count);
    }

    private void Emit(Vector3 pos,int count)
    {
        for(int i = 0; i < count; i++)
        {
            float azimuth = Random.Range(-Mathf.PI, Mathf.PI);
            float elevation = Random.Range(50f, 80f) * Mathf.Deg2Rad;
            float speed = Random.Range(_speedMin, _speedMax);

            float horizontal = Mathf.Cos(elevation);
            Vector3 velocity = speed * new Vector3(
                horizontal * Mathf.Cos(azimuth),
                Mathf.Sin(elevation),
                horizontal * Mathf.Sin(azimuth));
            
            GameObject star = Instantiate(starPrefab, pos, Quaternion.identity);
            star.GetComponent<Rigidbody>().linearVelocity = velocity;
        }
    }
}
