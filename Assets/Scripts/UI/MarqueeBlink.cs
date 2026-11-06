using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>Fait clignoter une enseigne en alternant ses sprites (ampoules allumées / éteintes).</summary>
    [RequireComponent(typeof(Image))]
    public class MarqueeBlink : MonoBehaviour
    {
        [SerializeField] Sprite[] frames = new Sprite[2];
        [SerializeField] float interval = 0.4f;

        Image image;

        void Awake() => image = GetComponent<Image>();

        void Update()
        {
            if (frames == null || frames.Length == 0) return;
            int i = Mathf.FloorToInt(Time.unscaledTime / Mathf.Max(0.05f, interval)) % frames.Length;
            if (frames[i] != null && image.sprite != frames[i]) image.sprite = frames[i];
        }
    }
}
