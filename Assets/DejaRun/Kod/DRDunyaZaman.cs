// ============================================================================
// DÉJÀ RUN · DRDunyaZaman.cs
// Mekanik: Haritanın zaman mekanikleri: kayan duvarlar, yankı kapısı (koşucunun birkaç sn önceki
//          hâli plakaya basar), kör nokta, karanlık bölge, zaman kırılması.
// Neden:   Temel 'Rehber 3 sn ileriyi görür' fikrinin üstüne iki oyuncunun birlikte çözmesi gereken
//          bulmacalar kurmak için.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

// DÉJÀ RUN - Haritanın zaman mekanikleri (DRDunya'nın devamı)
//  - Kayan duvar: bazı duvarlar inip kalkar, kısa yol açar. Rehber 3 sn önceden görür.
//  - Yankı kapısı: basınç plakasına koşucunun YANKISI (birkaç saniye önceki hâli) basarsa kapı açılır.
//  - Kör nokta: Rehber'in göremediği sisli bölge.   - Karanlık bölge: fenerin çalışmadığı bölge.
//  - Zaman kırılması: Rehber'in gördüğü gelecek kısa süre bozulur, bazı tuzaklar yalan söyler.
//  - Tuzak dondurma (Rehber) ve ışık kristalleri (koşucu).
// Hepsi seed'den üretilir: iki bilgisayarda birebir aynı.
public partial class DRDunya
{
    // Sunum modunda hangi parçaların kurulacağı (DRSunum bitleri; 0 = normal oyun, seviyeye göre)
    public static int SunumMaske;
    static bool Acik(int bit, int zorluk, int seviye) =>
        SunumMaske != 0 ? (SunumMaske & bit) != 0 : zorluk >= seviye;

    // ================================================================== KAYAN DUVAR
    public class KayanDuvar
    {
        public Vector2Int kare;
        public float periyot, faz, acikOran, derinlik;
        public Transform blok;
        public Collider carpisma;
        public Renderer iz;
        public AudioSource ses;
        public bool sonKapali = true;

        // Kapalı = duvar yukarıda (normal duvar)
        public bool Kapali(float t)
        {
            float a = t - faz;
            float lp = a - periyot * Mathf.Floor(a / periyot);
            return lp >= periyot * acikOran;
        }
    }

    readonly List<KayanDuvar> kayanlar = new List<KayanDuvar>();
    readonly HashSet<Vector2Int> kayanSet = new HashSet<Vector2Int>();
    public bool KayanVar => kayanlar.Count > 0;
    bool KayanMi(Vector2Int p) => kayanSet.Contains(p);

    // ================================================================== YANKI KAPISI
    public class EkoKapi
    {
        public Vector2Int plaka, kare;
        public bool xYonu;
        public Transform panel;
        public BoxCollider carpisma;
        public Renderer plakaR, iz;
        public AudioSource ses;
        public bool sonAcik;
    }

    readonly List<EkoKapi> ekoKapilar = new List<EkoKapi>();
    public bool EkoVar => ekoKapilar.Count > 0;
    // Yankının yeri (DRYerel her kare yazar; görünmüyorsa false)
    [System.NonSerialized] public Vector3 ekoKonumu;
    [System.NonSerialized] public bool ekoGorunur;
    Transform ekoObje;
    Light ekoIsik;
    public bool PlakaMi(Vector2Int k) { foreach (var e in ekoKapilar) if (e.plaka == k) return true; return false; }

    // ================================================================== BÖLGELER
    public bool KorNoktaVar { get; private set; }
    public bool KaranlikVar { get; private set; }
    Vector2Int korMerkez, karanlikMerkez;
    int bolgeR;
    Transform sis;
    Renderer sisUst;

    static int Uzaklik(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    public bool KaranlikMi(Vector2Int k) => KaranlikVar && Uzaklik(k, karanlikMerkez) <= bolgeR;
    public bool KorNoktaMi(Vector2Int k) => KorNoktaVar && Uzaklik(k, korMerkez) <= bolgeR;

    // ================================================================== ZAMAN KIRILMASI
    readonly List<float> kirilmalar = new List<float>();
    readonly List<HashSet<Vector2Int>> yalanlar = new List<HashSet<Vector2Int>>();
    float kirilmaSure;

    int KirilmaIndeksi(float t)
    {
        for (int i = 0; i < kirilmalar.Count; i++)
            if (t >= kirilmalar[i] && t < kirilmalar[i] + kirilmaSure) return i;
        return -1;
    }

    // Rehber'in ekranında şu an kırılma var mı (t = Rehber'in gördüğü zaman)
    public bool KirilmaAktif(float t) => KirilmaIndeksi(t) >= 0;

    // Bu tuzak şu an Rehber'e yalan mı söylüyor
    bool Yalan(Vector2Int k, float t)
    {
        if (!gorucuGorunumu || hepsiniGoster || izOnsezi > 0f) return false;
        int i = KirilmaIndeksi(t);
        return i >= 0 && yalanlar[i].Contains(k);
    }

    // ================================================================== TUZAK DONDURMA
    class Donma
    {
        public Vector2Int kare;
        public float bas, son;
        public Transform buz;
    }

    readonly List<Donma> donmalar = new List<Donma>();

    public bool Donmus(Vector2Int k, float t)
    {
        for (int i = 0; i < donmalar.Count; i++)
        {
            var d = donmalar[i];
            if (d.kare == k && t >= d.bas && t < d.son) return true;
        }
        return false;
    }

    // Ağdan gelir: bu tuzak [bas, son) arasında çalışmaz
    public void Dondur(Vector2Int k, float bas, float son)
    {
        if (kok == null || !harita.ContainsKey(k)) return;
        var d = new Donma { kare = k, bas = bas, son = son };
        var buz = new GameObject("Buz").transform;
        buz.SetParent(kok, false);
        buz.position = KareMerkez(k);
        var m = M("buz", new Color(0.55f, 0.85f, 1f), 1.6f);
        Parca(PrimitiveType.Cube, buz, new Vector3(0f, 0.14f, 0f), new Vector3(KARE * 0.96f, 0.22f, KARE * 0.96f), m, Quaternion.identity);
        for (int i = 0; i < 4; i++) // buz sarkıtları
            Parca(PrimitiveType.Cube, buz, new Vector3((i % 2 - 0.5f) * KARE * 0.5f, 0.5f, (i / 2 - 0.5f) * KARE * 0.5f),
                  new Vector3(0.18f, 0.7f, 0.18f), m, Quaternion.Euler(0f, 45f, 12f * (i - 1.5f)));
        var l = new GameObject("Isik").AddComponent<Light>();
        l.transform.SetParent(buz, false);
        l.transform.localPosition = Vector3.up * 1.2f;
        l.type = LightType.Point; l.color = new Color(0.55f, 0.85f, 1f); l.range = 3.5f; l.intensity = 2f; l.shadows = LightShadows.None;
        buz.gameObject.SetActive(false);
        d.buz = buz;
        donmalar.Add(d);
    }

    // ================================================================== IŞIK KRİSTALLERİ
    readonly List<Transform> kristaller = new List<Transform>();

    public void KristalEkle(Vector3 p)
    {
        if (kok == null) return;
        var kr = new GameObject("Kristal").transform;
        kr.SetParent(kok, false);
        kr.position = new Vector3(p.x, 0f, p.z);
        var m = M("kristal", new Color(0.6f, 0.95f, 1f), 3f);
        var govde = new GameObject("Govde").transform;
        govde.SetParent(kr, false);
        govde.localPosition = Vector3.up * 0.55f;
        Parca(PrimitiveType.Cube, govde, Vector3.zero, new Vector3(0.28f, 0.28f, 0.28f), m, Quaternion.Euler(45f, 0f, 45f));
        Parca(PrimitiveType.Cube, govde, new Vector3(0f, 0.22f, 0f), new Vector3(0.14f, 0.32f, 0.14f), m, Quaternion.Euler(0f, 45f, 0f));
        Parca(PrimitiveType.Cylinder, kr, new Vector3(0f, 0.02f, 0f), new Vector3(0.7f, 0.01f, 0.7f), M("kristalTaban", new Color(0.3f, 0.7f, 1f), 1.5f), Quaternion.identity);
        var l = new GameObject("Isik").AddComponent<Light>();
        l.transform.SetParent(kr, false);
        l.transform.localPosition = Vector3.up * 1.1f;
        l.type = LightType.Point; l.color = new Color(0.6f, 0.92f, 1f); l.range = 5.5f; l.intensity = 2.6f; l.shadows = LightShadows.None;
        kristaller.Add(kr);
        IzKoy(KareBul(p), M("izKristal", new Color(0.6f, 0.95f, 1f), 1.4f));
    }

    // ================================================================== kurulum
    void YeniTemizle()
    {
        kayanlar.Clear();
        kayanSet.Clear();
        ekoKapilar.Clear();
        ekoObje = null;
        ekoIsik = null;
        ekoGorunur = false;
        KorNoktaVar = KaranlikVar = false;
        sis = null;
        sisUst = null;
        kirilmalar.Clear();
        yalanlar.Clear();
        donmalar.Clear();
        kristaller.Clear();
    }

    void YeniYerlestir(int seed, int zorluk, int[,] mesafe)
    {
        var rng = new System.Random(unchecked(seed * 31 + 977)); // eski yerleşimleri bozmasın diye ayrı sayı dizisi
        bolgeR = Mathf.Max(1, A.bolgeYaricap);

        var dolu = new HashSet<Vector2Int>(harita.Keys) { Baslangic, Cikis };
        if (AnahtarVar) dolu.Add(Anahtar);
        if (SahteVar) dolu.Add(SahteCikis);
        foreach (var p in Piller) dolu.Add(p);
        foreach (var p in Saklanmalar) dolu.Add(p);
        foreach (var k in kapilar) dolu.Add(k.kare);
        if (GolgeVar) dolu.Add(GolgeBaslangic);

        int enUzak = 1;
        for (int x = 0; x < N; x++) for (int z = 0; z < N; z++) enUzak = Mathf.Max(enUzak, mesafe[x, z]);

        // ---- 1) Yankı kapısı: çıkış yolunun üstünde, 3 kare önünde basınç plakası
        if (Acik(DRSunum.EKO, zorluk, A.ekoSeviyesi))
        {
            var yol = new List<Vector2Int>();
            YolBul(Baslangic, Cikis, yol);
            int adet = zorluk >= A.ekoSeviyesi + 3 || SunumMaske != 0 ? 2 : 1;
            var adaylar = new List<int>();
            for (int i = Mathf.Max(5, (int)(yol.Count * 0.3f)); i < (int)(yol.Count * 0.85f); i++)
            {
                var k = yol[i];
                if (dolu.Contains(k) || KomsuTehlike(k)) continue;
                bool xY = !duvar[k.x - 1, k.y] && !duvar[k.x + 1, k.y] && duvar[k.x, k.y - 1] && duvar[k.x, k.y + 1];
                bool zY = !duvar[k.x, k.y - 1] && !duvar[k.x, k.y + 1] && duvar[k.x - 1, k.y] && duvar[k.x + 1, k.y];
                if (!xY && !zY) continue;
                bool temiz = true;
                for (int j = i - 3; j < i; j++) if (harita.ContainsKey(yol[j]) || dolu.Contains(yol[j])) temiz = false;
                foreach (var kp in kapilar) if (Mathf.Abs(kp.kare.x - k.x) + Mathf.Abs(kp.kare.y - k.y) < 3) temiz = false;
                if (temiz) adaylar.Add(i);
            }
            for (int n = 0; n < adet && adaylar.Count > 0; n++)
            {
                int i = adaylar[rng.Next(adaylar.Count)];
                adaylar.RemoveAll(j => Mathf.Abs(j - i) < 8);
                var k = yol[i];
                ekoKapilar.Add(new EkoKapi { kare = k, plaka = yol[i - 3], xYonu = !duvar[k.x - 1, k.y] && !duvar[k.x + 1, k.y] });
                dolu.Add(k);
                dolu.Add(yol[i - 3]);
            }
        }

        // ---- 2) Kayan duvarlar: iki koridoru ayıran tek duvar; açılınca kısa yol olur
        if (Acik(DRSunum.KAYAN, zorluk, A.kayanDuvarSeviyesi))
        {
            int adet = Mathf.Clamp(A.kayanDuvarSayisi + (zorluk - A.kayanDuvarSeviyesi) / 2, 1, 6);
            var adaylar = new List<(Vector2Int p, int fark)>();
            for (int z = 2; z < N - 2; z++)
                for (int x = 2; x < N - 2; x++)
                {
                    if (!duvar[x, z]) continue;
                    Vector2Int a, b;
                    if (!duvar[x - 1, z] && !duvar[x + 1, z] && duvar[x, z - 1] && duvar[x, z + 1]) { a = new Vector2Int(x - 1, z); b = new Vector2Int(x + 1, z); }
                    else if (!duvar[x, z - 1] && !duvar[x, z + 1] && duvar[x - 1, z] && duvar[x + 1, z]) { a = new Vector2Int(x, z - 1); b = new Vector2Int(x, z + 1); }
                    else continue;
                    if (mesafe[a.x, a.y] < 0 || mesafe[b.x, b.y] < 0) continue;
                    int fark = Mathf.Abs(mesafe[a.x, a.y] - mesafe[b.x, b.y]);
                    if (fark >= 6) adaylar.Add((new Vector2Int(x, z), fark));
                }
            adaylar.Sort((u, v) => v.fark.CompareTo(u.fark));
            if (adaylar.Count > adet * 3) adaylar.RemoveRange(adet * 3, adaylar.Count - adet * 3);
            for (int n = 0; n < adet && adaylar.Count > 0; n++)
            {
                var sec = adaylar[rng.Next(adaylar.Count)];
                adaylar.RemoveAll(q => Mathf.Abs(q.p.x - sec.p.x) + Mathf.Abs(q.p.y - sec.p.y) < 4);
                var kd = new KayanDuvar
                {
                    kare = sec.p,
                    periyot = 6f + (float)rng.NextDouble() * 3f,
                    acikOran = 0.4f + (float)rng.NextDouble() * 0.12f
                };
                kd.faz = (float)rng.NextDouble() * kd.periyot;
                kayanlar.Add(kd);
                kayanSet.Add(sec.p);
            }
        }

        // ---- 3) Bölgeler: kör nokta (Rehber göremez) ve karanlık bölge (fener çalışmaz)
        Vector2Int BolgeSec(Vector2Int? uzakDur)
        {
            var aday = new List<Vector2Int>();
            for (int z = 1; z < N - 1; z++)
                for (int x = 1; x < N - 1; x++)
                {
                    var p = new Vector2Int(x, z);
                    if (duvar[x, z]) continue;
                    float f = mesafe[x, z] / (float)enUzak;
                    if (f < 0.25f || f > 0.8f) continue;
                    if (Uzaklik(p, Baslangic) <= bolgeR + 1 || Uzaklik(p, Cikis) <= bolgeR + 1) continue;
                    if (uzakDur.HasValue && Uzaklik(p, uzakDur.Value) < bolgeR * 2 + 3) continue;
                    aday.Add(p);
                }
            return aday.Count > 0 ? aday[rng.Next(aday.Count)] : new Vector2Int(-100, -100);
        }
        if (Acik(DRSunum.KOR, zorluk, A.korNoktaSeviyesi))
        {
            korMerkez = BolgeSec(null);
            KorNoktaVar = korMerkez.x > 0;
        }
        if (Acik(DRSunum.KARANLIK, zorluk, A.karanlikSeviyesi))
        {
            karanlikMerkez = BolgeSec(KorNoktaVar ? korMerkez : (Vector2Int?)null);
            KaranlikVar = karanlikMerkez.x > 0;
        }

        // ---- 4) Zaman kırılmaları: turun ortasında, Rehber'in gördüğü zamanda
        if (Acik(DRSunum.KIRILMA, zorluk, A.kirilmaSeviyesi) && tehlikeler.Count > 0)
        {
            kirilmaSure = A.kirilmaSuresi;
            // Sunumda süre yok: kırılma her ~15 sn'de bir tekrar eder
            float tur = SunumMaske != 0 ? 300f : A.TurSuresi(zorluk);
            int adet = SunumMaske != 0 ? 18 : Mathf.Max(1, A.kirilmaSayisi + (zorluk - A.kirilmaSeviyesi) / 3);
            float aralik = Mathf.Max(kirilmaSure + 2f, (tur - 16f) / adet);
            for (int i = 0; i < adet; i++)
            {
                float bas = 9f + i * aralik + (float)rng.NextDouble() * Mathf.Max(0f, aralik - kirilmaSure - 1f);
                if (bas + kirilmaSure > tur) break;
                kirilmalar.Add(bas);
                var y = new HashSet<Vector2Int>();
                for (int j = 0; j < A.kirilmaYalanSayisi * 3 && y.Count < A.kirilmaYalanSayisi; j++)
                    y.Add(tehlikeler[rng.Next(tehlikeler.Count)].kare);
                yalanlar.Add(y);
            }
        }
    }

    // Kayan duvarın karesi: altında zemin, üstünde inip kalkan duvar bloğu
    void KayanDuvarInsa(Vector2Int p, Transform duvarlar, Transform zeminler, Material mDuvar, Material mZemin)
    {
        var kd = kayanlar.Find(q => q.kare == p);
        Vector3 m = KareMerkez(p);
        A.zemin.Olustur($"KayanZemin {p.x},{p.y}", zeminler, m, false, mZemin);
        var blok = A.duvar.Olustur($"KayanDuvar {p.x},{p.y}", duvarlar, m, true, mDuvar);
        kd.blok = blok.transform;
        kd.carpisma = blok.GetComponent<Collider>();
        float boy = A.duvar.hedefBoyut.y > 0f ? A.duvar.hedefBoyut.y : 2.2f;
        kd.derinlik = boy + 0.15f;
        // Üstünde mor çizgiler: herkes bunun hareketli olduğunu anlasın
        var mor = M("kayanSerit", new Color(0.7f, 0.4f, 1f), 1.8f);
        Parca(PrimitiveType.Cube, kd.blok, new Vector3(0f, boy + 0.02f, 0f), new Vector3(KARE * 0.9f, 0.05f, 0.14f), mor, Quaternion.identity);
        Parca(PrimitiveType.Cube, kd.blok, new Vector3(0f, boy + 0.02f, 0f), new Vector3(0.14f, 0.05f, KARE * 0.9f), mor, Quaternion.identity);
        Parca(PrimitiveType.Cube, kd.blok, new Vector3(0f, boy * 0.55f, 0f), new Vector3(KARE * 1.01f, 0.08f, KARE * 1.01f), mor, Quaternion.identity);
        kd.iz = IzKoy(p, M("izKayanAcik", new Color(0.7f, 0.4f, 1f), 1f));
        if (sesler)
        {
            var sg = new GameObject("Ses");
            sg.transform.SetParent(blok.transform, false);
            sg.transform.localPosition = Vector3.up;
            kd.ses = DRSes.UcBoyutlu(sg, A.tuzakDuyulmaMesafesi);
        }
    }

    void YeniInsa()
    {
        var kap = new GameObject("ZamanMekanikleri").transform;
        kap.SetParent(kok, false);

        // ---- Yankı kapıları + basınç plakaları
        var celik = M("ekoCelik", new Color(0.32f, 0.3f, 0.42f));
        var ekoRenk = M("ekoSerit", new Color(0.45f, 0.85f, 1f), 2f);
        foreach (var e in ekoKapilar)
        {
            var kok2 = new GameObject("YankiKapisi").transform;
            kok2.SetParent(kap, false);
            kok2.position = KareMerkez(e.kare);
            kok2.rotation = e.xYonu ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            var panel = new GameObject("Panel").transform;
            panel.SetParent(kok2, false);
            Parca(PrimitiveType.Cube, panel, Vector3.zero, new Vector3(0.2f, 2.4f, KARE * 0.98f), celik, Quaternion.identity);
            for (int i = -1; i <= 1; i++) // saat kadranı gibi parlak çizgiler
                Parca(PrimitiveType.Cube, panel, new Vector3(0.11f, i * 0.55f, 0f), new Vector3(0.02f, 0.08f, KARE * 0.8f), ekoRenk, Quaternion.identity);
            Parca(PrimitiveType.Cylinder, panel, new Vector3(0.12f, 0f, 0f), new Vector3(0.6f, 0.02f, 0.6f), ekoRenk, Quaternion.Euler(0f, 0f, 90f));
            panel.localPosition = Vector3.up * 1.2f;
            var bc = panel.gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.3f, 2.4f, KARE);
            e.panel = panel;
            e.carpisma = bc;
            e.iz = IzKoy(e.kare, M("izEkoKapali", new Color(0.45f, 0.85f, 1f), 0.8f));

            // Basınç plakası
            var pl = new GameObject("BasincPlakasi").transform;
            pl.SetParent(kap, false);
            pl.position = KareMerkez(e.plaka);
            Parca(PrimitiveType.Cylinder, pl, new Vector3(0f, 0.03f, 0f), new Vector3(KARE * 0.7f, 0.03f, KARE * 0.7f), celik, Quaternion.identity);
            e.plakaR = Parca(PrimitiveType.Cylinder, pl, new Vector3(0f, 0.06f, 0f), new Vector3(KARE * 0.5f, 0.02f, KARE * 0.5f), ekoRenk, Quaternion.identity).GetComponent<Renderer>();
            IzKoy(e.plaka, M("izPlaka", new Color(0.45f, 0.85f, 1f), 1.2f));
            if (sesler)
            {
                var sg = new GameObject("Ses");
                sg.transform.SetParent(kok2, false);
                sg.transform.localPosition = Vector3.up;
                e.ses = DRSes.UcBoyutlu(sg, A.tuzakDuyulmaMesafesi);
            }
        }

        // ---- Yankı: koşucunun birkaç saniye önceki hâli (titreyen mavi silüet)
        if (EkoVar)
        {
            ekoObje = new GameObject("Yanki").transform;
            ekoObje.SetParent(kap, false);
            var hayalet = M("yanki", new Color(0.35f, 0.75f, 1f), 2.2f);
            Parca(PrimitiveType.Capsule, ekoObje, new Vector3(0f, 0.9f, 0f), new Vector3(0.55f, 0.85f, 0.4f), hayalet, Quaternion.identity);
            Parca(PrimitiveType.Sphere, ekoObje, new Vector3(0f, 1.95f, 0f), Vector3.one * 0.38f, hayalet, Quaternion.identity);
            Parca(PrimitiveType.Cylinder, ekoObje, new Vector3(0f, 0.03f, 0f), new Vector3(1.1f, 0.01f, 1.1f), hayalet, Quaternion.identity);
            ekoIsik = new GameObject("Isik").AddComponent<Light>();
            ekoIsik.transform.SetParent(ekoObje, false);
            ekoIsik.transform.localPosition = Vector3.up * 1.4f;
            ekoIsik.type = LightType.Point; ekoIsik.color = new Color(0.35f, 0.75f, 1f); ekoIsik.range = 3.5f; ekoIsik.intensity = 1.6f; ekoIsik.shadows = LightShadows.None;
            ekoObje.gameObject.SetActive(false);
        }

        float duvarBoy = A.duvar.hedefBoyut.y > 0f ? A.duvar.hedefBoyut.y : 2.2f;

        // ---- Kör nokta: sadece Rehber'in ekranında, bölgenin üstünde koyu sis
        if (KorNoktaVar && gorucuGorunumu)
        {
            sis = new GameObject("KorNokta").transform;
            sis.SetParent(kap, false);
            sis.position = KareMerkez(korMerkez);
            float g = (bolgeR * 2 + 1) * KARE;
            var koyu = M("sis", new Color(0.05f, 0.04f, 0.08f));
            var alt = Parca(PrimitiveType.Cube, sis, new Vector3(0f, duvarBoy + 0.5f, 0f), new Vector3(g, 0.3f, g), koyu, Quaternion.identity);
            alt.layer = IZ_KATMANI;
            var ust = Parca(PrimitiveType.Cube, sis, new Vector3(0f, duvarBoy + 0.7f, 0f), new Vector3(g * 0.92f, 0.05f, g * 0.92f), M("sisParilti", new Color(0.35f, 0.2f, 0.55f), 0.6f), Quaternion.identity);
            ust.layer = IZ_KATMANI;
            sisUst = ust.GetComponent<Renderer>();
            // kenar çizgisi
            var kenar = M("sisKenar", new Color(0.62f, 0.35f, 1f), 1.6f);
            for (int i = 0; i < 4; i++)
            {
                bool yatay = i < 2;
                float s = (i % 2 == 0 ? 1f : -1f) * g * 0.5f;
                var c = Parca(PrimitiveType.Cube, sis, yatay ? new Vector3(0f, duvarBoy + 0.75f, s) : new Vector3(s, duvarBoy + 0.75f, 0f),
                              yatay ? new Vector3(g, 0.06f, 0.12f) : new Vector3(0.12f, 0.06f, g), kenar, Quaternion.identity);
                c.layer = IZ_KATMANI;
            }
        }

        // ---- Karanlık bölge: Rehber'de mor kesikli çerçeve (tuzak işaretlerini kapatmaz)
        if (KaranlikVar)
        {
            var kr = new GameObject("KaranlikBolge").transform;
            kr.SetParent(kap, false);
            kr.position = KareMerkez(karanlikMerkez);
            float g = (bolgeR * 2 + 1) * KARE;
            var mor = M("karanlikKenar", new Color(0.5f, 0.2f, 0.9f), 1.8f);
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 5; j++)
                {
                    bool yatay = i < 2;
                    float s = (i % 2 == 0 ? 1f : -1f) * g * 0.5f;
                    float u = (j - 2) * g / 5f;
                    var c = Parca(PrimitiveType.Cube, kr, yatay ? new Vector3(u, 0.05f, s) : new Vector3(s, 0.05f, u),
                                  yatay ? new Vector3(g / 7f, 0.04f, 0.16f) : new Vector3(0.16f, 0.04f, g / 7f), mor, Quaternion.identity);
                    c.layer = IZ_KATMANI;
                }
        }
    }

    void YeniGuncelle(float t)
    {
        // ---- Kayan duvarlar
        foreach (var kd in kayanlar)
        {
            if (kd.blok == null) continue;
            bool kapali = kd.Kapali(t);
            var p = kd.blok.position;
            float hedefY = kapali ? 0f : -kd.derinlik;
            p.y = Mathf.MoveTowards(p.y, hedefY, Time.deltaTime * kd.derinlik / 0.5f);
            kd.blok.position = p;
            bool icinde = KareBul(kosucuKonumu) == kd.kare;
            bool carp = p.y > -kd.derinlik * 0.6f && !icinde;
            if (kd.carpisma != null && kd.carpisma.enabled != carp) kd.carpisma.enabled = carp;
            if (kd.ses != null && kapali != kd.sonKapali) kd.ses.PlayOneShot(DRSes.Klip(DRSesTuru.KayaGurultu), 0.5f);
            kd.sonKapali = kapali;
            if (kd.iz != null)
            {
                bool izKapali = izOnsezi > 0f ? kd.Kapali(t + izOnsezi) : kapali;
                var m = izKapali ? M("izKayanKapali", new Color(0.35f, 0.15f, 0.5f), 0.4f) : M("izKayanAcik", new Color(0.7f, 0.4f, 1f), 1f);
                if (kd.iz.sharedMaterial != m) kd.iz.sharedMaterial = m;
            }
        }

        // ---- Yankı ve yankı kapıları
        if (ekoObje != null)
        {
            if (ekoObje.gameObject.activeSelf != ekoGorunur) ekoObje.gameObject.SetActive(ekoGorunur);
            if (ekoGorunur)
            {
                ekoObje.position = new Vector3(ekoKonumu.x, 0f, ekoKonumu.z);
                // hologram gibi titrer
                float tt = Time.time;
                float s = 1f + 0.05f * Mathf.Sin(tt * 23f);
                ekoObje.localScale = new Vector3(s, 1f, s);
                if (ekoIsik != null) ekoIsik.intensity = 1.2f + 0.6f * Mathf.PerlinNoise(tt * 8f, 0.5f);
            }
        }
        var ekoKare = KareBul(ekoKonumu);
        var kosucuKare = KareBul(kosucuKonumu);
        foreach (var e in ekoKapilar)
        {
            if (e.panel == null) continue;
            bool acik = ekoGorunur && ekoKare == e.plaka;
            var lp = e.panel.localPosition;
            lp.y = Mathf.MoveTowards(lp.y, acik ? -1.3f : 1.2f, Time.deltaTime * 2.5f / 0.3f);
            e.panel.localPosition = lp;
            float dx = e.kare.x * KARE - kosucuKonumu.x, dz = e.kare.y * KARE - kosucuKonumu.z;
            bool icinde = (e.xYonu ? Mathf.Abs(dx) : Mathf.Abs(dz)) < A.kosucuYaricapi + 0.25f
                          && (e.xYonu ? Mathf.Abs(dz) : Mathf.Abs(dx)) < KARE * 0.6f;
            bool carp = lp.y > 0f && !icinde;
            if (e.carpisma.enabled != carp) e.carpisma.enabled = carp;
            if (e.ses != null && acik != e.sonAcik) e.ses.PlayOneShot(DRSes.Klip(DRSesTuru.Kapi), 0.8f);
            e.sonAcik = acik;
            // Plaka: yankı basınca parlak, koşucu basınca yarı parlak (kayıt alınıyor)
            if (e.plakaR != null)
            {
                var m = acik ? M("plakaAktif", new Color(0.6f, 0.95f, 1f), 4f)
                      : kosucuKare == e.plaka ? M("plakaKayit", new Color(0.45f, 0.85f, 1f), 2.5f)
                      : M("ekoSerit", new Color(0.45f, 0.85f, 1f), 2f);
                if (e.plakaR.sharedMaterial != m) e.plakaR.sharedMaterial = m;
            }
            if (e.iz != null)
            {
                var m = acik ? M("izEkoAcik", new Color(0.3f, 0.9f, 0.5f), 0.6f) : M("izEkoKapali", new Color(0.45f, 0.85f, 1f), 0.8f);
                if (e.iz.sharedMaterial != m) e.iz.sharedMaterial = m;
            }
        }

        // ---- Buzlar (Rehber kendi gördüğü zamanda, koşucu şimdide görür)
        for (int i = donmalar.Count - 1; i >= 0; i--)
        {
            var d = donmalar[i];
            if (d.buz == null) { donmalar.RemoveAt(i); continue; }
            bool aktif = t >= d.bas && t < d.son;
            if (d.buz.gameObject.activeSelf != aktif) d.buz.gameObject.SetActive(aktif);
            if (aktif)
            {
                float kalan = d.son - t;
                d.buz.localScale = Vector3.one * (kalan < 0.4f ? Mathf.Lerp(0.2f, 1f, kalan / 0.4f) : 1f);
            }
        }

        // ---- Kristaller döner
        foreach (var k in kristaller)
            if (k != null && k.childCount > 0)
                k.GetChild(0).localRotation = Quaternion.Euler(0f, Time.time * 40f, 0f);

        // ---- Kör nokta sisi hafifçe dalgalanır
        if (sisUst != null)
            sisUst.transform.localScale = new Vector3(sisUst.transform.localScale.x, 0.05f + 0.03f * Mathf.Sin(Time.time * 1.7f), sisUst.transform.localScale.z);
    }

    // Kayan duvar koşucunun olduğu karede kapanıyorsa: koşucuyu açık komşu kareye it
    public bool DuvarItme(Vector3 p, float t, out Vector3 hedef)
    {
        hedef = p;
        var k = KareBul(p);
        foreach (var kd in kayanlar)
        {
            if (kd.kare != k || !kd.Kapali(t)) continue;
            var y4 = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            float enIyi = float.MaxValue;
            foreach (var y in y4)
            {
                var n = k + y;
                if (!ZeminMi(n)) continue;
                float d = (KareMerkez(n) - p).sqrMagnitude;
                if (d < enIyi) { enIyi = d; hedef = KareMerkez(n); }
            }
            return enIyi < float.MaxValue;
        }
        return false;
    }
}
