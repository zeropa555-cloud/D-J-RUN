// ============================================================================
// DÉJÀ RUN · DRAyarlar.cs
// Mekanik: Tüm oyun ayarları tek dosyada (ScriptableObject): boyutlar, hızlar, kamera, ışıklar, her
//          objenin modeli ve ölçeği.
// Neden:   Takımda kod bilmeyen arkadaşların da oyunu kod değiştirmeden ayarlayabilmesi için.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Bütün ayarlar tek yerde
// Dosya: Assets/DejaRun/Resources/DejaRunAyarlar.asset  (üst menü: DÉJÀ RUN > Ayarları Aç)
// Boyutlar, hızlar, kamera, ışıklar ve her objenin modeli / ölçeği / yeri buradan değiştirilir.
// Kod değiştirmeden oyunu ayarlamak için burayı kullan.

[CreateAssetMenu(fileName = "DejaRunAyarlar", menuName = "DÉJÀ RUN/Ayarlar")]
public class DRAyarlar : ScriptableObject
{
    public const string RESOURCES_ADI = "DejaRunAyarlar";

    [Header("Önsezi")]
    [Tooltip("Rehber haritayı kaç saniye ileriden görüyor")]
    public float onseziSuresi = 3f;
    [Tooltip("Önsezi her kaç seviyede bir 1 saniye kısalır (0 = hiç kısalmaz)")]
    public int onseziKisalmaAraligi = 2;
    [Tooltip("Önsezi en fazla bu kadar kısalır")]
    public float onseziEnAz = 1f;
    [Tooltip("Tur başlamadan önceki geri sayım")]
    public float geriSayim = 4f;

    [Header("Harita")]
    [Tooltip("Bir karenin dünya birimindeki boyu")]
    public float kareBoyutu = 2f;
    [Tooltip("1. seviyedeki labirent büyüklüğü (hücre). Seviye arttıkça büyür.")]
    public int baslangicHucre = 5;
    public int enBuyukHucre = 11;
    [Range(0f, 0.6f)] public float tuzakYogunlugu = 0.18f;
    [Range(0f, 0.1f)] public float seviyeBasinaYogunluk = 0.04f;
    [Range(0f, 0.8f)] public float enFazlaYogunluk = 0.42f;

    [Header("Koşucu")]
    public float kosucuHizi = 5f;
    public float kosucuYaricapi = 0.45f;
    [Tooltip("Koşucu kaç saniyede bir yerini gönderiyor")]
    public float konumGondermeAraligi = 0.05f;

    [Header("Koşucu kamerası")]
    [Tooltip("Koşucu tuzakları ancak bu kadar yakındayken görür (metre). Uzaktakileri Rehber söylemeli.")]
    [Range(0f, 10f)] public float tuzakGorusMesafesi = 2.6f;
    [Tooltip("Açıksa koşucu birinci şahıstan (FPS) görür, kapalıysa arkadan / yukarıdan takip kamerası")]
    public bool kosucuFPS = true;
    public float gozYuksekligi = 1.55f;
    [Tooltip("Fare hassasiyeti (derece / piksel)")]
    public float fareHassasiyeti = 0.12f;
    public float fpsGorusAcisi = 75f;
    [Tooltip("FPS'te el feneri: koni açısı ve menzili")]
    public float elFeneriAcisi = 65f;
    public float elFeneriMenzili = 11f;

    [Header("Kamera")]
    [Tooltip("Koşucunun kamerası: koşucuya göre nerede duruyor")]
    public Vector3 kosucuKameraOfset = new Vector3(0f, 9f, -5.5f);
    public float kosucuKameraGorusAcisi = 55f;
    [Tooltip("Rehberin yukarıdan kamerası: harita etrafında boşluk")]
    public float rehberKenarPayi = 1.15f;
    [Tooltip("Menüde arkada dönen harita kamerasının hızı")]
    public float menuKameraHizi = 6f;
    [Tooltip("Menü arkasında dönen harita kaç saniye görünsün, sonra oynanış sahnesine geçer")]
    public float menuYorungeSuresi = 12f;
    [Tooltip("Menüdeki oynanış sahnesi en fazla kaç saniye sürsün")]
    public float menuOynanisEnFazla = 45f;

    [Header("Işık")]
    public Color kosucuOrtamIsigi = new Color(0.025f, 0.025f, 0.04f);
    public Color rehberOrtamIsigi = new Color(0.45f, 0.47f, 0.55f);
    public Color fenerRengi = new Color(1f, 0.85f, 0.6f);
    public float fenerMenzili = 7f;
    public float fenerSiddeti = 3f;
    public float gunesSiddeti = 1.1f;

    [Header("Süre / Can (İş Birliği)")]
    public int baslangicCan = 3;
    public float turSuresiTemel = 50f;
    public float turSuresiSeviyeBasina = 8f;
    public float turSuresiEnFazla = 120f;

    [Header("Modeller (internetten gelenleri buraya sürükle)")]
    public DRModelYuvasi kosucu = new DRModelYuvasi(PrimitiveType.Capsule, new Vector3(0.9f, 1.8f, 0.9f), new Color(1f, 0.55f, 0.15f), 0.4f);
    public DRModelYuvasi duvar = new DRModelYuvasi(PrimitiveType.Cube, new Vector3(2f, 2.2f, 2f), new Color(0.20f, 0.24f, 0.36f));
    public DRModelYuvasi zemin = new DRModelYuvasi(PrimitiveType.Cube, new Vector3(1.94f, 0.4f, 1.94f), new Color(0.32f, 0.33f, 0.36f)) { zemineOturt = false, konumOfset = new Vector3(0f, -0.2f, 0f) };
    public DRModelYuvasi baslangicNoktasi = new DRModelYuvasi(PrimitiveType.Cube, new Vector3(1.6f, 0.05f, 1.6f), new Color(0.25f, 0.5f, 1f), 1.2f);
    [Tooltip("Duvar meşalesi (KayKit torch). Boşsa basit bir çubuk + ateş")]
    public DRModelYuvasi mesale = new DRModelYuvasi(PrimitiveType.Cylinder, new Vector3(0.5f, 0.9f, 0.5f), new Color(0.35f, 0.25f, 0.15f)) { zemineOturt = false };
    [Tooltip("Lobide seçilebilecek karakterler (Disaridan/Karakterler'e eklenenler otomatik girer). 0. sıra: Koşucu yuvasındaki model")]
    public GameObject[] karakterler = new GameObject[0];
    public DRModelYuvasi cikisKapisi = new DRModelYuvasi(PrimitiveType.Cylinder, new Vector3(0.9f, 1.2f, 0.9f), new Color(0.2f, 1f, 0.45f), 2.2f);
    public DRModelYuvasi alev = new DRModelYuvasi(PrimitiveType.Cylinder, new Vector3(1.2f, 2.4f, 1.2f), new Color(1f, 0.45f, 0.05f), 3f);
    public DRModelYuvasi kaya = new DRModelYuvasi(PrimitiveType.Sphere, new Vector3(1.6f, 1.6f, 1.6f), new Color(0.45f, 0.42f, 0.4f));
    public DRModelYuvasi diken = new DRModelYuvasi(PrimitiveType.Cube, new Vector3(1.8f, 0.8f, 1.8f), new Color(0.55f, 0.55f, 0.6f));

    [Header("Tuzak kareleri (sadece Rehber görür)")]
    public Color cokenZeminIzi = new Color(0.42f, 0.27f, 0.15f);
    public Color cokenZeminAktif = new Color(0.9f, 0.15f, 0.1f);
    public Color alevIzi = new Color(0.55f, 0.2f, 0.05f);
    public Color kayaIzi = new Color(0.3f, 0.3f, 0.42f);
    public Color dikenIzi = new Color(0.35f, 0.42f, 0.3f);
    public Color bicakIzi = new Color(0.45f, 0.3f, 0.45f);

    [Header("Animasyon (Asset Kontrol penceresi doldurur)")]
    public RuntimeAnimatorController kosucuAnimator;
    public AnimationClip animBekleme;
    public AnimationClip animKosma;
    public AnimationClip animOlum;
    public AnimationClip animZafer;

    [Header("Arayüz sesleri (Disaridan/Sesler/Arayuz'dan otomatik dolar)")]
    public AudioClip sesUstunde;
    public AudioClip sesTik;
    public AudioClip sesGeri;
    [Range(0f, 1f)] public float arayuzSesSeviyesi = 0.6f;

    [Header("Oyun sesleri (boş bırakırsan kodla üretilir)")]
    [Range(0f, 1f)] public float oyunSesSeviyesi = 0.8f;
    [Tooltip("Tuzak sesleri kaç metreden duyulsun")]
    public float tuzakDuyulmaMesafesi = 9f;
    [Tooltip("Süre bu kadar saniyenin altına inince kalp atışı başlar")]
    public float kalpAtisiSuresi = 15f;
    public AudioClip sesPing, sesAyak, sesAtes, sesKaya, sesDiken, sesCokme, sesKalp;

    [Header("Eşyalar ve özel kareler")]
    [Tooltip("Bu seviyeden itibaren çıkış kilitli, önce anahtar bulunmalı")]
    public int anahtarSeviyesi = 2;
    [Tooltip("Bu seviyeden itibaren bir de SAHTE çıkış olur (sadece Rehber ayırt eder)")]
    public int sahteCikisSeviyesi = 3;
    [Tooltip("Bu seviyeden itibaren koridorlarda açılıp kapanan kapılar olur")]
    public int kapiSeviyesi = 2;
    [Tooltip("Haritadaki pil sayısı (her 2 seviyede +1)")]
    public int pilSayisi = 2;
    [Tooltip("Dolu fener pili kaç saniye dayanır")]
    public float pilSuresi = 55f;
    [Range(0f, 1f)] public float pilDolum = 0.6f;
    [Tooltip("Déjà vu: koşucu turda kaç kez Rehber'in gözünden bakabilir")]
    public int dejavuHakki = 1;
    public float dejavuSuresi = 2f;

    [Header("Görsel")]
    [Tooltip("Her 100 duvar kenarının kaçında meşale olsun")]
    [Range(0f, 30f)] public float mesaleYogunlugu = 7f;
    public int mesaleEnFazla = 22;
    public Color mesaleIsigi = new Color(1f, 0.58f, 0.22f);
    public float mesaleSiddeti = 1.8f;
    public float mesaleMenzili = 5f;
    [Tooltip("Koşucu ekranında kenar kararması, kumlanma, gölge yaklaşınca kırmızılaşma")]
    public bool sinematikEfekt = true;

    [Header("Kovalayan gölge ve saklanma")]
    [Tooltip("Bu seviyeden itibaren labirentte koşucuyu kovalayan bir gölge olur")]
    public int golgeSeviyesi = 3;
    [Tooltip("Tur başladıktan kaç saniye sonra gölge uyanır")]
    public float golgeGecikme = 10f;
    public float golgeHizi = 2.2f;
    [Tooltip("Her seviyede gölge bu kadar hızlanır")]
    public float golgeHizArtisi = 0.15f;
    public float golgeYakalamaMesafesi = 0.9f;
    [Tooltip("Gölgenin nefesi kaç metreden duyulur")]
    public float golgeDuyulmaMesafesi = 12f;
    [Tooltip("Haritadaki saklanma köşesi sayısı")]
    public int saklanmaSayisi = 3;

    [Header("Rehber yol çizimi")]
    [Tooltip("Rehber'in çizdiği yol kaç saniye yerde parlasın")]
    public float yolSuresi = 6f;
    public int yolEnFazlaKare = 40;

    [Header("Hain modu")]
    [Tooltip("Hain modunda toplam kaç tur oynanır")]
    public int hainTurSayisi = 6;
    [Tooltip("Rehber'in bir turda hain olma ihtimali")]
    [Range(0f, 1f)] public float hainOlasiligi = 0.5f;

    [Header("Müzik (boş bırakırsan kodla üretilir)")]
    [Range(0f, 1f)] public float muzikSesSeviyesi = 0.45f;
    public AudioClip muzikMenu, muzikKosucu, muzikRehber;
    [Tooltip("Her seviyede müzik bu kadar hızlanır (1.03 = %3)")]
    public float muzikHizlanma = 0.03f;

    [Header("Zaman mekanikleri")]
    [Tooltip("Bu seviyeden itibaren Rehber'in gördüğü gelecek arada bir BOZULUR (bazı tuzaklar yanlış görünür)")]
    public int kirilmaSeviyesi = 3;
    public int kirilmaSayisi = 2;
    public float kirilmaSuresi = 3.5f;
    [Tooltip("Kırılma anında kaç tuzak yalan söyler")]
    public int kirilmaYalanSayisi = 4;
    [Tooltip("Bu seviyeden itibaren basınç plakası + yankı kapısı olur")]
    public int ekoSeviyesi = 2;
    [Tooltip("Yankı koşucunun kaç saniye gerisinden gelir")]
    public float ekoGecikme = 4f;
    [Tooltip("Zaman çapası: turda kaç kez (ölünce çapada dirilirsin)")]
    public int capaHakki = 1;
    [Tooltip("Çapada dirilince zaman bu kadar ileri atlar (süre azalır)")]
    public float capaCezasi = 10f;

    [Header("Rehber enerjisi ve tuzak dondurma")]
    public float enerjiEnFazla = 100f;
    [Tooltip("Saniyede dolan enerji")]
    public float enerjiDolum = 9f;
    public float isaretMaliyet = 15f, yolMaliyet = 30f, sinyalMaliyet = 8f, dondurMaliyet = 50f;
    [Tooltip("Rehber sağ tıkla bir tuzağı bu kadar saniye dondurur")]
    public float dondurSuresi = 2.5f;
    public float dondurBekleme = 10f;

    [Header("Harita şekli")]
    [Tooltip("Harita kare değil; daire, halka, artı, elmas, L, U, mağara gibi şekillerde olur")]
    public bool haritaSekilleri = true;
    [Tooltip("Bu seviyeden itibaren şekilli haritalar çıkar (öncesi klasik kare)")]
    public int sekilSeviyesi = 2;
    [Tooltip("Şekilli haritalar alan kaybetmesin diye bu kadar büyütülür")]
    public float sekilBuyutme = 1.3f;

    [Header("Haritada yeni şeyler")]
    [Tooltip("Bu seviyeden itibaren Rehber'in göremediği sisli bir bölge olur")]
    public int korNoktaSeviyesi = 2;
    [Tooltip("Bu seviyeden itibaren fenerin çalışmadığı karanlık bir bölge olur")]
    public int karanlikSeviyesi = 3;
    [Tooltip("Bölgelerin yarıçapı (kare)")]
    public int bolgeYaricap = 2;
    [Tooltip("Bu seviyeden itibaren inip kalkan duvarlar olur (kısa yollar açar)")]
    public int kayanDuvarSeviyesi = 4;
    public int kayanDuvarSayisi = 3;
    [Tooltip("Koşucunun turda bırakabileceği ışık kristali sayısı")]
    public int kristalSayisi = 3;

    [Header("Hain modu: suçlama ve sahte işaret")]
    [Tooltip("Koşucu haini doğru suçlarsa alacağı puan")]
    public int suclamaOdul = 2;
    [Tooltip("Yanlış suçlarsa kaybedeceği puan (Rehber +1 alır)")]
    public int suclamaCeza = 1;

    [Header("Ekip (ana menü > EKİP ekranı)")]
    public string ekipSes = "ALİ";
    public string ekipKod = "KEOS  &  ALPARSLAN";
    public string ekipAsset = "EREN";
    [TextArea(2, 4)] public string ekipNot = "Sınıf projesi  ·  Unity 6  ·  Netcode for GameObjects  ·  URP";

    [Header("Rehber işaretleri")]
    [Tooltip("Rehber'in koyduğu işaret kaç saniye görünsün")]
    public float isaretSuresi = 3.5f;
    [Tooltip("İki işaret arası en az bekleme (spam olmasın)")]
    public float isaretAraligi = 0.3f;

    [Header("Malzemeler (Kurulum otomatik bağlar, dokunma)")]
    public Material normalMalzeme;
    public Material isikliMalzeme;
    [Tooltip("Ateş parçacıklarının malzemesi (Kurulum otomatik oluşturur)")]
    public Material parcacikMalzeme;

#if UNITY_EDITOR
    // Ayarlar değişince editördeki önizleme kendini yenilesin
    public static event System.Action Degisti;
    void OnValidate() => Degisti?.Invoke();
#endif

    // ------------------------------------------------------------------
    static DRAyarlar aktif;

    /// Oyunun her yerinden ayarlara ulaşmak için: DRAyarlar.Al()
    public static DRAyarlar Al()
    {
        if (aktif == null) aktif = Resources.Load<DRAyarlar>(RESOURCES_ADI);
        if (aktif == null)
        {
            Debug.LogWarning("[DÉJÀ RUN] Ayarlar dosyası yok, varsayılanlar kullanılıyor. (DÉJÀ RUN > Kurulum)");
            aktif = CreateInstance<DRAyarlar>();
        }
        return aktif;
    }

    public int HucreSayisi(int zorluk) => Mathf.Clamp(baslangicHucre - 1 + zorluk, baslangicHucre, enBuyukHucre);
    public float Yogunluk(int zorluk) => Mathf.Min(tuzakYogunlugu + seviyeBasinaYogunluk * (zorluk - 1), enFazlaYogunluk);
    public float TurSuresi(int zorluk) => Mathf.Min(turSuresiTemel + turSuresiSeviyeBasina * zorluk, turSuresiEnFazla);

    // Seviyeye göre Rehber kaç saniye ileriyi görür (Seviye 1-2: 3 sn, 3-4: 2 sn, 5+: 1 sn)
    public float Onsezi(int seviye)
    {
        if (onseziKisalmaAraligi <= 0) return onseziSuresi;
        float kisalma = Mathf.Floor((Mathf.Max(1, seviye) - 1) / (float)onseziKisalmaAraligi);
        return Mathf.Max(onseziEnAz, onseziSuresi - kisalma);
    }
}
