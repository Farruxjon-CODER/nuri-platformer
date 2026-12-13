using UnityEngine;

namespace Platformer.CameraSystem
{
    /// <summary>
    /// Fon qatlami kameraga nisbatan sekinroq siljiydi — chuqurlik hissi beradi.
    /// factor = 1 — kamera bilan birga (osmon), 0 — joyida turadi (oddiy obyekt).
    /// </summary>
    [DefaultExecutionOrder(100)] // kamera harakatidan keyin
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private Vector2 factor = new(0.5f, 0.5f);

        private Transform cam;
        private Vector3 startPos;
        private Vector3 camStart;

        private void Start()
        {
            if (Camera.main == null) { enabled = false; return; }
            cam = Camera.main.transform;
            startPos = transform.position;
            camStart = cam.position;
        }

        private void LateUpdate()
        {
            Vector3 d = cam.position - camStart;
            transform.position = new Vector3(startPos.x + d.x * factor.x, startPos.y + d.y * factor.y, startPos.z);
        }
    }
}
