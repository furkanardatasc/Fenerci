using System;
using System.Collections.Generic;

namespace Fenerci
{
    public enum Lang { TR = 0, EN = 1 }

    /// <summary>Basit iki dilli metin tablosu. Yeni dil eklemek için her diziye bir eleman ekle.</summary>
    public static class Loc
    {
        public static Lang Current = Lang.TR;
        public static event Action Changed;

        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // Menü
            { "title", new[] { "FENERCİ", "FENERCİ" } },
            { "subtitle", new[] { "Solgun Derinlik", "The Pale Deep" } },
            { "continue", new[] { "Devam et", "Continue" } },
            { "newgame", new[] { "Yeni oyun", "New game" } },
            { "start", new[] { "Başla", "Start" } },
            { "settings", new[] { "Ayarlar", "Settings" } },
            { "controls", new[] { "Kontroller", "Controls" } },
            { "quit", new[] { "Çıkış", "Quit" } },
            { "back", new[] { "Geri", "Back" } },
            { "language", new[] { "Dil", "Language" } },
            { "master", new[] { "Genel ses", "Master volume" } },
            { "music", new[] { "Müzik ve ortam", "Music & ambience" } },
            { "sfx", new[] { "Efektler", "Effects" } },
            { "paused", new[] { "Duraklatıldı", "Paused" } },
            { "resume", new[] { "Devam", "Resume" } },
            { "tomenu", new[] { "Ana menü", "Main menu" } },
            { "confirm_new", new[] { "Kayıtlı ilerlemen silinecek. Emin misin?", "Your saved progress will be erased. Are you sure?" } },
            { "yes", new[] { "Evet", "Yes" } },
            { "no", new[] { "Hayır", "No" } },
            { "hint_touch", new[] { "Yatay oyna · Kulaklık önerilir", "Play in landscape · Headphones recommended" } },
            { "hint_keys", new[] { "Kulaklık önerilir", "Headphones recommended" } },

            // Kontroller ekranı
            { "ctrl_touch", new[] { "Dokunmatik", "Touch" } },
            { "ctrl_keys", new[] { "Klavye", "Keyboard" } },
            { "act_move", new[] { "Yürü", "Move" } },
            { "act_jump", new[] { "Zıpla", "Jump" } },
            { "act_attack", new[] { "Vur", "Attack" } },
            { "act_aim", new[] { "Yukarı / aşağı vur", "Attack up / down" } },
            { "act_dash", new[] { "Atıl", "Dash" } },
            { "act_pause", new[] { "Duraklat", "Pause" } },
            { "touch_move", new[] { "Sol yarıda parmağını kaydır", "Drag on the left half" } },
            { "touch_jump", new[] { "ZIPLA (basılı tut: daha yüksek)", "JUMP (hold: higher)" } },
            { "touch_attack", new[] { "VUR", "HIT" } },
            { "touch_aim", new[] { "Joystick yukarı/aşağı + VUR", "Stick up/down + HIT" } },
            { "touch_dash", new[] { "ATIL (yetenek açılınca)", "DASH (once unlocked)" } },
            { "touch_pause", new[] { "Sağ üstteki II tuşu", "II button, top right" } },
            { "keys_move", new[] { "Oklar / WASD", "Arrows / WASD" } },
            { "keys_jump", new[] { "Boşluk / Z", "Space / Z" } },
            { "keys_attack", new[] { "X / J", "X / J" } },
            { "keys_aim", new[] { "Yukarı / Aşağı + X", "Up / Down + X" } },
            { "keys_dash", new[] { "C / Shift", "C / Shift" } },
            { "keys_pause", new[] { "Esc / P · Harita: M", "Esc / P · Map: M" } },
            { "b_jump", new[] { "ZIPLA", "JUMP" } },
            { "b_attack", new[] { "VUR", "HIT" } },
            { "b_dash", new[] { "ATIL", "DASH" } },

            // Dünya
            { "room_giris", new[] { "Solgun Kapı", "The Pale Gate" } },
            { "room_kuyu", new[] { "Yankı Kuyusu", "Echo Well" } },
            { "room_salon", new[] { "Boğulmuş Salon", "The Drowned Hall" } },
            { "room_bekci", new[] { "Bekçinin Odası", "The Warden's Chamber" } },
            { "sign_pit", new[] { "Bu çukurun öbür yanına zıplayarak ulaşılmaz. Atılmayı öğrenmelisin.", "No jump will carry you across this pit. You must learn to dash." } },
            { "sign_soon", new[] { "Devamı yakında: Solgun Derinlik'in kalbi bu duvarın ardında.", "To be continued: the heart of the Pale Deep lies beyond this wall." } },
            { "sign_warden", new[] { "Bekçi, eski yeteneği hâlâ koruyor.", "The Warden still guards the old art." } },
            { "boss_bekci", new[] { "SOLGUN BEKÇİ", "THE PALE WARDEN" } },

            // Mesajlar
            { "msg_rest", new[] { "Feneri yaktın. Canın doldu, ölürsen burada uyanacaksın.", "You lit the lantern. Health restored; you will wake here." } },
            { "msg_cache", new[] { "Eski bir kıvılcım sandığı buldun.", "You found an old spark cache." } },
            { "msg_dash_touch", new[] { "ATILMA öğrenildi! ATIL tuşuyla ileri atıl. Havada da çalışır.", "DASH learned! Press DASH to lunge forward, even in mid-air." } },
            { "msg_dash_keys", new[] { "ATILMA öğrenildi! C veya Shift ile ileri atıl. Havada da çalışır.", "DASH learned! Press C or Shift to lunge forward, even in mid-air." } },
            { "msg_wake", new[] { "Fenerinin ışığında uyandın.", "You wake in your lantern's light." } },
            { "msg_hint_touch", new[] { "Sol tarafta parmağını kaydır: yürü. Yukarı/aşağı + VUR: o yöne vur.", "Drag on the left to move. Up/down + HIT to strike that way." } },
            { "msg_hint_keys", new[] { "Oklar/WASD: yürü · Z: zıpla · X: vur · Yukarı/Aşağı + X: o yöne vur", "Arrows/WASD: move · Z: jump · X: attack · Up/Down + X: aim" } },
            { "msg_boss_dead", new[] { "Bekçi düştü. Yol açıldı.", "The Warden has fallen. The way is open." } },

            // Genişletilmiş dünya
            { "room_gizli", new[] { "Unutulmuş Oda", "The Forgotten Room" } },
            { "room_kavsak", new[] { "Fısıltı Kavşağı", "Whispering Crossroads" } },
            { "room_koru", new[] { "Taş Bahçe", "The Stone Garden" } },
            { "room_magara", new[] { "Pençe Mağarası", "The Claw Hollow" } },
            { "room_kule", new[] { "Sessiz Kule", "The Silent Spire" } },
            { "sign_hub", new[] { "Sol: Solgun Kapı. Sağ: Taş Bahçe ve Yankı Kuyusu. Yukarı: Sessiz Kule (tırmanan girebilir).", "West: the Pale Gate. East: the Stone Garden and the Echo Well. Above: the Silent Spire, for those who climb." } },
            { "sign_claw", new[] { "Duvarlara tutunan, kuleye ulaşır.", "Those who cling to walls will reach the spire." } },
            { "sign_garden", new[] { "Bahçenin sonundaki yağ, ancak atılabilenlerin.", "The oil at the garden's end belongs to those who can dash." } },
            { "sign_spire", new[] { "Tepedeki geçitten sisli köprülere çıkılır. Ama oraya ancak kanatları olan ulaşır.", "The passage at the top leads to the misty bridges. Only the winged can reach it." } },
            { "room_kopru", new[] { "Sisli Köprüler", "The Misty Bridges" } },
            { "room_kemer", new[] { "Rüzgâr Kemeri", "The Windward Arch" } },
            { "room_kok", new[] { "Kökün Yatağı", "The Root Bed" } },
            { "sign_bridges", new[] { "Köprüler çürük. Taşların üstünde oyalanma. Aşağısı dipsiz.", "The bridges are rotten. Don't linger on the stones. Below is bottomless." } },
            { "sign_arch", new[] { "Aşağıdaki kuyu Pençe Mağarası'na iner. Düşen geri dönemez.", "The shaft below drops into the Claw Hollow. Those who fall cannot climb back." } },
            { "sign_heart", new[] { "Kök Ana'nın altında Derinliğin kalbi atıyor. Yol buradan aşağı iniyor. Devamı yakında.", "Beneath the Root Mother beats the heart of the Deep. The way leads down from here. To be continued." } },
            { "boss_kok", new[] { "KÖK ANA", "THE ROOT MOTHER" } },
            { "boss_kok_sub", new[] { "Derinliği ayakta tutan", "She who holds up the Deep" } },
            { "msg_wings_touch", new[] { "GÜVE KANATLARI! Havadayken ZIPLA'ya bir kez daha bas: ikinci kez zıplarsın.", "MOTH WINGS! Press JUMP again in mid-air to jump a second time." } },
            { "msg_wings_keys", new[] { "GÜVE KANATLARI! Havadayken Z'ye bir kez daha bas: ikinci kez zıplarsın.", "MOTH WINGS! Press Z again in mid-air to jump a second time." } },
            { "act_double", new[] { "Çift zıplama", "Double jump" } },
            { "touch_double", new[] { "Havada tekrar ZIPLA", "JUMP again in mid-air" } },
            { "keys_double", new[] { "Havada tekrar Z", "Z again in mid-air" } },

            // Eşyalar ve mekanikler
            { "msg_claw_touch", new[] { "TIRMANMA PENÇESİ! Havadayken duvara doğru git: tutunursun. ZIPLA ile duvardan sekersin.", "MANTLE CLAW! Move into a wall in mid-air to cling. Press JUMP to kick off." } },
            { "msg_claw_keys", new[] { "TIRMANMA PENÇESİ! Havadayken duvara doğru bas: tutunursun. Z ile duvardan sekersin.", "MANTLE CLAW! Hold toward a wall in mid-air to cling. Press Z to kick off." } },
            { "msg_shard", new[] { "Alev parçası buldun.", "You found a flame shard." } },
            { "msg_shard_full", new[] { "İki parça birleşti: bir can alevi daha kazandın!", "Two shards fused: you gained another flame!" } },
            { "msg_oil", new[] { "Fener yağı! Işığın daha uzağa ulaşıyor.", "Lantern oil! Your light reaches further." } },
            { "msg_shade_left", new[] { "Kıvılcımların gölgende kaldı. Düştüğün yere dön ve onu yen.", "Your sparks remain with your shade. Return where you fell and defeat it." } },
            { "msg_shade_back", new[] { "Gölgeni yendin. Kıvılcımların geri döndü.", "You defeated your shade. Your sparks return." } },
            { "msg_focus_hint_touch", new[] { "Ruhun doldu: ODAK'ı basılı tut, can yenile. Kısa bas: fener alevi fırlat.", "Soul gathered: hold FOCUS to heal. Tap it to cast a lantern flame." } },
            { "msg_focus_hint_keys", new[] { "Ruhun doldu: F'yi basılı tut, can yenile. Kısa bas: fener alevi fırlat.", "Soul gathered: hold F to heal. Tap it to cast a lantern flame." } },

            // Kontroller (yeni)
            { "act_focus", new[] { "Odaklan (can yenile)", "Focus (heal)" } },
            { "act_spell", new[] { "Fener alevi", "Lantern flame" } },
            { "act_wall", new[] { "Duvar zıplaması", "Wall jump" } },
            { "touch_focus", new[] { "ODAK basılı tut", "Hold FOCUS" } },
            { "touch_spell", new[] { "ODAK kısa bas", "Tap FOCUS" } },
            { "touch_wall", new[] { "Duvara tutun + ZIPLA", "Cling to wall + JUMP" } },
            { "keys_focus", new[] { "F basılı tut", "Hold F" } },
            { "keys_spell", new[] { "F kısa bas", "Tap F" } },
            { "keys_wall", new[] { "Duvara tutun + Z", "Cling to wall + Z" } },
            { "b_focus", new[] { "ODAK", "FOCUS" } },

            // Harita
            { "map", new[] { "Harita", "Map" } },
            { "map_legend", new[] { "Turuncu: fener direği · Beyaz: sen · Mor: gölgen", "Orange: lantern post · White: you · Purple: your shade" } },
            { "boss_gozcu", new[] { "KULE GÖZCÜSÜ", "THE SPIRE WATCHER" } },
            { "boss_bekci_sub", new[] { "Fenerlerin son koruyucusu", "Last keeper of the lanterns" } },
            { "boss_gozcu_sub", new[] { "Kulenin uykusuz gözü", "The sleepless eye of the spire" } },
        };

        public static string Get(string key)
        {
            if (key == null) return "";
            return Table.TryGetValue(key, out var v) ? v[(int)Current] : key;
        }

        public static void Set(Lang lang)
        {
            Current = lang;
            Changed?.Invoke();
        }
    }
}
