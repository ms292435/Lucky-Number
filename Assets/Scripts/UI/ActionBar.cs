using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>Un bouton du bandeau d'actions : texte, action, et s'il est cliquable.</summary>
    public struct ActionSpec
    {
        public string label;
        public Action onClick;
        public bool interactable;
        /// <summary>Déclenche dès l'appui (et non au relâchement) : pour les jeux de timing.</summary>
        public bool triggerOnPress;

        public ActionSpec(string label, Action onClick, bool interactable = true, bool triggerOnPress = false)
        {
            this.label = label;
            this.onClick = onClick;
            this.interactable = interactable;
            this.triggerOnPress = triggerOnPress;
        }
    }

    /// <summary>Un visuel de mini-jeu qui place ses choix (Hit, Stop, 2 à 12…) dans le bandeau d'actions.</summary>
    public interface IActionProvider
    {
        MiniGameBase MiniGame { get; }
        void CollectActions(List<ActionSpec> actions);
    }

    /// <summary>
    /// Rangée de boutons de choix. GameUI lui donne à chaque image la liste des actions du moment ; les boutons sont
    /// réutilisés (pas de création à chaque image), dimensionnés selon leur texte et centrés dans « Button Row ».
    /// Dans l'éditeur (hors jeu), un aperçu des boutons (« Editor Preview ») s'affiche exactement là où ils
    /// apparaîtront en jeu, pour placer la rangée à l'œil. Cet aperçu n'est jamais sauvegardé dans la scène.
    /// </summary>
    [ExecuteAlways]
    public class ActionBar : MonoBehaviour
    {
        public enum Align { Center, Left, Right }

        [SerializeField] RectTransform buttonRow;
        [SerializeField] Font font;
        [SerializeField] int fontSize = 7;
        [SerializeField] Sprite normalSprite;
        [SerializeField] Sprite hoverSprite;
        [SerializeField] Sprite pressedSprite;
        [SerializeField] Sprite disabledSprite;
        [SerializeField] Color labelColor = new Color32(20, 10, 6, 255);
        [SerializeField] Color disabledLabelColor = new Color32(140, 126, 106, 255);
        [SerializeField] float buttonHeight = 20f;
        [SerializeField] float minButtonWidth = 24f;
        [SerializeField] float labelPadding = 8f;
        [SerializeField] float gap = 5f;
        [Tooltip("Où se rangent les boutons dans la rangée. Right : le dernier bouton touche le bord droit et les autres " +
                 "s'ajoutent vers la gauche (ex. BRIBE / NO dans la boîte de dialogue) ; Left : l'inverse ; Center : centrés.")]
        [SerializeField] Align alignment = Align.Center;
        [Tooltip("Boutons montrés en aperçu dans l'éditeur (hors jeu), pour voir où ils tomberont. Vide = pas d'aperçu.")]
        [SerializeField] string[] editorPreview = { "NEXT" };

        readonly List<Button> buttons = new List<Button>();
        readonly List<Text> labels = new List<Text>();
        readonly List<ActionSpec> current = new List<ActionSpec>();
        string layoutKey = "";

        const string PreviewName = "Aperçu (éditeur)";
        readonly List<RectTransform> previewButtons = new List<RectTransform>();
        readonly List<Text> previewLabels = new List<Text>();
        string previewKey = "";

        void Awake()
        {
            if (Application.isPlaying) ClearPreview();   // en jeu : aucun reste d'aperçu
        }

        void OnDisable() => ClearPreview();

        void Update()
        {
            if (Application.isPlaying || buttonRow == null) return;
            RefreshPreview();
        }

        /// <summary>Affiche ces actions (liste vide = bandeau vide).</summary>
        public void Show(List<ActionSpec> actions)
        {
            current.Clear();
            current.AddRange(actions);
            while (buttons.Count < current.Count) CreateButton(buttons.Count);

            string key = "";
            for (int i = 0; i < buttons.Count; i++)
            {
                bool used = i < current.Count;
                if (buttons[i].gameObject.activeSelf != used) buttons[i].gameObject.SetActive(used);
                if (!used) continue;

                var spec = current[i];
                if (labels[i].text != spec.label) labels[i].text = spec.label;
                buttons[i].interactable = spec.interactable;
                labels[i].color = spec.interactable ? labelColor : disabledLabelColor;
                key += spec.label + "|";
            }

            if (key != layoutKey)
            {
                layoutKey = key;
                var rects = new List<RectTransform>();
                for (int i = 0; i < current.Count; i++) rects.Add((RectTransform)buttons[i].transform);
                LayoutRow(rects, labels);
            }
        }

        /// <summary>Largeur selon le texte, boutons centrés dans la rangée (en jeu comme dans l'aperçu).</summary>
        void LayoutRow(List<RectTransform> rects, List<Text> texts)
        {
            float total = 0f;
            var widths = new float[rects.Count];
            for (int i = 0; i < rects.Count; i++)
            {
                widths[i] = Mathf.Max(minButtonWidth, Mathf.Ceil(texts[i].preferredWidth) + labelPadding * 2f);
                total += widths[i];
            }
            total += gap * Mathf.Max(0, rects.Count - 1);

            float x = -total / 2f;
            if (buttonRow != null && alignment == Align.Right) x = buttonRow.rect.xMax - total - buttonRow.rect.center.x;
            if (buttonRow != null && alignment == Align.Left) x = buttonRow.rect.xMin - buttonRow.rect.center.x;
            for (int i = 0; i < rects.Count; i++)
            {
                rects[i].sizeDelta = new Vector2(widths[i], buttonHeight);
                rects[i].anchoredPosition = new Vector2(Mathf.Round(x + widths[i] / 2f), 0f);
                x += widths[i] + gap;
            }
        }

        void CreateButton(int index)
        {
            var (rt, label) = MakeVisual($"Action{index + 1}", true);
            var go = rt.gameObject;
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            if (normalSprite != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState
                {
                    highlightedSprite = hoverSprite, pressedSprite = pressedSprite,
                    selectedSprite = normalSprite, disabledSprite = disabledSprite,
                };
            }
            int i = index;
            button.onClick.AddListener(() =>
            {
                if (i < current.Count && !current[i].triggerOnPress) { SoundManager.Play(Sfx.ButtonClick); current[i].onClick?.Invoke(); }
            });
            var trigger = go.AddComponent<EventTrigger>();
            var press = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            press.callback.AddListener(_ =>
            {
                if (i < current.Count && current[i].triggerOnPress && button.interactable) { SoundManager.Play(Sfx.ButtonClick); current[i].onClick?.Invoke(); }
            });
            trigger.triggers.Add(press);

            buttons.Add(button);
            labels.Add(label);
        }

        /// <summary>Fond du bouton (sprite étiré) et son texte, centrés dans la rangée.</summary>
        (RectTransform, Text) MakeVisual(string objectName, bool clickable)
        {
            var go = clickable
                ? new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button))
                : new GameObject(objectName, typeof(RectTransform), typeof(Image));
            go.layer = buttonRow.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(buttonRow, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var image = go.GetComponent<Image>();
            image.sprite = normalSprite;
            image.type = Image.Type.Sliced;
            image.raycastTarget = clickable;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.layer = go.layer;
            var lrt = (RectTransform)labelGo.transform;
            lrt.SetParent(rt, false);
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var label = labelGo.GetComponent<Text>();
            label.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.color = labelColor;
            return (rt, label);
        }

        // ---------- Aperçu dans l'éditeur ----------

        /// <summary>Mêmes sprites, police, tailles et placement qu'en jeu ; reconstruit quand un réglage change.</summary>
        void RefreshPreview()
        {
            var wanted = editorPreview ?? new string[0];
            string key = string.Join("|", wanted) + $"#{font}{fontSize}{normalSprite}{buttonHeight}{minButtonWidth}{labelPadding}{gap}{labelColor}{alignment}{buttonRow.rect.size}";
            bool intact = previewButtons.Count == wanted.Length && previewButtons.TrueForAll(b => b != null);
            if (key == previewKey && intact) return;

            ClearPreview();
            previewKey = key;
            foreach (var text in wanted)
            {
                var (rt, label) = MakeVisual(PreviewName, false);
                rt.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
                label.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
                label.text = text;
                previewButtons.Add(rt);
                previewLabels.Add(label);
            }
            LayoutRow(previewButtons, previewLabels);
        }

        void ClearPreview()
        {
            foreach (var b in previewButtons)
                if (b != null) DestroyImmediate(b.gameObject);
            previewButtons.Clear();
            previewLabels.Clear();
            previewKey = "";
            // Aperçus orphelins (après une recompilation) : retrouvés par leur nom.
            if (buttonRow == null) return;
            for (int i = buttonRow.childCount - 1; i >= 0; i--)
            {
                var child = buttonRow.GetChild(i);
                if (child.name == PreviewName) DestroyImmediate(child.gameObject);
            }
        }
    }
}
