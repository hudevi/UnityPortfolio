using UnityEngine;

public class PipeScorer : MonoBehaviour
{
    private bool hasScored = false;

    void Update()
    {
        if (!hasScored && BirdController3D.Instance != null)
        {
            float birdX = BirdController3D.Instance.transform.position.x;
            float pipeX = transform.position.x;

            if (pipeX < birdX)
            {
                hasScored = true;
                GameManager3D.Instance.AddScore();
            }
        }
    }
}
