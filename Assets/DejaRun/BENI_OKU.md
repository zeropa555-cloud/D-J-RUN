# DÉJÀ RUN

Rehber geleceği görür, koşucu karanlıkta koşar.

## İlk kurulum
1. Unity açılınca **DÉJÀ RUN Kurulum** penceresi kendiliğinden açılır.
   (Açılmazsa: üst menü **DÉJÀ RUN > Kurulum**)
2. **HEPSİNİ KUR** butonuna bas. Paketler, TextMesh Pro, Türkçe font, ayarlar, sahne ve menü sırayla kurulur.
3. Online (oda kodu) için proje Unity Cloud'a bağlı olmalı: **Edit > Project Settings > Services**.
   LAN bunsuz da çalışır.

## Üst menü: DÉJÀ RUN
| Menü | Ne işe yarar |
|---|---|
| Kurulum | Eksik olanları kurar |
| Ayarları Aç | Bütün boyutlar, hızlar, kamera, ışık, modeller (DejaRunAyarlar) |
| Asset Kontrol | İnternetten gelen modelleri kontrol et, yuvaya ata, sahnede önizle, animator kur |
| Kod Güncelle (Ctrl+Shift+U) | Yeni kodu yapıştır ya da `Assets/_Yeni` klasörüne sürükle, eski dosyanın yerine geçer |
| Sahneyi + Menüyü Kur | Oyun sahnesini ve menüyü baştan kurar |
| Fontu Düzelt (Türkçe) | Türkçe harfler kare çıkarsa |
| Test İçin Build Al | İki oyunculu test için .exe çıkarır |

## İnternetten asset eklemek
`Assets/DejaRun/Disaridan` altındaki doğru klasöre sürükle:
- **Karakterler/** → Humanoid yapılır
- **Animasyonlar/** → Humanoid, idle/run/walk döngü yapılır
- **Modeller/** → duvar, kaya, kapı...
- **Dokular/**, **Sesler/**, **Muzik/**

Sonra **DÉJÀ RUN > Asset Kontrol** → modeli **Yuvaya ata** → **Sahnede Önizle** ile boyutuna bak.

## İki kişi test
**Window > Multiplayer > Multiplayer Play Mode** → bir sanal oyuncu aç. Biri HOST/ODA KUR, diğeri KATIL.

## Klasörler
- `Kod/` oyun kodları, `Kod/Editor/` editör araçları
- `Resources/DejaRunAyarlar.asset` ayarlar
- `Sahneler/DejaRun.unity` oyun sahnesi
- `Disaridan/` internetten gelenler
