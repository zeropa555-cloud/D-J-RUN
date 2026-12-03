// ============================================================================
// DÉJÀ RUN · DRTercihler.cs
// Mekanik: Oyuncunun bilgisayarındaki tercihler ve rekorlar: ses, hassasiyet, eğitim ipuçları, renk
//          körü modu.
// Neden:   Proje ayarlarına dokunmadan oyuncuya kişisel çarpanlar vermek; renk körü modu tuzakları
//          renk yerine şekille de ayırt ettirir.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Oyuncunun kendi bilgisayarındaki tercihleri ve rekorları (PlayerPrefs'te saklanır)
// Ayarlar menüsü buraya yazar. DRAyarlar (proje ayarları) değişmez, bunlar onların ÇARPANI.
public static class DRTercihler
{
    const string GENEL = "dr_genelSes", ARAYUZ = "dr_arayuzSes", FARE = "dr_fare", TAM = "dr_tamEkran";
    const string MUZIK = "dr_muzikSes", IPUCU = "dr_ipuclari";

    public static float MuzikSes
    {
        get => PlayerPrefs.GetFloat(MUZIK, 0.7f);
        set => PlayerPrefs.SetFloat(MUZIK, Mathf.Clamp01(value));
    }

    // Oyunun ilk turlarında ekrana çıkan eğitim ipuçları
    public static bool Ipuclari
    {
        get => PlayerPrefs.GetInt(IPUCU, 1) == 1;
        set => PlayerPrefs.SetInt(IPUCU, value ? 1 : 0);
    }
    const string R_SEVIYE = "dr_rekorSeviye", R_SURE = "dr_rekorSure";

    // Renk körü modu: tuzak renkleri ayırt edilmesi kolay renklere döner, üstlerine şekil konur
    public static bool RenkKoru
    {
        get => PlayerPrefs.GetInt("dr_renkKoru", 0) == 1;
        set { PlayerPrefs.SetInt("dr_renkKoru", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static float GenelSes
    {
        get => PlayerPrefs.GetFloat(GENEL, 1f);
        set { PlayerPrefs.SetFloat(GENEL, Mathf.Clamp01(value)); AudioListener.volume = GenelSes; }
    }

    public static float ArayuzSes
    {
        get => PlayerPrefs.GetFloat(ARAYUZ, 1f);
        set => PlayerPrefs.SetFloat(ARAYUZ, Mathf.Clamp01(value));
    }

    public static float FareCarpani
    {
        get => PlayerPrefs.GetFloat(FARE, 1f);
        set => PlayerPrefs.SetFloat(FARE, Mathf.Clamp(value, 0.2f, 3f));
    }

    public static bool TamEkran
    {
        get => PlayerPrefs.GetInt(TAM, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(TAM, value ? 1 : 0);
            Uygula();
        }
    }

    // ---- rekorlar
    public static int RekorSeviye => PlayerPrefs.GetInt(R_SEVIYE, 0);
    public static float RekorSure => PlayerPrefs.GetFloat(R_SURE, 0f);
    public static bool YeniRekor { get; private set; }
    public static int YeniRekorTur { get; private set; } = -1;

    // Çıkışa ulaşılınca: kaçıncı seviye geçildi, kaç saniyede
    public static void CikisKaydet(int seviye, float sure, int tur)
    {
        bool yeni = false;
        if (seviye > RekorSeviye) { PlayerPrefs.SetInt(R_SEVIYE, seviye); yeni = true; }
        if (sure > 0f && (RekorSure <= 0f || sure < RekorSure)) { PlayerPrefs.SetFloat(R_SURE, sure); yeni = true; }
        PlayerPrefs.Save();
        YeniRekor = yeni;
        YeniRekorTur = yeni ? tur : -1;
    }

    public static string RekorYazisi()
    {
        if (RekorSeviye <= 0) return "REKOR  ·  henüz yok, ilk sen kır!";
        return $"REKOR  ·  SEVİYE {RekorSeviye}  ·  EN HIZLI ÇIKIŞ {RekorSure:0.0} SN";
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Basla()
    {
        YeniRekor = false;
        YeniRekorTur = -1;
        AudioListener.volume = GenelSes;
        if (!Application.isEditor) Uygula();
    }

    static void Uygula()
    {
        if (Application.isEditor) return; // editörde pencere modunu bozma
        if (TamEkran)
            Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
        else
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
    }
}
