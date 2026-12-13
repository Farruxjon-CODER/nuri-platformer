using UnityEngine;

namespace Platformer.Level
{
    /// <summary>
    /// Nuqtalar orasida harakatlanadigan platforma. Rigidbody2D — Kinematic.
    /// O'yinchi uning tezligini PlayerController orqali "meros" oladi, shuning uchun sirpanib ketmaydi.
    /// Waypoint'lar platformaning bolasi bo'lishi mumkin — pozitsiyalar Awake'da saqlab olinadi.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private float speed = 2.5f;
        [SerializeField] private float waitTime = 0.5f;
        [Tooltip("Yoqilsa: 0→1→2→1→0; o'chirilsa: 0→1→2→0")]
        [SerializeField] private bool pingPong = true;

        private Rigidbody2D rb;
        private Vector2[] points;
        private int index;
        private int step = 1;
        private float waitUntil;

        public Vector2 Velocity { get; private set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
#if UNITY_6000_0_OR_NEWER
            rb.bodyType = RigidbodyType2D.Kinematic;
#else
            rb.isKinematic = true;
#endif
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            if (waypoints == null || waypoints.Length < 2)
            {
                points = new[] { (Vector2)transform.position };
                return;
            }

            points = new Vector2[waypoints.Length];
            for (int i = 0; i < waypoints.Length; i++) points[i] = waypoints[i].position;
            rb.position = points[0];
        }

        private void FixedUpdate()
        {
            if (points.Length < 2 || Time.time < waitUntil)
            {
                Velocity = Vector2.zero;
                return;
            }

            Vector2 target = points[index];
            Vector2 newPos = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
            Velocity = (newPos - rb.position) / Time.fixedDeltaTime;
            rb.MovePosition(newPos);

            if ((newPos - target).sqrMagnitude < 0.0001f)
            {
                waitUntil = Time.time + waitTime;
                AdvanceIndex();
            }
        }

        private void AdvanceIndex()
        {
            if (pingPong)
            {
                if (index + step >= points.Length || index + step < 0) step = -step;
                index += step;
            }
            else
            {
                index = (index + 1) % points.Length;
            }
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null || waypoints.Length < 2) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                if (waypoints[i] == null || waypoints[i + 1] == null) continue;
                Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
            if (!pingPong && waypoints[0] != null && waypoints[^1] != null)
                Gizmos.DrawLine(waypoints[^1].position, waypoints[0].position);
        }
    }
}
