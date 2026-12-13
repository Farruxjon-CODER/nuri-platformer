using Platformer.Core;
using UnityEngine;

namespace Platformer.UI
{
    /// <summary>Obyektni faqat telefonda yoki faqat kompyuterda ko'rsatadi (masalan, boshqaruv bo'yicha yozuvlar).</summary>
    public class PlatformVisibility : MonoBehaviour
    {
        [SerializeField] private bool showOnMobile;

        private void Awake() => gameObject.SetActive(showOnMobile == Platform.IsMobile);
    }
}
