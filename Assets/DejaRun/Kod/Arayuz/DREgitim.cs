// ============================================================================
// DÉJÀ RUN · DREgitim.cs
// Mekanik: Eğitim kartı: adım adım görevler; biten adım yeşil olur, ölünce bile biten adımlar
//          kalır.
// Neden:   Asimetrik ve zamanla oynanan bir oyunu yeni oyuncuya parça parça öğretmek için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Eğitim bölümü kartı (HUD, üst ortada): adım adım görevler.
// Biten adım yeşil olur; sıradaki gösterilir. Ölünce harita yenilenir ama biten adımlar kalır.
public class DREgitim : MonoBehaviour
{
    public CanvasGroup grup;
    public TMP_Text baslik, metin;
    public Image[] noktalar;
    public Image tikIkon;

    struct Adim { public string ad, metin; public Adim(string a, string m) { ad = a; metin = m; } }

    static readonly Adim[] Adimlar =
    {
        new Adim("YÜRÜ", "<b>{HAREKET}</b> ile yürü. Karanlıkta sadece fenerinin aydınlattığı kadarını görürsün."),
        new Adim("ETRAFA BAK", "Ekrana tıkla, sonra <b>fareyle</b> etrafına bak. (ESC fareyi bırakır.)"),
        new Adim("PİLİ TOPLA", "Fenerin pili azalıyor! Yerdeki <color=#59FF80>yeşil pili</color> bul ve üstünden geç."),
        new Adim("TUZAKTAN GEÇ", "Tuzakları <b>göremezsin</b> ama yaklaşınca <b>duyarsın</b>. Sesi dinle, durduğu an üstünden geç."),
        new Adim("DÉJÀ VU", "<b>{DEJAVU}</b> tuşuna bas: 2 saniyeliğine Rehber'in gözünden, haritayı yukarıdan gör."),
        new Adim("IŞIK KRİSTALİ", "<b>{KRISTAL}</b> ile yere ışık kristali bırak. Karanlıkta geçtiğin yolu aydınlatır."),
        new Adim("ZAMAN ÇAPASI", "<b>{CAPA}</b> ile zaman çapası bırak. Ölürsen burada dirilirsin (zaman ileri atlar)."),
        new Adim("REHBERİN GÖZÜ", "Sağ üstteki harita <color=#39E0FF>Rehber'in ekranı</color>: tuzaklar 3 sn ÖNCEDEN kızarır. Gerçek oyunda bunu arkadaşın görür ve sana söyler."),
        new Adim("ÇIKIŞ", "Yeşil parlayan <b>çıkışa</b> ulaş ve eğitimi bitir!"),
    };

    static readonly bool[] bitti = new bool[Adimlar.Length];
    static int sonOyun = -1;
    float adimBas, flas;
    int gosterilen = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { System.Array.Clear(bitti, 0, bitti.Length); sonOyun = -1; }

    void Update()
    {
        var o = DROyun.Ornek;
        var y = DRYerel.Ornek;
        bool aktif = o != null && o.IsSpawned && o.Mod == OyunModu.Egitim && o.SuAnkiAsama == Asama.Oyun && y != null && o.BenKosucuyum;
        if (grup != null) grup.alpha = Mathf.MoveTowards(grup.alpha, aktif ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        if (!aktif)
        {
            if (o == null || !o.IsSpawned || o.SuAnkiAsama == Asama.Lobi) sonOyun = -1;
            return;
        }

        // Yeni eğitim başladıysa (lobiden) adımları sıfırla
        if (sonOyun < 0) System.Array.Clear(bitti, 0, bitti.Length);
        sonOyun = o.Tur.Value;

        var A = DRAyarlar.Al();
        Kontrol(0, y.YurunenMesafe > 4f);
        Kontrol(1, y.BakisToplam > 150f || !A.kosucuFPS);
        Kontrol(2, y.PilAldi);
        Kontrol(3, y.TuzakGecis > 0 && !y.Oldu);
        Kontrol(4, y.DejavuHakki < A.dejavuHakki);
        Kontrol(5, y.KristalHakki < A.kristalSayisi);
        Kontrol(6, y.CapaHakki < A.capaHakki || o.CapaVar.Value);

        int simdiki = 0;
        while (simdiki < Adimlar.Length && bitti[simdiki]) simdiki++;
        if (simdiki >= Adimlar.Length) simdiki = Adimlar.Length - 1;
        if (simdiki != gosterilen)
        {
            gosterilen = simdiki;
            adimBas = Time.time;
        }
        // Bilgi adımı: okunsun diye birkaç saniye sonra kendiliğinden geçer
        if (simdiki == 7 && Time.time - adimBas > 8f) Kontrol(7, true);

        var adim = Adimlar[simdiki];
        int bitenSayi = 0;
        foreach (var b in bitti) if (b) bitenSayi++;
        Yaz(baslik, $"EĞİTİM  ·  ADIM {simdiki + 1}/{Adimlar.Length}  ·  <color=#FFB020>{adim.ad}</color>");
        Yaz(metin, DRTuslar.Yaz(adim.metin));
        if (noktalar != null)
            for (int i = 0; i < noktalar.Length && i < Adimlar.Length; i++)
                noktalar[i].color = bitti[i] ? new Color(0.35f, 1f, 0.5f) : i == simdiki ? new Color(1f, 0.69f, 0.13f) : new Color(1f, 1f, 1f, 0.15f);
        flas = Mathf.MoveTowards(flas, 0f, Time.deltaTime * 1.5f);
        if (tikIkon != null)
        {
            tikIkon.color = new Color(0.35f, 1f, 0.5f, flas);
            tikIkon.rectTransform.localScale = Vector3.one * (1f + flas * 0.4f);
        }
    }

    void Kontrol(int i, bool tamam)
    {
        if (!tamam || bitti[i]) return;
        bitti[i] = true;
        flas = 1f;
        DRSes.Cal(DRSesTuru.Topla, 0.8f, 1.25f);
    }

    static void Yaz(TMP_Text t, string s)
    {
        if (t == null) return;
        s = DRDil.Cevir(s);
        if (t.text != s) t.text = s;
    }
}
