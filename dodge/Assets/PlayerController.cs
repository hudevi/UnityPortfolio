using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public float speed = 10.0f;
    public Rigidbody PlayerRB;
    public float zBound = 4;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        float horizontalInput = Input.GetAxis("Horizontal");
        float verticalInput = Input.GetAxis("Vertical");

        Vector3 currentPosition = PlayerRB.transform.position;
        Vector3 movementVector = new Vector3(horizontalInput, 0, verticalInput) * speed * Time.deltaTime;
        PlayerRB.MovePosition(currentPosition + movementVector);
        
        if (transform.position.z < - zBound)
        {
            transform.position = new Vector3(transform.position.x, transform.position.y, -zBound);
        }

        if (transform.position.z > zBound)
        {
            transform.position = new Vector3(transform.position.x, transform.position.y, zBound);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.CompareTag("Enemy"))
        {
            Debug.Log("Player has collided with enemy.");
        }
    }
     private void OnTriggerEnter(Collider other)
     {
        if(other.gameObject.CompareTag("Powerup"))
        Destroy (other.gameObject);

     }
}
