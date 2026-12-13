using Platformer.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Platformer.UI
{
    /// <summary>Tugma bosilganda "klik" ovozi.</summary>
    [RequireComponent(typeof(Button))]
    public class ButtonClickSound : MonoBehaviour
    {
        private void Awake() => GetComponent<Button>().onClick.AddListener(() => AudioManager.Play(Sfx.Click, 0.6f, 0f));
    }
}
