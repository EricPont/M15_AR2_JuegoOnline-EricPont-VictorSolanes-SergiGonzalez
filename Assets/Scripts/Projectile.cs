using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    public float disappearTime = 5f;

    public Vector3 forceMin = new Vector3(-1, -1, 50);
    public Vector3 forceMax = new Vector3(1, 1, 100);

    Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        rb.AddRelativeForce(
            new Vector3(
                Random.Range(forceMin.x, forceMax.x),
                Random.Range(forceMin.y, forceMax.y),
                Random.Range(forceMin.z, forceMax.z)
            ),
            ForceMode.Impulse
        );

        Destroy(gameObject, disappearTime);

        transform.parent = null;
    }
}
