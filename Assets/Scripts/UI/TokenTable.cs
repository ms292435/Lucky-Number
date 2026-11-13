using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Jetons sur la grande table : un jeton par point du compteur (ou par « Points par jeton »).
    /// Les jetons tombent dans la zone (ce RectTransform), s'empilent et se poussent grâce à la physique 2D de Unity ;
    /// la souris peut les bousculer. Quand le compteur baisse (mini-jeu perdu, pot-de-vin, achat…), les jetons du haut
    /// du tas s'envolent vers le Croupier, une fois revenu sur la scène normale.
    ///
    /// Fonctionnement : chaque jeton a un corps physique invisible (Rigidbody2D + cercle) dans un petit monde à l'écart
    /// (loin de tout le reste), et une Image dans l'interface qui recopie sa position à chaque image.
    /// Zone : bas du rectangle = le tapis où les jetons se posent, côtés gauche et droit = murs invisibles.
    /// Redimensionne ou déplace l'objet pour changer la zone ; les murs suivent.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class TokenTable : MonoBehaviour
    {
        [Header("Apparence")]
        [SerializeField] Sprite tokenSprite;
        [Tooltip("Taille d'un jeton à l'écran, en pixels de l'interface.")]
        [SerializeField] float tokenSize = 8f;
        [Tooltip("Points représentés par un jeton. 1 = un jeton par point ; monte-le si la table déborde.")]
        [Min(1)] [SerializeField] int pointsPerToken = 1;

        [Header("Physique")]
        [Tooltip("Pixels d'interface par unité de physique (la physique de Unity préfère des objets de taille ~1).")]
        [SerializeField] float pixelsPerUnit = 8f;
        [Tooltip("Force de la gravité sur les jetons (plus haut = chutes plus rapides).")]
        [SerializeField] float gravityScale = 4f;
        [Range(0f, 1f)] [SerializeField] float friction = 0.5f;
        [Range(0f, 1f)] [SerializeField] float bounciness = 0.1f;
        [Tooltip("Hauteur (en pixels, depuis le bas de la zone) d'où tombent les nouveaux jetons.")]
        [SerializeField] float dropHeight = 90f;
        [Tooltip("Jetons créés au maximum par image : un gros gain fait pleuvoir les jetons au lieu de tout faire apparaître d'un coup.")]
        [Min(1)] [SerializeField] int maxSpawnsPerFrame = 3;
        [Tooltip("Vitesse maximale d'un jeton, en pixels par seconde : évite qu'un jeton éjecté trop fort traverse les murs.")]
        [SerializeField] float maxTokenSpeed = 400f;
        [Tooltip("Les jetons ne peuvent pas monter plus haut que le haut de la zone (ils retombent).")]
        [SerializeField] bool ceilingAtZoneTop = true;

        [Header("Son")]
        [Tooltip("Temps minimal entre deux sons de pièce : quand il pleut des jetons, on n'entend pas une cacophonie.")]
        [SerializeField] float coinSoundSpacing = 0.08f;

        [Header("Souris")]
        [Tooltip("La souris bouscule les jetons quand elle passe sur la zone.")]
        [SerializeField] bool pointerPushes = true;
        [SerializeField] float pointerRadius = 8f;
        [Tooltip("Vitesse maximale de la « main » invisible qui suit la souris, en pixels par seconde (plus bas = poussées plus douces).")]
        [SerializeField] float maxPointerSpeed = 600f;

        [Header("Départ vers le Croupier")]
        [Tooltip("Où partent les jetons perdus (le Croupier).")]
        [SerializeField] RectTransform croupierTarget;
        [Tooltip("Décalage du point d'arrivée par rapport au centre de la tête du Croupier (ou du Croupier), en pixels.")]
        [SerializeField] Vector2 targetOffset = Vector2.zero;
        [SerializeField] float flyDuration = 0.6f;
        [Tooltip("Délai entre deux jetons qui partent.")]
        [SerializeField] float flyStagger = 0.02f;
        [Tooltip("Durée maximale de l'envol de tous les jetons (les délais se resserrent au-delà).")]
        [SerializeField] float maxStaggerTotal = 1.2f;
        [Tooltip("Hauteur de la courbe du vol, en pixels.")]
        [SerializeField] float arcHeight = 40f;
        [Tooltip("Gros plan de la table : les jetons attendent le retour sur la scène normale pour partir.")]
        [SerializeField] TableStage stage;

        class Token
        {
            public Rigidbody2D body;
            public RectTransform rt;
        }

        class Flying
        {
            public RectTransform rt;
            public Vector2 from;
            public float start;
        }

        // Le petit monde physique des jetons, loin de l'origine : rien d'autre ne peut les toucher.
        static int worldCount;
        Vector2 origin;

        RectTransform zone;
        Canvas canvas;
        GameManager game;
        Transform physicsRoot;
        PhysicsMaterial2D material;
        BoxCollider2D floor, leftWall, rightWall;
        Rigidbody2D pusher;
        Vector2 builtSize;
        bool pusherParked = true;

        readonly List<Token> tokens = new List<Token>();
        readonly List<Flying> flying = new List<Flying>();
        int targetCount;
        float lastCoinSound = -10f;

        /// <summary>Appelé par un jeton à son premier contact (table ou autre jeton).</summary>
        internal void OnTokenLanded()
        {
            if (Time.unscaledTime - lastCoinSound < coinSoundSpacing) return;
            lastCoinSound = Time.unscaledTime;
            SoundManager.Play(Sfx.CoinDrop);
        }

        float Radius => tokenSize * 0.5f / pixelsPerUnit;

        void Awake()
        {
            zone = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
            origin = new Vector2(10000f + 1000f * worldCount++, 10000f);

            physicsRoot = new GameObject($"{name} (physique des jetons)").transform;
            physicsRoot.position = origin;
            material = new PhysicsMaterial2D("Jeton") { friction = friction, bounciness = bounciness };
            floor = MakeWall("Sol");
            leftWall = MakeWall("Mur gauche");
            rightWall = MakeWall("Mur droit");
            BuildWalls();

            var pusherGo = new GameObject("Souris");
            pusherGo.transform.SetParent(physicsRoot, false);
            pusher = pusherGo.AddComponent<Rigidbody2D>();
            pusher.bodyType = RigidbodyType2D.Kinematic;
            pusher.position = Park;
            pusherGo.AddComponent<CircleCollider2D>().radius = pointerRadius / pixelsPerUnit;
        }

        void Start()
        {
            game = GameManager.Instance;
            if (game == null) return;
            game.CounterChanged += OnCounterChanged;
            game.NewGameStarted += ClearAll;
            targetCount = game.Counter / pointsPerToken;
        }

        void OnDestroy()
        {
            if (game != null)
            {
                game.CounterChanged -= OnCounterChanged;
                game.NewGameStarted -= ClearAll;
            }
            if (physicsRoot != null) Destroy(physicsRoot.gameObject);
        }

        void OnCounterChanged(int oldValue, int newValue) => targetCount = newValue / pointsPerToken;

        /// <summary>Nouvelle partie : la table est vidée d'un coup, sans envol.</summary>
        void ClearAll()
        {
            foreach (var t in tokens)
            {
                if (t.body != null) Destroy(t.body.gameObject);
                if (t.rt != null) Destroy(t.rt.gameObject);
            }
            tokens.Clear();
            foreach (var f in flying)
                if (f.rt != null) Destroy(f.rt.gameObject);
            flying.Clear();
            targetCount = game != null ? game.Counter / pointsPerToken : 0;
        }

        // ---------- Boucle ----------

        void Update()
        {
            if (zone.rect.size != builtSize) BuildWalls();

            // Nouveaux jetons : ils tombent quelques-uns par image.
            int spawns = Mathf.Min(targetCount - tokens.Count, maxSpawnsPerFrame);
            for (int i = 0; i < spawns; i++) Spawn();

            // Jetons perdus : ils partent vers le Croupier quand la scène normale est visible.
            if (tokens.Count > targetCount && SceneVisible) SendToCroupier(tokens.Count - targetCount);

            UpdateFlying();
        }

        void FixedUpdate()
        {
            KeepTokensInside();

            if (pusher == null) return;
            Vector2 local = default;
            bool active = pointerPushes && SceneVisible && TryPointerLocal(out local);
            if (active && pusherParked) pusher.position = ToWorld(local);   // arrivée de la souris : téléportation, pas d'élan
            else if (active)                                                 // déplacement limité en vitesse : pousse sans catapulter
                pusher.MovePosition(Vector2.MoveTowards(pusher.position, ToWorld(local), maxPointerSpeed / pixelsPerUnit * Time.fixedDeltaTime));
            else if (!pusherParked) pusher.position = Park;
            pusherParked = !active;
        }

        void LateUpdate()
        {
            // L'image suit le corps physique (position interpolée), au pixel près pour garder le pixel art net.
            foreach (var t in tokens)
            {
                Vector2 p = ToLocal(t.body.transform.position);
                t.rt.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
            }
        }

        /// <summary>
        /// Vitesse plafonnée : avec les murs épais, un jeton ne peut plus les traverser.
        /// Filet de sécurité en plus : un jeton sorti de la boîte (coincé par la souris contre un mur) est remis dedans.
        /// Les jetons immobiles (endormis par la physique) sont ignorés, et on ne touche à un jeton que s'il le faut :
        /// modifier un corps physique le réveille, et 777 jetons réveillés en permanence coûtent cher.
        /// </summary>
        void KeepTokensInside()
        {
            float r = tokenSize * 0.5f, margin = tokenSize;   // marge : un jeton posé contre un mur n'est pas « sorti »
            float minX = r - margin, maxX = zone.rect.width - r + margin, minY = r - margin, maxY = zone.rect.height - r;
            float maxSpeed = maxTokenSpeed / pixelsPerUnit, maxSqr = maxSpeed * maxSpeed;
            foreach (var t in tokens)
            {
                var body = t.body;
                if (body.IsSleeping()) continue;

                Vector2 v = body.linearVelocity;
                bool changed = false;
                if (v.sqrMagnitude > maxSqr) { v = v.normalized * maxSpeed; changed = true; }

                Vector2 p = ToLocal(body.position);
                if (p.x < minX || p.x > maxX || p.y < minY)
                {
                    p.x = Mathf.Clamp(p.x, r, Mathf.Max(r, zone.rect.width - r));
                    p.y = Mathf.Max(p.y, r);
                    body.position = ToWorld(p);
                    v = Vector2.zero;
                    changed = true;
                }
                else if (ceilingAtZoneTop && p.y > maxY && v.y > 0f) { v.y = 0f; changed = true; }

                if (changed) body.linearVelocity = v;
            }
        }

        bool SceneVisible => stage == null || (!stage.Open && stage.FullyClosed);

        // ---------- Jetons ----------

        void Spawn()
        {
            float w = zone.rect.width, half = tokenSize * 0.5f;
            var local = new Vector2(Random.Range(half, Mathf.Max(half, w - half)), dropHeight + Random.Range(0f, tokenSize * 2f));

            var go = new GameObject("Jeton");
            go.transform.SetParent(physicsRoot, false);
            go.transform.position = ToWorld(local);
            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = gravityScale;
            body.constraints = RigidbodyConstraints2D.FreezeRotation; // pas de rotation : pixel art net
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.linearVelocity = new Vector2(Random.Range(-1f, 1f), 0f);
            var circle = go.AddComponent<CircleCollider2D>();
            circle.radius = Radius;
            circle.sharedMaterial = material;
            go.AddComponent<TokenLanding>().table = this;

            var image = new GameObject("Jeton", typeof(RectTransform), typeof(Image));
            image.layer = gameObject.layer;
            var rt = (RectTransform)image.transform;
            rt.SetParent(zone, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(tokenSize, tokenSize);
            rt.anchoredPosition = local;
            var img = image.GetComponent<Image>();
            img.sprite = tokenSprite;
            img.raycastTarget = false;

            tokens.Add(new Token { body = body, rt = rt });
        }

        /// <summary>Les jetons du haut du tas quittent la physique et s'envolent vers le Croupier.</summary>
        void SendToCroupier(int count)
        {
            tokens.Sort((a, b) => b.body.position.y.CompareTo(a.body.position.y));
            SoundManager.Play(Sfx.CoinSuction);   // une fois pour toute la volée de jetons
            float stagger = count > 1 ? Mathf.Min(flyStagger, maxStaggerTotal / (count - 1)) : 0f;
            float now = Time.unscaledTime;
            for (int i = 0; i < count; i++)
            {
                var t = tokens[i];
                Destroy(t.body.gameObject);
                t.rt.SetAsLastSibling();
                flying.Add(new Flying { rt = t.rt, from = t.rt.anchoredPosition, start = now + i * stagger });
            }
            tokens.RemoveRange(0, count);
        }

        void UpdateFlying()
        {
            if (flying.Count == 0) return;
            Vector2 to = TargetLocal();
            float now = Time.unscaledTime;
            for (int i = flying.Count - 1; i >= 0; i--)
            {
                var f = flying[i];
                float k = (now - f.start) / Mathf.Max(0.01f, flyDuration);
                if (k < 0f) continue;
                if (k >= 1f || f.rt == null)
                {
                    if (f.rt != null) Destroy(f.rt.gameObject);
                    flying.RemoveAt(i);
                    continue;
                }
                float eased = k * k * (3f - 2f * k);
                // Courbe qui monte surtout au début du vol, puis arrive à plat dans la tête (pas par au-dessus).
                Vector2 p = Vector2.Lerp(f.from, to, eased) + Vector2.up * (arcHeight * 6.75f * k * (1f - k) * (1f - k));
                f.rt.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
                float s = Mathf.Lerp(1f, 0.5f, k);
                f.rt.localScale = new Vector3(s, s, 1f);
            }
        }

        // ---------- Murs ----------

        BoxCollider2D MakeWall(string wallName)
        {
            var go = new GameObject(wallName);
            go.transform.SetParent(physicsRoot, false);
            var box = go.AddComponent<BoxCollider2D>();
            box.sharedMaterial = material;
            return box;
        }

        /// <summary>Sol au bas de la zone, murs à gauche et à droite, très hauts (pas de plafond).</summary>
        void BuildWalls()
        {
            builtSize = zone.rect.size;
            float w = builtSize.x / pixelsPerUnit, thick = 50f, high = 200f; // murs épais : plus durs à traverser
            floor.size = new Vector2(w + thick * 2f, thick);
            floor.offset = new Vector2(w * 0.5f, -thick * 0.5f);
            leftWall.size = new Vector2(thick, high);
            leftWall.offset = new Vector2(-thick * 0.5f, high * 0.5f);
            rightWall.size = new Vector2(thick, high);
            rightWall.offset = new Vector2(w + thick * 0.5f, high * 0.5f);
        }

        // ---------- Conversions (position dans la zone, en pixels depuis le coin bas-gauche <-> monde physique) ----------

        Vector2 ToWorld(Vector2 local) => origin + local / pixelsPerUnit;
        Vector2 ToLocal(Vector3 world) => ((Vector2)world - origin) * pixelsPerUnit;
        Vector2 Park => origin + new Vector2(-50f, -50f);

        Vector2 TargetLocal()
        {
            if (croupierTarget == null) return new Vector2(zone.rect.width * 0.5f, zone.rect.height);
            // Croupier en deux parties : les jetons vont dans sa tête (centre de l'image Head, en tenant compte
            // de sa position et de son échelle), sinon au centre du Croupier.
            var target = croupierTarget.Find("Head") as RectTransform ?? croupierTarget;
            Vector3 world = target.TransformPoint(target.rect.center);
            return (Vector2)zone.InverseTransformPoint(world) - zone.rect.min + targetOffset;
        }

        bool TryPointerLocal(out Vector2 local)
        {
            local = default;
            var mouse = Mouse.current;
            if (mouse == null) return false;
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, mouse.position.ReadValue(), cam, out var p)) return false;
            local = p - zone.rect.min;
            return local.x > -pointerRadius && local.x < zone.rect.width + pointerRadius && local.y > -pointerRadius;
        }
    }
}
