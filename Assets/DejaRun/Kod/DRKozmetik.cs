// ============================================================================
// DÉJÀ RUN · DRKozmetik.cs
// Mekanik: Level ile açılan kozmetikler: Koşucu'nun fener ışığı ve Rehber'in işaret/yol rengi;
//          lobide arkadaşa da gönderilir.
// Neden:   İlerlemenin görünür bir ödülü olsun ve Koşucu, Rehber'in rengini tanısın diye.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Level ile açılan kozmetikler: koşucunun fener ışığı ve rehberin işaret / yol rengi.
// Seçim bu bilgisayarda saklanır, lobide arkadaşa da gider (rehberin rengini koşucu görür).
public static class DRKozmetik
{
    public struct Secenek
    {
        public string ad;
        public Color renk;
        public int lv;
        public Secenek(string ad, Color renk, int lv) { this.ad = ad; this.renk = renk; this.lv = lv; }
    }

    public static readonly Secenek[] Fener =
    {
        new Secenek("SICAK ALEV", new Color(1f, 0.85f, 0.6f), 0),
        new Secenek("AY IŞIĞI", new Color(0.7f, 0.85f, 1f), 3),
        new Secenek("ZÜMRÜT", new Color(0.45f, 1f, 0.6f), 5),
        new Secenek("KIZIL", new Color(1f, 0.42f, 0.36f), 8),
        new Secenek("MOR SİS", new Color(0.78f, 0.55f, 1f), 12),
        new Secenek("ALTIN", new Color(1f, 0.78f, 0.25f), 16),
    };

    public static readonly Secenek[] Isaret =
    {
        new Secenek("CAMGÖBEĞİ", new Color(0.22f, 0.88f, 1f), 0),
        new Secenek("KEHRİBAR", new Color(1f, 0.69f, 0.13f), 2),
        new Secenek("NEON YEŞİL", new Color(0.35f, 1f, 0.5f), 4),
        new Secenek("PEMBE", new Color(1f, 0.4f, 0.75f), 7),
        new Secenek("MOR", new Color(0.65f, 0.45f, 1f), 10),
        new Secenek("BEYAZ", new Color(0.95f, 0.97f, 1f), 15),
    };

    public static bool Acik(Secenek s) => DRProfil.Level >= s.lv;

    static int Oku(string ad, Secenek[] dizi)
    {
        int i = PlayerPrefs.GetInt("dr_k_" + ad, 0);
        return i >= 0 && i < dizi.Length && Acik(dizi[i]) ? i : 0; // kilitliyse (profil sıfırlandıysa) varsayılan
    }

    public static int FenerSecili
    {
        get => Oku("fener", Fener);
        set { PlayerPrefs.SetInt("dr_k_fener", Mathf.Clamp(value, 0, Fener.Length - 1)); PlayerPrefs.Save(); }
    }

    public static int IsaretSecili
    {
        get => Oku("isaret", Isaret);
        set { PlayerPrefs.SetInt("dr_k_isaret", Mathf.Clamp(value, 0, Isaret.Length - 1)); PlayerPrefs.Save(); }
    }

    public static Color FenerRengi => FenerSecili == 0 ? DRAyarlar.Al().fenerRengi : Fener[FenerSecili].renk;

    // Ağa giden paket: fener | işaret << 8
    public static int Paket => FenerSecili | (IsaretSecili << 8);
    public static int PaketIsaret(int paket) => Mathf.Clamp((paket >> 8) & 0xFF, 0, Isaret.Length - 1);
    public static Color IsaretRengi(int i) => Isaret[Mathf.Clamp(i, 0, Isaret.Length - 1)].renk;

    // Bu levelde açılan kozmetikler (level atlama bildirimi için)
    public static string LevelleAcilan(int lv)
    {
        foreach (var s in Fener) if (s.lv == lv && lv > 0) return $"Yeni fener rengi: {s.ad}";
        foreach (var s in Isaret) if (s.lv == lv && lv > 0) return $"Yeni işaret rengi: {s.ad}";
        return "";
    }
}
