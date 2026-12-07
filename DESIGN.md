# FENERCİ — Tasarım Belgesi

Hollow Knight tarzı, 2D, **Android öncelikli**, karanlık atmosferli bir metroidvania. Unity 6 (6000.6.9f1).
Hedef: mobilde eksik olan "Hollow Knight hissini" dokunmatik kontrollerle sunmak.

## Konsept
Batmış bir yeraltı şehri olan **Solgun Derinlik**'te pelerinli, fenerli küçük bir figür.
Fener her yerde: tek ışık kaynağın o; kayıt noktaları fener direği; can göstergesi fener alevleri.
**Ton:** Ürpertici ama kan/vahşet yok. 12+.

## Çekirdek mekanikler
| Mekanik | Nasıl çalışır |
|---|---|
| Karanlık | Fener çevrende ~26 px'i tam aydınlatır, ~150 px'te simsiyah. Fener direkleri, eşyalar, düşman gözleri karanlıkta ışık noktası olarak görünür. |
| Katana | Yana / yukarı / aşağı. Aşağı vuruşla düşman ve dikenden sekme (pogo). |
| Ruh ve odak | Her isabet +11 ruh (en fazla 99). ODAK'ı **basılı tut**: 33 ruhla 1 can. **Kısa bas**: 33 ruhla fener alevi (2 hasar, kalkan deler). |
| Gölge | Ölünce bütün kıvılcımlar ölünen yerde gölgende kalır. Gölgeni yenersen geri gelir. Bir daha ölürsen eskisi kaybolur. |
| Atılma | Bekçi'yi yenince. Havada bir kez. |
| Tırmanma Pençesi | Pençe Mağarası'nda. Havada duvara doğru bas: tutunur, yavaşça kayarsın. ZIPLA: duvardan sekersin. |
| Alev parçası | 2 parça = +1 can alevi (en fazla 9). |
| Fener yağı | Her biri ışık alanını %22 büyütür. |
| Harita | Gezilen odalar, fener direkleri, sen ve gölgen. Sağ üstteki "Harita" veya M. |

## Dünya (12 oda)
```
                                                                         [ Kökün Yatağı — BOSS: Kök Ana ]
                       [ Sessiz Kule ]══(kanat)══[ Sisli Köprüler ]══[ Rüzgâr ]
                       [BOSS: Gözcü  ]            (uçurum, çöken taş)   [ Kemeri ]
                              ║ (pençe)                                     ║ tek yönlü iniş
[Unutulmuş]──[Solgun Kapı]──[ Fısıltı Kavşağı ]──[ Taş Bahçe ]──[ Yankı  ]──[ Pençe   ]
 (atılma)                                                       [ Kuyusu ]  [ Mağarası]
                      [ Bekçinin Odası ]──[ Boğulmuş Salon ]──[         ]
                       BOSS: Solgun Bekçi
```
- Odalar dünya koordinatında yan yana dizilir. Kenardan çıkınca komşu odada aynı noktadan devam edilir.
- İlerleme (doğrulayıcıyla kontrol edildi): yeteneksiz 7 oda → atılma +1 → pençe +1 (kule) → kanat +3 (yeni bölge).
- Sisli Köprüler'in altı dipsiz: düşen 1 can kaybeder, son güvenli zemine döner.
- Kırılabilir duvarlar (`%`): 3 vuruşta kırılır, kalıcıdır. İnce çatlaklar ipucu verir.
- Çöken taşlar (`~`): basınca sallanır, 0.45 sn sonra düşer, 3 sn sonra geri gelir.
- Doğrulama: `Prototip~/araclar/RoomCheck` (Unity dışında çalışır). Kapı hizası, çakışma, zemin ve kaba erişilebilirlik testi.

## Düşmanlar
| Ad | Davranış | Can |
|---|---|---|
| Sürüngen | Zeminde gidip gelir | 3 |
| Uçan Göz | Yaklaşınca kovalar | 2 |
| Sıçrayan | Aralıklarla üstüne atlar | 2 |
| Kalkanlı Muhafız | Önden yan vuruşları engeller; mızrak hamlesi. Arkadan, üstten, hamle sonrası ya da alevle vurulur. | 5 |
| Gölge | Ölümünden kalan; süzülür, atılır | 6 |
| Tükürgen | Yerinden kıpırdamaz, menzile girince tohum tükürür | 3 |
| Dalgıç | Tavanda asılı uyur; altından geçince pike yapar, sonra yerine döner | 2 |

## Bosslar
**Solgun Bekçi** (22 can): uzun boylu, maskeli, tepesi fenerli asalı bekçi.
- Asa savurma (geniş yay)
- Sıçrayıp ezme + iki yana şok dalgası
- Yarı canın altında: tavandan işaretli kor yağmuru

**Kule Gözcüsü** (26 can): kulenin tepesinde uyuyan dev, tek gözlü güve. Uçar.
- Çapraz dalış
- 3'lü ışık küresi yelpazesi
- Yarı canın altında: **Karartma**, fenerin ışığını birkaç saniye yarıya indirir ve küre halkası yollar
- Ödül: **Güve Kanatları** (çift zıplama)

**Kök Ana** (30 can): Derinliği ayakta tutan köklerin dev soğanı. Yarı gömülü yaşar.
- Gömülüp tümsek olarak oyuncunun altına ilerler, toprak titreyince fırlar (gömülüyken vurulamaz)
- Yaya doğru 5 tohum fırlatır
- Yerde ışık işaretleri, ardından kök dikenleri (arenadaki platformlar kaçış yeri)
- Yarı canın altında: daha çok diken, çıkıştan sonra tohum

## Özgünlük ve telif
Mekanikler telifle korunmaz. Karakter, isimler, görseller, sesler ve müzik tamamen özgün ve kodla üretiliyor.
Can göstergesi maske değil fener alevi. Para birimi kıvılcım, kayıt noktası fener direği.

## Yeni içerik eklemek
- **Oda:** `RoomDefs.Build()` içine `Add(id, wx, wy, grid, palet)` ekle. Açıklıklar komşu odayla aynı dünya karesine denk gelmeli. Sonra RoomCheck'i çalıştır.
- **Yaratık:** `Enemies.cs` içinde `Enemy`'den türet, `Art.cs`'ye sprite, `Room.SpawnEnts`'e `case`.
- **Boss:** `BossBase`'den türet (bkz. `Warden.cs`). Odaya `boss` ve `gate` karoları ver.
- **Eşya:** `Item("shard"|"oil"|"dash"|"claw", id, x, y)`.

## Yol haritası
1. ✅ Hareket, katana, menüler, ayarlar, müzik, dokunmatik kontrol
2. ✅ Karanlık, ruh/odak/alev, gölge, pençe, 9 oda, 2 boss, harita
3. ✅ Sisli Köprüler (3 oda), çift zıplama, kırılabilir duvar, çöken taş, 2 yaratık, Kök Ana
4. Telefonda test ve his ayarı
5. Derinliğin Kalbi bölgesi, 4. boss, oyundaki tüccar
5. Takılar (charm) ve kıvılcımla alışveriş
6. Play Store iç test
