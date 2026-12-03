// ============================================================================
// DÉJÀ RUN · DRProfil.cs
// Mekanik: Oyuncu profili: istatistikler, başarımlar, XP, level ve rütbe (PlayerPrefs'te).
// Neden:   Tekrar oynamaya sebep vermek ve kozmetik açılımlarını bağlamak için.
// ============================================================================

using System;
using UnityEngine;

// DÉJÀ RUN - Oyuncu profili: istatistikler ve başarımlar (bu bilgisayarda, PlayerPrefs'te)
public static class DRProfil
{
    const string K = "dr_p_";

    // ---------------------------------------------------------------- ad
    public static string Ad
    {
        get => PlayerPrefs.GetString(K + "ad", "OYUNCU");
        set
        {
            var s = (value ?? "").Trim().ToUpperInvariant();
            if (s.Length > 14) s = s.Substring(0, 14);
            if (s.Length == 0) s = "OYUNCU";
            PlayerPrefs.SetString(K + "ad", s);
            PlayerPrefs.Save();
        }
    }

    // ---------------------------------------------------------------- sayaçlar
    public static int Al(string ad) => PlayerPrefs.GetInt(K + ad, 0);
    public static void Ekle(string ad, int n = 1) => PlayerPrefs.SetInt(K + ad, Al(ad) + n);
    public static float Sure => PlayerPrefs.GetFloat(K + "sure", 0f);

    public static int Oyun => Al("oyun");
    public static int Tur => Al("tur");
    public static int Kacis => Al("kacis");
    public static int Olum => Al("olum");
    public static int KosucuTur => Al("kosucuTur");
    public static int RehberTur => Al("rehberTur");
    public static int Saklanma => Al("saklanma");
    public static int Yol => Al("yol");
    public static int Isaret => Al("isaret");
    public static int OlumSebebi(int i) => Al("olumSebep" + i);

    public static readonly string[] SebepAdlari =
        { "Çöken zemin", "Alev", "Kaya", "Diken", "Bıçak", "Sahte çıkış", "Gölge" };

    public static string EnCokOldugun()
    {
        int en = -1, sayi = 0;
        for (int i = 0; i < SebepAdlari.Length; i++)
            if (OlumSebebi(i) > sayi) { sayi = OlumSebebi(i); en = i; }
        return en < 0 ? "—" : $"{SebepAdlari[en]} ({sayi})";
    }

    public static void OyunBasladi()
    {
        Ekle("oyun");
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------------- başarımlar
    public class Basarim
    {
        public string id, ad, aciklama, ikon;
        public Basarim(string id, string ad, string aciklama, string ikon) { this.id = id; this.ad = ad; this.aciklama = aciklama; this.ikon = ikon; }
    }

    public static readonly Basarim[] Basarimlar =
    {
        new Basarim("ilkKacis", "İLK KAÇIŞ", "Koşucuyken çıkışa ulaş.", "exitLeft"),
        new Basarim("hizli", "ŞİMŞEK", "20 saniyeden kısa sürede çık.", "fastForward"),
        new Basarim("pilsiz", "KARANLIKTA DOĞDUM", "Hiç pil toplamadan çık.", "power"),
        new Basarim("golge", "GÖLGEDEN KAÇAN", "Gölgenin olduğu bir turda çık.", "exitRight"),
        new Basarim("saklan", "NEFESİNİ TUT", "Gölgeden toplam 3 kez saklan.", "pause"),
        new Basarim("dejavusuz", "ÖNSEZİYE GEREK YOK", "Seviye 3+ turda déjà vu kullanmadan çık.", "star"),
        new Basarim("seviye5", "DERİNLERE", "5. seviyeyi geç.", "leaderboardsComplex"),
        new Basarim("kahin", "KÂHİN", "Rehberken 5 kez koşucuyu çıkışa ulaştır.", "medal1"),
        new Basarim("haritaci", "HARİTACI", "Toplam 20 yol çiz.", "menuGrid"),
        new Basarim("hainAvci", "HAİN AVCISI", "Rehber hainken yine de çık.", "target"),
        new Basarim("kusursuzHain", "KUSURSUZ HAİN", "Hain Rehberken koşucuyu tuzağa düşür.", "warning"),
        new Basarim("olumsuz", "ÖLÜMSÜZ DEĞİLSİN", "Toplam 10 kez öl.", "cross"),
    };

    public static event Action<Basarim> BasarimAcildi;

    public static bool Acik(string id) => PlayerPrefs.GetInt(K + "b_" + id, 0) == 1;

    public static int AcikSayisi
    {
        get
        {
            int n = 0;
            foreach (var b in Basarimlar) if (Acik(b.id)) n++;
            return n;
        }
    }

    static int turBasarim; // TurBitti sırasında açılan başarım sayısı (XP için)

    static void Ac(string id)
    {
        if (Acik(id)) return;
        PlayerPrefs.SetInt(K + "b_" + id, 1);
        turBasarim++;
        foreach (var b in Basarimlar)
            if (b.id == id) { BasarimAcildi?.Invoke(b); break; }
    }

    public static void Sifirla()
    {
        foreach (var k in new[] { "oyun", "tur", "kacis", "olum", "kosucuTur", "rehberTur", "saklanma", "yol", "isaret", "rehberZafer", "sure", "xp" })
            PlayerPrefs.DeleteKey(K + k);
        for (int i = 0; i < SebepAdlari.Length; i++) PlayerPrefs.DeleteKey(K + "olumSebep" + i);
        foreach (var b in Basarimlar) PlayerPrefs.DeleteKey(K + "b_" + b.id);
        PlayerPrefs.SetInt(K + "xp", 0);
        SonKazanc = default;
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------------- tur sonu
    public struct TurOzeti
    {
        public bool kosucu;          // bu bilgisayardaki oyuncu bu tur koşucu muydu
        public int sonuc;            // 0 = çıkış, 1 = öldü, 2 = süre doldu
        public int sebep;            // ölüm sebebi
        public float sure;
        public int seviye;
        public bool hainTuru, rehberHaindi, golgeVardi, dejavuKullandi;
        public int pil, isaret, yol, sinyal, saklanma, tuzakGecis;
    }

    public static void TurBitti(TurOzeti o)
    {
        int eskiXP = XP;
        turBasarim = 0;
        Ekle("tur");
        Ekle(o.kosucu ? "kosucuTur" : "rehberTur");
        PlayerPrefs.SetFloat(K + "sure", Sure + Mathf.Max(0f, o.sure));

        if (o.sonuc == 0)
        {
            Ekle("kacis");
            if (o.kosucu)
            {
                Ac("ilkKacis");
                if (o.sure < 20f) Ac("hizli");
                if (o.pil == 0) Ac("pilsiz");
                if (o.golgeVardi) Ac("golge");
                if (!o.dejavuKullandi && o.seviye >= 3) Ac("dejavusuz");
                if (o.hainTuru && o.rehberHaindi) Ac("hainAvci");
            }
            else
            {
                Ekle("rehberZafer");
                if (Al("rehberZafer") >= 5) Ac("kahin");
            }
            if (o.seviye >= 5) Ac("seviye5");
        }
        else if (o.sonuc == 1)
        {
            Ekle("olum");
            if (o.sebep >= 0 && o.sebep < SebepAdlari.Length) Ekle("olumSebep" + o.sebep);
            if (!o.kosucu && o.hainTuru && o.rehberHaindi) Ac("kusursuzHain");
            if (Olum >= 10) Ac("olumsuz");
        }

        if (o.kosucu) Ekle("saklanma", o.saklanma);
        else { Ekle("yol", o.yol); Ekle("isaret", o.isaret); }
        if (Saklanma >= 3) Ac("saklan");
        if (Yol >= 20) Ac("haritaci");
        XPVer(o, eskiXP);
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------------- LEVEL / XP
    // Her tur XP kazandırır. Level atladıkça rütbe yükselir, yeni karakterler açılır.
    public const int MaksLevel = 30;

    // lv'den lv+1'e geçmek için gereken XP
    public static int GerekenXP(int lv) => 100 + 50 * lv;   // LV 0 → 1: 100 XP

    public static int XP
    {
        get
        {
            // Eski kayıtlardan geçiş: level sistemi gelmeden önce oynanmış turlar boşa gitmesin
            if (!PlayerPrefs.HasKey(K + "xp"))
                PlayerPrefs.SetInt(K + "xp", Tur * 20 + Kacis * 60 + AcikSayisi * 50);
            return PlayerPrefs.GetInt(K + "xp", 0);
        }
    }

    // Toplam XP'den level, o leveldeki ilerleme ve gereken XP
    public static int LevelHesapla(int xp, out int ilerleme, out int gereken)
    {
        int lv = 0;
        while (lv < MaksLevel && xp >= GerekenXP(lv)) { xp -= GerekenXP(lv); lv++; }
        gereken = lv >= MaksLevel ? 0 : GerekenXP(lv);
        ilerleme = lv >= MaksLevel ? 0 : xp;
        return lv;
    }

    public static int LevelHesapla(int xp) => LevelHesapla(xp, out _, out _);
    public static float Oran(int xp)
    {
        LevelHesapla(xp, out int i, out int g);
        return g <= 0 ? 1f : (float)i / g;
    }

    public static int Level => LevelHesapla(XP);

    static readonly int[] RutbeLv = { 0, 3, 6, 10, 14, 19, 24, 30 };
    static readonly string[] RutbeAd = { "ÇAYLAK", "GEZGİN", "İZCİ", "KAŞİF", "YOL BULUCU", "KÂHİN", "ZAMAN BÜKÜCÜ", "DÉJÀ USTASI" };

    public static string Rutbe(int lv)
    {
        string r = RutbeAd[0];
        for (int i = 0; i < RutbeLv.Length; i++) if (lv >= RutbeLv[i]) r = RutbeAd[i];
        return r;
    }

    // Bir sonraki rütbe hangi levelde (yoksa -1)
    public static int SonrakiRutbeLv(int lv)
    {
        foreach (int r in RutbeLv) if (r > lv) return r;
        return -1;
    }

    // Karakter kilitleri: 0. karakter hep açık, sonrakiler levelle açılır
    static readonly int[] KarakterLv = { 0, 2, 4, 6, 9, 12 };
    public static int KarakterLeveli(int i) =>
        i <= 0 ? 0 : i < KarakterLv.Length ? KarakterLv[i] : Mathf.Min(MaksLevel, 12 + 3 * (i - KarakterLv.Length + 1));
    public static bool KarakterAcik(int i) => Level >= KarakterLeveli(i);

    public static event Action<int> LevelAtladi; // yeni level

    public struct Kazanc
    {
        public int toplam, eskiXP, eskiLv, yeniLv;
        public string satirlar;   // "Kaçış +60  ·  Seviye 3 +30 ..."
        public bool gecerli;
    }
    public static Kazanc SonKazanc { get; private set; }

    static void XPVer(TurOzeti o, int eskiXP)
    {
        var parca = new System.Text.StringBuilder();
        int toplam = 0;
        void Ekle_(string ad, int xp)
        {
            if (xp <= 0) return;
            toplam += xp;
            if (parca.Length > 0) parca.Append("  ·  ");
            parca.Append(ad).Append(" <color=#FFB020>+").Append(xp).Append("</color>");
        }

        Ekle_("Tur", 20);
        bool hainBen = !o.kosucu && o.hainTuru && o.rehberHaindi;
        if (o.sonuc == 0 && !hainBen)
        {
            if (o.kosucu) Ekle_("Kaçış", 60);
            else Ekle_("Kurtarış", 50);
            Ekle_($"Seviye {o.seviye}", 10 * Mathf.Max(0, o.seviye));
            if (o.kosucu && o.sure > 0f && o.sure < 30f) Ekle_("Hız", 20);
            if (o.kosucu && !o.dejavuKullandi && o.seviye >= 2) Ekle_("Önsezisiz", 15);
            if (o.kosucu && o.hainTuru && o.rehberHaindi) Ekle_("Haine rağmen", 40);
        }
        if (hainBen && o.sonuc == 1) Ekle_("Hain zaferi", 70);
        if (o.kosucu) Ekle_("Saklanma", 5 * o.saklanma);
        else Ekle_("Rehberlik", Mathf.Min(15, 3 * o.yol) + Mathf.Min(10, o.isaret + o.sinyal));
        Ekle_("Başarım", 50 * turBasarim);

        int eskiLv = LevelHesapla(eskiXP);
        PlayerPrefs.SetInt(K + "xp", eskiXP + toplam);
        int yeniLv = LevelHesapla(eskiXP + toplam);
        SonKazanc = new Kazanc { toplam = toplam, eskiXP = eskiXP, eskiLv = eskiLv, yeniLv = yeniLv, satirlar = parca.ToString(), gecerli = true };
        for (int lv = eskiLv + 1; lv <= yeniLv; lv++) LevelAtladi?.Invoke(lv);
    }

    public static string SureYazisi(float sn)
    {
        int d = Mathf.FloorToInt(sn / 60f);
        return d >= 60 ? $"{d / 60} sa {d % 60} dk" : $"{d} dk {Mathf.FloorToInt(sn % 60f)} sn";
    }
}
