using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Volumes choisis par le joueur dans le menu des options : musique (et ambiances) et effets sonores, de 0 à 1.
    /// Gardés d'une partie à l'autre (PlayerPrefs, qui marche aussi dans le navigateur).
    /// </summary>
    public static class VolumeSettings
    {
        const string MusicKey = "volume_music", EffectsKey = "volume_effects";

        public static float Music
        {
            get => PlayerPrefs.GetFloat(MusicKey, 1f);
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float Effects
        {
            get => PlayerPrefs.GetFloat(EffectsKey, 1f);
            set { PlayerPrefs.SetFloat(EffectsKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }
    }
}
