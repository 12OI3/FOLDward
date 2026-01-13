using UnityEngine;

public class CloudsMove : MonoBehaviour
{
    private float posX;
    public float Speed = 1f;
    private bool goingBack = false;
    void Start()
    {
        
    }
    
    void Update()
    {
        if (transform.position.x >= 280f)
        {
            goingBack = true;
        }
        if (transform.position.x <= 0f)
        {
            goingBack = false;
        }

        if (goingBack)
        {
            posX -= Speed * Time.deltaTime;
        }
        else
        {
            posX += Speed * Time.deltaTime;
        }
        transform.position = new Vector3(posX, transform.position.y, transform.position.z);
    }
}
