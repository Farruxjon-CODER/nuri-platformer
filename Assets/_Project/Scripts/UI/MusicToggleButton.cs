using Platformer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Platformer.UI
{
    /// <summary>Musiqani yoqish/o'chirish tugmasi (sozlama saqlanadi).</summary>
    [RequireComponent(typeof(Button))]
    public class MusicToggleButton : MonoBehaviour
    {
        private TMP_Text label;

        private void Awake()
        {
            label = GetComponentInChildren<TMP_Text>();
            GetComponent<Button>().onClick.AddListener(Toggle);
        }

        private void OnEnable() => Refresh();

        private void Toggle()
        {
            AudioManager.MusicOn = !AudioManager.MusicOn;
            Refresh();
        }

        private void Refresh()
        {
            if (label != null) label.text = AudioManager.MusicOn ? "MUSIQA: YOQIQ" : "MUSIQA: O'CHIQ";
        }
    }
}
