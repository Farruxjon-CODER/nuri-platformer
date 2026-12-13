using UnityEngine;

namespace Platformer.Level
{
    /// <summary>Aylanuvchi arra: ikki nuqta orasida boradi-keladi (yoki joyida aylanadi). Tegsa zarar beradi (Hazard bilan).</summary>
    public class SawBlade : MonoBehaviour
    {
        [SerializeField] private Vector2 pointA;
        [SerializeField] private Vector2 pointB;
        [SerializeField] private float speed = 3f;
        [SerializeField] private float spinSpeed = 540f;
        [SerializeField] private Transform visual;

        private float progress;

        private void Awake()
        {
            if (pointA == Vector2.zero && pointB == Vector2.zero) pointA = pointB = transform.position;
            if (visual == null) visual = transform;
        }

        private void Update()
        {
            visual.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
            float dist = Vector2.Distance(pointA, pointB);
            if (dist < 0.01f) return;
            progress += speed * Time.deltaTime / dist;
            transform.position = Vector2.Lerp(pointA, pointB, Mathf.SmoothStep(0f, 1f, Mathf.PingPong(progress, 1f)));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(pointA, pointB);
        }
    }
}
