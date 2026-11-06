using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Bulle d'explication des améliorations : au survol d'une ligne, affiche à sa gauche le nom,
    /// la description (GameConfig), le niveau et le prix du prochain niveau. Se met à jour en direct.
    /// Une seule bulle pour tout le panneau ; elle ne bloque pas les clics.
    /// </summary>
    public class UpgradeTooltip : MonoBehaviour
    {
        public static UpgradeTooltip Current { get; private set; }

        [SerializeField] RectTransform box;
        [SerializeField] Text titleText;
        [SerializeField] Text bodyText;
        [SerializeField] Text footerText;
        [Tooltip("Écart entre la bulle et la ligne survolée.")]
        [SerializeField] float gap = 6f;

        UpgradeRow target;

        void Awake()
        {
            Current = this;
            if (box != null) box.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public void Show(UpgradeRow row)
        {
            target = row;
            if (box == null) return;
            box.gameObject.SetActive(true);
            Refresh();
            PlaceNextTo(row);
        }

        public void Hide(UpgradeRow row)
        {
            if (target != row) return;
            target = null;
            if (box != null) box.gameObject.SetActive(false);
        }

        void Update()
        {
            if (target != null) Refresh();
        }

        void Refresh()
        {
            var game = GameManager.Instance;
            var def = game != null ? game.Upgrades?.Get(target.type) : null;
            if (def == null) return;

            int level = game.Upgrades.Level(target.type);
            bool maxed = game.Upgrades.IsMaxed(target.type);

            if (titleText != null) titleText.text = def.displayName.ToUpperInvariant();
            if (bodyText != null) bodyText.text = (def.description ?? "").ToUpperInvariant();
            if (footerText != null)
                footerText.text = maxed
                    ? $"LEVEL {level}/{def.MaxLevel} - MAXED"
                    : $"LEVEL {level}/{def.MaxLevel} - COST {game.Upgrades.NextPrice(target.type)}";
        }

        /// <summary>Place la bulle à gauche de la ligne, sans sortir de l'écran.</summary>
        void PlaceNextTo(UpgradeRow row)
        {
            var rowRect = (RectTransform)row.transform;
            var corners = new Vector3[4];
            rowRect.GetWorldCorners(corners); // 0 bas-gauche, 1 haut-gauche
            Vector3 leftMiddle = (corners[0] + corners[1]) / 2f;

            box.pivot = new Vector2(1f, 0.5f);
            box.position = leftMiddle;
            box.anchoredPosition += new Vector2(-gap, 0f);

            // Garde la bulle dans son parent (l'écran) verticalement.
            if (box.parent is RectTransform parent)
            {
                Rect area = parent.rect;
                Vector2 pos = box.anchoredPosition;
                float half = box.rect.height / 2f;
                Vector2 anchorRef = Vector2.Scale(parent.rect.size, (box.anchorMin + box.anchorMax) / 2f - parent.pivot);
                float centerY = anchorRef.y + pos.y;
                if (centerY + half > area.yMax) pos.y -= centerY + half - area.yMax;
                if (centerY - half < area.yMin) pos.y += area.yMin - (centerY - half);
                box.anchoredPosition = pos;
            }
        }
    }
}
