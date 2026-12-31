using System.Collections;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [Header("Target")]
    [SerializeField] private Transform target;

    [Header("Yükseklik ve Ofset")]
    [SerializeField] private float height = 15f;
    [SerializeField] private Vector2 planarOffset;

    [Header("Smoothing")]
    [SerializeField] private float smoothTime = 0.2f;

    [Header("Dış Katman (yavaş dönüş)")]
    [SerializeField] private Vector2 spinSpeed = new Vector2(3f, 10f);      // derece/sn
    [SerializeField] private Vector2 changeInterval = new Vector2(3f, 6f);  // sn
    [SerializeField] private float speedSmoothTime = 1f;

    [Header("İç Katman (salınım)")]
    [SerializeField] private float swingAngle = 4f;  // derece
    [SerializeField] private float swingSpeed = 1.2f;

    [Header("Zoom")]
    [SerializeField] private float zoomOutStepAmount;
    [SerializeField] private float zoomDuration = 1f;

    private const float LookHeight = 1.5f;

    private Coroutine zoomRoutine;
    private Vector3 currentVelocity;
    private Vector3 followPoint;
    private float baseHeight, targetHeight;
    private float spinAngle, currentSpin, targetSpin, spinAcceleration;
    private float swingPhase, nextChangeTime;

    private void Awake()
    {
        Instance = this;
        baseHeight = height;
        targetHeight = height;
        swingPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Start()
    {
        if (target != null) followPoint = target.position;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        // Rastgele anlarda yeni hız ve yön seç
        if (Time.time >= nextChangeTime)
        {
            float direction = Random.value < 0.5f ? -1f : 1f;
            targetSpin = direction * Random.Range(spinSpeed.x, spinSpeed.y);
            nextChangeTime = Time.time + Random.Range(changeInterval.x, changeInterval.y);
        }

        currentSpin = Mathf.SmoothDamp(currentSpin, targetSpin, ref spinAcceleration, speedSmoothTime);
        spinAngle = Mathf.Repeat(spinAngle + currentSpin * Time.deltaTime, 360f);
        swingPhase += swingSpeed * Time.deltaTime;
        float yaw = spinAngle + Mathf.Sin(swingPhase) * swingAngle;

        followPoint = Vector3.SmoothDamp(followPoint, target.position, ref currentVelocity, smoothTime);

        // Yükseklik arttıkça yatay mesafe de aynı oranda artar, eğim sabit kalır
        float lookY = followPoint.y + LookHeight;
        float scale = (height - lookY) / Mathf.Max(baseHeight - lookY, 0.01f);
        Vector3 offset = new Vector3(planarOffset.x * scale, height - followPoint.y, planarOffset.y * scale);

        transform.position = followPoint + Quaternion.Euler(0f, yaw, 0f) * offset;

        float distance = new Vector2(offset.x, offset.z).magnitude;
        float pitch = Mathf.Atan2(offset.y - LookHeight, distance) * Mathf.Rad2Deg;
        float heading = distance > 0.01f ? Mathf.Atan2(-offset.x, -offset.z) * Mathf.Rad2Deg : 0f;
        transform.rotation = Quaternion.Euler(pitch, heading + yaw, 0f);
    }

    public void SetTarget(Transform newTarget) => target = newTarget;

    public void ZoomOutStep()
    {
        targetHeight += zoomOutStepAmount;

        if (zoomRoutine != null) StopCoroutine(zoomRoutine);
        zoomRoutine = StartCoroutine(ZoomRoutine());
    }

    private IEnumerator ZoomRoutine()
    {
        float startHeight = height;
        float elapsed = 0f;

        while (elapsed < zoomDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / zoomDuration);
            height = Mathf.Lerp(startHeight, targetHeight, t);
            yield return null;
        }

        zoomRoutine = null;
    }
}
// using System.Collections;
// using UnityEngine;

// public class CameraFollow : MonoBehaviour
// {
//     public static CameraFollow Instance { get; private set; }

//     [Header("Target")]
//     [SerializeField] private Transform target; // Player transform

//     [Header("Yükseklik ve Ofset")]
//     [SerializeField] private float height = 15f;
//     [SerializeField] private Vector3 visionIncline;
//     // [SerializeField] private float visionIncline = 45f;
//     [SerializeField] private Vector2 planarOffset; // x/z ekseninde kaydırma gerekirse

//     [Header("Smoothing")]
//     [SerializeField] private float smoothTime = 0.2f;

//     [Header("Zoom")]
//     [SerializeField] private float zoomOutStepAmount;
//     [SerializeField] private float zoomDuration = 1f;

//     private Coroutine zoomRoutine;
//     private Vector3 currentVelocity = Vector3.zero;

//     private void Awake()
//     {
//         Instance = this;
//     }

//     private void Start()
//     {
//         if (target != null)
//         {
//             transform.localPosition = GetDesiredPosition();
//         }

//         transform.eulerAngles = visionIncline;
//     }

//     private void LateUpdate()
//     {
//         if (target == null) return;

//         Vector3 desiredPosition = GetDesiredPosition();
//         transform.localPosition = Vector3.SmoothDamp(
//             transform.localPosition, desiredPosition, ref currentVelocity, smoothTime);

//         // transform.LookAt(target.position);
//         transform.LookAt(target.position + Vector3.up * 1.5f); // Player'ın üstüne bakacak şekilde
//     }

//     private Vector3 GetDesiredPosition()
//     {
//         return new Vector3(
//             target.position.x + planarOffset.x,
//             height,
//             target.position.z + planarOffset.y);
//     }

//     public void SetTarget(Transform newTarget)
//     {
//         target = newTarget;
//     }

//     public void ZoomOutStep()
//     {
//         float targetPlanarOffsetX = planarOffset.x; // x ekseninde kaydırma gerekirse
//         float targetHeight = height + zoomOutStepAmount;
//         float targetPlanarOffsetY = planarOffset.y + 1.5f;

//         if (zoomRoutine != null)
//             StopCoroutine(zoomRoutine);

//         zoomRoutine = StartCoroutine(ZoomRoutine(new Vector3(targetPlanarOffsetX, targetHeight, targetPlanarOffsetY)));
//     }

//     private IEnumerator ZoomRoutine(Vector3 targetPoint)
//     {
//         float startHeight = height;
//         float elapsed = 0f;

//         while (elapsed < zoomDuration)
//         {
//             elapsed += Time.deltaTime;
//             float t = elapsed / zoomDuration;
//             height = Mathf.Lerp(startHeight, targetPoint.y, t);
//             planarOffset.x = Mathf.Lerp(planarOffset.x, targetPoint.x, t);
//             planarOffset.y = Mathf.Lerp(planarOffset.y, targetPoint.z, t);
//             yield return null;
//         }

//         height = targetPoint.y;
//         planarOffset.x = targetPoint.x;
//         planarOffset.y = targetPoint.z;
//         zoomRoutine = null;
//     }

    // private void Start()
    // {
    //     if (target != null)
    //     {
    //         transform.localPosition = GetDesiredPosition();
    //     }

    //     transform.eulerAngles = visionIncline;
    // }

    // private void LateUpdate()
    // {
    //     if (target == null) return;

    //     Vector3 desiredPosition = GetDesiredPosition();
    //     transform.localPosition = Vector3.SmoothDamp(
    //         transform.localPosition, desiredPosition, ref currentVelocity, smoothTime);

    //     transform.LookAt(target.position);
    //     // transform.LookAt(target.position + Vector3.up * 1.5f); // Player'ın üstüne bakacak şekilde
    // }

    // private Vector3 GetDesiredPosition()
    // {
    //     return new Vector3(
    //         target.position.x + planarOffset.x,
    //         height,
    //         target.position.z + planarOffset.y);
    // }

    // public void SetTarget(Transform newTarget)
    // {
    //     target = newTarget;
    // }

    // public void ZoomOutStep()
    // {
    //     float targetPlanarOffsetX = planarOffset.x; // x ekseninde kaydırma gerekirse
    //     float targetHeight = height + zoomOutStepAmount;
    //     float targetPlanarOffsetY = planarOffset.y + 1.5f;

    //     if (zoomRoutine != null)
    //         StopCoroutine(zoomRoutine);

    //     zoomRoutine = StartCoroutine(ZoomRoutine(new Vector3(targetPlanarOffsetX, targetHeight, targetPlanarOffsetY)));
    // }

    // private IEnumerator ZoomRoutine(Vector3 targetPoint)
    // {
    //     float startHeight = height;
    //     float elapsed = 0f;

    //     while (elapsed < zoomDuration)
    //     {
    //         elapsed += Time.deltaTime;
    //         float t = elapsed / zoomDuration;
    //         height = Mathf.Lerp(startHeight, targetPoint.y, t);
    //         planarOffset.x = Mathf.Lerp(planarOffset.x, targetPoint.x, t);
    //         planarOffset.y = Mathf.Lerp(planarOffset.y, targetPoint.z, t);
    //         yield return null;
    //     }

    //     height = targetPoint.y;
    //     planarOffset.x = targetPoint.x;
    //     planarOffset.y = targetPoint.z;
    //     zoomRoutine = null;
    // }

// }