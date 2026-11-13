using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Ticket de loto à gratter, posé sur la table pendant l'écran des tickets.
    /// On achète un ticket, on attrape la pièce et on la frotte sur les ronds gris : la couche grise s'efface
    /// pixel par pixel et révèle un 7 rouge ou une croix rouge. Trois 7 = gagné.
    /// Le résultat est tiré à l'achat (GameManager.TryBuyScratch) et appliqué quand les trois ronds sont grattés.
    /// Les ronds (rectangles en pixels du ticket, origine en bas à gauche) sont détectés par le menu d'installation.
    /// </summary>
    public class ScratchTicketView : MonoBehaviour
    {
        enum Phase { Idle, Scratching, Revealed }

        [SerializeField] GameObject content;
        [SerializeField] RectTransform ticket;
        [SerializeField] Image ticketImage;
        [SerializeField] RectTransform coin;
        [SerializeField] Text infoText;
        [SerializeField] Text hintText;

        [Header("Ticket")]
        [Tooltip("Agrandissement du ticket (pixel art) sur la table.")]
        [SerializeField] float scale = 3f;
        [Tooltip("Ronds à gratter, en pixels du ticket (origine en bas à gauche). Rempli par le menu.")]
        [SerializeField] List<Rect> scratchAreas = new List<Rect>();
        [SerializeField] Sprite sevenSprite;
        [SerializeField] Sprite crossSprite;
        [SerializeField] Color coverColor = new Color32(180, 180, 180, 255);
        [SerializeField] Color coverShade = new Color32(150, 150, 150, 255);
        [SerializeField] Color revealedColor = new Color32(255, 248, 222, 255);

        [Header("Grattage")]
        [Tooltip("Rayon de la pièce qui gratte, en pixels du ticket.")]
        [SerializeField] float brushRadius = 2.5f;
        [Tooltip("Part d'un rond à gratter avant qu'il se dévoile entièrement.")]
        [SerializeField, Range(0.2f, 1f)] float revealThreshold = 0.6f;
        [Tooltip("Pause avant d'appliquer le résultat, le temps de voir les trois symboles.")]
        [SerializeField] float resultDelay = 0.8f;

        class Area
        {
            public RectTransform root;
            public RawImage cover;
            public Texture2D texture, revealedTexture;
            public bool[] mask;        // pixels qui font partie du rond
            public int total, erased;
            public bool revealed;
        }

        readonly List<Area> areas = new List<Area>();
        GameManager game;
        Phase phase;
        Vector2 coinRest;
        Vector2? lastScratch;
        float resultTimer, scratchSoundTimer;

        void Start()
        {
            game = GameManager.Instance;
            if (coin != null) coinRest = coin.anchoredPosition;
            if (content != null) content.SetActive(false);
        }

        void Update()
        {
            bool show = game != null && game.CurrentScreen == GameScreen.Scratch;
            if (content != null && content.activeSelf != show) content.SetActive(show);
            if (!show)
            {
                if (phase != Phase.Idle) ResetTicket();
                SoundManager.SetLoop(Sfx.Scratch, false);
                return;
            }

            // Son de grattage tant qu'on gratte, coupé dès qu'on s'arrête.
            if (scratchSoundTimer > 0f)
            {
                scratchSoundTimer -= Time.unscaledDeltaTime;
                if (scratchSoundTimer <= 0f) SoundManager.SetLoop(Sfx.Scratch, false);
            }

            // Les trois ronds sont grattés : on laisse voir les symboles, puis le résultat s'applique.
            if (phase == Phase.Scratching && areas.Count > 0 && areas.TrueForAll(a => a.revealed))
            {
                resultTimer += Time.unscaledDeltaTime;
                if (resultTimer >= resultDelay)
                {
                    phase = Phase.Revealed;
                    game.RevealScratch();
                }
            }

            UpdateTexts();
        }

        void UpdateTexts()
        {
            int price = game.TicketPrice;
            if (infoText != null)
                infoText.text = $"TICKETS: {game.Lottery.Tickets}  -  COST: {price}  -  3 RED 7S TO WIN";
            if (hintText != null)
                hintText.text = phase switch
                {
                    Phase.Scratching => "GRAB THE COIN AND SCRATCH THE GREY CIRCLES!",
                    Phase.Revealed => "",
                    _ => game.Lottery.Tickets > 0 ? "" : "NO TICKETS LEFT. PASS PRIME NUMBERS TO EARN MORE.",
                };
        }

        // ---------- Boutons sur la table ----------

        /// <summary>Acheter / gratter un ticket, tout dévoiler, fermer.</summary>
        public void CollectActions(List<ActionSpec> actions)
        {
            if (game == null) return;
            int price = game.TicketPrice;
            bool canBuy = game.Lottery.Tickets > 0 && game.CanAfford(price) && !game.ScratchPending;
            switch (phase)
            {
                case Phase.Scratching:
                    actions.Add(new ActionSpec("REVEAL ALL", RevealAll));
                    break;
                case Phase.Revealed:
                    actions.Add(new ActionSpec($"NEXT TICKET ({price})", BuyTicket, canBuy));
                    break;
                default:
                    actions.Add(new ActionSpec($"SCRATCH A TICKET ({price})", BuyTicket, canBuy));
                    break;
            }
            actions.Add(new ActionSpec("CLOSE", game.CloseScreen));
        }

        void BuyTicket()
        {
            if (!game.TryBuyScratch(out bool winning)) return;
            ResetTicket();
            BuildAreas(PickSymbols(winning));
            phase = Phase.Scratching;
            resultTimer = 0f;
        }

        void RevealAll()
        {
            foreach (var a in areas) Reveal(a);
        }

        /// <summary>Trois 7 si gagnant ; sinon au hasard, avec au moins une croix (parfois deux 7 pour le suspense).</summary>
        bool[] PickSymbols(bool winning)
        {
            var sevens = new bool[scratchAreas.Count];
            if (winning) { for (int i = 0; i < sevens.Length; i++) sevens[i] = true; return sevens; }
            for (int i = 0; i < sevens.Length; i++) sevens[i] = Random.value < 0.5f;
            bool allSevens = true;
            foreach (var s in sevens) allSevens &= s;
            if (allSevens && sevens.Length > 0) sevens[Random.Range(0, sevens.Length)] = false;
            return sevens;
        }

        // ---------- Ronds à gratter ----------

        void BuildAreas(bool[] sevens)
        {
            if (ticket == null || ticketImage == null || ticketImage.sprite == null) return;
            Vector2 spriteSize = ticketImage.sprite.rect.size;

            for (int i = 0; i < scratchAreas.Count; i++)
            {
                Rect r = scratchAreas[i];
                int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);

                var root = NewRect($"Scratch{i + 1}", ticket);
                root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
                root.pivot = new Vector2(0f, 0f);
                root.anchoredPosition = (r.position - spriteSize / 2f) * scale;
                root.sizeDelta = new Vector2(w, h) * scale;

                // Masque circulaire du rond (ellipse inscrite dans le rectangle).
                var mask = new bool[w * h];
                int total = 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = (x + 0.5f - w / 2f) / (w / 2f), dy = (y + 0.5f - h / 2f) / (h / 2f);
                        bool inside = dx * dx + dy * dy <= 1.05f;
                        mask[y * w + x] = inside;
                        if (inside) total++;
                    }

                // Fond dévoilé, symbole, puis couche grise à gratter par-dessus.
                var bg = NewRaw("Revealed", root, MakeTexture(w, h, mask, (x, y) => revealedColor));
                // Le fond rond sert de masque : le symbole (carré) est découpé en rond, ses coins ne dépassent plus du rond gris.
                bg.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                var symbol = NewRect("Symbol", bg.rectTransform);
                Stretch(symbol);
                var symbolImage = symbol.gameObject.AddComponent<Image>();
                symbolImage.sprite = sevens[i] ? sevenSprite : crossSprite;
                symbolImage.preserveAspect = true;
                symbolImage.raycastTarget = false;

                var coverTex = MakeTexture(w, h, mask, (x, y) => (x + y) % 3 == 0 ? coverShade : coverColor);
                var cover = NewRaw("Cover", root, coverTex);

                areas.Add(new Area { root = root, cover = cover, texture = coverTex, revealedTexture = (Texture2D)bg.texture, mask = mask, total = total });
            }
        }

        /// <summary>Appelé par la pièce pendant qu'on la fait glisser : gratte sous son centre.</summary>
        public void ScratchAt(Vector2 screenPoint, Camera eventCamera)
        {
            if (phase != Phase.Scratching || ticket == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(ticket, screenPoint, eventCamera, out var local)) return;

            // Trace continue entre deux positions, pour ne pas laisser de trous si la souris va vite.
            Vector2 from = lastScratch ?? local;
            float dist = Vector2.Distance(from, local);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist / (brushRadius * scale * 0.5f)));
            bool any = false;
            for (int s = 1; s <= steps; s++) any |= EraseAt(Vector2.Lerp(from, local, (float)s / steps));
            lastScratch = local;

            if (any)
            {
                SoundManager.SetLoop(Sfx.Scratch, true);
                scratchSoundTimer = 0.15f;
            }
        }

        public void EndScratch() => lastScratch = null;

        bool EraseAt(Vector2 ticketLocal)
        {
            bool changed = false;
            foreach (var a in areas)
            {
                if (a.revealed) continue;
                // Position dans la texture du rond (en pixels du ticket).
                Vector2 p = (ticketLocal - a.root.anchoredPosition) / scale;
                int w = a.texture.width, h = a.texture.height;
                int r = Mathf.CeilToInt(brushRadius);
                bool areaChanged = false;
                for (int y = Mathf.FloorToInt(p.y) - r; y <= Mathf.FloorToInt(p.y) + r; y++)
                    for (int x = Mathf.FloorToInt(p.x) - r; x <= Mathf.FloorToInt(p.x) + r; x++)
                    {
                        if (x < 0 || y < 0 || x >= w || y >= h || !a.mask[y * w + x]) continue;
                        if ((new Vector2(x + 0.5f, y + 0.5f) - p).sqrMagnitude > brushRadius * brushRadius) continue;
                        if (a.texture.GetPixel(x, y).a == 0f) continue;
                        a.texture.SetPixel(x, y, Color.clear);
                        a.erased++;
                        areaChanged = true;
                    }
                if (!areaChanged) continue;
                changed = true;
                if ((float)a.erased / a.total >= revealThreshold) Reveal(a);
                else a.texture.Apply();
            }
            return changed;
        }

        void Reveal(Area a)
        {
            if (a.revealed) return;
            a.revealed = true;
            a.cover.gameObject.SetActive(false);
        }

        void ResetTicket()
        {
            foreach (var a in areas)
            {
                if (a.root != null) Destroy(a.root.gameObject);
                if (a.texture != null) Destroy(a.texture);
                if (a.revealedTexture != null) Destroy(a.revealedTexture);
            }
            areas.Clear();
            phase = Phase.Idle;
            lastScratch = null;
            resultTimer = 0f;
            if (coin != null) coin.anchoredPosition = coinRest;
        }

        // ---------- Pièce ----------

        public void ReturnCoin()
        {
            if (coin != null) coin.anchoredPosition = coinRest;
            EndScratch();
        }

        public bool CanScratch => phase == Phase.Scratching;

        // ---------- Utilitaires ----------

        static Texture2D MakeTexture(int w, int h, bool[] mask, System.Func<int, int, Color> color)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, mask[y * w + x] ? color(x, y) : Color.clear);
            tex.Apply();
            return tex;
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static RawImage NewRaw(string name, Transform parent, Texture2D tex)
        {
            var rt = NewRect(name, parent);
            Stretch(rt);
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;
            return raw;
        }
    }
}
