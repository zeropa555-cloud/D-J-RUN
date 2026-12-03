// ============================================================================
// DÉJÀ RUN · DRYerelZaman.cs
// Mekanik: Rollere göre zaman yetenekleri: Koşucu F = zaman çapası, R = ışık kristali; Rehber
//          enerjiyle işaret/yol/sinyal, sağ tık = tuzak dondur; hain modunda sahte işaret ve
//          suçlama.
// Neden:   İki rolün birbirine muhtaç olması ve iletişimin oyunun kendisi olması için.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

// DÉJÀ RUN - Bu bilgisayardaki zaman mekanikleri (DRYerel'in devamı)
//  Koşucu:  F = zaman çapası, R = ışık kristali, H = (hain modunda) Rehber'i suçla
//  Rehber:  enerji (işaret / yol / sinyal harcar), SAĞ TIK = tuzak dondur, T = (hainsen) sahte işaret
//  Herkes:  yankı (koşucunun birkaç sn önceki hâli), zaman kırılması efekti
public partial class DRYerel
{
    // ---- arayüz okur
    public float Enerji { get; private set; }
    public int CapaHakki { get; private set; }
    public int KristalHakki { get; private set; }
    public int SahteHakki { get; private set; }
    public bool KirilmaVar { get; private set; }
    public float DondurKalan => Mathf.Max(0f, A.dondurBekleme - (Time.time - sonDondur));
    public bool KaranliktaYim { get; private set; }
    // Eğitim adımları için sayaçlar (her tur sıfırlanır)
    public float YurunenMesafe { get; private set; }
    public float BakisToplam { get; private set; }
    public bool PilAldi => yerelPilMaske != 0;
    public int TuzakGecis => turTuzak.Count;

    float sonDondur = -100f, suclamaOnay = -100f, karanlikCarpan = 1f;
    bool oncekiKirilma, oncekiKaranlik;

    public void Bildir(string m) => Uyari(m);

    void ZamanOlaylari(bool bagla)
    {
        if (bagla)
        {
            DROyun.Dirildi += Dirildi;
            DROyun.SuclamaGeldi += SuclamaGeldi;
            DROyun.DondurmaGeldi += DondurmaGeldi;
            DROyun.GunlukBitti += DRGunluk.Bitti;
            DROyun.GunlukDeneme += DRGunluk.DenemeEkle;
        }
        else
        {
            DROyun.Dirildi -= Dirildi;
            DROyun.SuclamaGeldi -= SuclamaGeldi;
            DROyun.DondurmaGeldi -= DondurmaGeldi;
            DROyun.GunlukBitti -= DRGunluk.Bitti;
            DROyun.GunlukDeneme -= DRGunluk.DenemeEkle;
        }
    }

    void ZamanSifirla()
    {
        Enerji = A.enerjiEnFazla;
        CapaHakki = A.capaHakki;
        KristalHakki = A.kristalSayisi;
        SahteHakki = 1;
        sonDondur = -100f;
        suclamaOnay = -100f;
        karanlikCarpan = 1f;
        KirilmaVar = oncekiKirilma = oncekiKaranlik = false;
        KaranliktaYim = false;
        YurunenMesafe = BakisToplam = 0f;
        ekoKayit.Clear();
    }

    // ------------------------------------------------------------------ YANKI
    struct EkoNokta { public float t; public Vector3 p; }
    readonly List<EkoNokta> ekoKayit = new List<EkoNokta>();

    void EkoGuncelle(DROyun oyun, DRDunya dunya, bool gorucu)
    {
        if (!dunya.EkoVar || oyun.SuAnkiAsama != Asama.Oyun)
        {
            dunya.ekoGorunur = false;
            return;
        }
        float tz = oyun.TurZamani;
        Vector3 p = gorucu ? oyun.KosucuPoz.Value : avatar.position;
        if (tz >= 0f && (ekoKayit.Count == 0 || tz - ekoKayit[ekoKayit.Count - 1].t >= 0.05f))
            ekoKayit.Add(new EkoNokta { t = tz, p = p });

        float hedef = tz - A.ekoGecikme;
        while (ekoKayit.Count > 2 && ekoKayit[1].t <= hedef) ekoKayit.RemoveAt(0);
        if (hedef < 0f || ekoKayit.Count == 0 || ekoKayit[0].t > hedef)
        {
            dunya.ekoGorunur = false;
            return;
        }
        var a = ekoKayit[0];
        var b = ekoKayit.Count > 1 ? ekoKayit[1] : a;
        float f = b.t > a.t ? Mathf.Clamp01((hedef - a.t) / (b.t - a.t)) : 0f;
        dunya.ekoKonumu = Vector3.Lerp(a.p, b.p, f);
        dunya.ekoGorunur = true;
    }

    // ------------------------------------------------------------------ ZAMAN ÇAPASI GÖRÜNTÜSÜ
    Transform capaObje;

    void CapaGoster(DROyun oyun)
    {
        bool goster = oyun != null && oyun.IsSpawned && oyun.CapaVar.Value && oyun.SuAnkiAsama == Asama.Oyun;
        if (capaObje == null)
        {
            if (!goster) return;
            capaObje = new GameObject("ZamanCapasi").transform;
            capaObje.SetParent(transform, false);
            var altin = DRDunya.YeniMalzeme(new Color(1f, 0.75f, 0.25f), 2.5f);
            var koyu = DRDunya.YeniMalzeme(new Color(0.25f, 0.2f, 0.12f));
            var govde = new GameObject("Govde").transform;
            govde.SetParent(capaObje, false);
            govde.localPosition = Vector3.up * 1.1f;
            // kum saati: iki disk, ortada parlayan çekirdek, üç direk
            CapaParca(PrimitiveType.Cylinder, govde, new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 0.04f, 0.7f), koyu);
            CapaParca(PrimitiveType.Cylinder, govde, new Vector3(0f, -0.55f, 0f), new Vector3(0.7f, 0.04f, 0.7f), koyu);
            CapaParca(PrimitiveType.Sphere, govde, new Vector3(0f, 0.25f, 0f), new Vector3(0.42f, 0.36f, 0.42f), altin);
            CapaParca(PrimitiveType.Sphere, govde, new Vector3(0f, -0.25f, 0f), new Vector3(0.42f, 0.36f, 0.42f), altin);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                CapaParca(PrimitiveType.Cylinder, govde, new Vector3(Mathf.Cos(a) * 0.3f, 0f, Mathf.Sin(a) * 0.3f), new Vector3(0.05f, 0.55f, 0.05f), koyu);
            }
            CapaParca(PrimitiveType.Cylinder, capaObje, new Vector3(0f, 0.03f, 0f), new Vector3(1.4f, 0.01f, 1.4f), altin);
            var l = new GameObject("Isik").AddComponent<Light>();
            l.transform.SetParent(capaObje, false);
            l.transform.localPosition = Vector3.up * 1.4f;
            l.type = LightType.Point; l.color = new Color(1f, 0.75f, 0.3f); l.range = 4.5f; l.intensity = 2.2f; l.shadows = LightShadows.None;
        }
        if (capaObje.gameObject.activeSelf != goster) capaObje.gameObject.SetActive(goster);
        if (!goster) return;
        var cp = oyun.CapaPoz.Value;
        capaObje.position = new Vector3(cp.x, 0f, cp.z);
        var g = capaObje.GetChild(0);
        g.localRotation = Quaternion.Euler(0f, Time.time * 35f, 0f);
        g.localPosition = Vector3.up * (1.1f + Mathf.Sin(Time.time * 2f) * 0.1f);
    }

    static void CapaParca(PrimitiveType tur, Transform ebeveyn, Vector3 yer, Vector3 olcek, Material m)
    {
        var g = GameObject.CreatePrimitive(tur);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yer;
        g.transform.localScale = olcek;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ------------------------------------------------------------------ KOŞUCU
    void KosucuZaman(DROyun oyun, DRDunya dunya, bool hareket)
    {
        if (!hareket || DRArayuz.Duraklatildi) return;
        var kare = dunya.KareBul(avatar.position);

        // Kayan duvar kapanıyorsa yanına it
        if (dunya.DuvarItme(avatar.position, oyun.TurZamani, out var itme))
        {
            Isinla(itme);
            Uyari("DUVAR KAPANDI!");
        }

        // F: zaman çapası
        if (DRTuslar.Basildi(DRAksiyon.Capa))
        {
            if (CapaHakki <= 0 || oyun.CapaVar.Value) Uyari("ÇAPA HAKKIN YOK");
            else if (dunya.TehlikeMi(kare) || (dunya.SahteVar && kare == dunya.SahteCikis) || !dunya.ZeminMi(kare))
                Uyari("BURAYA ÇAPA BIRAKILMAZ");
            else
            {
                CapaHakki--;
                oyun.CapaRpc(dunya.KareMerkez(kare));
                DRSes.Cal(DRSesTuru.Dejavu, 0.6f, 1.4f);
                Uyari("ZAMAN ÇAPASI BIRAKILDI  ·  ölürsen burada dirilirsin");
            }
        }

        // R: ışık kristali
        if (DRTuslar.Basildi(DRAksiyon.Kristal))
        {
            if (KristalHakki <= 0) Uyari("KRİSTAL KALMADI");
            else
            {
                KristalHakki--;
                oyun.KristalRpc(avatar.position);
            }
        }

        // H: Rehber'i suçla (hain modu, iki kez bas = onay)
        if (oyun.Mod == OyunModu.Hain && oyun.SuclamaDurum.Value == 0 && DRTuslar.Basildi(DRAksiyon.Sucla))
        {
            if (Time.time - suclamaOnay < 2.5f)
            {
                suclamaOnay = -100f;
                oyun.SuclaRpc();
            }
            else
            {
                suclamaOnay = Time.time;
                Uyari($"EMİN MİSİN?  Suçlamak için {DRTuslar.Ad(DRAksiyon.Sucla)} tuşuna TEKRAR bas");
            }
        }
    }

    // Karanlık bölgede fener söner (kristaller ve meşaleler yine yanar)
    void KaranlikFener(DRDunya dunya)
    {
        bool karanlik = dunya.KaranlikMi(dunya.KareBul(avatar.position));
        KaranliktaYim = karanlik;
        karanlikCarpan = Mathf.MoveTowards(karanlikCarpan, karanlik ? 0f : 1f, Time.deltaTime * 1.5f);
        if (karanlik && !oncekiKaranlik) Uyari("KARANLIK BÖLGE  ·  fenerin çalışmıyor!");
        oncekiKaranlik = karanlik;
        if (karanlikCarpan < 1f)
        {
            float titre = karanlikCarpan > 0.05f ? 0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 14f, 0.7f) : 1f;
            fener.intensity *= karanlikCarpan * titre;
        }
    }

    // ------------------------------------------------------------------ REHBER
    bool Harca(float m)
    {
        if (Enerji >= m)
        {
            Enerji -= m;
            return true;
        }
        Uyari("ENERJİ YETMİYOR");
        DRSes.Cal(DRSesTuru.Dur, 0.3f, 0.6f);
        return false;
    }

    void RehberZaman(DROyun oyun, DRDunya dunya, bool arayuzUstunde)
    {
        Enerji = Mathf.Min(A.enerjiEnFazla, Enerji + A.enerjiDolum * Time.deltaTime);

        // SAĞ TIK: tuzak dondur (Rehber'in gördüğü andan itibaren)
        if (DRInput.SagTik() && !arayuzUstunde && FareKaresi(out var k))
        {
            if (!dunya.TehlikeMi(k)) Uyari("Sadece TUZAK dondurulabilir");
            else if (DondurKalan > 0f) Uyari($"DONDURMA HAZIR DEĞİL  ({DondurKalan:0} sn)");
            else if (Harca(A.dondurMaliyet))
            {
                sonDondur = Time.time;
                oyun.DondurRpc(k.x, k.y);
            }
        }

        // T: sahte işaret (sadece hainsen, turda bir kez)
        if (DRTuslar.Basildi(DRAksiyon.SahteIsaret) && oyun.Mod == OyunModu.Hain)
        {
            bool hain = DROyun.BenimGorevimHain && DROyun.GorevTuru == oyun.Tur.Value;
            if (!hain) Uyari("Sahte işaret sadece HAİN Rehber'e açık");
            else if (SahteHakki <= 0) Uyari("SAHTE İŞARET KULLANILDI");
            else if (FareKaresi(out var sk))
            {
                SahteHakki--;
                oyun.SahteIsaretRpc(dunya.KareMerkez(sk));
            }
        }
    }

    // ------------------------------------------------------------------ SAĞ ÜSTTEKİ PENCERE
    // Rehber: ana ekran koşucunun gözü + pencerede harita (V ile tersi). Tab: haritayı büyüt.
    // İzleyici (sunumda hoca): serbest kamera + pencerede harita. Sunumda koşucu: F3 ile Rehber haritası.
    public static bool RehberGoz { get; set; } = true;
    bool pencereAcik, haritaPencerede;

    void PencereGuncelle(DROyun oyun, DRDunya dunya, bool gorucu, bool izleyici)
    {
        var pen = DRSunumPencere.Ornek;
        int mod = 0; // 0 yok, 1 harita (aydınlık, üstten), 2 koşucunun gözü (karanlık)
        string etiket = "";
        float izOn = 0f;
        if (pen != null && oyun.SuAnkiAsama == Asama.Oyun && !DejavuAktif)
        {
            if (izleyici) { mod = 1; etiket = "HARİTA  ·  <b>ŞİMDİ</b>"; }
            else if (gorucu)
            {
                mod = RehberGoz ? 1 : 2;
                etiket = RehberGoz ? $"HARİTA  ·  <b>+{oyun.Onsezi:0} SN</b>   <size=80%><color=#7C8696>V: değiştir · TAB: büyüt</color></size>"
                                   : "KOŞUCUNUN GÖZÜ   <size=80%><color=#7C8696>V: değiştir</color></size>";
            }
            else if ((oyun.Mod == OyunModu.Sunum && DRSunumPaneli.IkiliAcik) || oyun.Mod == OyunModu.Egitim)
            {
                mod = 1;
                izOn = oyun.Onsezi;
                etiket = $"REHBER GÖRÜNÜMÜ  ·  <b>+{oyun.Onsezi:0} SN</b>";
            }
        }
        haritaPencerede = mod == 1 && gorucu;
        if (pen != null)
        {
            pen.Goster(mod != 0);
            pen.Etiket(etiket);
            pen.Buyuk = mod == 1 && (gorucu || izleyici) && DRInput.Basili(DRTus.Tab) && !DRArayuz.Duraklatildi;
            pen.LejantGoster = mod == 1 || gorucu;
        }
        if (mod == 0)
        {
            if (pencereAcik)
            {
                pencereAcik = false;
                ikiliGoruntu = false;
                if (rehberKam != null) rehberKam.enabled = false;
                if (!DejavuAktif && !gorucu) { dunya.izOnsezi = 0f; KosucuIsareti(false); }
            }
            return;
        }
        pencereAcik = true;
        ikiliGoruntu = true;
        RehberKameraOlustur();
        var oran = pen.EkranOrani();
        rehberKam.rect = oran;
        rehberKam.enabled = pen.Gorunur && oran.width > 0.01f && oran.height > 0.01f;
        KosucuIsareti(true);
        if (mod == 1)
        {
            // Pencerede aydınlık harita; ana ekran karanlık (koşucu / Rehber'in koşucu gözü / karanlık izleyici)
            rehberKam.orthographic = true;
            rehberKam.cullingMask = ~0;
            rehberKam.transform.SetPositionAndRotation(dunya.Merkez + Vector3.up * 40f, Quaternion.Euler(90f, 0f, 0f));
            float aspect = oran.width * Screen.width / Mathf.Max(1f, oran.height * Screen.height);
            rehberKam.orthographicSize = dunya.Boyut * 0.5f * Mathf.Max(1f, 1f / aspect) + 0.5f;
            karanlikKam = izleyici ? (izleyiciKaranlik ? kamera : null) : kamera;
            karanliktaFener = !izleyici;
            dunya.izOnsezi = izOn;
        }
        else
        {
            // Rehber haritayı büyük görüyor; pencerede koşucunun karanlık gözü
            rehberKam.cullingMask = ~(1 << DRDunya.IZ_KATMANI);
            GozKamerasi(rehberKam, oyun);
            karanlikKam = rehberKam;
            karanliktaFener = true;
            dunya.izOnsezi = 0f;
        }
    }

    // Rehber / izleyici ekranında koşucu modeli sunucudaki yerine ve baktığı yöne gider
    void KosucuyuTakip(DROyun oyun)
    {
        cc.enabled = false;
        Vector3 hedef = oyun.KosucuPoz.Value;
        if (Vector3.Distance(avatar.position, hedef) > 4f) avatar.position = hedef;
        else avatar.position = Vector3.Lerp(avatar.position, hedef, 15f * Time.deltaTime);
        Vector3 hareket = avatar.position - oncekiPoz;
        hareket.y = 0f;
        float hiz = Time.deltaTime > 0f ? hareket.magnitude / Time.deltaTime / Mathf.Max(0.01f, A.kosucuHizi) : 0f;
        if (!oldum)
            avatar.rotation = Quaternion.Slerp(avatar.rotation, Quaternion.Euler(0f, oyun.KosucuBakis.Value.x, 0f), 12f * Time.deltaTime);
        oncekiPoz = avatar.position;
        AnimHiz(Mathf.Clamp01(hiz));
    }

    // Kamerayı koşucunun gözüne koyar (FPS ya da arkadan takip, koşucunun ayarına göre) ve feneri ona göre yerleştirir
    void GozKamerasi(Camera c, DROyun oyun)
    {
        float dt = Time.deltaTime;
        var p = avatar.position;
        var b = oyun.KosucuBakis.Value;
        c.orthographic = false;
        if (A.kosucuFPS)
        {
            c.fieldOfView = A.fpsGorusAcisi;
            var hedef = p + Vector3.up * A.gozYuksekligi;
            c.transform.position = Vector3.Distance(c.transform.position, hedef) > 3f ? hedef : Vector3.Lerp(c.transform.position, hedef, 14f * dt);
            c.transform.rotation = Quaternion.Slerp(c.transform.rotation, Quaternion.Euler(b.y, b.x, 0f), 14f * dt);
            fener.type = LightType.Spot;
            fener.spotAngle = A.elFeneriAcisi;
            fener.range = A.elFeneriMenzili;
            fener.transform.SetPositionAndRotation(c.transform.position + c.transform.right * 0.25f - Vector3.up * 0.15f, c.transform.rotation);
        }
        else
        {
            c.fieldOfView = A.kosucuKameraGorusAcisi;
            c.transform.position = Vector3.Lerp(c.transform.position, p + A.kosucuKameraOfset, 8f * dt);
            c.transform.LookAt(p + Vector3.up * 0.8f);
            fener.type = LightType.Point;
            fener.range = A.fenerMenzili;
            fener.transform.localPosition = new Vector3(0f, (A.kosucu.hedefBoyut.y > 0f ? A.kosucu.hedefBoyut.y : 1.8f) + 0.9f, 0.4f);
            fener.transform.localRotation = Quaternion.identity;
        }
        fener.intensity = A.fenerSiddeti * Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(oyun.KosucuPil.Value / 0.6f));
        fener.color = DRKozmetik.FenerRengi;
    }

    // ------------------------------------------------------------------ İZLEYİCİ (sunumda hoca): serbest kamera
    // WASD git · sağ tık basılı tut: etrafa bak · Space / Ctrl: yukarı / aşağı · Shift: hızlı
    // L: ışıkları aç / kapat (koşucunun karanlığı) · G: koşucunun yanına git
    bool izleyiciKaranlik, izleyiciBasladi;
    float serbestYaw, serbestPitch = 50f;
    Light izleyiciIsik;

    void Izleyici(DROyun oyun, DRDunya dunya)
    {
        float dt = Time.deltaTime;
        KosucuyuTakip(oyun);
        dunya.hepsiniGoster = true;                // bütün tuzaklar her yerden görünsün
        GovdeGorunur(true);
        Isik(izleyiciKaranlik);
        kamera.cullingMask = izleyiciKaranlik ? ~(1 << DRDunya.IZ_KATMANI) : ~0;
        kamera.orthographic = false;
        kamera.fieldOfView = 60f;

        if (!izleyiciBasladi)
        {
            izleyiciBasladi = true;
            kamera.transform.position = dunya.Merkez + new Vector3(0f, dunya.Boyut * 0.7f, -dunya.Boyut * 0.55f);
            serbestYaw = 0f;
            serbestPitch = 50f;
        }

        bool serbest = !DRArayuz.Duraklatildi;
        if (serbest && DRInput.Basildi(DRTus.L)) izleyiciKaranlik = !izleyiciKaranlik;
        if (serbest && DRInput.Basildi(DRTus.G))
        {
            var k = oyun.KosucuPoz.Value;
            kamera.transform.position = k + new Vector3(0f, 6f, -5f);
            serbestYaw = 0f;
            serbestPitch = 48f;
        }

        // Sağ tık basılıyken fareyle bak
        bool bak = serbest && DRInput.SagBasili();
        Imlec(bak);
        if (bak)
        {
            Vector2 d = DRInput.FareHareketi() * A.fareHassasiyeti * DRTercihler.FareCarpani;
            serbestYaw += d.x;
            serbestPitch = Mathf.Clamp(serbestPitch - d.y, -85f, 89f);
        }
        kamera.transform.rotation = Quaternion.Euler(serbestPitch, serbestYaw, 0f);

        if (serbest)
        {
            Vector2 v = DRInput.Hareket();
            float yuk = (DRInput.Basili(DRTus.Bosluk) ? 1f : 0f) - (DRInput.Basili(DRTus.Ctrl) ? 1f : 0f);
            float hiz = DRInput.Basili(DRTus.Shift) ? 26f : 9f;
            var yon = kamera.transform.forward * v.y + kamera.transform.right * v.x + Vector3.up * yuk;
            kamera.transform.position += yon * hiz * dt;
            var cp = kamera.transform.position;
            cp.y = Mathf.Clamp(cp.y, 0.4f, 120f);
            kamera.transform.position = cp;
        }

        // Karanlıkta kameranın kendi küçük ışığı (yoksa hiçbir şey görünmez)
        if (izleyiciIsik == null)
        {
            izleyiciIsik = new GameObject("IzleyiciIsigi").AddComponent<Light>();
            izleyiciIsik.transform.SetParent(kamera.transform, false);
            izleyiciIsik.type = LightType.Point;
            izleyiciIsik.range = 9f;
            izleyiciIsik.intensity = 1.2f;
            izleyiciIsik.color = new Color(0.75f, 0.85f, 1f);
            izleyiciIsik.shadows = LightShadows.None;
        }
        izleyiciIsik.enabled = izleyiciKaranlik;
    }

    // ------------------------------------------------------------------ OLAYLAR
    void Dirildi(Vector3 poz)
    {
        var oyun = DROyun.Ornek;
        ekoKayit.Clear();
        DRSes.Cal(DRSesTuru.Dejavu, 1f, 0.7f);
        if (oyun != null && oyun.BenKosucuyum)
        {
            Isinla(new Vector3(poz.x, 0f, poz.z));
            oldum = false;
            avatar.localScale = Vector3.one;
            AnimSifirla();
            Uyari($"ZAMAN ÇAPASI!  Zaman {A.capaCezasi:0} sn ileri atladı");
        }
        else Uyari($"Koşucu ÇAPADA dirildi!  Zaman {A.capaCezasi:0} sn ileri atladı");
    }

    void SuclamaGeldi(bool hakli)
    {
        DRSes.Cal(hakli ? DRSesTuru.Cikis : DRSesTuru.Olum, 0.7f, 1.2f);
        Uyari(hakli ? $"SUÇLAMA HAKLI!  Rehber HAİNDİ  (koşucu +{A.suclamaOdul})"
                    : $"SUÇLAMA HAKSIZ!  Rehber dürüsttü  (koşucu −{A.suclamaCeza}, Rehber +1)");
    }

    void DondurmaGeldi(Vector2Int k)
    {
        var oyun = DROyun.Ornek;
        if (oyun != null && !oyun.BenKosucuyum)
        {
            DRSes.Cal(DRSesTuru.Topla, 0.6f, 0.55f);
            Uyari($"TUZAK DONDURULDU  ·  {oyun.Onsezi:0} sn sonra {A.dondurSuresi:0.#} sn çalışmaz");
        }
    }

    // Rehber ekranında zaman kırılması: renk kayması, kumlanma, titreme
    void KirilmaEfekti(DROyun oyun, bool gorucu)
    {
        if (vinyet == null) return;
        if (KirilmaVar && !oncekiKirilma)
        {
            DRSes.Cal(DRSesTuru.Dejavu, 0.8f, 0.55f);
            Uyari("ZAMAN KIRILMASI!  Gördüğün gelecek bozuldu");
        }
        oncekiKirilma = KirilmaVar;
        if (!KirilmaVar || !gorucu || tekrarBas >= 0f) return;
        float n = Mathf.PerlinNoise(Time.time * 11f, 3.3f);
        renkKaymasi.intensity.value = 0.75f + 0.25f * n;
        kumlanma.intensity.value = 0.75f;
        renkAyari.colorFilter.value = Color.Lerp(Color.white, new Color(0.75f, 0.6f, 1f), 0.4f + 0.4f * n);
        if (Random.value < 0.12f)
            kamera.transform.position += new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
    }
}
