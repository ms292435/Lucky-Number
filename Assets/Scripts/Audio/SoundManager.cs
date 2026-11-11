using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
    /// Touche M : couper / remettre le son.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [SerializeField] SoundLibrary library;
        [Range(0f, 1f)] [SerializeField] float masterVolume = 0.8f;
        [Tooltip("Petit « tic » à chaque comptage.")]
        [SerializeField] bool countTick = true;
        [Tooltip("Musique un peu plus basse pendant les mini-jeux.")]
        [SerializeField, Range(0f, 1f)] float musicDuckDuringMiniGames = 0.6f;
        [Tooltip("Délai avant le son du résultat du pile ou face (quand la pièce se pose).")]
        [SerializeField] float coinRevealDelay = 0.96f;
        [Tooltip("Temps minimal entre deux petits sons d'ambiance (ticket, bonus de 7).")]
        [SerializeField] float ambientSpacing = 0.35f;

        static readonly HashSet<Sfx> Jingles = new HashSet<Sfx>
        {
            Sfx.CroupierStop, Sfx.MiniGameWin, Sfx.MiniGameLose, Sfx.CoinFlip, Sfx.Scratch,
            Sfx.Jackpot, Sfx.Victory, Sfx.CoinLose, Sfx.LuckyDay,
        };

        static readonly HashSet<Sfx> Ambient = new HashSet<Sfx>
        {
            Sfx.CountTick, Sfx.PrimeTicket, Sfx.SevenBonus, Sfx.CroupierTalk,
        };

        const int Voices = 8;
        readonly List<AudioSource> voices = new List<AudioSource>();
        AudioSource musicSource, loopSource, jingleSource, ambientSource;
        GameManager game;
        bool muted;
        float quietUntil;        // les sons d'ambiance sont muets jusqu'à cet instant
        float lastAmbientTime = -10f;
        float lastSfxTime = -10f;
        bool talkPending;

        void Awake()
        {
            Instance = this;
            musicSource = NewSource(loop: true);
            loopSource = NewSource(loop: true);
            jingleSource = NewSource(loop: false);
            ambientSource = NewSource(loop: false);
            for (int i = 0; i < Voices; i++) voices.Add(NewSource(loop: false));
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
                var dialogue = game.GetComponentInChildren<CroupierDialogue>();
                // La voix est jouée en fin d'image : si un jingle démarre dans la même image, il a la priorité.
                if (dialogue != null) dialogue.LineChanged += (_, __) => talkPending = true;
            }

            if (library != null && library.music != null)
            {
                musicSource.clip = library.music;
                musicSource.volume = library.musicVolume * masterVolume;
                musicSource.Play();
            }
        }

        void Update()
        {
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
                float target = library.musicVolume * masterVolume * (duck ? musicDuckDuringMiniGames : 1f);
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime);
            }
        }

        void LateUpdate()
        {
            if (!talkPending) return;
            talkPending = false;
            Play(Sfx.CroupierTalk);
        }

        // ---------- API ----------

        /// <summary>Joue un effet (sans risque si le gestionnaire ou le son est absent).</summary>
        public static void Play(Sfx id, float pitchMultiplier = 1f)
        {
            if (Instance != null) Instance.PlayInternal(id, pitchMultiplier);
        }

        /// <summary>Démarre ou arrête un son en boucle (ex. rouleaux de la machine à sous).</summary>
        public static void SetLoop(Sfx id, bool on)
        {
            if (Instance != null) Instance.SetLoopInternal(id, on);
        }

        void PlayInternal(Sfx id, float pitchMultiplier)
        {
            var e = library != null ? library.Get(id) : null;
            if (e == null || e.clips == null || e.clips.Length == 0) return;
            var clip = e.clips[Random.Range(0, e.clips.Length)];
            if (clip == null) return;

            float now = Time.unscaledTime;
            float pitch = Random.Range(e.pitch.x, e.pitch.y) * pitchMultiplier;
            float volume = e.volume * masterVolume;

            if (Jingles.Contains(id))
            {
                // Canal unique : le nouveau jingle remplace le précédent et fait taire l'ambiance.
                jingleSource.Stop();
                ambientSource.Stop();
                jingleSource.clip = clip;
                jingleSource.pitch = pitch;
                jingleSource.volume = volume;
                jingleSource.Play();
                quietUntil = Mathf.Max(quietUntil, now + clip.length / Mathf.Max(0.1f, pitch) + 0.15f);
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
            else
            {
                var voice = FreeVoice();
                voice.pitch = pitch;
                voice.PlayOneShot(clip, volume);
            }
            if (id != Sfx.CountTick) lastSfxTime = now;
        }

        void SetLoopInternal(Sfx id, bool on)
        {
            var e = library != null ? library.Get(id) : null;
            var clip = e != null && e.clips != null && e.clips.Length > 0 ? e.clips[0] : null;
            if (on && clip != null)
            {
                if (loopSource.isPlaying && loopSource.clip == clip) return;
                loopSource.clip = clip;
                loopSource.volume = e.volume * masterVolume;
                loopSource.Play();
            }
            else if (!on && loopSource.isPlaying && (clip == null || loopSource.clip == clip))
            {
                loopSource.Stop();
            }
        }

        AudioSource FreeVoice()
        {
            foreach (var v in voices) if (!v.isPlaying) return v;
            return voices[Random.Range(0, voices.Count)];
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
            PlayLater(won ? Sfx.Victory : Sfx.CoinLose, coinRevealDelay);
        }

        void OnCroupierEvent(CroupierEvent evt)
        {
            switch (evt)
            {
                case CroupierEvent.MiniGameStart: Play(Sfx.CroupierStop); break;
                case CroupierEvent.PlayerWonMiniGame: Play(Sfx.MiniGameWin); break;
                case CroupierEvent.PlayerLostMiniGame: Play(Sfx.MiniGameLose); break;
                case CroupierEvent.BribePaid: Play(Sfx.UpgradeBuy); break;   // jetons glissés au Croupier
                case CroupierEvent.LuckyDay: Play(Sfx.LuckyDay); break;
                case CroupierEvent.TrapBought: Play(Sfx.CoinLose); break;
            }
        }
    }
}
