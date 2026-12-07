using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fenerci
{
    /// <summary>Oyun ilerlemesi. JSON olarak PlayerPrefs'te tutulur.</summary>
    [Serializable]
    public class SaveData
    {
        // yetenekler
        public bool dash;
        public bool claw;
        public bool wings;      // Güve Kanatları: çift zıplama
        // toplananlar
        public int sparks;
        public int shards;      // alev parçası: her 2 parça = +1 can
        public int oils;        // fener yağı: her biri ışık alanını büyütür
        public List<string> items = new List<string>();   // bir kez alınan eşyaların kimlikleri
        public List<string> bosses = new List<string>();
        public List<string> visited = new List<string>(); // haritada görünen odalar
        // kayıt noktası
        public string bench = "giris";
        // gölge (ölünce bırakılan kıvılcımlar)
        public string shadeRoom = "";
        public float shadeX, shadeY;
        public int shadeSparks;

        const string Key = "fenerci-save-v2";
        public static SaveData Current = new SaveData();
        public static bool Exists => PlayerPrefs.HasKey(Key);

        public int MaxHp => 5 + shards / 2;
        public float LightScale => 1f + 0.22f * oils;
        public bool HasShade => !string.IsNullOrEmpty(shadeRoom);

        public static void Load()
        {
            Current = new SaveData();
            if (!Exists) return;
            try { Current = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key)) ?? new SaveData(); }
            catch (Exception) { Current = new SaveData(); }
        }

        public static void Write()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        public static void Reset()
        {
            Current = new SaveData();
            Write();
        }
    }
}
