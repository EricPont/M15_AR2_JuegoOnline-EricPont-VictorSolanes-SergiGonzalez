using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class GenericGun : NetworkBehaviour
{
    [Header("Ammo")]
    public int clipMax = 30;
    public int clipCurrent = 30;

    [Header("Shooting")]
    public bool automatic = true;

    [Min(1f / 60f)]
    public float fireTime = 0.1f;

    public float damage = 21f;
    public float range = 100f;

    public LayerMask hitMask;

    [Header("Reload")]
    public bool reloading;
    public float reloadTime = 0.5f;

    [Header("Visuals")]
    public UnityEvent onFire;
    public Transform firePoint;
    public GameObject bullet;

    [Header("Knockback")]
    public float positionRecover;
    public float rotationRecover;

    public Vector3 knockbackPosition;
    public Vector3 knockbackRotation;

    Vector3 originalPosition;
    Quaternion originalRotation;

    float nextFire;

    [Header("References")]
    public CharacterMover cm;

    void Start()
    {
        originalPosition = transform.localPosition;
        originalRotation = transform.localRotation;
    }

    void Update()
    {
        
        if (!cm.IsOwner)
            return;

        
        transform.localPosition = Vector3.Lerp(
            transform.localPosition,
            originalPosition,
            positionRecover * Time.deltaTime
        );

        
        transform.localRotation = Quaternion.Lerp(
            transform.localRotation,
            originalRotation,
            rotationRecover * Time.deltaTime
        );

        
        if (clipCurrent > 0)
        {
            bool shootInput =
                InputManager.actions.Player.Attack.WasPressedThisFrame() ||
                (automatic &&
                InputManager.actions.Player.Attack.IsPressed());

            if (shootInput && Time.time >= nextFire)
            {
                nextFire = Time.time + fireTime;

                Fire();
            }
        }
        else if (!reloading)
        {
            StartCoroutine(Reload_Coroutine());
        }
    }

    void Fire()
    {
        clipCurrent--;

        
        if (bullet != null)
        {
            SpawnBulletServerRpc(
                firePoint.position,
                firePoint.rotation
            );
        }

        
        RaycastHit hit;

        if (Physics.Raycast(
            firePoint.position,
            firePoint.forward,
            out hit,
            range,
            hitMask))
        {
            Debug.Log(
                "Hit object: " +
                hit.collider.name
            );

            
            PlayerHealth playerHealth =
                hit.collider.GetComponentInParent<PlayerHealth>();

            if (playerHealth != null)
            {
                
                if (playerHealth.gameObject != gameObject)
                {
                    Debug.Log("Hit another player!");

                    
                    DamagePlayerServerRpc(
                        playerHealth.NetworkObjectId,
                        damage
                    );
                }
            }
        }

        
        onFire.Invoke();

        
        StartCoroutine(Knockback_Coroutine());
    }

    
    [ServerRpc]
    void DamagePlayerServerRpc(
        ulong playerObjectId,
        float damageAmount)
    {
        if (NetworkManager.Singleton.SpawnManager
            .SpawnedObjects.TryGetValue(
                playerObjectId,
                out NetworkObject obj))
        {
            PlayerHealth health =
                obj.GetComponent<PlayerHealth>();

            if (health != null)
            {
                health.TakeDamage(
                    damageAmount,
                    NetworkObjectId
                );
            }
        }
    }

    
    [ServerRpc]
    void SpawnBulletServerRpc(
        Vector3 pos,
        Quaternion rot)
    {
        SpawnBulletClientRpc(pos, rot);
    }

    
    [ClientRpc]
    void SpawnBulletClientRpc(
        Vector3 pos,
        Quaternion rot)
    {
        if (bullet != null)
        {
            GameObject spawnedBullet =
                Instantiate(bullet, pos, rot);

            Destroy(spawnedBullet, 10f);
        }
    }

    IEnumerator Knockback_Coroutine()
    {
        yield return null;

        transform.localPosition -= new Vector3(
            Random.Range(
                -knockbackPosition.x,
                knockbackPosition.x
            ),

            Random.Range(
                0,
                knockbackPosition.y
            ),

            Random.Range(
                -knockbackPosition.z,
                -knockbackPosition.z * .5f
            )
        );

        transform.localEulerAngles -= new Vector3(
            Random.Range(
                knockbackRotation.x * 0.5f,
                knockbackRotation.x
            ),

            Random.Range(
                -knockbackRotation.y,
                knockbackRotation.y
            ),

            Random.Range(
                -knockbackRotation.z,
                knockbackRotation.z
            )
        );
    }

    IEnumerator Reload_Coroutine()
    {
        reloading = true;

        yield return new WaitForSeconds(reloadTime);

        clipCurrent = clipMax;

        reloading = false;
    }
}