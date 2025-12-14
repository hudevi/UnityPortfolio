using UnityEngine;

public class MoveDown : MonoBehaviour
{
    public float speed = 50.0f;
    private Rigidbody objectRb;
    private float zDestroy = -6.0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        objectRb = GetComponent <Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        Vector3 currentPosition = objectRb.transform.position;
        Vector3 movementVector = new Vector3(0, 0, -1) * speed * Time.deltaTime;
        objectRb.MovePosition(currentPosition + movementVector);

        if (transform.position.z < zDestroy)
        {
           Destroy(gameObject);
        }
        
    }
    


}
