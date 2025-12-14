using UnityEngine;

public class PipeSpawner3D : MonoBehaviour
{
    public GameObject pipePrefab;
    public float spawnRate = 2f;
    public float minY = -1f;
    public float maxY = 3f;

    private bool isSpawning = true;

    void Start()
    {
        InvokeRepeating(nameof(SpawnPipe), 1f, spawnRate);
    }

    void SpawnPipe()
    {
        if (!isSpawning || GameManager3D.Instance == null || GameManager3D.Instance.IsGameOver())
            return;

        Vector3 pos = new Vector3(transform.position.x, Random.Range(minY, maxY), 0f);
        Instantiate(pipePrefab, pos, Quaternion.identity);
    }

    public void StopSpawning()
    {
        isSpawning = false;
        CancelInvoke(nameof(SpawnPipe));
    }
}
