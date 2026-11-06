using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Visuel du jeu de dés : choix de la somme, puis lancer animé de deux dés sur la table.
    /// L'animation est procédurale (calculée à chaque lancer, avec du hasard partout) :
    /// arc depuis le côté du Croupier, rebonds qui s'amortissent, glissade, ombre au sol,
    /// faces qui défilent puis s'arrêtent sur le vrai résultat (déjà tiré par DiceMiniGame).
    /// En cas d'égalité, chaque lancer à égalité est rejoué avant le lancer final.
    /// </summary>
    public class DiceView : MonoBehaviour
    {
        [SerializeField] DiceMiniGame miniGame;
        [SerializeField] GameObject content;

        [Header("Choix de la somme")]
        [SerializeField] GameObject guessPanel;
        [Tooltip("Boutons des sommes 2 à 12, dans l'ordre.")]
        [SerializeField] Button[] guessButtons = new Button[11];

        [Header("Table")]
        [Tooltip("Zone où les dés atterrissent (et qui tremble aux rebonds).")]
        [SerializeField] RectTransform tableArea;
        [SerializeField] Vector2 dieSize = new Vector2(32, 32);

        [Header("Textes et boutons")]
        [SerializeField] Text hintText;
        [SerializeField] Text rollText;
        [SerializeField] Text resultText;
        [SerializeField] Button continueButton;

        [Header("Sprites (provisoires générés si vides)")]
        [Tooltip("Faces 1 à 6, dans l'ordre.")]
        [SerializeField] Sprite[] faces = new Sprite[6];
        [Tooltip("Optionnel : images du dé en train de rouler, alternées pendant le vol.")]
        [SerializeField] Sprite[] tumbleFrames = new Sprite[0];
        [Tooltip("Teinte appliquée aux images de roulement (utile si elles sont blanches et le dé d'une autre couleur).")]
        [SerializeField] Color tumbleTint = Color.white;
        [SerializeField] Sprite shadowSprite;

        [Header("Lancer")]
        [SerializeField] Vector2 throwDuration = new Vector2(0.9f, 1.3f);
        [Tooltip("Hauteur de départ (pixels) au-dessus de la table.")]
        [SerializeField] Vector2 startHeight = new Vector2(35f, 60f);
        [Tooltip("Nombre de rebonds après la première chute.")]
        [SerializeField] Vector2Int bounces = new Vector2Int(1, 3);
        [Tooltip("Hauteur de chaque rebond par rapport au précédent.")]
        [SerializeField, Range(0.1f, 0.8f)] float bounceDamping = 0.4f;
        [Tooltip("Faire pivoter le dé par quarts de tour pendant le vol.")]
        [SerializeField] bool spinQuarterTurns = true;
        [Tooltip("Écart minimal entre les deux dés à l'arrivée.")]
        [SerializeField] float minDiceGap = 40f;
        [SerializeField] float tableShake = 2f;
        [SerializeField] float pauseAfterTie = 1f;

        [Header("Événements (sons…)")]
        public UnityEvent onBounce;

        Image[] dice;
        Image[] shadows;
        Vector2 tableRestPos;
        Coroutine playing;
        bool animationDone;
        bool wasRunning;

        void Awake()
        {
            if (miniGame == null) return;
            for (int i = 0; i < guessButtons.Length; i++)
            {
                int sum = i + 2;
                if (guessButtons[i] != null) guessButtons[i].onClick.AddListener(() => miniGame.SubmitGuess(sum));
            }
            if (continueButton != null) continueButton.onClick.AddListener(miniGame.Continue);
            if (tableArea != null) tableRestPos = tableArea.anchoredPosition;
            EnsureSprites();
            CreateDice();
        }

        void OnDisable()
        {
            SetVisible(content, false);
            StopAnimation();
            wasRunning = false;
        }

        void OnEnable() => SetVisible(content, miniGame != null && miniGame.IsRunning);

        void Update()
        {
            bool show = miniGame != null && miniGame.IsRunning;
            SetVisible(content, show);
            if (!show)
            {
                wasRunning = false;
                return;
            }

            if (!wasRunning)
            {
                // Nouvelle partie : dés cachés, choix de la somme.
                StopAnimation();
                foreach (var d in dice) d.gameObject.SetActive(false);
                foreach (var s in shadows) s.gameObject.SetActive(false);
                wasRunning = true;
            }

            bool guessing = miniGame.CurrentPhase == DiceMiniGame.Phase.Guessing;
            if (!guessing && playing == null && !animationDone)
                playing = StartCoroutine(PlayRolls());

            SetVisible(guessPanel, guessing);
            if (guessing && hintText != null) hintText.text = "Guess the sum of the two dice. Closest wins.";
            if (!guessing && hintText != null) hintText.text = $"You: {miniGame.PlayerGuess}   ·   Croupier: {miniGame.CroupierGuess}";
            SetVisible(continueButton, !guessing && animationDone);
            if (resultText != null)
                resultText.text = !guessing && animationDone ? (miniGame.PlayerWon ? "You win!" : "You lose...") : "";
            if (guessing && rollText != null) rollText.text = "";
        }

        // ---------- Séquence des lancers ----------

        IEnumerator PlayRolls()
        {
            animationDone = false;

            foreach (var tie in miniGame.TiedRolls)
            {
                yield return ThrowDice(tie.x, tie.y);
                if (rollText != null) rollText.text = $"{tie.x} + {tie.y} = {tie.x + tie.y}: tie, both equally close! Rerolling...";
                yield return new WaitForSeconds(pauseAfterTie);
            }

            yield return ThrowDice(miniGame.Die1, miniGame.Die2);
            if (rollText != null) rollText.text = $"{miniGame.Die1} + {miniGame.Die2} = {miniGame.Sum}";

            animationDone = true;
            playing = null;
        }

        void StopAnimation()
        {
            StopAllCoroutines(); // séquence, lancers et tremblements
            playing = null;
            animationDone = false;
            if (tableArea != null) tableArea.anchoredPosition = tableRestPos;
        }

        /// <summary>Lance les deux dés en même temps (léger décalage) et attend qu'ils soient posés.</summary>
        IEnumerator ThrowDice(int face1, int face2)
        {
            if (rollText != null) rollText.text = "";
            Rect area = tableArea.rect;

            // Points d'arrivée : moitié basse de la table, assez éloignés l'un de l'autre.
            Vector2 end1 = RandomLanding(area);
            Vector2 end2 = RandomLanding(area);
            for (int tries = 0; tries < 20 && Vector2.Distance(end1, end2) < minDiceGap; tries++)
                end2 = RandomLanding(area);

            var throw1 = StartCoroutine(ThrowOne(0, face1, end1, 0f));
            var throw2 = StartCoroutine(ThrowOne(1, face2, end2, Random.Range(0.05f, 0.15f)));
            yield return throw1;
            yield return throw2;
        }

        Vector2 RandomLanding(Rect area)
        {
            float margin = dieSize.x;
            return new Vector2(
                Random.Range(area.xMin + margin, area.xMax - margin),
                Random.Range(area.yMin + margin * 0.75f, area.center.y));
        }

        IEnumerator ThrowOne(int index, int finalFace, Vector2 end, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            var die = dice[index];
            var shadow = shadows[index];
            Rect area = tableArea.rect;

            // Départ : bord haut de la table, côté Croupier, position et hauteur au hasard.
            Vector2 start = new Vector2(Random.Range(area.xMin + 40f, area.xMax - 40f), area.yMax - 6f);
            float duration = Random.Range(throwDuration.x, throwDuration.y);
            float height0 = Random.Range(startHeight.x, startHeight.y);
            int bounceCount = Random.Range(bounces.x, bounces.y + 1);

            // Découpage du temps : chute, rebonds de plus en plus courts, puis glissade.
            var segments = new List<float> { 1f };
            float w = 1f;
            for (int b = 0; b < bounceCount; b++) { w *= 0.6f; segments.Add(w); }
            float slide = 0.25f;
            float total = slide;
            foreach (var s in segments) total += s;
            float airTime = (total - slide) / total; // part du temps passée en l'air

            die.gameObject.SetActive(true);
            shadow.gameObject.SetActive(true);
            die.rectTransform.localEulerAngles = Vector3.zero;

            float t = 0f, nextFaceChange = 0f;
            int lastSegment = -1;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float clamped = Mathf.Clamp01(t);

                // Position au sol : rapide au début, ralentit à la fin (frottement).
                float groundT = 1f - (1f - clamped) * (1f - clamped);
                Vector2 ground = Vector2.Lerp(start, end, groundT);

                // Hauteur : chute puis rebonds amortis.
                float height = 0f;
                int segment = -1;
                if (clamped < airTime)
                {
                    float u = clamped / airTime * (total - slide);
                    float amp = height0;
                    for (int s = 0; s < segments.Count; s++)
                    {
                        if (u <= segments[s])
                        {
                            float local = u / segments[s];
                            height = s == 0 ? amp * Mathf.Cos(local * Mathf.PI / 2f) : amp * Mathf.Sin(local * Mathf.PI);
                            segment = s;
                            break;
                        }
                        u -= segments[s];
                        amp *= bounceDamping;
                    }
                }

                // Chaque fois qu'un segment se termine, le dé touche la table.
                if (lastSegment >= 0 && segment != lastSegment) Bounce();
                lastSegment = segment;

                // Faces : défilent vite en l'air, ralentissent, puis la vraie face à l'arrêt.
                bool airborne = clamped < airTime;
                if (airborne && t >= nextFaceChange)
                {
                    bool tumble = tumbleFrames != null && tumbleFrames.Length > 0 && Random.value < 0.5f;
                    die.sprite = tumble ? tumbleFrames[Random.Range(0, tumbleFrames.Length)] : faces[Random.Range(0, 6)];
                    die.color = tumble ? tumbleTint : Color.white;
                    if (spinQuarterTurns) die.rectTransform.localEulerAngles = new Vector3(0, 0, 90f * Random.Range(0, 4));
                    nextFaceChange = t + Mathf.Lerp(0.03f, 0.12f, clamped / airTime);
                }
                else if (!airborne)
                {
                    die.sprite = faces[Mathf.Clamp(finalFace, 1, 6) - 1];
                    die.color = Color.white;
                    die.rectTransform.localEulerAngles = Vector3.zero;
                }

                // Positions arrondies au pixel pour garder le pixel art net.
                die.rectTransform.anchoredPosition = Snap(ground + new Vector2(0f, height));
                shadow.rectTransform.anchoredPosition = Snap(ground - new Vector2(0f, dieSize.y * 0.4f));
                float shrink = Mathf.Clamp01(1f - height / (height0 * 1.6f));
                shadow.rectTransform.localScale = new Vector3(shrink, shrink, 1f);
                shadow.color = new Color(0f, 0f, 0f, 0.35f * shrink);

                yield return null;
            }

            die.sprite = faces[Mathf.Clamp(finalFace, 1, 6) - 1];
            die.color = Color.white;
            die.rectTransform.localEulerAngles = Vector3.zero;
        }

        void Bounce()
        {
            onBounce?.Invoke();
            if (tableArea != null && tableShake > 0f) StartCoroutine(Shake());
        }

        IEnumerator Shake()
        {
            for (int i = 0; i < 3; i++)
            {
                tableArea.anchoredPosition = tableRestPos + Snap(Random.insideUnitCircle * tableShake);
                yield return null;
            }
            tableArea.anchoredPosition = tableRestPos;
        }

        static Vector2 Snap(Vector2 v) => new Vector2(Mathf.Round(v.x), Mathf.Round(v.y));

        // ---------- Création des objets ----------

        void CreateDice()
        {
            dice = new Image[2];
            shadows = new Image[2];
            if (tableArea == null) return;
            for (int i = 0; i < 2; i++)
            {
                shadows[i] = CreateImage($"Shadow{i + 1}", shadowSprite, new Vector2(dieSize.x, dieSize.y * 0.4f));
                shadows[i].color = new Color(0f, 0f, 0f, 0.35f);
            }
            for (int i = 0; i < 2; i++)
                dice[i] = CreateImage($"Die{i + 1}", faces[0], dieSize);
        }

        Image CreateImage(string name, Sprite sprite, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = tableArea.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(tableArea, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            go.SetActive(false);
            return img;
        }

        /// <summary>Faces et ombre provisoires (en attendant tes sprites) : dé blanc à points noirs, ovale noir.</summary>
        void EnsureSprites()
        {
            if (faces == null || faces.Length < 6) System.Array.Resize(ref faces, 6);
            for (int f = 0; f < 6; f++)
                if (faces[f] == null) faces[f] = PlaceholderFace(f + 1);
            if (shadowSprite == null) shadowSprite = PlaceholderShadow();
        }

        static Sprite PlaceholderFace(int value)
        {
            const int n = 16;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var white = new Color(0.95f, 0.95f, 0.95f, 1f);
            var outline = new Color(0.2f, 0.2f, 0.2f, 1f);
            var pip = new Color(0.1f, 0.1f, 0.1f, 1f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                    bool edge = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                    tex.SetPixel(x, y, corner ? Color.clear : edge ? outline : white);
                }

            // Positions classiques des points (grille 3×3 : 4, 7, 10).
            int[] p = { 4, 7, 10 };
            var spots = new List<Vector2Int>();
            if (value % 2 == 1) spots.Add(new Vector2Int(p[1], p[1]));
            if (value >= 2) { spots.Add(new Vector2Int(p[0], p[2])); spots.Add(new Vector2Int(p[2], p[0])); }
            if (value >= 4) { spots.Add(new Vector2Int(p[0], p[0])); spots.Add(new Vector2Int(p[2], p[2])); }
            if (value == 6) { spots.Add(new Vector2Int(p[0], p[1])); spots.Add(new Vector2Int(p[2], p[1])); }
            foreach (var s in spots)
                for (int dy = 0; dy < 2; dy++)
                    for (int dx = 0; dx < 2; dx++)
                        tex.SetPixel(s.x + dx, s.y + dy, pip);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        static Sprite PlaceholderShadow()
        {
            const int w = 16, h = 6;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                    tex.SetPixel(x, y, dx * dx + dy * dy <= 1f ? Color.white : Color.clear);
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        static void SetVisible(Component c, bool visible)
        {
            if (c != null) SetVisible(c.gameObject, visible);
        }

        static void SetVisible(GameObject go, bool visible)
        {
            if (go != null && go.activeSelf != visible) go.SetActive(visible);
        }
    }
}
