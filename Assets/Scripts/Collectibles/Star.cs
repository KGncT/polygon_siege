using UnityEngine;

public class Star : MonoBehaviour
{
    private Transform player;
    private float lifetime = 15f;
    private float magnetDistance = 5f;
    private bool isCollected;
    private AudioSource audioSource;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
        isCollected = false;
        audioSource = GetComponent<AudioSource>();
    }

    // Update is called once per frame
    void Update()
    {
        if(!isCollected)
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f)
            {
                Destroy(gameObject);
            }
        }

        if(Vector3.Distance(transform.position, player.position) < magnetDistance)
        {
            isCollected = true;            
        }

        if(isCollected)
        {
            Vector3 dir = (player.position - transform.position).normalized;
            float speed = 15f;
            transform.position += dir * speed * Time.deltaTime;

            if (Vector3.Distance(transform.position, player.position) < 1f)
            {
                Collect();
            }          
        }
    }

    private void Collect()
    {
        enabled = false; // Update bir daha çalışmaz, ses tekrar tetiklenmez

        foreach (var r in GetComponentsInChildren<Renderer>())
            r.enabled = false;

        foreach (var c in GetComponentsInChildren<Collider>())
            c.enabled = false;

        if (TryGetComponent(out Rigidbody rb))
            rb.isKinematic = true;

        ScoreManager.Instance.AddScore(10);
        audioSource.PlayOneShot(audioSource.clip);
        Destroy(gameObject, audioSource.clip.length);
    }
}
