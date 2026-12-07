using System;
using UnityEngine;

namespace Fenerci
{
    /// <summary>Oyuncu ayarları: dil ve ses seviyeleri. PlayerPrefs'te saklanır.</summary>
    public static class Settings
    {
        public static float Master = 0.8f;
        public static float Music = 0.6f;
        public static float Sfx = 0.9f;
        public static event Action Changed;

        public static void Load()
        {
            var defLang = Application.systemLanguage == SystemLanguage.Turkish ? Lang.TR : Lang.EN;
            Loc.Current = (Lang)PlayerPrefs.GetInt("lang", (int)defLang);
            Master = PlayerPrefs.GetFloat("vol_master", Master);
            Music = PlayerPrefs.GetFloat("vol_music", Music);
            Sfx = PlayerPrefs.GetFloat("vol_sfx", Sfx);
            Apply();
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("lang", (int)Loc.Current);
            PlayerPrefs.SetFloat("vol_master", Master);
            PlayerPrefs.SetFloat("vol_music", Music);
            PlayerPrefs.SetFloat("vol_sfx", Sfx);
            PlayerPrefs.Save();
        }

        public static void Apply()
        {
            AudioListener.volume = Master;
            Changed?.Invoke();
        }
    }
}
