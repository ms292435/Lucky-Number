using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LuckyNumber.EditorTools
{
    /// <summary>
    /// Menu « Lucky Number > Installer les sons » : branche les sons de Assets/Audio.
    /// - Réglages d'import (musiques en streaming, effets chargés en mémoire, compression Vorbis pour un build WebGL léger) ;
    /// - bibliothèque Assets/Audio/SoundLibrary.asset : fond_sonore = musique du casino, cartes, dés, pièces qui tombent,
    ///   gobelets du bonneteau, jetons aspirés par le Croupier, rouleaux et victoire de la machine à sous ;
    /// - scène du jeu : le SoundManager utilise cette bibliothèque (le « tic » du comptage est coupé, les pièces le remplacent) ;
    /// - scène d'intro : outside_intro en ambiance devant le casino, door_open quand on entre.
    /// Les volumes se règlent ensuite dans SoundLibrary.asset (et sur l'objet Intro pour l'ambiance de la rue).
    /// Peut être relancé : ne remet pas à zéro les volumes déjà réglés dans la bibliothèque.
    /// </summary>
    public static class SoundSetup
    {
        const string Folder = "Assets/Audio";
        const string LibraryPath = Folder + "/SoundLibrary.asset";
        const string GameScenePath = "Assets/Scenes/SampleScene.unity";
        const string IntroScenePath = "Assets/Scenes/Intro.unity";

        [MenuItem("Lucky Number/Installer les sons", false, 19)]
        static void Install()
        {
            var music = Clip("fond_sonore.wav", isMusic: true);
            var street = Clip("outside_intro.wav", isMusic: true);
            var card = Clip("give_card.mp3");
            var dice = Clip("rolling_dice.mp3");
            var cups = Clip("shellgame_slide.mp3");
            var suction = Clip("coins_suction.mp3");
            var door = Clip("door_open.wav");
            var reels = Clip("reel_spinning.wav", isMusic: true);   // long : lu en streaming, en boucle (WAV : pas de blanc d'encodeur, boucle parfaite)
            var slotWin = Clip("slot_win.mp3");
            var talk = Clip("dialogue_sound.wav");
            var scratch = Clip("scratching_ticket.mp3");
            var coinFlip = Clip("coin_flip.mp3");
            var click = Clip("button_click.mp3");
            var denied = Clip("error_button.mp3");
            var jackpot = Clip("jackpot_win.mp3");
            var coins = new[] { "coin_falling1.mp3", "coin_falling2.mp3", "coin_falling3.mp3", "coin_falling4.mp3" }
                .Select(f => Clip(f)).Where(c => c != null).ToArray();

            // Bibliothèque.
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SoundLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            library.music = music;
            SetEntry(library, Sfx.CardDeal, new[] { card }, 0.8f, new Vector2(0.95f, 1.05f));
            SetEntry(library, Sfx.DiceRoll, new[] { dice }, 0.8f, new Vector2(0.95f, 1.05f));
            SetEntry(library, Sfx.CoinDrop, coins, 0.45f, new Vector2(0.9f, 1.1f));
            SetEntry(library, Sfx.CupSwish, new[] { cups }, 0.8f, new Vector2(0.95f, 1.05f));
            SetEntry(library, Sfx.CoinSuction, new[] { suction }, 0.8f, new Vector2(1f, 1f));
            SetEntry(library, Sfx.SlotSpin, new[] { reels }, 0.6f, new Vector2(1f, 1f));
            SetEntry(library, Sfx.SlotWin, new[] { slotWin }, 0.8f, new Vector2(1f, 1f));
            SetEntry(library, Sfx.CroupierTalk, new[] { talk }, 0.5f, new Vector2(1f, 1f));
            SetEntry(library, Sfx.Scratch, new[] { scratch }, 0.7f, new Vector2(1f, 1f));      // en boucle tant qu'on gratte
            SetEntry(library, Sfx.CoinFlip, new[] { coinFlip }, 0.8f, new Vector2(1f, 1f));    // pile ou face à 777
            SetEntry(library, Sfx.ButtonClick, new[] { click }, 0.6f, new Vector2(0.97f, 1.03f));   // tous les boutons
            SetEntry(library, Sfx.Denied, new[] { denied }, 0.6f, new Vector2(1f, 1f));          // clic sur un bouton grisé (trop cher)
            SetEntry(library, Sfx.Jackpot, new[] { jackpot }, 0.8f, new Vector2(1f, 1f));        // ticket gagnant
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();

            // Scènes.
            WithScene(GameScenePath, scene =>
            {
                var manager = FindInScene<SoundManager>(scene);
                if (manager == null)
                {
                    var go = new GameObject("Sound");
                    SceneManager.MoveGameObjectToScene(go, scene);
                    manager = go.AddComponent<SoundManager>();
                }
                var so = new SerializedObject(manager);
                so.FindProperty("library").objectReferenceValue = library;
                so.FindProperty("countTick").boolValue = false;
                so.ApplyModifiedProperties();
            });
            WithScene(IntroScenePath, scene =>
            {
                var intro = FindInScene<IntroScreen>(scene);
                if (intro == null) return;
                var so = new SerializedObject(intro);
                so.FindProperty("ambience").objectReferenceValue = street;
                so.FindProperty("doorSound").objectReferenceValue = door;
                so.FindProperty("clickSound").objectReferenceValue = click;
                so.ApplyModifiedProperties();
            });

            Selection.activeObject = library;
            Debug.Log("[Lucky Number] Sons installés : musique du casino, ambiance de l'intro, cartes, dés, pièces. " +
                      "Volumes dans Assets/Audio/SoundLibrary.asset. Pense à sauvegarder la scène ouverte.");
        }

        static AudioClip Clip(string file, bool isMusic = false)
        {
            string path = $"{Folder}/{file}";
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                var settings = importer.defaultSampleSettings;
                settings.loadType = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = isMusic ? 0.5f : 0.7f;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = isMusic;
                importer.SaveAndReimport();
            }
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning($"[Lucky Number] Son introuvable : {path}");
            return clip;
        }

        /// <summary>Remplit un effet ; garde le volume et la hauteur s'il existait déjà (réglés à la main).</summary>
        static void SetEntry(SoundLibrary library, Sfx id, AudioClip[] clips, float volume, Vector2 pitch)
        {
            var entry = library.Get(id);
            if (entry == null)
            {
                entry = new SoundLibrary.Entry { id = id, volume = volume, pitch = pitch };
                library.entries.Add(entry);
            }
            entry.clips = clips.Where(c => c != null).ToArray();
        }

        /// <summary>Modifie une scène : déjà ouverte = marquée à sauvegarder ; sinon ouverte à côté, sauvegardée, refermée.</summary>
        static void WithScene(string path, System.Action<Scene> edit)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) return;
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }
            edit(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!wasOpen)
            {
                EditorSceneManager.SaveScene(scene);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static T FindInScene<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }
    }
}
