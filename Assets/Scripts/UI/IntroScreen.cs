using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Scène d'introduction : la façade du casino. Cliquer sur le chevalet ouvre une courte présentation,
    /// puis (seulement après avoir lu le panneau) cliquer sur la porte fait entrer dans le casino (fondu au noir, puis la scène du jeu),
    /// où le Croupier explique les règles (CroupierTutorial).
    /// En WebGL, le premier clic du joueur ici débloque aussi le son du navigateur (Unity le fait tout seul).
    /// </summary>
    public class IntroScreen : MonoBehaviour
    {
        [SerializeField] Button signButton;
        [SerializeField] Button doorButton;
        [Tooltip("Fenêtre de présentation (s'ouvre avec le chevalet, se ferme d'un clic).")]
        [SerializeField] GameObject introPanel;
        [SerializeField] Button closePanelButton;
        [Tooltip("Indication en bas de l'écran.")]
        [SerializeField] Text hintText;
        [Tooltip("Écran noir pour les fondus (CanvasGroup).")]
        [SerializeField] CanvasGroup fader;
        [SerializeField] float fadeDuration = 0.6f;
        [Tooltip("Nom de la scène du jeu (elle doit être dans File > Build Profiles > Scene List).")]
        [SerializeField] string gameScene = "SampleScene";

        [Header("Son")]
        [Tooltip("Ambiance devant le casino, en boucle ; elle s'éteint pendant le fondu en entrant.")]
        [SerializeField] AudioClip ambience;
        [Range(0f, 1f)] [SerializeField] float ambienceVolume = 0.6f;
        [Tooltip("Porte qui s'ouvre quand on entre ; le son continue dans le casino pendant le chargement.")]
        [SerializeField] AudioClip doorSound;
        [Range(0f, 1f)] [SerializeField] float doorVolume = 0.8f;
        [Tooltip("Clic du bouton PLAY de l'écran de démarrage (le panneau et la porte n'en font pas).")]
        [SerializeField] AudioClip clickSound;
        [Range(0f, 1f)] [SerializeField] float clickVolume = 0.6f;

        [Header("Écran de démarrage")]
        [Tooltip("Écran noir avec le titre et le bouton PLAY, affiché avant la façade. Le clic sur PLAY débloque le son " +
                 "du navigateur (WebGL) : l'ambiance démarre en même temps que la façade. Vide = pas d'écran de démarrage.")]
        [SerializeField] GameObject startScreen;
        [SerializeField] Button startButton;

        [SerializeField] string hintBeforeSign = "CLICK THE SIGN";
        [SerializeField] string hintAfterSign = "CLICK THE DOOR TO ENTER";

        bool leaving;
        AudioSource ambienceSource;
        /// <summary>L'écran de démarrage ne s'affiche qu'une fois par session (pas en revenant de la scène de fin).</summary>
        static bool started;

        void Start()
        {
            if (introPanel != null) introPanel.SetActive(false);
            if (signButton != null) signButton.onClick.AddListener(OpenPanel);
            if (closePanelButton != null) closePanelButton.onClick.AddListener(ClosePanel);
            if (doorButton != null)
            {
                doorButton.onClick.AddListener(Enter);
                // Porte fermée tant que le panneau n'a pas été lu (même aspect qu'au repos, mais pas cliquable).
                var colors = doorButton.colors;
                colors.disabledColor = colors.normalColor;
                doorButton.colors = colors;
                doorButton.interactable = false;
            }
            SetHint(hintBeforeSign);

            if (startScreen != null && !started)
            {
                // Façade cachée derrière le noir tant que le joueur n'a pas cliqué sur PLAY.
                if (fader != null) { fader.alpha = 1f; fader.blocksRaycasts = true; }
                startScreen.SetActive(true);
                startScreen.transform.SetAsLastSibling();
                if (startButton != null) startButton.onClick.AddListener(Begin);
            }
            else
            {
                if (startScreen != null) startScreen.SetActive(false);
                Begin();
            }
        }

        /// <summary>Le jeu commence vraiment : ambiance de la rue et fondu sur la façade.</summary>
        void Begin()
        {
            if (startScreen != null && startScreen.activeSelf) Click();
            started = true;
            if (startScreen != null) startScreen.SetActive(false);
            if (ambience != null && ambienceSource == null)
            {
                ambienceSource = gameObject.AddComponent<AudioSource>();
                ambienceSource.clip = ambience;
                ambienceSource.loop = true;
                ambienceSource.volume = 0f;
                ambienceSource.Play();
            }
            StartCoroutine(Fade(1f, 0f));
        }

        AudioSource clickSource;

        void Click()
        {
            if (clickSound == null) return;
            if (clickSource == null) clickSource = gameObject.AddComponent<AudioSource>();
            clickSource.PlayOneShot(clickSound, clickVolume * VolumeSettings.Effects);
        }

        void OpenPanel()
        {
            if (leaving || introPanel == null) return;
            introPanel.SetActive(true);
            SetHint("");
        }

        void ClosePanel()
        {
            if (introPanel != null) introPanel.SetActive(false);
            if (doorButton != null) doorButton.interactable = true;   // présentation lue : on peut entrer
            SetHint(hintAfterSign);
        }

        void Enter()
        {
            if (leaving) return;
            leaving = true;
            CroupierTutorial.RequestedByIntro = true;
            PlayDoor();
            StartCoroutine(EnterRoutine());
        }

        /// <summary>Le son de la porte survit au changement de scène, puis disparaît une fois fini.</summary>
        void PlayDoor()
        {
            if (doorSound == null) return;
            var go = new GameObject("Porte (son)");
            DontDestroyOnLoad(go);
            var source = go.AddComponent<AudioSource>();
            source.PlayOneShot(doorSound, doorVolume * VolumeSettings.Effects);
            Destroy(go, doorSound.length + 0.1f);
        }

        IEnumerator EnterRoutine()
        {
            yield return Fade(0f, 1f);
            SceneManager.LoadScene(gameScene);
        }

        IEnumerator Fade(float from, float to)
        {
            if (fader == null) yield break;
            fader.blocksRaycasts = true;
            for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                fader.alpha = Mathf.Lerp(from, to, t / fadeDuration);
                if (ambienceSource != null) ambienceSource.volume = ambienceVolume * VolumeSettings.Music * (1f - fader.alpha);
                yield return null;
            }
            fader.alpha = to;
            if (ambienceSource != null) ambienceSource.volume = ambienceVolume * VolumeSettings.Music * (1f - to);
            fader.blocksRaycasts = to > 0f;
        }

        void SetHint(string text)
        {
            if (hintText != null) hintText.text = text;
        }
    }
}
