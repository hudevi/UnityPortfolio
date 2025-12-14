using UnityEngine;
using System.Collections;

public class BirdController3D : MonoBehaviour
{
    public static BirdController3D Instance;

    public float flapForce = 7f;
    private Rigidbody rb;
    private bool isDead = false;
    public AudioClip flapSound;
    private AudioSource audioSource;

    public TrailRenderer trail;
    public GameObject popEffectPrefab; // 👈 Pop prefab instead of direct particle system

    private Vector3 originalScale;
    private Renderer birdRenderer;

    void Start()
    {
        Instance = this;

        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();
        originalScale = transform.localScale;
        birdRenderer = GetComponentInChildren<Renderer>();

        if (trail != null)
        {
            trail.emitting = false;
        }
    }

    void Update()
    {
        if (!isDead && Input.GetKeyDown(KeyCode.Space))
        {
            rb.linearVelocity = Vector3.up * flapForce;
            audioSource.PlayOneShot(flapSound);

            if (trail != null && trail.gameObject.activeInHierarchy)
            {
                trail.emitting = true;
                StartCoroutine(DisableTrail());
            }
        }
    }

    IEnumerator DisableTrail()
    {
        yield return new WaitForSeconds(0.3f);
        if (trail != null && trail.gameObject.activeInHierarchy)
        {
            trail.emitting = false;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!isDead)
        {
            isDead = true;
            GameManager3D.Instance.GameOver();
            StartCoroutine(PlayPopEffect());
        }
    }

    IEnumerator PlayPopEffect()
    {
        float popTime = 0.2f;

        // Instantiate pop effect prefab at bird's position
        if (popEffectPrefab != null)
        {
            Instantiate(popEffectPrefab, transform.position, Quaternion.identity);
        }

        // Stretch
        transform.localScale = originalScale * 1.3f;
        yield return new WaitForSecondsRealtime(popTime);

        // Squash
        transform.localScale = originalScale * 0.7f;
        yield return new WaitForSecondsRealtime(0.15f);

        // Return to normal and hide the bird mesh
        transform.localScale = originalScale;

        if (birdRenderer != null)
        {
            birdRenderer.enabled = false;
        }
    }

    public bool IsDead()
    {
        return isDead;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
