using Platformer.Characters;
using Platformer.Core;
using UnityEngine;

namespace Platformer.Level
{
    /// <summary>Yig'iladigan tanga. Collider2D "Is Trigger" yoqilgan bo'lishi kerak.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class Coin : MonoBehaviour
    {
        [SerializeField, Min(1)] private int value = 1;
        [Tooltip("Ixtiyoriy: yig'ilganda chiqadigan effekt (particle) prefabi")]
        [SerializeField] private GameObject pickupEffect;
        [SerializeField] private AudioClip pickupSound;

        [Header("Suzish animatsiyasi")]
        [SerializeField] private float bobAmplitude = 0.1f;
        [SerializeField] private float bobFrequency = 2f;

        private Vector3 startPos;
        private bool collected;

        private void Awake()
        {
            startPos = transform.position;
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Update()
        {
            float offset = Mathf.Sin((Time.time + startPos.x) * bobFrequency) * bobAmplitude;
            transform.position = startPos + Vector3.up * offset;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !Player.TryGetFromCollider(other, out _)) return;
            collected = true;

            if (LevelManager.Instance != null) LevelManager.Instance.AddCoins(value);
            if (pickupEffect != null) Instantiate(pickupEffect, transform.position, Quaternion.identity);
            if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
            else AudioManager.Play(Sfx.Coin, 0.6f, 0.03f);
            Fx.Burst(transform.position, new Color(1f, 0.85f, 0.25f), 8, 3f, 0.35f, 0.12f, 2f);

            Destroy(gameObject);
        }
    }
}
