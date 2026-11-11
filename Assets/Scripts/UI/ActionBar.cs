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
    /// Bandeau d'actions en bas de la scène : tous les boutons de choix du jeu y apparaissent.
    /// GameUI lui donne à chaque image la liste des actions du moment ; les boutons sont réutilisés
    /// (pas de création à chaque image), dimensionnés selon leur texte et centrés.
    /// </summary>
    public class ActionBar : MonoBehaviour
    {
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

        readonly List<Button> buttons = new List<Button>();
        readonly List<Text> labels = new List<Text>();
        readonly List<ActionSpec> current = new List<ActionSpec>();
        string layoutKey = "";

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
                Layout();
            }
        }

        /// <summary>Largeur selon le texte, boutons centrés dans la rangée.</summary>
        void Layout()
        {
            float total = 0f;
            var widths = new float[current.Count];
            for (int i = 0; i < current.Count; i++)
            {
                widths[i] = Mathf.Max(minButtonWidth, Mathf.Ceil(labels[i].preferredWidth) + labelPadding * 2f);
                total += widths[i];
            }
            total += gap * Mathf.Max(0, current.Count - 1);

            float x = -total / 2f;
            for (int i = 0; i < current.Count; i++)
            {
                var rt = (RectTransform)buttons[i].transform;
                rt.sizeDelta = new Vector2(widths[i], buttonHeight);
                rt.anchoredPosition = new Vector2(Mathf.Round(x + widths[i] / 2f), 0f);
                x += widths[i] + gap;
            }
        }

        void CreateButton(int index)
        {
            var go = new GameObject($"Action{index + 1}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = buttonRow.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(buttonRow, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);

            var image = go.GetComponent<Image>();
            image.sprite = normalSprite;
            image.type = Image.Type.Sliced;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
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

            buttons.Add(button);
            labels.Add(label);
        }
    }
}
