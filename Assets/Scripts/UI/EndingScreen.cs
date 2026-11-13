using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Scène de fin : le casino au lever du jour apparaît en fondu, on le contemple quelques secondes,
    /// fondu au noir, puis les phrases de l'épilogue apparaissent une à une sur l'écran noir, enfin « THE END »
    /// et, en dessous, le message de remerciement.
    /// Un clic à la fin ramène devant le casino (scène d'introduction) pour rejouer.
    /// Les phrases et les durées se règlent dans l'Inspector.
    /// </summary>
    public class EndingScreen : MonoBehaviour
    {
        [Header("Objets")]
        [Tooltip("Image du casino au lever du jour.")]
        [SerializeField] CanvasGroup dawn;
        [Tooltip("Texte de l'épilogue (une phrase à la fois).")]
        [SerializeField] Text epilogueText;
        [Tooltip("Texte « THE END ».")]
        [SerializeField] Text theEndText;
        [Tooltip("Message de remerciement sous THE END (vide = créé tout seul sous THE END, avec le style de l'épilogue).")]
        [SerializeField] Text thanksText;
        [Tooltip("Petite indication à la toute fin (« CLICK TO PLAY AGAIN »).")]
        [SerializeField] Text hintText;

        [Header("Épilogue")]
        [TextArea(1, 3)]
        [SerializeField] List<string> lines = new List<string>
        {
            "You made the right choice and won the game!",
            "But as soon as the coin touched the table, your vision blurred and you lost consciousness.",
            "You woke up at dawn, in front of the casino, with no memory of what happened.",
            "You decided to accept that and just went on with your life !",
            "Still, what a weird experience..."
        };

        [Header("Remerciements")]
        [TextArea(2, 5)]
        [SerializeField] string thanks = "Thank you for playing! This was my first ever game jam," +
                                         "I hope you enjoyed this game!";
        [Tooltip("Délai entre l'apparition de THE END et celle des remerciements.")]
        [SerializeField] float thanksDelay = 1.5f;
        [SerializeField] float thanksFade = 1.5f;

        [Header("Durées (secondes)")]
        [SerializeField] float dawnFadeIn = 2f;
        [SerializeField] float dawnHold = 4f;
        [SerializeField] float dawnFadeOut = 2f;
        [SerializeField] float lineFade = 1f;
        [SerializeField] float lineHold = 5f;
        [SerializeField] float pauseBetweenLines = 0.6f;
        [SerializeField] float theEndFade = 2f;
        [SerializeField] float hintDelay = 2f;

        [Header("Son")]
        [Tooltip("Ambiance pendant le lever du jour (facultatif).")]
        [SerializeField] AudioClip ambience;
        [Range(0f, 1f)] [SerializeField] float ambienceVolume = 0.5f;

        [Header("Après la fin")]
        [Tooltip("Scène chargée au clic final (vide = rester sur THE END).")]
        [SerializeField] string nextScene = "Intro";

        AudioSource ambienceSource;
        OptionsMenu options;
        bool canLeave;

        void Start()
        {
            AudioListener.volume = 1f;   // le fondu de la victoire avait coupé le son
            SetAlpha(dawn, 0f);
            SetText(epilogueText, "", 0f);
            SetText(theEndText, theEndText != null ? theEndText.text : "", 0f);
            SetText(hintText, hintText != null ? hintText.text : "", 0f);
            if (thanksText == null) thanksText = MakeThanksText();
            SetText(thanksText, "", 0f);
            if (ambience != null)
            {
                ambienceSource = gameObject.AddComponent<AudioSource>();
                ambienceSource.clip = ambience;
                ambienceSource.loop = true;
                ambienceSource.volume = 0f;
                ambienceSource.Play();
            }
            StartCoroutine(Play());
        }

        void Update()
        {
            if (!canLeave || string.IsNullOrEmpty(nextScene)) return;
            if (options == null) options = FindAnyObjectByType<OptionsMenu>();
            if (options != null && options.IsOpen) return;
            bool clicked = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                           (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame &&
                            !Keyboard.current.spaceKey.wasPressedThisFrame && !Keyboard.current.escapeKey.wasPressedThisFrame);
            if (clicked)
            {
                canLeave = false;
                SceneManager.LoadScene(nextScene);
            }
        }

        IEnumerator Play()
        {
            // 1) Le casino au lever du jour.
            yield return Fade(k => { SetAlpha(dawn, k); SetAmbience(k); }, dawnFadeIn);
            yield return new WaitForSeconds(dawnHold);
            yield return Fade(k => { SetAlpha(dawn, 1f - k); SetAmbience(1f - k); }, dawnFadeOut);
            if (ambienceSource != null) ambienceSource.Stop();

            // 2) L'épilogue, phrase par phrase, sur le noir.
            foreach (var line in lines)
            {
                string text = (line ?? "").Replace("…", "...").ToUpperInvariant();   // police sans minuscules ni « … »
                yield return Fade(k => SetText(epilogueText, text, k), lineFade);
                yield return new WaitForSeconds(lineHold);
                yield return Fade(k => SetText(epilogueText, text, 1f - k), lineFade);
                yield return new WaitForSeconds(pauseBetweenLines);
            }

            // 3) THE END.
            yield return Fade(k => SetText(theEndText, theEndText != null ? theEndText.text : "", k), theEndFade);

            // 4) Les remerciements, sous THE END.
            if (!string.IsNullOrEmpty(thanks))
            {
                yield return new WaitForSeconds(thanksDelay);
                string message = thanks.Replace("…", "...").ToUpperInvariant();
                yield return Fade(k => SetText(thanksText, message, k), thanksFade);
            }
            yield return new WaitForSeconds(hintDelay);
            if (!string.IsNullOrEmpty(nextScene))
            {
                yield return Fade(k => SetText(hintText, hintText != null ? hintText.text : "", k), 1f);
                canLeave = true;
            }
        }

        /// <summary>Texte des remerciements créé à la volée : copie du style de l'épilogue, placé sous THE END.</summary>
        Text MakeThanksText()
        {
            if (epilogueText == null || theEndText == null) return null;
            var copy = Instantiate(epilogueText, epilogueText.transform.parent);
            copy.name = "Thanks";
            var rt = copy.rectTransform;
            var endRt = theEndText.rectTransform;
            rt.anchorMin = endRt.anchorMin;
            rt.anchorMax = endRt.anchorMax;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 420f), 40f);
            rt.anchoredPosition = endRt.anchoredPosition + new Vector2(0f, -endRt.rect.height * 0.5f - 14f);
            copy.horizontalOverflow = HorizontalWrapMode.Wrap;
            copy.alignment = TextAnchor.UpperCenter;
            return copy;
        }

        static IEnumerator Fade(System.Action<float> apply, float duration)
        {
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                apply(Mathf.SmoothStep(0f, 1f, t / duration));
                yield return null;
            }
            apply(1f);
        }

        void SetAmbience(float k)
        {
            if (ambienceSource != null) ambienceSource.volume = ambienceVolume * VolumeSettings.Music * k;
        }

        static void SetAlpha(CanvasGroup group, float alpha)
        {
            if (group != null) group.alpha = alpha;
        }

        static void SetText(Text target, string text, float alpha)
        {
            if (target == null) return;
            target.text = text;
            var c = target.color;
            target.color = new Color(c.r, c.g, c.b, alpha);
        }
    }
}
