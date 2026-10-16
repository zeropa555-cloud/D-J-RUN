using System.Collections.Generic;
using UnityEngine;

// DÉJÀ RUN - Labirent ve oyun içi objelerin oluşturulması
// Harita bir "seed" sayısından üretilir: iki bilgisayar aynı seed ile birebir aynı haritayı kurar.
// Objeler DRAyarlar'daki model yuvalarından oluşur (model yoksa basit şekiller).
// Tuzaklar zamana bağlı bir formülle çalışır: "3 saniye sonrasını göstermek" = formüle şimdi + 3 vermek.

public enum TehlikeTuru { CokenZemin = 0, Alev = 1, Kaya = 2, Diken = 3 }

public class Tehlike
{
    public Vector2Int kare;
    public TehlikeTuru tur;
    public float periyot, faz, sure;
    public Transform zemin, efekt;
    public Renderer iz;          // Rehber'in gördüğü renkli işaret
    public AudioSource ses;      // Koşucu yaklaşınca duyar
    public bool sesAktif, kayaDusuyor;
    public float efektY;

    // 0..periyot arasında döngüdeki yeri
    public float YerelFaz(float t)
    {
        float a = t - faz;
        return a - periyot * Mathf.Floor(a / periyot);
    }

    public bool Aktif(float t) => YerelFaz(t) < sure;
}

public class DRDunya : MonoBehaviour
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
    }

    // gorucu = true ise tuzak kareleri renkli işaretli görünür (sadece Rehber'in ekranında)
    public void Kur(int seed, int zorluk, bool gorucu)
    {
        Temizle();
        // Ayarlar değişmiş olabilir: malzemeleri tazele
        malzemeler.Clear();
        gorucuGorunumu = gorucu;
        sesler = !gorucu && Application.isPlaying; // tuzak sesleri sadece koşucunun bilgisayarında
        var rng = new System.Random(seed);

        int k = A.HucreSayisi(zorluk);
        N = 2 * k + 1;
        duvar = new bool[N, N];
        for (int x = 0; x < N; x++)
            for (int z = 0; z < N; z++)
                duvar[x, z] = true;

        // 1) Labirenti kaz (derinlik öncelikli)
        var yonler2 = new[] { new Vector2Int(2, 0), new Vector2Int(-2, 0), new Vector2Int(0, 2), new Vector2Int(0, -2) };
        var yigin = new Stack<Vector2Int>();
        var adaylar = new List<Vector2Int>(4);
        var bas = new Vector2Int(1, 1);
        duvar[1, 1] = false;
        yigin.Push(bas);
        while (yigin.Count > 0)
        {
            var c = yigin.Peek();
            adaylar.Clear();
            foreach (var y in yonler2)
            {
                var n = c + y;
                if (n.x > 0 && n.y > 0 && n.x < N - 1 && n.y < N - 1 && duvar[n.x, n.y]) adaylar.Add(n);
            }
            if (adaylar.Count == 0) { yigin.Pop(); continue; }
            var s = adaylar[rng.Next(adaylar.Count)];
            duvar[(c.x + s.x) / 2, (c.y + s.y) / 2] = false;
            duvar[s.x, s.y] = false;
            yigin.Push(s);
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
        mesafe[1, 1] = 0;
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
                    tur = r < 0.35 ? TehlikeTuru.CokenZemin : r < 0.6 ? TehlikeTuru.Alev
                        : r < 0.8 ? TehlikeTuru.Kaya : TehlikeTuru.Diken,
                    periyot = 2.8f + (float)rng.NextDouble() * 2.4f
                };
                h.sure = h.tur == TehlikeTuru.CokenZemin ? 1.0f + (float)rng.NextDouble() * 0.6f
                       : h.tur == TehlikeTuru.Alev ? 0.8f + (float)rng.NextDouble() * 0.6f
                       : h.tur == TehlikeTuru.Diken ? 0.9f + (float)rng.NextDouble() * 0.5f
                       : 0.5f;
                h.faz = (float)rng.NextDouble() * h.periyot;
                tehlikeler.Add(h);
                harita[p] = h;
            }
        }

        Insa();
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
                    A.duvar.Olustur($"Duvar {x},{z}", duvarlar, m, true, mDuvar);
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

                // Rehber'e özel renkli işaret (zeminin hemen üstünde ince plaka)
                if (gorucuGorunumu)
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
            }
        }

        A.baslangicNoktasi.Olustur("Baslangic", kok, KareMerkez(Baslangic), false, YuvaMalzemesi("baslangic", A.baslangicNoktasi));
        A.cikisKapisi.Olustur("Cikis", kok, KareMerkez(Cikis), false, YuvaMalzemesi("cikis", A.cikisKapisi));
    }

    Material IzMalzemesi(TehlikeTuru t) =>
        t == TehlikeTuru.CokenZemin ? M("izCoken", A.cokenZeminIzi)
        : t == TehlikeTuru.Alev ? M("izAlev", A.alevIzi)
        : t == TehlikeTuru.Diken ? M("izDiken", A.dikenIzi)
        : M("izKaya", A.kayaIzi);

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

    bool Gizli(Tehlike h)
    {
        if (gorucuGorunumu && !uzaktakiniGizle) return false;
        float dx = h.kare.x * KARE - kosucuKonumu.x, dz = h.kare.y * KARE - kosucuKonumu.z;
        float r = A.tuzakGorusMesafesi;
        return dx * dx + dz * dz > r * r;
    }

    public void Guncelle(float t)
    {
        foreach (var h in tehlikeler)
        {
            float lp = h.YerelFaz(t);
            bool gizli = Gizli(h);
            // Uzaktaki tuzak koşucu için "boşta" gibi görünür (ölümcüllük ayrıca hesaplanır)
            bool aktif = lp < h.sure && !gizli;
            bool izAktif = izOnsezi > 0f ? h.Aktif(t + izOnsezi) : aktif;
            if (h.ses != null) TuzakSesi(h, lp);
            switch (h.tur)
            {
                case TehlikeTuru.CokenZemin:
                {
                    var p = h.zemin.position;
                    p.y = aktif ? Mathf.Lerp(0f, -2.6f, Mathf.Clamp01(lp / 0.15f)) : 0f;
                    h.zemin.position = p;
                    if (h.iz != null)
                    {
                        var hedef = izAktif ? M("cokenAktif", A.cokenZeminAktif, 1.2f) : IzMalzemesi(h.tur);
                        if (h.iz.sharedMaterial != hedef) h.iz.sharedMaterial = hedef;
                    }
                    break;
                }
                case TehlikeTuru.Diken:
                {
                    // Aktif olunca 0.12 sn'de yukarı fırlar, sonra geri iner
                    float yuk = aktif ? Mathf.Clamp01(lp / 0.12f) : Mathf.Clamp01(1f - (lp - h.sure) / 0.3f);
                    if (gizli || (!aktif && lp - h.sure > 0.3f)) yuk = 0f;
                    var p = h.efekt.position;
                    float hedefY = h.efektY - DikenDerinligi * (1f - yuk);
                    if (Mathf.Abs(p.y - hedefY) > 0.001f) h.efekt.position = new Vector3(p.x, hedefY, p.z);
                    if (h.iz != null)
                    {
                        var hedef = izAktif ? M("dikenAktif", A.cokenZeminAktif, 1.2f) : IzMalzemesi(h.tur);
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
                case TehlikeTuru.Kaya:
                {
                    const float dusus = 0.8f;
                    bool gorunur = !gizli && (aktif || lp > h.periyot - dusus);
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
            if ((h.tur == TehlikeTuru.Alev || h.tur == TehlikeTuru.Kaya) && h.iz != null)
            {
                var hedef = izAktif ? M("aktif" + h.tur, A.cokenZeminAktif, 1.2f) : IzMalzemesi(h.tur);
                if (h.iz.sharedMaterial != hedef) h.iz.sharedMaterial = hedef;
            }
        }
    }

    // Tuzak görünmese de sesi duyulur: koşucu için önemli ipucu
    void TuzakSesi(Tehlike h, float lp)
    {
        bool calisiyor = lp < h.sure;
        switch (h.tur)
        {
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

    public bool Olumcul(Vector2Int kare, float t, out int sebep)
    {
        sebep = 0;
        if (!harita.TryGetValue(kare, out var h)) return false;
        sebep = (int)h.tur;
        return h.Aktif(t);
    }

    // ------------------------------------------------------------------ yardımcılar
    public Vector2Int KareBul(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / KARE), Mathf.RoundToInt(p.z / KARE));
    public Vector3 KareMerkez(Vector2Int k) => new Vector3(k.x * KARE, 0f, k.y * KARE);
    public bool ZeminMi(Vector2Int k) => duvar != null && k.x >= 0 && k.y >= 0 && k.x < N && k.y < N && !duvar[k.x, k.y];
}
