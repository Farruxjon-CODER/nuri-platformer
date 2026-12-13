using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Platformer.UI
{
    /// <summary>
    /// Ekrandagi bosib turiladigan tugma (multitouch). Bir nechta barmoq bir vaqtda turli tugmalarni bosishi mumkin.
    /// Harakat tugmalarida barmoqni bir tugmadan ikkinchisiga surib o'tish ham ishlaydi.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public enum Kind { Left, Right, Jump, Dash, Pause }

        [SerializeField] private Kind kind;
        [SerializeField] private Image background;
        [SerializeField] private Color idleColor = new(1f, 1f, 1f, 0.28f);
        [SerializeField] private Color pressedColor = new(1f, 0.85f, 0.3f, 0.6f);
        [SerializeField] private bool slideIn; // barmoq surib kirganda ham bosiladi (chap/o'ng)

        private readonly HashSet<int> pointers = new();

        public Kind Type => kind;
        public bool IsHeld => pointers.Count > 0;
        public event Action<TouchButton, bool> Changed;

        private void Awake()
        {
            if (background == null) background = GetComponent<Image>();
            background.color = idleColor;
        }

        public void OnPointerDown(PointerEventData e) => Press(e.pointerId);
        public void OnPointerUp(PointerEventData e) => Release(e.pointerId);
        public void OnPointerExit(PointerEventData e) => Release(e.pointerId);

        public void OnPointerEnter(PointerEventData e)
        {
            // Sichqoncha shunchaki ustidan o'tsa bosilmaydi; faqat bosib turilgan barmoq surilganda
            if (slideIn && e.pointerPress != null) Press(e.pointerId);
        }

        public void Press(int id)
        {
            bool was = IsHeld;
            pointers.Add(id);
            if (!was) SetState(true);
        }

        public void Release(int id)
        {
            if (!pointers.Remove(id)) return;
            if (!IsHeld) SetState(false);
        }

        public void ReleaseAll()
        {
            if (pointers.Count == 0) return;
            pointers.Clear();
            SetState(false);
        }

        private void SetState(bool held)
        {
            background.color = held ? pressedColor : idleColor;
            transform.localScale = held ? Vector3.one * 0.92f : Vector3.one;
            Changed?.Invoke(this, held);
        }

        private void OnDisable() => ReleaseAll();
    }
}
