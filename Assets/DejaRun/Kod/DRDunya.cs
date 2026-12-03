// ============================================================================
// DÉJÀ RUN · DRDunya.cs
// Mekanik: Labirent ve objeler: harita bir seed sayısından üretilir; tuzaklar zamana bağlı formülle
//          çalışır (3 sn sonrasını göstermek = formüle şimdi + 3 vermek).
// Neden:   Oyunun asıl fikri 'biri şimdiyi, diğeri geleceği görür'; tuzakları formülle yazmak bunu
//          ağdan ekstra veri göndermeden mümkün kılıyor.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

// DÉJÀ RUN - Labirent ve oyun içi objelerin oluşturulması
// Harita bir "seed" sayısından üretilir: iki bilgisayar aynı seed ile birebir aynı haritayı kurar.
// Objeler DRAyarlar'daki model yuvalarından oluşur (model yoksa basit şekiller).
// Tuzaklar zamana bağlı bir formülle çalışır: "3 saniye sonrasını göstermek" = formüle şimdi + 3 vermek.

public enum TehlikeTuru { CokenZemin = 0, Alev = 1, Kaya = 2, Diken = 3, Bicak = 4 }

public class Tehlike
{
    public Vector2Int kare;
    public TehlikeTuru tur;
    public float periyot, faz, sure;
    public Transform zemin, efekt;
    public Renderer iz;          // Rehber'in gördüğü renkli işaret
    public Transform sembol;     // renk körü modunda işaretin üstündeki şekil
    public AudioSource ses;      // Koşucu yaklaşınca duyar
    public bool sesAktif, kayaDusuyor;
    public float efektY;

    // 0..periyot arasında döngüdeki yeri
    public float YerelFaz(float t)
    {
        float a = t - faz;
        return a - periyot * Mathf.Floor(a / periyot);
    }

    public bool bicakX;          // bıçak koridoru x yönünde mi (sallanma yönü)

    // Sallanan bıçak: en alttan geçerken (açı ~0) öldürür, her turda iki kez
    public const float BICAK_ESIK = 0.3f;
    public float BicakAcisi(float lp) => Mathf.Cos(2f * Mathf.PI * lp / periyot);
    public bool AktifFaz(float lp) => tur == TehlikeTuru.Bicak ? Mathf.Abs(BicakAcisi(lp)) < BICAK_ESIK : lp < sure;
    public bool Aktif(float t) => AktifFaz(YerelFaz(t));
}

public partial class DRDunya : MonoBehaviour
{
    public static DRDunya Ornek { get; private set; }

    public int N { get; private set; }
    public Vector2Int Baslangic { get; private set; }
    public Vector2Int Cikis { get; private set; }
    public float KARE => A.kareBoyutu;
    public float Boyut => N * KARE;
    public Vector3 Merkez => new Vector3((N - 1) * KARE * 0.5f, 0f, (N - 1) * KARE * 0.5f);
    public bool Kurulu => kok != null;

    static DRAyarlar A => DRAyarlar.Al();

    bool[,] duvar;
    readonly List<Tehlike> tehlikeler = new List<Tehlike>();
    readonly Dictionary<Vector2Int, Tehlike> harita = new Dictionary<Vector2Int, Tehlike>();
    Transform kok;
    bool gorucuGorunumu, sesler;

    readonly Dictionary<string, Material> malzemeler = new Dictionary<string, Material>();

    void Awake() => Ornek = this;

    void OnDestroy()
    {
        if (Ornek == this) Ornek = null;
    }

    // ------------------------------------------------------------------ malzemeler
    public static Material YeniMalzeme(Color renk, float isik = 0f)
    {
        var a = DRAyarlar.Al();
        Material temel = isik > 0f && a.isikliMalzeme != null ? a.isikliMalzeme : a.normalMalzeme;
        if (temel == null) temel = VarsayilanMalzeme();

        var m = new Material(temel);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", renk); // URP
        if (m.HasProperty("_Color")) m.SetColor("_Color", renk);         // Built-in
        if (isik > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", renk * isik);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
        }
        return m;
    }

    static Material varsayilan;
    static Material VarsayilanMalzeme()
    {
        if (varsayilan == null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            varsayilan = g.GetComponent<Renderer>().sharedMaterial;
            if (Application.isPlaying) Destroy(g);
            else DestroyImmediate(g);
        }
        return varsayilan;
    }

    Material M(string anahtar, Color renk, float isik = 0f)
    {
        if (!malzemeler.TryGetValue(anahtar, out var m) || m == null)
        {
            m = YeniMalzeme(renk, isik);
            malzemeler[anahtar] = m;
        }
        return m;
    }

    Material YuvaMalzemesi(string ad, DRModelYuvasi y) => M(ad, y.yedekRenk, y.yedekIsik);

    // ------------------------------------------------------------------ harita kurma
    public void Temizle()
    {
        if (kok != null) Destroy(kok.gameObject);
        kok = null;
        tehlikeler.Clear();
        harita.Clear();
        kapilar.Clear();
        Piller.Clear();
        pilObjeleri.Clear();
        saklanmaObjeleri.Clear();
        mesaleIsiklari.Clear();
        AnahtarVar = SahteVar = GolgeVar = false;
        Saklanmalar.Clear();
        anahtarObje = kilitObje = null;
        anahtarAlindi = false;
        pilMaske = 0;
        YeniTemizle();
    }

    // gorucu = true ise tuzak kareleri renkli işaretli görünür (sadece Rehber'in ekranında)
    public void Kur(int seed, int zorluk, bool gorucu, bool ogeler = true)
    {
        Temizle();
        // Ayarlar değişmiş olabilir: malzemeleri tazele
        malzemeler.Clear();
        gorucuGorunumu = gorucu;
        sesler = !gorucu && Application.isPlaying; // tuzak sesleri sadece koşucunun bilgisayarında
        var rng = new System.Random(seed);
        KurulanSeed = seed;

        int k = A.HucreSayisi(zorluk);
        // 0) Haritanın şekli (kare, daire, halka, artı, elmas, L, U, mağara...): dışarısı boşluk
        Sekil = SekilSec(rng, zorluk);
        if (Sekil != HaritaSekli.Kare) k = Mathf.Min(Mathf.RoundToInt(k * A.sekilBuyutme), A.enBuyukHucre + 4);
        var yonler2 = new[] { new Vector2Int(2, 0), new Vector2Int(-2, 0), new Vector2Int(0, 2), new Vector2Int(0, -2) };
        var yigin = new Stack<Vector2Int>();
        var adaylar = new List<Vector2Int>(4);
        Vector2Int bas = new Vector2Int(1, 1);
        for (int deneme = 0; deneme < 2; deneme++)
        {
            N = 2 * k + 1;
            duvar = new bool[N, N];
            for (int x = 0; x < N; x++)
                for (int z = 0; z < N; z++)
                    duvar[x, z] = true;
            icerde = SekilMaskesi(Sekil, N, rng);

            // Başlangıç: şeklin içindeki en sol-alt hücre
            bas = new Vector2Int(-1, -1);
            for (int z = 1; z < N - 1 && bas.x < 0; z += 2)
                for (int x = 1; x < N - 1; x += 2)
                    if (icerde[x, z] && (bas.x < 0 || x + z < bas.x + bas.y)) bas = new Vector2Int(x, z);
            for (int z = 1; z < N - 1; z += 2)
                for (int x = 1; x < N - 1; x += 2)
                    if (icerde[x, z] && x + z < bas.x + bas.y) bas = new Vector2Int(x, z);
            if (bas.x < 0) bas = new Vector2Int(1, 1);

            // 1) Labirenti kaz (derinlik öncelikli), sadece şeklin içinde
            int kazilan = 1;
            duvar[bas.x, bas.y] = false;
            yigin.Clear();
            yigin.Push(bas);
            while (yigin.Count > 0)
            {
                var c = yigin.Peek();
                adaylar.Clear();
                foreach (var y in yonler2)
                {
                    var n = c + y;
                    if (n.x > 0 && n.y > 0 && n.x < N - 1 && n.y < N - 1 && duvar[n.x, n.y] && icerde[n.x, n.y]) adaylar.Add(n);
                }
                if (adaylar.Count == 0) { yigin.Pop(); continue; }
                var s = adaylar[rng.Next(adaylar.Count)];
                duvar[(c.x + s.x) / 2, (c.y + s.y) / 2] = false;
                duvar[s.x, s.y] = false;
                kazilan++;
                yigin.Push(s);
            }
            // Şekil çok parçalı çıktıysa (mağara) klasik kareye dön
            if (kazilan >= k * k * 0.3f || Sekil == HaritaSekli.Kare) break;
            Sekil = HaritaSekli.Kare;
            k = A.HucreSayisi(zorluk);
        }

        // 2) Birkaç duvarı daha kır: alternatif yollar olsun
        int ekstra = k * k / 5;
        for (int i = 0; i < ekstra; i++)
        {
            int x = rng.Next(1, N - 1), z = rng.Next(1, N - 1);
            if (!duvar[x, z]) continue;
            if (x % 2 == 1 && z % 2 == 0 && !duvar[x, z - 1] && !duvar[x, z + 1]) duvar[x, z] = false;
            else if (x % 2 == 0 && z % 2 == 1 && !duvar[x - 1, z] && !duvar[x + 1, z]) duvar[x, z] = false;
        }

        // 3) Çıkış = başlangıca en uzak kare
        var mesafe = new int[N, N];
        for (int x = 0; x < N; x++)
            for (int z = 0; z < N; z++)
                mesafe[x, z] = -1;
        var yonler1 = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        var kuyruk = new Queue<Vector2Int>();
        mesafe[bas.x, bas.y] = 0;
        kuyruk.Enqueue(bas);
        var enUzak = bas;
        while (kuyruk.Count > 0)
        {
            var c = kuyruk.Dequeue();
            foreach (var y in yonler1)
            {
                var n = c + y;
                if (!ZeminMi(n) || mesafe[n.x, n.y] >= 0) continue;
                mesafe[n.x, n.y] = mesafe[c.x, c.y] + 1;
                if (mesafe[n.x, n.y] > mesafe[enUzak.x, enUzak.y]) enUzak = n;
                kuyruk.Enqueue(n);
            }
        }
        Baslangic = bas;
        Cikis = enUzak;

        // 4) Tuzaklar. İki tuzak yan yana gelmez: aralarında her zaman bekleyecek güvenli kare olur.
        float yogunluk = A.Yogunluk(zorluk);
        for (int z = 1; z < N - 1; z++)
        {
            for (int x = 1; x < N - 1; x++)
            {
                var p = new Vector2Int(x, z);
                if (duvar[x, z] || mesafe[x, z] < 3 || p == Cikis) continue;
                if (KomsuTehlike(p)) continue;
                if (rng.NextDouble() >= yogunluk) continue;

                double r = rng.NextDouble();
                var h = new Tehlike
                {
                    kare = p,
                    tur = r < 0.3 ? TehlikeTuru.CokenZemin : r < 0.5 ? TehlikeTuru.Alev
                        : r < 0.67 ? TehlikeTuru.Kaya : r < 0.84 ? TehlikeTuru.Diken : TehlikeTuru.Bicak,
                    periyot = 2.8f + (float)rng.NextDouble() * 2.4f
                };
                h.sure = h.tur == TehlikeTuru.CokenZemin ? 1.0f + (float)rng.NextDouble() * 0.6f
                       : h.tur == TehlikeTuru.Alev ? 0.8f + (float)rng.NextDouble() * 0.6f
                       : h.tur == TehlikeTuru.Diken ? 0.9f + (float)rng.NextDouble() * 0.5f
                       : 0.5f;
                h.faz = (float)rng.NextDouble() * h.periyot;
                if (h.tur == TehlikeTuru.Bicak)
                {
                    // Bıçak sadece düz koridora konur (yoksa diken olur)
                    bool xYonu = !duvar[x - 1, z] && !duvar[x + 1, z] && duvar[x, z - 1] && duvar[x, z + 1];
                    bool zYonu = !duvar[x, z - 1] && !duvar[x, z + 1] && duvar[x - 1, z] && duvar[x + 1, z];
                    if (xYonu || zYonu) h.bicakX = xYonu;
                    else h.tur = TehlikeTuru.Diken;
                }
                tehlikeler.Add(h);
                harita[p] = h;
            }
        }

        if (ogeler) OgeleriYerlestir(rng, zorluk, mesafe);
        if (ogeler) YeniYerlestir(seed, zorluk, mesafe);
        Insa();
    }

    // ------------------------------------------------------------------ HARİTA ŞEKLİ
    public enum HaritaSekli { Kare, Daire, Halka, Arti, Elmas, L, U, Magara }
    public HaritaSekli Sekil { get; private set; }
    public int KurulanSeed { get; private set; }
    // Menü arka planı her şekli sırayla göstersin diye (oyunda null)
    public static HaritaSekli? ZorlaSekil;
    public static readonly HaritaSekli[] TanitimSirasi =
        { HaritaSekli.Daire, HaritaSekli.Halka, HaritaSekli.Arti, HaritaSekli.Elmas, HaritaSekli.L, HaritaSekli.U, HaritaSekli.Magara, HaritaSekli.Kare };
    bool[,] icerde;

    public static string SekilAdi(HaritaSekli s) => s switch
    {
        HaritaSekli.Daire => "DAİRE",
        HaritaSekli.Halka => "HALKA",
        HaritaSekli.Arti => "ARTI",
        HaritaSekli.Elmas => "ELMAS",
        HaritaSekli.L => "L",
        HaritaSekli.U => "U",
        HaritaSekli.Magara => "MAĞARA",
        _ => "KARE",
    };

    HaritaSekli SekilSec(System.Random rng, int zorluk)
    {
        int r = rng.Next(1000); // her zaman çekilir: iki bilgisayarda aynı sırada kalsın
        if (ZorlaSekil.HasValue) return ZorlaSekil.Value; // menüdeki tanıtım haritaları
        if (!A.haritaSekilleri || zorluk < A.sekilSeviyesi) return HaritaSekli.Kare;
        var sekiller = new[] { HaritaSekli.Daire, HaritaSekli.Halka, HaritaSekli.Arti, HaritaSekli.Elmas,
                               HaritaSekli.L, HaritaSekli.U, HaritaSekli.Magara, HaritaSekli.Kare };
        return sekiller[r % sekiller.Length];
    }

    static bool[,] SekilMaskesi(HaritaSekli s, int n, System.Random rng)
    {
        var m = new bool[n, n];
        float c = (n - 1) * 0.5f, yr = Mathf.Max(1f, (n - 1) * 0.5f);
        float ox = (float)rng.NextDouble() * 100f, oz = (float)rng.NextDouble() * 100f;
        for (int x = 0; x < n; x++)
            for (int z = 0; z < n; z++)
            {
                float u = (x - c) / yr, v = (z - c) / yr, r2 = u * u + v * v;
                bool ic;
                switch (s)
                {
                    case HaritaSekli.Daire: ic = r2 <= 1.02f; break;
                    case HaritaSekli.Halka: ic = r2 <= 1.02f && r2 >= 0.17f; break;
                    case HaritaSekli.Arti: ic = Mathf.Abs(u) <= 0.4f || Mathf.Abs(v) <= 0.4f; break;
                    case HaritaSekli.Elmas: ic = Mathf.Abs(u) + Mathf.Abs(v) <= 1.08f; break;
                    case HaritaSekli.L: ic = !(u > 0f && v > 0f); break;
                    case HaritaSekli.U: ic = !(Mathf.Abs(u) < 0.36f && v > -0.25f); break;
                    case HaritaSekli.Magara:
                        ic = Mathf.PerlinNoise(ox + x * 0.16f, oz + z * 0.16f) - 0.55f * r2 > 0.02f; break;
                    default: ic = true; break;
                }
                m[x, z] = ic;
            }
        return m;
    }

    // Bu duvar karesinin yanında (8 komşu) zemin var mı: yoksa hiç kurulmaz
    bool ZemineKomsu(int x, int z)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dz = -1; dz <= 1; dz++)
            {
                int a = x + dx, b = z + dz;
                if (a >= 0 && b >= 0 && a < N && b < N && !duvar[a, b]) return true;
            }
        return false;
    }

    bool KomsuTehlike(Vector2Int p) =>
        harita.ContainsKey(p + Vector2Int.right) || harita.ContainsKey(p + Vector2Int.left) ||
        harita.ContainsKey(p + Vector2Int.up) || harita.ContainsKey(p + Vector2Int.down);

    // ------------------------------------------------------------------ objeleri oluştur
    void Insa()
    {
        kok = new GameObject("Harita").transform;
        kok.SetParent(transform, false);
        var duvarlar = new GameObject("Duvarlar").transform;
        duvarlar.SetParent(kok, false);
        var zeminler = new GameObject("Zeminler").transform;
        zeminler.SetParent(kok, false);
        var tuzaklar = new GameObject("Tuzaklar").transform;
        tuzaklar.SetParent(kok, false);

        var mDuvar = YuvaMalzemesi("duvar", A.duvar);
        var mZemin = YuvaMalzemesi("zemin", A.zemin);

        for (int x = 0; x < N; x++)
        {
            for (int z = 0; z < N; z++)
            {
                var p = new Vector2Int(x, z);
                Vector3 m = KareMerkez(p);
                if (duvar[x, z])
                {
                    if (!ZemineKomsu(x, z)) continue; // şeklin dışı: boşluk
                    if (KayanMi(p)) KayanDuvarInsa(p, duvarlar, zeminler, mDuvar, mZemin);
                    else A.duvar.Olustur($"Duvar {x},{z}", duvarlar, m, true, mDuvar);
                    continue;
                }

                harita.TryGetValue(p, out var h);
                var zemin = A.zemin.Olustur($"Zemin {x},{z}", h != null ? tuzaklar : zeminler, m, false, mZemin);
                if (h == null) continue;

                h.zemin = zemin.transform;
                h.zemin.name = $"Tuzak {h.tur} {x},{z}";

                if (sesler)
                {
                    var sg = new GameObject("Ses");
                    sg.transform.SetParent(tuzaklar, false);
                    sg.transform.position = m + Vector3.up * 0.6f;
                    h.ses = DRSes.UcBoyutlu(sg, A.tuzakDuyulmaMesafesi);
                }

                // Rehber'e özel renkli işaret (zeminin hemen üstünde ince plaka).
                // Koşucuda da kurulur ama koşucu kamerası bu katmanı görmez (déjà vu anında görür)
                {
                    var iz = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(iz.GetComponent<Collider>());
                    iz.name = "Iz";
                    iz.layer = IZ_KATMANI;
                    iz.transform.SetParent(h.zemin, false);
                    iz.transform.localPosition = Vector3.up * 0.015f;
                    iz.transform.localScale = new Vector3(KARE * 0.9f, 0.02f, KARE * 0.9f);
                    h.iz = iz.GetComponent<Renderer>();
                    h.iz.sharedMaterial = IzMalzemesi(h.tur);
                    if (DRTercihler.RenkKoru) h.sembol = SembolKoy(h);
                }

                if (h.tur == TehlikeTuru.Alev)
                {
                    // Model konmadıysa gerçek ateş efekti (parçacık) kullan
                    h.efekt = A.alev.model != null
                        ? A.alev.Olustur("Alev", h.zemin, m, false, YuvaMalzemesi("alev", A.alev)).transform
                        : AtesOlustur(h.zemin, m);
                    h.efekt.gameObject.SetActive(false);
                }
                else if (h.tur == TehlikeTuru.Diken)
                {
                    // Dikenler zeminin altında saklı durur, aktif olunca fırlar
                    h.efekt = A.diken.Olustur("Diken", tuzaklar, m, false, YuvaMalzemesi("diken", A.diken)).transform;
                    h.efektY = h.efekt.position.y;
                    h.efekt.position += Vector3.down * DikenDerinligi;
                }
                else if (h.tur == TehlikeTuru.Kaya)
                {
                    h.efekt = A.kaya.Olustur("Kaya", tuzaklar, m, false, YuvaMalzemesi("kaya", A.kaya)).transform;
                    h.efektY = h.efekt.position.y;
                    h.efekt.gameObject.SetActive(false);
                }
                else if (h.tur == TehlikeTuru.Bicak)
                {
                    h.efekt = BicakOlustur(tuzaklar, m, h.bicakX);
                }
            }
        }

        A.baslangicNoktasi.Olustur("Baslangic", kok, KareMerkez(Baslangic), false, YuvaMalzemesi("baslangic", A.baslangicNoktasi));
        A.cikisKapisi.Olustur("Cikis", kok, KareMerkez(Cikis), false, YuvaMalzemesi("cikis", A.cikisKapisi));
        OgeleriInsaEt();
        MesaleleriKur();
        YeniInsa();
    }

    // ---- Tuzak renkleri (renk körü modunda Okabe-Ito paleti: her türlü renk körlüğünde ayırt edilir)
    public static Color IzRengi(TehlikeTuru t)
    {
        var a = DRAyarlar.Al();
        if (DRTercihler.RenkKoru)
            switch (t)
            {
                case TehlikeTuru.CokenZemin: return new Color(0.9f, 0.62f, 0f);    // turuncu
                case TehlikeTuru.Alev: return new Color(0.84f, 0.37f, 0f);         // kızıl turuncu
                case TehlikeTuru.Kaya: return new Color(0f, 0.45f, 0.7f);          // mavi
                case TehlikeTuru.Diken: return new Color(0f, 0.62f, 0.45f);        // mavimsi yeşil
                default: return new Color(0.8f, 0.47f, 0.65f);                     // pembe-mor
            }
        switch (t)
        {
            case TehlikeTuru.CokenZemin: return a.cokenZeminIzi;
            case TehlikeTuru.Alev: return a.alevIzi;
            case TehlikeTuru.Kaya: return a.kayaIzi;
            case TehlikeTuru.Diken: return a.dikenIzi;
            default: return a.bicakIzi;
        }
    }

    // Çalışacak tuzağın rengi (renk körü modunda parlak sarı + şekli büyür)
    public static Color AktifRengi => DRTercihler.RenkKoru ? new Color(0.95f, 0.9f, 0.26f) : DRAyarlar.Al().cokenZeminAktif;

    // Renk körü modunda tuzak işaretinin üstüne konan beyaz şekil (sadece Rehber katmanında)
    Transform SembolKoy(Tehlike h)
    {
        var s = new GameObject("Sembol").transform;
        s.SetParent(h.zemin, false);
        s.localPosition = Vector3.up * 0.04f;
        var m = M("sembol", new Color(0.97f, 0.97f, 1f), 0.8f);
        float k = KARE * 0.22f, t = 0.07f, y = 0.015f;
        void Cubuk(Vector3 p, float uz, float aci) =>
            Parca(PrimitiveType.Cube, s, p, new Vector3(uz, y, t), m, Quaternion.Euler(0f, aci, 0f)).layer = IZ_KATMANI;
        switch (h.tur)
        {
            case TehlikeTuru.CokenZemin: // kare
                Cubuk(new Vector3(0f, 0f, k), k * 2f, 0f); Cubuk(new Vector3(0f, 0f, -k), k * 2f, 0f);
                Cubuk(new Vector3(k, 0f, 0f), k * 2f, 90f); Cubuk(new Vector3(-k, 0f, 0f), k * 2f, 90f);
                break;
            case TehlikeTuru.Alev: // üçgen
                Cubuk(new Vector3(0f, 0f, -k * 0.8f), k * 2f, 0f);
                Cubuk(new Vector3(-k * 0.5f, 0f, 0.07f * k), k * 2f, 60f);
                Cubuk(new Vector3(k * 0.5f, 0f, 0.07f * k), k * 2f, -60f);
                break;
            case TehlikeTuru.Kaya: // halka
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    Cubuk(new Vector3(Mathf.Cos(a) * k, 0f, Mathf.Sin(a) * k), k * 0.8f, -i * 45f + 90f);
                }
                break;
            case TehlikeTuru.Diken: // çarpı
                Cubuk(Vector3.zero, k * 2.6f, 45f); Cubuk(Vector3.zero, k * 2.6f, -45f);
                break;
            default: // bıçak: eşittir
                Cubuk(new Vector3(0f, 0f, k * 0.45f), k * 2.4f, 0f); Cubuk(new Vector3(0f, 0f, -k * 0.45f), k * 2.4f, 0f);
                break;
        }
        return s;
    }

    // Lejant / renk körü için şekil yazısı
    public static string SembolYazi(TehlikeTuru t) => t switch
    {
        TehlikeTuru.CokenZemin => "[ ]",
        TehlikeTuru.Alev => "/\\",
        TehlikeTuru.Kaya => "( )",
        TehlikeTuru.Diken => "X",
        _ => "=",
    };

    static string RkEk => DRTercihler.RenkKoru ? "_rk" : "";
    Material IzMalzemesi(TehlikeTuru t) => M("iz" + t + RkEk, IzRengi(t));

    const float DikenDerinligi = 1.2f;

    // Kodla üretilen ateş: yukarı savrulan turuncu parçacıklar + titreyen turuncu ışık
    Transform AtesOlustur(Transform ebeveyn, Vector3 merkez)
    {
        var go = new GameObject("Ates");
        go.transform.SetParent(ebeveyn, false);
        go.transform.position = merkez + Vector3.up * 0.05f;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ana = ps.main;
        ana.loop = true;
        ana.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        ana.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        ana.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
        ana.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ana.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.45f, 0.1f));
        ana.simulationSpace = ParticleSystemSimulationSpace.World;
        ana.maxParticles = 250;
        ana.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var yayim = ps.emission;
        yayim.rateOverTime = 70f;

        var sekil = ps.shape;
        sekil.shapeType = ParticleSystemShapeType.Cone;
        sekil.angle = 12f;
        sekil.radius = KARE * 0.25f;

        var renk = ps.colorOverLifetime;
        renk.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.45f),
                    new GradientColorKey(new Color(0.6f, 0.08f, 0.02f), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        renk.color = g;

        var boyut = ps.sizeOverLifetime;
        boyut.enabled = true;
        boyut.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = ParcacikMalzemesi();
        r.renderMode = ParticleSystemRenderMode.Billboard;

        var isik = new GameObject("AtesIsigi").AddComponent<Light>();
        isik.transform.SetParent(go.transform, false);
        isik.transform.position = merkez + Vector3.up * 1.2f;
        isik.type = LightType.Point;
        isik.color = new Color(1f, 0.55f, 0.2f);
        isik.range = 5f;
        isik.intensity = 2.5f;
        isik.shadows = LightShadows.None;

        ps.Play();
        return go.transform;
    }

    // Sallanan bıçak: tavandaki mafsal + uzun kol + koridoru kesen geniş bıçak (ağzı parlak)
    Transform BicakOlustur(Transform ebeveyn, Vector3 merkez, bool xYonu)
    {
        var pivot = new GameObject("Bicak").transform;
        pivot.SetParent(ebeveyn, false);
        pivot.position = merkez + Vector3.up * 3.1f;
        // x koridorunda z ekseni etrafında sallanır (bıçak koridoru enine keser)
        pivot.rotation = xYonu ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);

        var govde = new GameObject("Govde").transform; // sallanan kısım
        govde.SetParent(pivot, false);

        var celik = M("bicakCelik", new Color(0.62f, 0.64f, 0.7f));
        var agiz = M("bicakAgiz", new Color(1f, 0.25f, 0.2f), 1.6f);
        Parca(PrimitiveType.Cylinder, govde, new Vector3(0f, -1.1f, 0f), new Vector3(0.09f, 1.1f, 0.09f), celik, Quaternion.identity);
        Parca(PrimitiveType.Cube, govde, new Vector3(0f, -2.35f, 0f), new Vector3(0.08f, 0.55f, KARE * 0.85f), celik, Quaternion.identity);
        Parca(PrimitiveType.Cube, govde, new Vector3(0f, -2.65f, 0f), new Vector3(0.1f, 0.05f, KARE * 0.85f), agiz, Quaternion.identity);
        Parca(PrimitiveType.Sphere, pivot, Vector3.zero, Vector3.one * 0.3f, celik, Quaternion.identity);
        return pivot;
    }

    static GameObject Parca(PrimitiveType tur, Transform ebeveyn, Vector3 yer, Vector3 olcek, Material mat, Quaternion don)
    {
        var g = GameObject.CreatePrimitive(tur);
        var c = g.GetComponent<Collider>();
        if (Application.isPlaying) Destroy(c); else DestroyImmediate(c);
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yer;
        g.transform.localRotation = don;
        g.transform.localScale = olcek;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    static Material parcacik;
    static Material ParcacikMalzemesi()
    {
        if (A.parcacikMalzeme != null) return A.parcacikMalzeme;
        if (parcacik == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            parcacik = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        }
        return parcacik;
    }

    // ------------------------------------------------------------------ zaman
    // t: turun başından beri geçen saniye (Rehber için + önsezi süresi)
    // Koşucunun yeri (DRYerel her kare yazar). Koşucu tuzakları sadece yakınındayken görür,
    // uzaktakileri Rehber'in söylemesi gerekir.
    [System.NonSerialized] public Vector3 kosucuKonumu;

    // Rehber işaretleri bu katmanda: koşucu kamerası bu katmanı görmez (menüdeki ikili görüntü için)
    public const int IZ_KATMANI = 30;
    // İşaretler kaç saniye İLERİYİ göstersin (menüde: efektler şimdi, işaretler +3 sn)
    [System.NonSerialized] public float izOnsezi;
    // İşaretli haritada bile uzaktaki tuzak efektlerini gizle (menüdeki koşucu görüntüsü için)
    [System.NonSerialized] public bool uzaktakiniGizle;
    // Tur tekrarında her şey görünsün
    [System.NonSerialized] public bool hepsiniGoster;

    bool Gizli(Tehlike h)
    {
        if (hepsiniGoster || (gorucuGorunumu && !uzaktakiniGizle)) return false;
        float dx = h.kare.x * KARE - kosucuKonumu.x, dz = h.kare.y * KARE - kosucuKonumu.z;
        float r = A.tuzakGorusMesafesi;
        return dx * dx + dz * dz > r * r;
    }

    public void Guncelle(float t)
    {
        OgeleriGuncelle(t);
        YeniGuncelle(t);
        foreach (var h in tehlikeler)
        {
            float lp = h.YerelFaz(t);
            bool gizli = Gizli(h);
            // Rehber dondurduysa çalışmaz; zaman kırılmasında Rehber'e yalan söyleyebilir
            bool donuk = Donmus(h.kare, t);
            bool yalan = Yalan(h.kare, t);
            if (yalan && h.tur == TehlikeTuru.Bicak) lp = h.YerelFaz(t + h.periyot * 0.25f);
            if (donuk && h.tur == TehlikeTuru.Bicak) lp = 0f; // bıçak yukarıda donar
            // Uzaktaki tuzak koşucu için "boşta" gibi görünür (ölümcüllük ayrıca hesaplanır)
            bool calisiyor = h.AktifFaz(lp) && !donuk;
            if (yalan && h.tur != TehlikeTuru.Bicak) calisiyor = !calisiyor;
            bool aktif = calisiyor && !gizli;
            bool izDonuk = izOnsezi > 0f ? Donmus(h.kare, t + izOnsezi) : donuk;
            bool izAktif = izOnsezi > 0f ? h.Aktif(t + izOnsezi) && !izDonuk : aktif;
            if (h.ses != null) TuzakSesi(h, h.YerelFaz(t), donuk);
            switch (h.tur)
            {
                case TehlikeTuru.CokenZemin:
                {
                    var p = h.zemin.position;
                    p.y = aktif ? Mathf.Lerp(0f, -2.6f, Mathf.Clamp01(lp / 0.15f)) : 0f;
                    h.zemin.position = p;
                    if (h.iz != null)
                    {
                        var hedef = izAktif ? M("cokenAktif" + RkEk, AktifRengi, 1.2f) : IzMalzemesi(h.tur);
                        if (h.iz.sharedMaterial != hedef) h.iz.sharedMaterial = hedef;
                    }
                    break;
                }
                case TehlikeTuru.Diken:
                {
                    // Aktif olunca 0.12 sn'de yukarı fırlar, sonra geri iner
                    float yuk = aktif ? Mathf.Clamp01(lp / 0.12f) : Mathf.Clamp01(1f - (lp - h.sure) / 0.3f);
                    if (gizli || (donuk && !yalan) || (!aktif && lp - h.sure > 0.3f)) yuk = 0f;
                    var p = h.efekt.position;
                    float hedefY = h.efektY - DikenDerinligi * (1f - yuk);
                    if (Mathf.Abs(p.y - hedefY) > 0.001f) h.efekt.position = new Vector3(p.x, hedefY, p.z);
                    if (h.iz != null)
                    {
                        var hedef = izAktif ? M("dikenAktif" + RkEk, AktifRengi, 1.2f) : IzMalzemesi(h.tur);
                        if (h.iz.sharedMaterial != hedef) h.iz.sharedMaterial = hedef;
                    }
                    break;
                }
                case TehlikeTuru.Alev:
                {
                    if (h.efekt.gameObject.activeSelf != aktif) h.efekt.gameObject.SetActive(aktif);
                    if (aktif && A.alev.model != null)
                    {
                        float titre = 0.85f + 0.15f * Mathf.Sin(t * 37f + h.faz * 10f);
                        h.efekt.localScale = new Vector3(titre, 1f, titre);
                    }
                    break;
                }
                case TehlikeTuru.Bicak:
                {
                    if (h.efekt.gameObject.activeSelf == gizli) h.efekt.gameObject.SetActive(!gizli);
                    if (!gizli)
                        h.efekt.GetChild(0).localRotation = Quaternion.Euler(0f, 0f, 62f * h.BicakAcisi(lp));
                    break;
                }
                case TehlikeTuru.Kaya:
                {
                    const float dusus = 0.8f;
                    bool gorunur = !gizli && (aktif || (!donuk && !yalan && lp > h.periyot - dusus));
                    if (h.efekt.gameObject.activeSelf != gorunur) h.efekt.gameObject.SetActive(gorunur);
                    if (gorunur)
                    {
                        float y = h.efektY;
                        if (!aktif)
                        {
                            float f = (lp - (h.periyot - dusus)) / dusus;
                            y = Mathf.Lerp(h.efektY + 12f, h.efektY, f * f);
                        }
                        var p = h.efekt.position;
                        h.efekt.position = new Vector3(p.x, y, p.z);
                    }
                    break;
                }
            }

            // Alev ve kaya işaretleri de çalışırken kızarsın (çöken zemin / diken yukarıda yapıyor)
            if ((h.tur == TehlikeTuru.Alev || h.tur == TehlikeTuru.Kaya || h.tur == TehlikeTuru.Bicak) && h.iz != null)
            {
                var hedef = izAktif ? M("aktif" + h.tur + RkEk, AktifRengi, 1.2f) : IzMalzemesi(h.tur);
                if (h.iz.sharedMaterial != hedef) h.iz.sharedMaterial = hedef;
            }
            // Renk körü: çalışacak tuzağın şekli büyür
            if (h.sembol != null)
            {
                float hs = izAktif ? 1.35f + 0.1f * Mathf.Sin(Time.time * 12f) : 1f;
                h.sembol.localScale = new Vector3(hs, 1f, hs);
            }
            // Donmuş tuzağın işareti buz mavisi
            if (izDonuk && h.iz != null)
            {
                var buz = M("izBuz", new Color(0.55f, 0.85f, 1f), 1.4f);
                if (h.iz.sharedMaterial != buz) h.iz.sharedMaterial = buz;
            }
        }
    }

    // Tuzak görünmese de sesi duyulur: koşucu için önemli ipucu
    void TuzakSesi(Tehlike h, float lp, bool donuk)
    {
        bool calisiyor = h.AktifFaz(lp) && !donuk;
        switch (h.tur)
        {
            case TehlikeTuru.Bicak:
                if (calisiyor && !h.sesAktif) h.ses.PlayOneShot(DRSes.Klip(DRSesTuru.Bicak));
                break;
            case TehlikeTuru.Alev:
                if (calisiyor && !h.ses.isPlaying)
                {
                    h.ses.clip = DRSes.Klip(DRSesTuru.Ates);
                    h.ses.loop = true;
                    h.ses.time = Random.Range(0f, h.ses.clip.length * 0.8f);
                    h.ses.Play();
                }
                else if (!calisiyor && h.ses.isPlaying) h.ses.Stop();
                break;
            case TehlikeTuru.Diken:
                if (calisiyor && !h.sesAktif) h.ses.PlayOneShot(DRSes.Klip(DRSesTuru.Diken));
                break;
            case TehlikeTuru.CokenZemin:
                if (calisiyor && !h.sesAktif) h.ses.PlayOneShot(DRSes.Klip(DRSesTuru.Cokme));
                break;
            case TehlikeTuru.Kaya:
                if (!calisiyor && lp > h.periyot - 0.8f && !h.kayaDusuyor)
                {
                    h.kayaDusuyor = true;
                    h.ses.PlayOneShot(DRSes.Klip(DRSesTuru.KayaGurultu), 0.7f);
                }
                if (calisiyor && !h.sesAktif)
                {
                    h.kayaDusuyor = false;
                    h.ses.PlayOneShot(DRSes.Klip(DRSesTuru.KayaCarpma));
                }
                break;
        }
        h.sesAktif = calisiyor;
    }

    // ================================================================== EŞYALAR / ÖZEL KARELER
    // Anahtar (kilitli çıkış), sahte çıkış, piller, zamanlı kapılar. Hepsi seed'den: iki bilgisayarda aynı.
    public class Kapi
    {
        public Vector2Int kare;
        public bool xYonu;
        public float periyot, faz, acikOran;
        public Transform panel;
        public BoxCollider carpisma;
        public Renderer iz;
        public AudioSource ses;
        public bool sonKapali;

        public bool Kapali(float t)
        {
            float a = t - faz;
            float lp = a - periyot * Mathf.Floor(a / periyot);
            return lp >= periyot * acikOran;
        }
    }

    public bool GolgeVar { get; private set; }
    public Vector2Int GolgeBaslangic { get; private set; }
    public readonly List<Vector2Int> Saklanmalar = new List<Vector2Int>();
    readonly List<Transform> saklanmaObjeleri = new List<Transform>();
    public bool SaklanmaMi(Vector2Int k) => Saklanmalar.Contains(k);

    public Vector2Int RastgeleZemin(System.Random r)
    {
        for (int i = 0; i < 100; i++)
        {
            var p = new Vector2Int(r.Next(1, N - 1), r.Next(1, N - 1));
            if (ZeminMi(p)) return p;
        }
        return Baslangic;
    }

    // En kısa yol (BFS). yol: bas dahil, son dahil
    public void YolBul(Vector2Int bas, Vector2Int son, List<Vector2Int> yol)
    {
        yol.Clear();
        if (!ZeminMi(bas) || !ZeminMi(son)) return;
        var once = new Dictionary<Vector2Int, Vector2Int> { [bas] = bas };
        var q = new Queue<Vector2Int>();
        q.Enqueue(bas);
        var y4 = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (q.Count > 0)
        {
            var k = q.Dequeue();
            if (k == son) break;
            foreach (var y in y4)
            {
                var n = k + y;
                if (!ZeminMi(n) || once.ContainsKey(n)) continue;
                once[n] = k;
                q.Enqueue(n);
            }
        }
        if (!once.ContainsKey(son)) return;
        for (var k = son; k != bas; k = once[k]) yol.Add(k);
        yol.Add(bas);
        yol.Reverse();
    }

    public bool AnahtarVar { get; private set; }
    public Vector2Int Anahtar { get; private set; }
    public bool SahteVar { get; private set; }
    public Vector2Int SahteCikis { get; private set; }
    public readonly List<Vector2Int> Piller = new List<Vector2Int>();
    readonly List<Transform> pilObjeleri = new List<Transform>();
    readonly List<Kapi> kapilar = new List<Kapi>();
    Transform anahtarObje, kilitObje;

    // Ağdan gelen durum (DRYerel her kare yazar)
    [System.NonSerialized] public bool anahtarAlindi;
    [System.NonSerialized] public int pilMaske;

    public int PilIndeksi(Vector2Int k) => Piller.IndexOf(k);
    public bool KapiVar => kapilar.Count > 0;
    public bool TurVar(TehlikeTuru t)
    {
        foreach (var h in tehlikeler) if (h.tur == t) return true;
        return false;
    }
    public bool TehlikeMi(Vector2Int k) => harita.ContainsKey(k);

    int KomsuZemin(Vector2Int p)
    {
        int n = 0;
        if (ZeminMi(p + Vector2Int.right)) n++;
        if (ZeminMi(p + Vector2Int.left)) n++;
        if (ZeminMi(p + Vector2Int.up)) n++;
        if (ZeminMi(p + Vector2Int.down)) n++;
        return n;
    }

    void OgeleriYerlestir(System.Random rng, int zorluk, int[,] mesafe)
    {
        var dolu = new HashSet<Vector2Int>(harita.Keys) { Baslangic, Cikis };
        var cikmazlar = new List<Vector2Int>();
        for (int z = 1; z < N - 1; z++)
            for (int x = 1; x < N - 1; x++)
            {
                var p = new Vector2Int(x, z);
                if (!duvar[x, z] && !dolu.Contains(p) && KomsuZemin(p) == 1 && mesafe[x, z] > 2) cikmazlar.Add(p);
            }
        // En uzaktan yakına
        cikmazlar.Sort((a, b) => mesafe[b.x, b.y].CompareTo(mesafe[a.x, a.y]));

        // Anahtar: uzak çıkmazlardan biri (çıkışın yanında olmasın)
        if (Acik(DRSunum.ANAHTAR, zorluk, A.anahtarSeviyesi) && cikmazlar.Count > 0)
        {
            int ust = Mathf.Max(1, cikmazlar.Count / 2);
            var a = cikmazlar[rng.Next(ust)];
            Anahtar = a;
            AnahtarVar = true;
            cikmazlar.Remove(a);
            dolu.Add(a);
        }

        // Sahte çıkış: kalan en uzak çıkmaz
        if (Acik(DRSunum.SAHTE, zorluk, A.sahteCikisSeviyesi) && cikmazlar.Count > 0)
        {
            SahteCikis = cikmazlar[0];
            SahteVar = true;
            cikmazlar.RemoveAt(0);
            dolu.Add(SahteCikis);
        }

        // Piller: önce çıkmazlar, yetmezse rastgele boş kare
        int pil = A.pilSayisi + zorluk / 2;
        for (int i = 0; i < pil && cikmazlar.Count > 0; i++)
        {
            var p = cikmazlar[rng.Next(cikmazlar.Count)];
            cikmazlar.Remove(p);
            Piller.Add(p);
            dolu.Add(p);
        }
        for (int deneme = 0; Piller.Count < pil && deneme < 200; deneme++)
        {
            var p = new Vector2Int(rng.Next(1, N - 1), rng.Next(1, N - 1));
            if (duvar[p.x, p.y] || dolu.Contains(p)) continue;
            Piller.Add(p);
            dolu.Add(p);
        }

        // Kovalayan gölge + saklanma köşeleri (kalan çıkmazlar)
        if (Acik(DRSunum.GOLGE, zorluk, A.golgeSeviyesi))
        {
            GolgeVar = true;
            GolgeBaslangic = cikmazlar.Count > 0 ? cikmazlar[0] : Cikis;
            for (int i = 0; i < A.saklanmaSayisi && cikmazlar.Count > 1; i++)
            {
                var p = cikmazlar[1 + rng.Next(cikmazlar.Count - 1)];
                cikmazlar.Remove(p);
                Saklanmalar.Add(p);
                dolu.Add(p);
            }
        }

        // Zamanlı kapılar: düz koridorlara, tuzakların yanına değil
        if (Acik(DRSunum.KAPI, zorluk, A.kapiSeviyesi))
        {
            int kapi = Mathf.Min(4, 1 + (zorluk - A.kapiSeviyesi) / 2);
            var adaylar = new List<Vector2Int>();
            for (int z = 2; z < N - 2; z++)
                for (int x = 2; x < N - 2; x++)
                {
                    var p = new Vector2Int(x, z);
                    if (duvar[x, z] || dolu.Contains(p) || KomsuTehlike(p)) continue;
                    bool xY = !duvar[x - 1, z] && !duvar[x + 1, z] && duvar[x, z - 1] && duvar[x, z + 1];
                    bool zY = !duvar[x, z - 1] && !duvar[x, z + 1] && duvar[x - 1, z] && duvar[x + 1, z];
                    if (xY || zY) adaylar.Add(p);
                }
            for (int i = 0; i < kapi && adaylar.Count > 0; i++)
            {
                var p = adaylar[rng.Next(adaylar.Count)];
                adaylar.Remove(p);
                adaylar.RemoveAll(q => Mathf.Abs(q.x - p.x) + Mathf.Abs(q.y - p.y) < 4);
                var k = new Kapi
                {
                    kare = p,
                    xYonu = !duvar[p.x - 1, p.y] && !duvar[p.x + 1, p.y],
                    periyot = 4f + (float)rng.NextDouble() * 2.5f,
                    acikOran = 0.5f + (float)rng.NextDouble() * 0.15f
                };
                k.faz = (float)rng.NextDouble() * k.periyot;
                kapilar.Add(k);
                dolu.Add(p);
            }
        }
    }

    void OgeleriInsaEt()
    {
        var ogeler = new GameObject("Ogeler").transform;
        ogeler.SetParent(kok, false);

        // ---- Anahtar (altın, döner) + çıkışta kırmızı parmaklıklar
        if (AnahtarVar)
        {
            var altin = M("altin", new Color(1f, 0.78f, 0.2f), 1.8f);
            var a = new GameObject("Anahtar").transform;
            a.SetParent(ogeler, false);
            a.position = KareMerkez(Anahtar) + Vector3.up * 1.1f;
            Parca(PrimitiveType.Cylinder, a, new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.04f, 0.42f), altin, Quaternion.Euler(90f, 0f, 0f));
            Parca(PrimitiveType.Cube, a, new Vector3(0f, -0.12f, 0f), new Vector3(0.09f, 0.62f, 0.09f), altin, Quaternion.identity);
            Parca(PrimitiveType.Cube, a, new Vector3(0.1f, -0.36f, 0f), new Vector3(0.16f, 0.07f, 0.09f), altin, Quaternion.identity);
            Parca(PrimitiveType.Cube, a, new Vector3(0.08f, -0.2f, 0f), new Vector3(0.12f, 0.06f, 0.09f), altin, Quaternion.identity);
            var l = new GameObject("Isik").AddComponent<Light>();
            l.transform.SetParent(a, false);
            l.type = LightType.Point; l.color = new Color(1f, 0.8f, 0.3f); l.range = 3.5f; l.intensity = 2f; l.shadows = LightShadows.None;
            anahtarObje = a;
            IzKoy(Anahtar, M("izAnahtar", new Color(1f, 0.78f, 0.2f), 1.2f));

            var kirmizi = M("kilit", new Color(1f, 0.2f, 0.18f), 2f);
            var k = new GameObject("Kilit").transform;
            k.SetParent(ogeler, false);
            k.position = KareMerkez(Cikis);
            for (int i = -2; i <= 2; i++)
            {
                Parca(PrimitiveType.Cylinder, k, new Vector3(i * KARE * 0.18f, 1.2f, 0f), new Vector3(0.07f, 1.2f, 0.07f), kirmizi, Quaternion.identity);
                Parca(PrimitiveType.Cylinder, k, new Vector3(0f, 1.2f, i * KARE * 0.18f), new Vector3(0.07f, 1.2f, 0.07f), kirmizi, Quaternion.identity);
            }
            kilitObje = k;
        }

        // ---- Sahte çıkış: koşucu için gerçeğinin aynısı, Rehber'de kırmızı çarpı
        if (SahteVar)
        {
            A.cikisKapisi.Olustur("SahteCikis", ogeler, KareMerkez(SahteCikis), false, YuvaMalzemesi("cikis", A.cikisKapisi));
            var carpi = M("izSahte", new Color(1f, 0.15f, 0.15f), 2f);
            var c = new GameObject("SahteIsaret").transform;
            c.SetParent(ogeler, false);
            c.position = KareMerkez(SahteCikis) + Vector3.up * 0.05f;
            var c1 = Parca(PrimitiveType.Cube, c, Vector3.zero, new Vector3(KARE * 1.0f, 0.05f, 0.22f), carpi, Quaternion.Euler(0f, 45f, 0f));
            var c2 = Parca(PrimitiveType.Cube, c, Vector3.zero, new Vector3(KARE * 1.0f, 0.05f, 0.22f), carpi, Quaternion.Euler(0f, -45f, 0f));
            c1.layer = c2.layer = IZ_KATMANI;
        }

        // ---- Piller (yeşil parlayan)
        var yesil = M("pil", new Color(0.3f, 1f, 0.45f), 2f);
        var gri = M("pilGovde", new Color(0.25f, 0.27f, 0.3f));
        foreach (var p in Piller)
        {
            var b = new GameObject("Pil").transform;
            b.SetParent(ogeler, false);
            b.position = KareMerkez(p) + Vector3.up * 0.8f;
            Parca(PrimitiveType.Cylinder, b, Vector3.zero, new Vector3(0.28f, 0.3f, 0.28f), gri, Quaternion.identity);
            Parca(PrimitiveType.Cylinder, b, new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.18f, 0.3f), yesil, Quaternion.identity);
            Parca(PrimitiveType.Cylinder, b, new Vector3(0f, 0.34f, 0f), new Vector3(0.12f, 0.05f, 0.12f), gri, Quaternion.identity);
            pilObjeleri.Add(b);
            IzKoy(p, M("izPil", new Color(0.3f, 1f, 0.45f), 1f));
        }

        // ---- Saklanma köşeleri: koyu perde + mor parıltı
        var perde = M("perde", new Color(0.08f, 0.05f, 0.1f));
        var mor = M("saklanma", new Color(0.62f, 0.35f, 1f), 1.4f);
        foreach (var p in Saklanmalar)
        {
            // Çıkmazın ağzı hangi yönde? Perde oraya asılır
            var acik = ZeminMi(p + Vector2Int.right) ? Vector2Int.right : ZeminMi(p + Vector2Int.left) ? Vector2Int.left
                     : ZeminMi(p + Vector2Int.up) ? Vector2Int.up : Vector2Int.down;
            var s = new GameObject("Saklanma").transform;
            s.SetParent(ogeler, false);
            s.position = KareMerkez(p) + new Vector3(acik.x, 0f, acik.y) * KARE * 0.42f;
            s.rotation = Quaternion.LookRotation(new Vector3(acik.x, 0f, acik.y));
            for (int i = -2; i <= 2; i++) // şerit şerit perde
                Parca(PrimitiveType.Cube, s, new Vector3(i * KARE * 0.17f, 1.15f, 0.02f * (i % 2)), new Vector3(KARE * 0.16f, 2.1f, 0.04f), perde, Quaternion.Euler(0f, 0f, i * 1.5f));
            Parca(PrimitiveType.Cube, s, new Vector3(0f, 2.25f, 0f), new Vector3(KARE * 0.95f, 0.08f, 0.08f), mor, Quaternion.identity);
            Parca(PrimitiveType.Cube, s, new Vector3(0f, 0.03f, -0.5f), new Vector3(KARE * 0.7f, 0.02f, 0.7f), mor, Quaternion.identity);
            saklanmaObjeleri.Add(s);
            IzKoy(p, M("izSaklanma", new Color(0.62f, 0.35f, 1f), 1f));
        }

        // ---- Zamanlı kapılar
        var celik = M("kapiCelik", new Color(0.42f, 0.45f, 0.5f));
        var serit = M("kapiSerit", new Color(1f, 0.69f, 0.13f), 1.2f);
        foreach (var k in kapilar)
        {
            var kok2 = new GameObject("Kapi").transform;
            kok2.SetParent(ogeler, false);
            kok2.position = KareMerkez(k.kare);
            kok2.rotation = k.xYonu ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            // panel koridoru enine kapatır (x koridorunda z boyunca)
            var panel = new GameObject("Panel").transform;
            panel.SetParent(kok2, false);
            Parca(PrimitiveType.Cube, panel, Vector3.zero, new Vector3(0.18f, 2.4f, KARE * 0.98f), celik, Quaternion.identity);
            Parca(PrimitiveType.Cube, panel, new Vector3(0.1f, 0.6f, 0f), new Vector3(0.02f, 0.12f, KARE * 0.9f), serit, Quaternion.identity);
            Parca(PrimitiveType.Cube, panel, new Vector3(-0.1f, 0.6f, 0f), new Vector3(0.02f, 0.12f, KARE * 0.9f), serit, Quaternion.identity);
            panel.localPosition = Vector3.up * 1.2f;
            var bc = panel.gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.3f, 2.4f, KARE);
            k.panel = panel;
            k.carpisma = bc;
            k.iz = IzKoy(k.kare, M("izKapiAcik", new Color(0.3f, 0.9f, 0.5f), 0.6f));
            if (sesler)
            {
                var sg = new GameObject("Ses");
                sg.transform.SetParent(kok2, false);
                sg.transform.localPosition = Vector3.up;
                k.ses = DRSes.UcBoyutlu(sg, A.tuzakDuyulmaMesafesi);
            }
        }
    }

    // Rehber katmanında ince işaret plakası
    Renderer IzKoy(Vector2Int kare, Material m)
    {
        var iz = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(iz.GetComponent<Collider>());
        iz.name = "Iz";
        iz.layer = IZ_KATMANI;
        iz.transform.SetParent(kok, false);
        iz.transform.position = KareMerkez(kare) + Vector3.up * 0.02f;
        iz.transform.localScale = new Vector3(KARE * 0.9f, 0.02f, KARE * 0.9f);
        var r = iz.GetComponent<Renderer>();
        r.sharedMaterial = m;
        return r;
    }

    bool Uzak(Vector2Int k)
    {
        if (hepsiniGoster || (gorucuGorunumu && !uzaktakiniGizle)) return false;
        float dx = k.x * KARE - kosucuKonumu.x, dz = k.y * KARE - kosucuKonumu.z;
        float r = A.tuzakGorusMesafesi * 1.2f;
        return dx * dx + dz * dz > r * r;
    }

    // ---- Duvar meşaleleri: karanlıkta küçük ışık adaları (koşucu için yön işareti)
    readonly List<Light> mesaleIsiklari = new List<Light>();

    void MesaleleriKur()
    {
        var kap = new GameObject("Mesaleler").transform;
        kap.SetParent(kok, false);
        var y4 = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        int sayi = 0;
        for (int z = 1; z < N - 1 && sayi < A.mesaleEnFazla; z++)
            for (int x = 1; x < N - 1 && sayi < A.mesaleEnFazla; x++)
            {
                var p = new Vector2Int(x, z);
                if (!ZeminMi(p) || harita.ContainsKey(p) || p == Baslangic || p == Cikis || KaranlikMi(p)) continue;
                foreach (var y in y4)
                {
                    if (ZeminMi(p + y)) continue; // o tarafta duvar yok
                    // Seed'e bağlı olmadan ama iki bilgisayarda aynı: konumdan karma sayı
                    int karma = ((x * 73856093) ^ (z * 19349663) ^ (y.x * 83492791 + y.y * 2654435)) & 0x7fffffff;
                    if (karma % 1000 >= A.mesaleYogunlugu * 10f) continue;
                    var yon = new Vector3(y.x, 0f, y.y);
                    var m = new GameObject("Mesale").transform;
                    m.SetParent(kap, false);
                    m.position = KareMerkez(p) + yon * (KARE * 0.46f) + Vector3.up * 1.55f;
                    m.rotation = Quaternion.LookRotation(-yon); // yüzü koridora
                    A.mesale.Olustur("Model", m, m.position, false, YuvaMalzemesi("mesale", A.mesale));
                    // Küçük gerçek ateş (parçacık); ışığı ayrı ekleniyor
                    var ates = AtesOlustur(m, m.position + Vector3.up * 0.42f + yon * 0.05f);
                    ates.localScale = Vector3.one * 0.22f;
                    foreach (var l in ates.GetComponentsInChildren<Light>()) Destroy(l.gameObject);
                    var isik = new GameObject("Isik").AddComponent<Light>();
                    isik.transform.SetParent(m, false);
                    isik.transform.position = m.position + Vector3.up * 0.55f - yon * 0.35f;
                    isik.type = LightType.Point;
                    isik.color = A.mesaleIsigi;
                    isik.range = A.mesaleMenzili;
                    isik.intensity = A.mesaleSiddeti;
                    isik.shadows = LightShadows.None;
                    mesaleIsiklari.Add(isik);
                    sayi++;
                    break; // bir kareye bir meşale
                }
            }
    }

    void OgeleriGuncelle(float t)
    {
        // Meşaleler titrer
        for (int i = 0; i < mesaleIsiklari.Count; i++)
            if (mesaleIsiklari[i] != null)
                mesaleIsiklari[i].intensity = A.mesaleSiddeti * (0.75f + 0.35f * Mathf.PerlinNoise(Time.time * 3.1f, i * 7.3f));
        float sallan = Mathf.Sin(Time.time * 2.4f) * 0.12f;
        if (anahtarObje != null)
        {
            bool goster = !anahtarAlindi && !Uzak(Anahtar);
            if (anahtarObje.gameObject.activeSelf != goster) anahtarObje.gameObject.SetActive(goster);
            if (goster)
            {
                anahtarObje.position = KareMerkez(Anahtar) + Vector3.up * (1.1f + sallan);
                anahtarObje.rotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
            }
        }
        if (kilitObje != null && kilitObje.gameObject.activeSelf == anahtarAlindi)
            kilitObje.gameObject.SetActive(!anahtarAlindi);

        for (int i = 0; i < saklanmaObjeleri.Count; i++)
        {
            bool g = !Uzak(Saklanmalar[i]);
            if (saklanmaObjeleri[i].gameObject.activeSelf != g) saklanmaObjeleri[i].gameObject.SetActive(g);
        }

        for (int i = 0; i < pilObjeleri.Count; i++)
        {
            bool alindi = (pilMaske & (1 << i)) != 0;
            bool goster = !alindi && !Uzak(Piller[i]);
            var b = pilObjeleri[i];
            if (b.gameObject.activeSelf != goster) b.gameObject.SetActive(goster);
            if (goster)
            {
                b.position = KareMerkez(Piller[i]) + Vector3.up * (0.8f + sallan);
                b.rotation = Quaternion.Euler(0f, Time.time * 70f, 0f);
            }
        }

        foreach (var k in kapilar)
        {
            bool kapali = k.Kapali(t);
            // Kapanırken / açılırken 0.35 sn kayar
            float hedefY = kapali ? 1.2f : -1.3f;
            var lp = k.panel.localPosition;
            lp.y = Mathf.MoveTowards(lp.y, hedefY, Time.deltaTime * 2.5f / 0.35f);
            k.panel.localPosition = lp;
            // Koşucu tam kapının içindeyse çarpışma açılmaz (sıkışmasın)
            float dx = k.kare.x * KARE - kosucuKonumu.x, dz = k.kare.y * KARE - kosucuKonumu.z;
            bool icinde = (k.xYonu ? Mathf.Abs(dx) : Mathf.Abs(dz)) < A.kosucuYaricapi + 0.25f
                          && (k.xYonu ? Mathf.Abs(dz) : Mathf.Abs(dx)) < KARE * 0.6f;
            bool carp = lp.y > 0f && !icinde;
            if (k.carpisma.enabled != carp) k.carpisma.enabled = carp;
            if (k.ses != null && kapali != k.sonKapali) k.ses.PlayOneShot(DRSes.Klip(DRSesTuru.Kapi), 0.8f);
            k.sonKapali = kapali;
            if (k.iz != null)
            {
                bool izKapali = izOnsezi > 0f ? k.Kapali(t + izOnsezi) : kapali;
                var m = izKapali ? M("izKapiKapali", new Color(1f, 0.35f, 0.2f), 1f) : M("izKapiAcik", new Color(0.3f, 0.9f, 0.5f), 0.6f);
                if (k.iz.sharedMaterial != m) k.iz.sharedMaterial = m;
            }
        }
    }

    public bool Olumcul(Vector2Int kare, float t, out int sebep)
    {
        sebep = 0;
        if (!harita.TryGetValue(kare, out var h)) return false;
        sebep = (int)h.tur;
        return h.Aktif(t) && !Donmus(kare, t);
    }

    // ------------------------------------------------------------------ yardımcılar
    public Vector2Int KareBul(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / KARE), Mathf.RoundToInt(p.z / KARE));
    public Vector3 KareMerkez(Vector2Int k) => new Vector3(k.x * KARE, 0f, k.y * KARE);
    public bool ZeminMi(Vector2Int k) => duvar != null && k.x >= 0 && k.y >= 0 && k.x < N && k.y < N && !duvar[k.x, k.y];
}
