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
}
