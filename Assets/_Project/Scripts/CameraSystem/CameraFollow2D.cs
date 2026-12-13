using Platformer.Characters;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Platformer.CameraSystem
{
    /// <summary>
    /// Oddiy, lekin qulay 2D kamera: silliq kuzatish, oldinga qarash (look-ahead)
    /// va level chegaralaridan chiqmaslik. Keyinroq Cinemachine'ga o'tish mumkin.
    /// Main Camera'ga qo'shiladi.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class CameraFollow2D : MonoBehaviour
    {
        private static CameraFollow2D current;
        private float shakeTime, shakeDuration, shakeStrength;

        /// <summary>Kamerani silkitish (zarba, portlash, o'lim).</summary>
        public static void Shake(float strength, float duration)
        {
            if (current == null) return;
            if (strength < current.shakeStrength * (current.shakeTime / Mathf.Max(0.0001f, current.shakeDuration))) return;
            current.shakeStrength = strength;
            current.shakeDuration = current.shakeTime = duration;
        }

        private void OnEnable() => current = this;
        private void OnDisable() { if (current == this) current = null; }

        [SerializeField] private Transform target;
        [SerializeField] private Vector2 offset = new(0f, 1f);
        [SerializeField] private float smoothTime = 0.15f;

        [Header("Oldinga qarash")]
        [SerializeField] private float lookAheadDistance = 2f;
        [SerializeField] private float lookAheadSpeed = 3f;

        [Header("Chegaralar (ixtiyoriy)")]
        [SerializeField] private bool useBounds = false;
        [SerializeField] private Vector2 minBounds = new(-10f, -5f);
        [SerializeField] private Vector2 maxBounds = new(100f, 20f);

        private Camera cam;
        private PlayerController controller;
        private Vector3 velocity;
        private float currentLookAhead;
        private Vector3 basePos;
        private bool hasBase;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (target == null)
            {
                var player = FindAnyObjectByType<Player>();
                if (player != null) target = player.transform;
            }
            if (target != null) controller = target.GetComponent<PlayerController>();
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float desiredLookAhead = controller != null ? controller.FacingDirection * lookAheadDistance : 0f;
            currentLookAhead = Mathf.Lerp(currentLookAhead, desiredLookAhead, lookAheadSpeed * Time.deltaTime);

            Vector3 desired = new(
                target.position.x + offset.x + currentLookAhead,
                target.position.y + offset.y,
                transform.position.z);

            Vector3 pos = Vector3.SmoothDamp(hasBase ? basePos : transform.position, desired, ref velocity, smoothTime);

            if (useBounds && cam != null && cam.orthographic)
            {
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;
                pos.x = Mathf.Clamp(pos.x, minBounds.x + halfW, Mathf.Max(minBounds.x + halfW, maxBounds.x - halfW));
                pos.y = Mathf.Clamp(pos.y, minBounds.y + halfH, Mathf.Max(minBounds.y + halfH, maxBounds.y - halfH));
            }

            basePos = pos;
            hasBase = true;
            transform.position = pos;

            if (shakeTime > 0f)
            {
                shakeTime -= Time.deltaTime;
                float k = Mathf.Clamp01(shakeTime / shakeDuration);
                Vector2 o = Random.insideUnitCircle * shakeStrength * k;
                transform.position = pos + new Vector3(o.x, o.y, 0f);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!useBounds) return;
            Gizmos.color = Color.white;
            Vector3 center = (minBounds + maxBounds) / 2f;
            Vector3 size = maxBounds - minBounds;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
