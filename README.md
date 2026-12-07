# 🏮 Fenerci

**Mobil için karanlık atmosferli, 2D bir metroidvania.** Batmış yeraltı şehri *Solgun Derinlik*'te elindeki fenerden başka ışığı olmayan, pelerinli küçük bir yolcusun.

Geliştirici: **Furkan Arda** ([@furkanardatasc](https://github.com/furkanardatasc))

Unity 6 • Android öncelikli • Dokunmatik kontroller • Türkçe

---

## 🎮 Oyun

- **Karanlık ve fener:** Tek ışık kaynağın fenerin. Kayıt noktaları fener direği, can göstergen fener alevleri.
- **Katana:** Yana, yukarı ve aşağı vuruş. Aşağı vuruşla düşmanlardan ve dikenlerden sekebilirsin.
- **Ruh ve odak:** Her isabet ruh kazandırır. Odakla can yenile ya da alev fırlat.
- **Gölge:** Ölünce kıvılcımların gölgende kalır. Geri almak için gölgeni yen.
- **Yetenekler:** Atılma, tırmanma pençesi, güve kanatları (çift zıplama).
- **12 odalık dünya:** Kırılabilir duvarlar, çöken taşlar, dipsiz köprüler ve gizli yollar.
- **7 düşman türü** ve **3 boss:** Solgun Bekçi, Kule Gözcüsü ve Kök Ana.
- Harita, ayarlar, müzik ve ses efektleri.

Ayrıntılı tasarım: **[DESIGN.md](DESIGN.md)**

## 🛠️ Teknik

- **Motor:** Unity 6 (6000.6.9f1), C#
- **Özgün içerik:** Karakterler, görseller, sesler ve müzik **koddan üretiliyor**. Dışarıdan alınmış bir görsel veya ses dosyası yok.
- **Dünya doğrulayıcı:** `Prototip~/araclar/RoomCheck` odaları Unity dışında kontrol eder: kapı hizası, çakışma ve erişilebilirlik.

## 🚀 Projeyi açmak

1. [Unity Hub](https://unity.com/download) ile **Unity 6000.6.9f1** kur. Android için *Android Build Support* modülünü de ekle.
2. Bu depoyu klonla ve Unity Hub'da **Add** ile proje klasörünü aç.
3. `Assets/Fenerci/Scenes/Main.unity` sahnesini açıp **Play**'e bas.

## 📁 Yapı

```
Assets/Fenerci/
  Scripts/
    Core/       Giriş, ses, müzik, kayıt, ayarlar, dil
    Entities/   Oyuncu, düşmanlar, bosslar, mermiler, efektler
    World/      Odalar, oda tanımları, fizik
    Gfx/        Koddan üretilen sprite'lar
    UI/         Arayüz ve menüler
  Editor/       Proje kurulumu
  Scenes/       Ana sahne
Prototip~/araclar/RoomCheck/   Dünya doğrulayıcı
```

## 🗺️ Yol haritası

- [x] Hareket, katana, menüler, ayarlar, müzik, dokunmatik kontrol
- [x] Karanlık, ruh/odak/alev, gölge, pençe, harita, 2 boss
- [x] Sisli Köprüler bölgesi, çift zıplama, Kök Ana
- [ ] Telefonda test ve his ayarı
- [ ] Derinliğin Kalbi bölgesi, 4. boss, tüccar
- [ ] Takılar ve kıvılcımla alışveriş
- [ ] Google Play iç test

## © Telif

© 2026 Furkan Arda. Tüm hakları saklıdır.
