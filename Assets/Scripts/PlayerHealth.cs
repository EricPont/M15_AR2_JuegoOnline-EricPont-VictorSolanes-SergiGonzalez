using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour
{
    [Header("Health")]
    public float maxHealth = 100f;

    public NetworkVariable<float> health = new NetworkVariable<float>(100f);

    [Header("Respawn")]
    public Transform respawnPoint;

    [Header("Visuals")]
    public GameObject visuals;

    [Header("Score")]
    public NetworkVariable<int> score = new NetworkVariable<int>(0);

    bool dead;
    Rigidbody rb;
    CharacterMover mover;

    const float RespawnTime = 3f;
    const int KillPoints = 100;
    int lastPoints = 0;
    public void Update()
    {
        
    }
    public override void OnNetworkSpawn()
    {
        rb = GetComponent<Rigidbody>();
        mover = GetComponent<CharacterMover>();

        if (IsServer)
        {
            health.Value = maxHealth;
        }

        FindSpawnPoint();
    }

    public void TakeDamage(float damage, ulong attackerId)
    {
        if (!IsServer || dead)
        {
            return;
        }

        health.Value -= damage;
        Debug.Log(name + " HP: " + health.Value);

        if (health.Value <= 0)
        {
            Die(attackerId);
        }
    }

    void Die(ulong attackerId)
    {
        dead = true;

        Debug.Log(name + " died!");

        GivePointsToAttacker(attackerId);
        StartCoroutine(RespawnCoroutine());
    }

    void GivePointsToAttacker(ulong attackerId)
    {
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(attackerId, out NetworkObject attackerObject))
        {
            return;
        }

        PlayerHealth attackerHealth = attackerObject.GetComponent<PlayerHealth>();

        if (attackerHealth == null)
        {
            return;
        }

        attackerHealth.score.Value += KillPoints;
        attackerHealth.ChangePointsOnUI();
        Debug.Log("[POINTS] " + attackerHealth.name + ": " + attackerHealth.score.Value);
    }
    public void ChangePointsOnUI()
    {
        InputManager.instance.numText.text = score.Value.ToString();
    }

    IEnumerator RespawnCoroutine()
    {
        SetMovement(false);
        SetVisualStateClientRpc(false);

        yield return new WaitForSeconds(RespawnTime);

        transform.position = GetSpawnPosition();
        health.Value = maxHealth;

        SetMovement(true);
        SetVisualStateClientRpc(true);

        dead = false;
    }

    void SetMovement(bool active)
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            rb.isKinematic = !active;
            rb.useGravity = active;
        }

        if (mover != null)
        {
            mover.enabled = active;
        }
    }

    void FindSpawnPoint()
    {
        GameObject spawnObject = GameObject.Find("SpawnPoint");

        if (spawnObject != null)
        {
            respawnPoint = spawnObject.transform;
        }
    }

    Vector3 GetSpawnPosition()
    {
        if (respawnPoint != null)
        {
            return respawnPoint.position;
        }

        return Vector3.zero;
    }

    [ClientRpc]
    void SetVisualStateClientRpc(bool state)
    {
        if (visuals != null)
        {
            visuals.SetActive(state);
        }
    }
}
