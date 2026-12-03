// ============================================================================
// DÉJÀ RUN · DRDil.cs
// Mekanik: Dil desteği: kaynak Türkçe, Resources/DRDil.txt tablosundan 9 dile çeviri; metinler
//          parça parça çevrilir, zengin metin etiketleri korunur.
// Neden:   Oyunu itch.io'da farklı dillerde oynanabilir yapmak; her yazıya ayrı anahtar vermeden
//          çevirmek için.
// ============================================================================

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

// DÉJÀ RUN - Dil desteği. Kaynak dil Türkçe; Resources/DRDil.txt tablosu (TR → 9 dil).
// Metinler parça parça çevrilir: zengin metin etiketleri korunur, "·", "/", ":" ve çift boşluk
// ayraçtır, sayılar {0} olarak eşleşir. {s} içeren satırlar şablondur (isim, kod vb.).
// DRCeviri bileşeni sahnedeki tüm TMP metinlerine otomatik eklenir.
public static class DRDil
{
    public const int TR = 0, EN = 1, ZH = 2, RU = 3, ES = 4, PT = 5, DE = 6, FR = 7, JA = 8, KO = 9;
    public const int SAYI = 10;
    static readonly string[] adlar =
        { "TÜRKÇE", "ENGLISH", "简体中文", "РУССКИЙ", "ESPAÑOL", "PORTUGUÊS (BR)", "DEUTSCH", "FRANÇAIS", "日本語", "한국어" };
    const string ANAHTAR = "dr_dil";

    public static event Action Degisti;
    static int secili = -1;

    public static int Secili
    {
        get
        {
            if (secili < 0) secili = Mathf.Clamp(PlayerPrefs.GetInt(ANAHTAR, Varsayilan()), 0, SAYI - 1);
            return secili;
        }
        set
        {
            value = ((value % SAYI) + SAYI) % SAYI;
            if (value == Secili) return;
            secili = value;
            PlayerPrefs.SetInt(ANAHTAR, value);
            PlayerPrefs.Save();
            onbellek.Clear();
            DRDilYoneticisi.FontlariAyarla();
            Degisti?.Invoke();
        }
    }

    public static string Ad(int d) => adlar[Mathf.Clamp(d, 0, SAYI - 1)];
    public static void Sonraki() => Secili = Secili + 1;
    public static bool CJK => Secili == ZH || Secili == JA || Secili == KO;

    static int Varsayilan()
    {
        switch (Application.systemLanguage)
        {
            case SystemLanguage.Turkish: return TR;
            case SystemLanguage.Chinese:
            case SystemLanguage.ChineseSimplified:
            case SystemLanguage.ChineseTraditional: return ZH;
            case SystemLanguage.Russian: return RU;
            case SystemLanguage.Spanish: return ES;
            case SystemLanguage.Portuguese: return PT;
            case SystemLanguage.German: return DE;
            case SystemLanguage.French: return FR;
            case SystemLanguage.Japanese: return JA;
            case SystemLanguage.Korean: return KO;
            default: return EN;
        }
    }

    // ------------------------------------------------------------------ tablo
    struct Sablon { public Regex rx; public bool[] yaziMi; public string[] ceviri; }

    static Dictionary<string, string[]> tablo;
    static List<Sablon> sablonlar;
    static readonly Dictionary<string, string> onbellek = new Dictionary<string, string>();

    static readonly Regex ETIKET = new Regex(@"(<[^>]*>)", RegexOptions.Compiled);
    static readonly Regex AYRAC = new Regex(@"(\s*[·|•:/\-—–]\s+|\s+[·|•:/\-—–]\s*|\s{2,}|\n)", RegexOptions.Compiled);
    static readonly Regex SAYI_RX = new Regex(@"\d+(?:[.,:]\d+)*", RegexOptions.Compiled);
    const string KIRP = " :·|•-—–";

    static void Yukle()
    {
        if (tablo != null) return;
        tablo = new Dictionary<string, string[]>();
        sablonlar = new List<Sablon>();
        var ta = Resources.Load<TextAsset>("DRDil");
        if (ta == null) { Debug.LogWarning("[DÉJÀ RUN] Resources/DRDil.txt bulunamadı"); return; }
        var satirlar = ta.text.Split('\n');
        for (int i = 1; i < satirlar.Length; i++)
        {
            var s = satirlar[i].TrimEnd('\r');
            if (s.Length == 0) continue;
            var c = s.Split('\t');
            if (c.Length < SAYI) continue;
            var ceviri = new string[SAYI];
            for (int k = 0; k < SAYI; k++) ceviri[k] = c[k].Replace("\\n", "\n");
            if (c[0].Contains("{s}"))
            {
                var tur = new List<bool>();
                var rx = new StringBuilder("^");
                int p = 0;
                var m = Regex.Matches(c[0], @"\{s\}|\{0\}");
                foreach (Match mm in m)
                {
                    rx.Append(Regex.Escape(c[0].Substring(p, mm.Index - p)));
                    bool yazi = mm.Value == "{s}";
                    rx.Append(yazi ? "(.+?)" : @"(\d+(?:[.,:]\d+)*)");
                    tur.Add(yazi);
                    p = mm.Index + mm.Length;
                }
                rx.Append(Regex.Escape(c[0].Substring(p))).Append('$');
                sablonlar.Add(new Sablon { rx = new Regex(rx.ToString()), yaziMi = tur.ToArray(), ceviri = ceviri });
            }
            else tablo[c[0]] = ceviri;
        }
    }

    // ------------------------------------------------------------------ çeviri
    public static string Cevir(string s)
    {
        if (string.IsNullOrEmpty(s) || Secili == TR) return s;
        if (onbellek.TryGetValue(s, out var hazir)) return hazir;
        Yukle();
        var sb = new StringBuilder(s.Length + 16);
        foreach (var parca in ETIKET.Split(s))
        {
            if (parca.Length == 0) continue;
            if (parca[0] == '<' && parca[parca.Length - 1] == '>') sb.Append(parca);
            else sb.Append(Parca(parca));
        }
        var sonuc = sb.ToString();
        if (sonuc == s) sonuc = s;
        if (onbellek.Count > 4000) onbellek.Clear();
        onbellek[s] = sonuc;
        return sonuc;
    }

    static string Parca(string p)
    {
        if (Bul(p, out var tum)) return tum;
        var bolumler = AYRAC.Split(p);
        if (bolumler.Length == 1) return p;
        var sb = new StringBuilder(p.Length + 16);
        for (int i = 0; i < bolumler.Length; i++)
        {
            if (i % 2 == 1) { sb.Append(bolumler[i]); continue; }   // ayraç
            sb.Append(Bul(bolumler[i], out var c) ? c : bolumler[i]);
        }
        return sb.ToString();
    }

    static bool Bul(string ham, out string sonuc)
    {
        sonuc = ham;
        int a = 0, b = ham.Length;
        while (a < b && KIRP.IndexOf(ham[a]) >= 0) a++;
        while (b > a && KIRP.IndexOf(ham[b - 1]) >= 0) b--;
        if (a >= b) return false;
        string cekirdek = ham.Substring(a, b - a);
        string hedef = null;

        var sayilar = SAYI_RX.Matches(cekirdek);
        string anahtar = sayilar.Count > 0 ? SAYI_RX.Replace(cekirdek, "{0}") : cekirdek;
        if (tablo.TryGetValue(anahtar, out var ceviri))
        {
            var sablon = ceviri[Secili];
            if (string.IsNullOrEmpty(sablon)) return false;
            var degerler = new List<string>();
            foreach (Match m in sayilar) degerler.Add(m.Value);
            hedef = Doldur(sablon, degerler, null);
        }
        else
        {
            foreach (var sb in sablonlar)
            {
                var m = sb.rx.Match(cekirdek);
                if (!m.Success) continue;
                var sablon = sb.ceviri[Secili];
                if (string.IsNullOrEmpty(sablon)) return false;
                var sayi = new List<string>();
                var yazi = new List<string>();
                for (int g = 0; g < sb.yaziMi.Length; g++)
                {
                    var v = m.Groups[g + 1].Value;
                    if (sb.yaziMi[g]) yazi.Add(Bul(v, out var vc) ? vc : v);
                    else sayi.Add(v);
                }
                hedef = Doldur(sablon, sayi, yazi);
                break;
            }
        }
        if (hedef == null) return false;
        sonuc = ham.Substring(0, a) + hedef + ham.Substring(b);
        return true;
    }

    static string Doldur(string sablon, List<string> sayi, List<string> yazi)
    {
        if (sablon.IndexOf('{') < 0) return sablon;
        var sb = new StringBuilder(sablon.Length + 16);
        int si = 0, yi = 0;
        for (int i = 0; i < sablon.Length; i++)
        {
            if (sablon[i] == '{' && i + 2 < sablon.Length && sablon[i + 2] == '}')
            {
                char k = sablon[i + 1];
                if (k == '0') { sb.Append(si < sayi.Count ? sayi[si++] : ""); i += 2; continue; }
                if (k == 's' && yazi != null) { sb.Append(yi < yazi.Count ? yazi[yi++] : ""); i += 2; continue; }
            }
            sb.Append(sablon[i]);
        }
        return sb.ToString();
    }
}

// Sahnedeki TMP metinlerine DRCeviri ekler, CJK için sistem fontlarını yedek olarak bağlar.
public class DRDilYoneticisi : MonoBehaviour
{
    static DRDilYoneticisi ornek;
    float sonraki;
    readonly HashSet<TMP_Text> islenen = new HashSet<TMP_Text>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Kur()
    {
        if (ornek != null) return;
        var go = new GameObject("DRDil");
        DontDestroyOnLoad(go);
        ornek = go.AddComponent<DRDilYoneticisi>();
        Application.quitting += FontlariTemizle;
        FontlariAyarla();
    }

    void Update()
    {
        if (Time.unscaledTime < sonraki) return;
        sonraki = Time.unscaledTime + 0.5f;
        Tara();
    }

    void Tara()
    {
        var giris = new HashSet<TMP_Text>();
        foreach (var g in FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include))
            if (g.textComponent != null) giris.Add(g.textComponent);
        bool yeniFont = false;
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            if (!islenen.Add(t)) continue;
            if (t.font != null && fontlar.Add(t.font)) yeniFont = true;
            if (giris.Contains(t) || t.GetComponent<DRCeviriYok>() != null) continue;
            if (t.GetComponent<DRCeviri>() == null) t.gameObject.AddComponent<DRCeviri>();
        }
        if (yeniFont) FontlariAyarla();
    }

    // ------------------------------------------------------------------ CJK yedek fontları
    static readonly HashSet<TMP_FontAsset> fontlar = new HashSet<TMP_FontAsset>();
    static readonly Dictionary<int, List<TMP_FontAsset>> sistem = new Dictionary<int, List<TMP_FontAsset>>();
    static readonly List<(TMP_FontAsset ana, TMP_FontAsset yedek)> eklenen = new List<(TMP_FontAsset, TMP_FontAsset)>();

    static readonly string[] zhAd = { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans SC" };
    static readonly string[] jaAd = { "Yu Gothic", "Yu Gothic UI", "Meiryo", "MS Gothic", "Hiragino Sans", "Noto Sans CJK JP", "Noto Sans JP" };
    static readonly string[] koAd = { "Malgun Gothic", "Gulim", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR" };

    static List<TMP_FontAsset> Sistem(int dil, string[] adlar)
    {
        if (sistem.TryGetValue(dil, out var l)) return l;
        l = new List<TMP_FontAsset>();
        foreach (var ad in adlar)
        {
            try
            {
                var f = TMP_FontAsset.CreateFontAsset(ad, "Regular", 48);
                if (f == null) f = TMP_FontAsset.CreateFontAsset(ad, "Normal", 48);
                if (f != null) { f.isMultiAtlasTexturesEnabled = true; f.name = "DR_" + ad; l.Add(f); break; }
            }
            catch (Exception) { }
        }
        sistem[dil] = l;
        return l;
    }

    public static void FontlariAyarla()
    {
        if (ornek == null) return;
        if (TMP_Settings.defaultFontAsset != null) fontlar.Add(TMP_Settings.defaultFontAsset);
        FontlariTemizle();
        if (!DRDil.CJK) return;
        // Seçili dilin fontu önce, diğer CJK fontları sonra
        var sira = new List<TMP_FontAsset>();
        int d = DRDil.Secili;
        if (d == DRDil.ZH) sira.AddRange(Sistem(DRDil.ZH, zhAd));
        if (d == DRDil.JA) sira.AddRange(Sistem(DRDil.JA, jaAd));
        if (d == DRDil.KO) sira.AddRange(Sistem(DRDil.KO, koAd));
        if (d != DRDil.ZH) sira.AddRange(Sistem(DRDil.ZH, zhAd));
        if (d != DRDil.JA) sira.AddRange(Sistem(DRDil.JA, jaAd));
        if (d != DRDil.KO) sira.AddRange(Sistem(DRDil.KO, koAd));
        if (sira.Count == 0) Debug.LogWarning("[DÉJÀ RUN] Sistemde CJK font bulunamadı; Çince/Japonca/Korece kare görünebilir.");
        foreach (var ana in fontlar)
        {
            if (ana == null) continue;
            if (ana.fallbackFontAssetTable == null) ana.fallbackFontAssetTable = new List<TMP_FontAsset>();
            foreach (var y in sira)
                if (y != ana && !ana.fallbackFontAssetTable.Contains(y)) { ana.fallbackFontAssetTable.Add(y); eklenen.Add((ana, y)); }
        }
        foreach (var t in FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude)) t.SetAllDirty();
    }

    // Editörde font asset'ine kalıcı yazılmasın diye çıkışta (ve dil değişince) geri alınır.
    static void FontlariTemizle()
    {
        foreach (var (ana, y) in eklenen)
            if (ana != null && ana.fallbackFontAssetTable != null) ana.fallbackFontAssetTable.Remove(y);
        eklenen.Clear();
    }
}

// Bu bileşen olan metin çevrilmez (oyuncu adı, oda kodu vb. için).
public class DRCeviriYok : MonoBehaviour { }
