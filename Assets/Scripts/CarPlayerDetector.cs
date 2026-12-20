using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(CarNavMeshTraffic))]
public class CarPlayerDetector : MonoBehaviour
{
    public float hitDistance = 1.5f;
    public Vector2 hitBoxHalfSize = new Vector2(1f, 1f);
    public float frontOffset = 1f;
    public float heightOffset = 0.8f;
    public float minSpeedToHit = 0.5f;

    private CarNavMeshTraffic traffic;
    private NavMeshAgent agent;

    private void Awake()
    {
        traffic = GetComponent<CarNavMeshTraffic>();
        agent = traffic.agent != null ? traffic.agent : GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        PlayerHitByCarManager manager = PlayerHitByCarManager.Instance;
        if (manager == null || !manager.CanBeHit())
            return;

        // Car is disabled (e.g. CarCrashManager took over) or not moving.
        if (traffic == null || !traffic.enabled)
            return;
        if (agent == null || !agent.enabled || agent.velocity.magnitude < minSpeedToHit)
            return;

        GetBox(out Vector3 center, out Quaternion rotation, out Vector3 halfSize);

        Collider[] hits = Physics.OverlapBox(
            center, halfSize, rotation, ~0, QueryTriggerInteraction.Ignore);

        Transform player = manager.player;

        foreach (Collider hit in hits)
        {
            if (hit == null)
                continue;

            if (hit.transform == player || hit.transform.IsChildOf(player))
            {
                // Stop this car where it is.
                if (agent.isOnNavMesh)
                    agent.isStopped = true;
                traffic.enabled = false;

                manager.PlayerHitByCar(gameObject);
                return;
            }
        }
    }

    private void GetBox(out Vector3 center, out Quaternion rotation, out Vector3 halfSize)
    {
        Transform sensor = traffic != null ? traffic.frontSensorPoint : null;

        if (sensor != null)
        {
            center = sensor.position + sensor.forward * (hitDistance * 0.5f);
            rotation = sensor.rotation;
        }
        else
        {
            center = transform.position +
                     transform.forward * (hitDistance * 0.5f + frontOffset) +
                     transform.up * heightOffset;
            rotation = transform.rotation;
        }

        halfSize = new Vector3(hitBoxHalfSize.x, hitBoxHalfSize.y, hitDistance * 0.5f);
    }

    // Red box in the Scene view shows where the car "hits" the player.
    private void OnDrawGizmosSelected()
    {
        if (traffic == null)
            traffic = GetComponent<CarNavMeshTraffic>();

        GetBox(out Vector3 center, out Quaternion rotation, out Vector3 halfSize);

        Gizmos.color = Color.red;
        Gizmos.matrix = Matrix4x4.TRS(center, rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, halfSize * 2f);
        Gizmos.matrix = Matrix4x4.identity;
    }
}