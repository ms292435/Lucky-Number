using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Joue la musique d'ambiance en boucle et les effets sonores, avec des priorités pour éviter les chevauchements :
    /// - les « jingles » (interruption, mini-jeu gagné / perdu, pièce, grattage, jackpot, victoire…) passent sur un
    ///   canal unique : un nouveau jingle coupe le précédent ;
    /// - tant qu'un jingle joue (ou va jouer), les petits sons d'ambiance (tic du comptage, ticket, bonus de 7,
    ///   voix du Croupier) sont muets ;
    /// - les petits sons ne s'empilent pas entre eux (un seul à la fois, le tic cède la place aux autres).
    /// Les sons d'action (cartes, dés, rouleaux, gobelets, achats, clics) jouent toujours.
    /// Les pièces qui tombent ont leurs propres canaux : coupées net dès que le Croupier interrompt pour un mini-jeu.
    /// Le blanc au début des fichiers est sauté automatiquement, pour que le son parte au bon moment.
    /// Touche M : couper / remettre le son.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [SerializeField] SoundLibrary library;
        [Range(0f, 1f)] [SerializeField] float masterVolume = 0.8f;
        [Tooltip("Petit « tic » à chaque comptage.")]
        [SerializeField] bool countTick = false;
        [Tooltip("Musique un peu plus basse pendant les mini-jeux.")]
        [SerializeField, Range(0f, 1f)] float musicDuckDuringMiniGames = 0.6f;
        [Tooltip("Temps minimal entre deux petits sons d'ambiance (ticket, bonus de 7).")]
        [SerializeField] float ambientSpacing = 0.35f;
        [Tooltip("Saute le silence au début des effets (le son démarre au premier vrai bruit).")]
        [SerializeField] bool skipLeadingSilence = true;

        static readonly HashSet<Sfx> Jingles = new HashSet<Sfx>
        {
            Sfx.CroupierStop, Sfx.MiniGameWin, Sfx.MiniGameLose, Sfx.CoinFlip, Sfx.Scratch,
            Sfx.Jackpot, Sfx.Victory, Sfx.CoinLose, Sfx.LuckyDay, Sfx.SlotWin,
        };

        static readonly HashSet<Sfx> Ambient = new HashSet<Sfx>
        {
            Sfx.CountTick, Sfx.PrimeTicket, Sfx.SevenBonus,
        };

        const int Voices = 8, CoinVoices = 4;
        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly List<AudioSource> coinVoices = new List<AudioSource>();
        readonly Dictionary<AudioClip, float> startOffsets = new Dictionary<AudioClip, float>();
        AudioSource musicSource, loopSource, jingleSource, ambientSource;
        GameManager game;
        bool muted;
        float quietUntil;        // les sons d'ambiance sont muets jusqu'à cet instant
        float lastAmbientTime = -10f;
        float lastSfxTime = -10f;
        AudioSource talkSource;  // voix du Croupier : en boucle tant que sa réplique s'écrit
        Sfx? loopId;             // effet en boucle en cours (rouleaux, grattage…)

        void Awake()
        {
            Instance = this;
            musicSource = NewSource(loop: true);
            loopSource = NewSource(loop: true);
            jingleSource = NewSource(loop: false);
            ambientSource = NewSource(loop: false);
            talkSource = NewSource(loop: true);
            for (int i = 0; i < Voices; i++) voices.Add(NewSource(loop: false));
            for (int i = 0; i < CoinVoices; i++) coinVoices.Add(NewSource(loop: false));
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            return s;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (game == null) return;
            game.CounterChanged -= OnCounterChanged;
            game.TicketGained -= OnTicketGained;
            game.LuckySevenBonus -= OnLuckySeven;
            game.UpgradeBought -= OnUpgradeBought;
            game.TicketScratched -= OnTicketScratched;
            game.CoinFlipped -= OnCoinFlipped;
            game.CroupierEventRaised -= OnCroupierEvent;
            game.StateChanged -= OnStateChanged;
        }

        void Start()
        {
            game = GameManager.Instance;
            if (game != null)
            {
                game.CounterChanged += OnCounterChanged;
                game.TicketGained += OnTicketGained;
                game.LuckySevenBonus += OnLuckySeven;
                game.UpgradeBought += OnUpgradeBought;
                game.TicketScratched += OnTicketScratched;
                game.CoinFlipped += OnCoinFlipped;
                game.CroupierEventRaised += OnCroupierEvent;
                game.StateChanged += OnStateChanged;
            }

            if (library != null && library.music != null)
            {
                musicSource.clip = library.music;
                musicSource.volume = library.musicVolume * masterVolume * VolumeSettings.Music;
                musicSource.Play();
            }
        }

        readonly List<RaycastResult> clickHits = new List<RaycastResult>();

        /// <summary>
        /// Son de clic sur n'importe quel bouton cliquable de la scène (boutons de la table, améliorations, « ? »,
        /// ticket doré, gobelets, boîte de dialogue…), au moment de l'appui. Bouton grisé = son « refusé » (Denied).
        /// </summary>
        void PlayClickOnButtons()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || EventSystem.current == null) return;
            var data = new PointerEventData(EventSystem.current) { position = mouse.position.ReadValue() };
            clickHits.Clear();
            EventSystem.current.RaycastAll(data, clickHits);
            if (clickHits.Count == 0) return;
            var button = clickHits[0].gameObject.GetComponentInParent<Button>();
            if (button == null) return;
            // Bouton grisé (amélioration trop chère, ticket ou pot-de-vin hors de prix…) : son « refusé ».
            Play(button.IsInteractable() ? Sfx.ButtonClick : Sfx.Denied);
        }

        float loopBase, talkBase;

        void Update()
        {
            PlayClickOnButtons();
            // Les sons en boucle suivent le réglage des effets en direct (menu des options).
            if (loopSource.isPlaying) loopSource.volume = loopBase * VolumeSettings.Effects;
            if (talkSource.isPlaying) talkSource.volume = talkBase * VolumeSettings.Effects;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame)
            {
                muted = !muted;
                AudioListener.volume = muted ? 0f : 1f;
            }

            // Musique un peu plus basse pendant les mini-jeux et le pile ou face.
            if (library != null && musicSource.clip != null)
            {
                bool duck = game != null && (game.State == GameState.Interrupted || game.State == GameState.AwaitingFinal);
                float target = library.musicVolume * masterVolume * VolumeSettings.Music * (duck ? musicDuckDuringMiniGames : 1f);
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime);
            }
        }

        /// <summary>
        /// Voix du Croupier (effet CroupierTalk) : jouée en boucle tant que sa réplique s'écrit lettre par lettre
        /// (appelé par DialogueBox), coupée dès que la réplique est complète. Repart d'un endroit différent du son
        /// à chaque réplique, pour ne pas toujours entendre la même chose. Canal à part : ne coupe ni les rouleaux ni la musique.
        /// </summary>
        public static void SetTalking(bool on)
        {
            if (Instance == null) return;
            try { Instance.SetTalkingInternal(on); }
            catch (System.Exception e) { Instance.ReportAudioError(e); }
        }

        void SetTalkingInternal(bool on)
        {
            if (!on)
            {
                if (talkSource.isPlaying) talkSource.Stop();
                return;
            }
            if (talkSource.isPlaying) return;
            var e = library != null ? library.Get(Sfx.CroupierTalk) : null;
            var clip = e != null && e.clips != null && e.clips.Length > 0 ? e.clips[Random.Range(0, e.clips.Length)] : null;
            if (clip == null || !IsLoaded(clip)) return;   // navigateur : on attend que le son soit chargé
            talkSource.clip = clip;
            talkBase = e.volume * masterVolume;
            talkSource.volume = talkBase * VolumeSettings.Effects;
            talkSource.pitch = Random.Range(e.pitch.x, e.pitch.y);
            SetTime(talkSource, Random.Range(0f, Mathf.Max(0f, clip.length - 0.5f)));
            talkSource.Play();
        }

        // ---------- API ----------

        /// <summary>Joue un effet (sans risque si le gestionnaire ou le son est absent).</summary>
        public static void Play(Sfx id, float pitchMultiplier = 1f)
        {
            if (Instance == null) return;
            try { Instance.PlayInternal(id, pitchMultiplier); }
            catch (System.Exception e) { Instance.ReportAudioError(e); }
        }

        bool audioErrorReported;

        /// <summary>
        /// Un problème de son ne doit jamais bloquer le jeu (un mini-jeu qui joue un son au démarrage, par exemple) :
        /// l'erreur est seulement notée dans la console, une fois.
        /// </summary>
        void ReportAudioError(System.Exception e)
        {
            if (audioErrorReported) return;
            audioErrorReported = true;
            Debug.LogWarning($"[Lucky Number] Son ignoré après une erreur : {e.Message}");
        }

        /// <summary>Démarre ou arrête un son en boucle (ex. rouleaux de la machine à sous).</summary>
        public static void SetLoop(Sfx id, bool on)
        {
            if (Instance == null) return;
            try { Instance.SetLoopInternal(id, on); }
            catch (System.Exception e) { Instance.ReportAudioError(e); }
        }

        void PlayInternal(Sfx id, float pitchMultiplier)
        {
            var e = library != null ? library.Get(id) : null;
            if (e == null || e.clips == null || e.clips.Length == 0) return;
            int index = Random.Range(0, e.clips.Length);
            var clip = e.clips[index];
            if (clip == null) return;
            float offset = StartOffset(e, index, clip);

            float now = Time.unscaledTime;
            float pitch = Random.Range(e.pitch.x, e.pitch.y) * pitchMultiplier;
            float volume = e.volume * masterVolume * VolumeSettings.Effects;   // réglage « effets » du joueur

            if (Jingles.Contains(id))
            {
                // Canal unique : le nouveau jingle remplace le précédent et fait taire l'ambiance.
                jingleSource.Stop();
                ambientSource.Stop();
                jingleSource.clip = clip;
                jingleSource.pitch = pitch;
                jingleSource.volume = volume;
                jingleSource.Play();
                if (IsLoaded(clip)) quietUntil = Mathf.Max(quietUntil, now + clip.length / Mathf.Max(0.1f, pitch) + 0.15f);
            }
            else if (Ambient.Contains(id))
            {
                if (now < quietUntil) return;                                       // un jingle joue ou arrive
                if (id == Sfx.CountTick && now - lastSfxTime < 0.15f) return;       // le tic cède la place
                if (id != Sfx.CountTick && now - lastAmbientTime < ambientSpacing) return; // pas deux d'affilée
                if (id != Sfx.CountTick) lastAmbientTime = now;
                ambientSource.Stop();
                ambientSource.clip = clip;
                ambientSource.pitch = pitch;
                ambientSource.volume = volume;
                ambientSource.Play();
            }
            else if (id == Sfx.CoinDrop)
            {
                // Pas de pièces pendant une interruption (mini-jeu, pot-de-vin) : elles sont coupées à son début.
                if (game != null && game.State == GameState.Interrupted) return;
                PlayOn(FreeVoice(coinVoices), clip, volume, pitch, offset);
            }
            else PlayOn(FreeVoice(voices), clip, volume, pitch, offset);
            if (id != Sfx.CountTick) lastSfxTime = now;
        }

        void SetLoopInternal(Sfx id, bool on)
        {
            if (!on)
            {
                // N'arrête que la boucle de cet effet (le ticket qui coupe son grattage ne coupe pas les rouleaux).
                if (loopId == id) { loopSource.Stop(); loopId = null; }
                return;
            }
            var e = library != null ? library.Get(id) : null;
            var clip = e != null && e.clips != null && e.clips.Length > 0 ? e.clips[0] : null;
            if (clip == null) return;
            if (loopId == id && loopSource.isPlaying && loopSource.clip == clip) return;
            loopSource.clip = clip;
            loopBase = e.volume * masterVolume;
            loopSource.volume = loopBase * VolumeSettings.Effects;
            loopSource.Play();
            loopId = id;
        }

        AudioSource FreeVoice(List<AudioSource> pool)
        {
            foreach (var v in pool) if (!v.isPlaying) return v;
            return pool[Random.Range(0, pool.Count)];
        }

        void PlayOn(AudioSource voice, AudioClip clip, float volume, float pitch, float offset)
        {
            voice.Stop();
            voice.clip = clip;
            voice.volume = volume;
            voice.pitch = pitch;
            SetTime(voice, offset);
            voice.Play();
        }

        /// <summary>
        /// Le son est prêt à être lu. Dans le navigateur, les sons se chargent en arrière-plan : avant, demander leur
        /// durée remplit la console d'avertissements. On lance le chargement s'il n'a pas commencé.
        /// </summary>
        static bool IsLoaded(AudioClip clip)
        {
            if (clip.loadState == AudioDataLoadState.Loaded) return true;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return false;
        }

        /// <summary>Position de départ dans le son ; sans danger si la plateforme ne la gère pas.</summary>
        static void SetTime(AudioSource source, float seconds)
        {
            if (seconds <= 0f) return;
            try { source.time = seconds; }
            catch (System.Exception) { /* pas de saut du blanc : le son part du début */ }
        }

        /// <summary>
        /// Où démarrer le son pour sauter le blanc du début : valeur calculée au build (SoundLibrary.startOffsets),
        /// sinon calculée ici une fois par son. En version navigateur, ce calcul est impossible : sans valeur du build,
        /// le son part simplement du début.
        /// </summary>
        float StartOffset(SoundLibrary.Entry e, int index, AudioClip clip)
        {
            if (!skipLeadingSilence) return 0f;
            if (e.startOffsets != null && index < e.startOffsets.Length) return e.startOffsets[index];
#if UNITY_WEBGL && !UNITY_EDITOR
            return 0f;
#else
            if (startOffsets.TryGetValue(clip, out float offset)) return offset;
            offset = SoundLibrary.ComputeStartOffset(clip, library != null ? library.silenceThreshold : 0.2f);
            startOffsets[clip] = offset;
            return offset;
#endif
        }

        void OnStateChanged(GameState state)
        {
            if (state != GameState.Interrupted) return;
            foreach (var v in coinVoices) v.Stop();
        }

        /// <summary>Jingle différé : l'ambiance se tait dès maintenant, pour ne pas le chevaucher.</summary>
        void PlayLater(Sfx id, float delay)
        {
            quietUntil = Mathf.Max(quietUntil, Time.unscaledTime + delay + 0.1f);
            StartCoroutine(PlayAfter(id, delay));
        }

        IEnumerator PlayAfter(Sfx id, float delay)
        {
            yield return new WaitForSeconds(delay);
            Play(id);
        }

        // ---------- Événements du jeu ----------

        void OnCounterChanged(int oldValue, int newValue)
        {
            if (countTick && newValue > oldValue && game.State == GameState.Counting) Play(Sfx.CountTick);
        }

        void OnTicketGained(int prime) => Play(Sfx.PrimeTicket);
        void OnLuckySeven(int multiple, int bonus) => Play(Sfx.SevenBonus);
        void OnUpgradeBought(UpgradeType type, int level) => Play(Sfx.UpgradeBuy);

        // Le grattage lui-même a son son (pendant qu'on frotte la pièce) : ici, seulement le résultat.
        void OnTicketScratched(bool won)
        {
            if (won) Play(Sfx.Jackpot);
        }

        void OnCoinFlipped(CoinSide side, bool won)
        {
            Play(Sfx.CoinFlip);
            PlayLater(won ? Sfx.Victory : Sfx.CoinLose, game != null ? game.CoinLandsAfter : 1.2f);   // quand la pièce retombe
        }

        /// <summary>
        /// Machine à sous gagnée avec un son SlotWin : il a déjà été joué quand les rouleaux ont affiché la victoire,
        /// donc pas de son de victoire générique en plus quand le joueur clique sur Continue.
        /// </summary>
        bool SlotWinPlayedEarlier()
        {
            var current = game != null && game.Interruptions != null ? game.Interruptions.Current : null;
            var entry = library != null ? library.Get(Sfx.SlotWin) : null;
            return current is SlotMachineMiniGame && entry != null && entry.clips != null && entry.clips.Length > 0;
        }

        void OnCroupierEvent(CroupierEvent evt)
        {
            switch (evt)
            {
                case CroupierEvent.MiniGameStart: Play(Sfx.CroupierStop); break;
                case CroupierEvent.PlayerWonMiniGame: if (!SlotWinPlayedEarlier()) Play(Sfx.MiniGameWin); break;
                case CroupierEvent.PlayerLostMiniGame: Play(Sfx.MiniGameLose); break;
                case CroupierEvent.BribePaid: Play(Sfx.UpgradeBuy); break;   // jetons glissés au Croupier
            }
        }
    }
}
