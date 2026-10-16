using UnityEngine;

// DÉJÀ RUN - Bu bilgisayarda olanlar: kamera, ışıklar, koşucu karakteri, hareket.
// Ağ durumunu DROyun'dan okur; haritayı DRDunya'ya kurdurur.
//  - Koşucuysan: karanlık, fener ışığı, arkadan kamera, WASD ile hareket. Tuzakları ŞİMDİKİ zamanda görürsün.
//  - Rehbersen: aydınlık, yukarıdan kamera, harita +3 saniye İLERİDEN. Koşucunun şimdiki yerini görürsün.
//  - Menüdeyken: arkada örnek bir harita döner.

public class DRYerel : MonoBehaviour
{
    public static DRYerel Ornek { get; private set; }

    [Tooltip("Kurulum aracı bağlar. Boşsa oyun kendisi oluşturur.")]
    public Camera kamera;
    public Light gunes;

    const int MENU_SEED = 20261016;

    static DRAyarlar A => DRAyarlar.Al();

    Transform avatar;
    CharacterController cc;
    Light fener;
    Animator anim;
    bool animHiz, animOlum, animZafer;
    Vector3 oncekiPoz;
    Renderer[] govde;
    float yaw, pitch;
    bool imlecKilitli;

    int kurulanSeed = int.MinValue;
    bool kurulanGorucu, menuKurulu;
    bool oldum, ciktim;
    float pozSayac, adimSayac;

    public Vector3 KosucuKonumu => avatar != null ? avatar.position : Vector3.zero;

    // ---- Koşucu durumu (arayüz okur)
    float pil = 1f;
    int yerelPilMaske;
    bool yerelAnahtar;
    float dejavuBitis;
    public float Pil => pil;
    public bool Sakli { get; private set; }
    public int DejavuHakki { get; private set; }
    public bool DejavuAktif => Time.time < dejavuBitis;
    public string UyariMetni { get; private set; } = "";
    public float UyariZamani { get; private set; } = -100f;

    void Uyari(string m)
    {
        if (UyariMetni == m && Time.time - UyariZamani < 1.5f) return;
        UyariMetni = m;
        UyariZamani = Time.time;
    }

    void DejavuKapat(DRDunya dunya)
    {
        dunya.izOnsezi = 0f;
        dunya.hepsiniGoster = false;
        KosucuIsareti(false);
    }
    public bool Oldu => oldum;
    public bool Cikti => ciktim;

    void Awake()
    {
        Ornek = this;
        if (kamera == null)
        {
            kamera = new GameObject("Main Camera").AddComponent<Camera>();
            kamera.tag = "MainCamera";
            kamera.gameObject.AddComponent<AudioListener>();
        }
        kamera.clearFlags = CameraClearFlags.SolidColor;
        kamera.nearClipPlane = 0.1f;
        kamera.farClipPlane = 400f;

        if (gunes == null)
        {
            gunes = new GameObject("Gunes").AddComponent<Light>();
            gunes.type = LightType.Directional;
            gunes.transform.rotation = Quaternion.Euler(55f, 30f, 0f);
            gunes.shadows = LightShadows.Soft;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.fog = false;
    }

    void Start() => AvatarOlustur();

    void OnDestroy()
    {
        if (Ornek == this) Ornek = null;
    }

    // ------------------------------------------------------------------ karakter
    void AvatarOlustur()
    {
        if (avatar != null) Destroy(avatar.gameObject);
        var y = A.kosucu;
        var go = y.Olustur("Kosucu", transform, Vector3.zero, false, DRDunya.YeniMalzeme(y.yedekRenk, y.yedekIsik));
        avatar = go.transform;

        cc = go.AddComponent<CharacterController>();
        float boy = y.hedefBoyut.y > 0f ? y.hedefBoyut.y : 1.8f;
        cc.height = boy;
        cc.radius = A.kosucuYaricapi;
        cc.center = Vector3.up * boy * 0.5f;
        cc.skinWidth = 0.02f;

        // Fener karakterin DIŞINDA olmalı (içindeyse model bembeyaz yanar)
        fener = new GameObject("Fener").AddComponent<Light>();
        fener.transform.SetParent(avatar, false);
        fener.transform.localPosition = new Vector3(0f, boy + 0.9f, 0.4f);
        fener.type = LightType.Point;
        fener.shadows = LightShadows.None;
        govde = go.GetComponentsInChildren<Renderer>(true);

        anim = go.GetComponentInChildren<Animator>();
        animHiz = animOlum = animZafer = false;
        if (anim != null)
        {
            anim.applyRootMotion = false;
            if (A.kosucuAnimator != null) anim.runtimeAnimatorController = A.kosucuAnimator;
            if (anim.runtimeAnimatorController != null)
            {
                foreach (var p in anim.parameters)
                {
                    if (p.name == "Hiz") animHiz = true;
                    if (p.name == "Olum") animOlum = true;
                    if (p.name == "Zafer") animZafer = true;
                }
            }
        }
        avatar.gameObject.SetActive(false);
    }

    void Isinla(Vector3 p)
    {
        cc.enabled = false;
        avatar.position = p;
        oncekiPoz = p;
        cc.enabled = true;
    }

    void AnimSifirla()
    {
        avatar.localScale = Vector3.one;
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            anim.Rebind();
            anim.Update(0f);
        }
    }

    void AnimHiz(float hiz)
    {
        if (animHiz) anim.SetFloat("Hiz", hiz, 0.08f, Time.deltaTime);
    }

    // ------------------------------------------------------------------ her kare
    void Update()
    {
        var oyun = DROyun.Ornek;
        var dunya = DRDunya.Ornek;
        if (dunya == null || avatar == null) return;

        bool oyunda = oyun != null && oyun.IsSpawned && oyun.SuAnkiAsama != Asama.Lobi;
        if (!oyunda)
        {
            TekrarKapat(dunya);
            kayit.Clear();
            if (golge != null) golge.gameObject.SetActive(false);
            DRMuzik.Cal(DRParca.Menu);
            MenuGorunumu(dunya);
            return;
        }
        if (menuKurulu)
        {
            menuKurulu = false;
            IkiliGoruntu(dunya, false);
            menuSahne = MenuSahne.Yorunge;
            perdeKararinca = null;
            perdeHedef = 0f;
            if (perde != null) perde.alpha = 0f;
        }

        bool gorucu = !oyun.BenKosucuyum;
        DRMuzik.Cal(gorucu ? DRParca.Rehber : DRParca.Kosucu,
                    Mathf.Min(1.3f, 1f + A.muzikHizlanma * (oyun.Zorluk.Value - 1)));
        if (oyun.Seed.Value != kurulanSeed || gorucu != kurulanGorucu)
            YeniTur(oyun, dunya, gorucu);

        // Tur bitti: son anları tekrar oynat
        var asama = oyun.SuAnkiAsama;
        if ((asama == Asama.TurSonu || asama == Asama.OyunBitti) && kayit.Count > 3)
        {
            if (golge != null) golge.gameObject.SetActive(false);
            Tekrar(dunya);
            return;
        }
        TekrarKapat(dunya);

        float t = oyun.TurZamani + (gorucu ? oyun.Onsezi : 0f);
        dunya.kosucuKonumu = avatar.position;
        dunya.anahtarAlindi = oyun.AnahtarAlindi.Value || yerelAnahtar;
        dunya.pilMaske = oyun.PilMaske.Value | yerelPilMaske;
        dunya.Guncelle(t);

        if (gorucu) Rehber(oyun);
        else Kosucu(oyun, dunya);
        GolgeGoster(oyun, !gorucu);
        KalpAtisi(oyun);
        Kaydet(oyun, gorucu);
    }

    void YeniTur(DROyun oyun, DRDunya dunya, bool gorucu)
    {
        dunya.Kur(oyun.Seed.Value, oyun.Zorluk.Value, gorucu);
        kurulanSeed = oyun.Seed.Value;
        kayit.Clear();
        kayitSayac = 0f;
        TekrarKapat(dunya);
        pil = 1f;
        yerelPilMaske = 0;
        yerelAnahtar = false;
        DejavuHakki = A.dejavuHakki;
        dejavuBitis = 0f;
        DejavuKapat(dunya);
        kurulanGorucu = gorucu;
        oldum = ciktim = false;
        avatar.gameObject.SetActive(true);
        Isinla(dunya.KareMerkez(dunya.Baslangic));
        avatar.rotation = Quaternion.identity;
        yaw = 0f;
        pitch = 10f;
        AnimSifirla();
        if (!gorucu) kamera.transform.position = avatar.position + A.kosucuKameraOfset;
    }

    // ------------------------------------------------------------------ TUR TEKRARI
    // Tur boyunca koşucunun yeri kaydedilir; tur bitince haritanın üstünden, aydınlıkta,
    // izlediği yol çizilir ve son saniyeler 2 kat hızla yeniden oynar (tuzaklarla birlikte).
    struct Kayit { public float t; public Vector3 p; }
    readonly System.Collections.Generic.List<Kayit> kayit = new System.Collections.Generic.List<Kayit>();
    float kayitSayac, tekrarBas = -1f;
    LineRenderer iz;
    Vector3 tekrarKamHiz;
    const float TEKRAR_SON = 8f, TEKRAR_HIZ = 2f;

    void Kaydet(DROyun oyun, bool gorucu)
    {
        if (oyun.SuAnkiAsama != Asama.Oyun || oyun.TurZamani < 0f) return;
        kayitSayac -= Time.deltaTime;
        if (kayitSayac > 0f) return;
        kayitSayac = 0.1f;
        var p = gorucu ? oyun.KosucuPoz.Value : avatar.position;
        kayit.Add(new Kayit { t = oyun.TurZamani, p = new Vector3(p.x, 0f, p.z) });
    }

    void IzOlustur()
    {
        if (iz != null) return;
        iz = new GameObject("TekrarIzi").AddComponent<LineRenderer>();
        iz.transform.SetParent(transform, false);
        iz.widthMultiplier = 0.28f;
        iz.numCapVertices = 4;
        iz.numCornerVertices = 3;
        iz.alignment = LineAlignment.TransformZ;
        iz.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // yere yatık şerit
        iz.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var m = A.parcacikMalzeme;
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            m = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        }
        iz.sharedMaterial = m;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(0.22f, 0.88f, 1f), 0f), new GradientColorKey(new Color(1f, 0.69f, 0.13f), 1f) },
                  new[] { new GradientAlphaKey(0.35f, 0f), new GradientAlphaKey(1f, 1f) });
        iz.colorGradient = g;
    }

    void Tekrar(DRDunya dunya)
    {
        float son = kayit[kayit.Count - 1].t;
        float bas = Mathf.Max(kayit[0].t, son - TEKRAR_SON);
        if (tekrarBas < 0f)
        {
            tekrarBas = Time.time;
            IzOlustur();
            iz.gameObject.SetActive(true);
            iz.positionCount = kayit.Count;
            for (int i = 0; i < kayit.Count; i++) iz.SetPosition(i, kayit[i].p + Vector3.up * 0.12f);
            Imlec(false);
            cc.enabled = false;
            avatar.gameObject.SetActive(true);
            avatar.localScale = Vector3.one;
            AnimSifirla();
            kamera.transform.position = kayit[kayit.Count - 1].p + new Vector3(0f, 14f, -10f);
        }

        // Son saniyeler 2 kat hızla döner; sonda kısa bir duraklama, sonra baştan
        float uzun = (son - bas) / TEKRAR_HIZ + 0.8f;
        float rt = bas + Mathf.Min(son - bas, ((Time.time - tekrarBas) % uzun) * TEKRAR_HIZ);

        dunya.hepsiniGoster = true;
        dunya.izOnsezi = 0f;
        kamera.cullingMask = ~0;
        KosucuIsareti(false);
        dunya.Guncelle(rt);
        Isik(false);
        fener.enabled = false;
        GovdeGorunur(true);

        // Kayıttan konum (ara değer)
        int k = 1;
        while (k < kayit.Count - 1 && kayit[k].t < rt) k++;
        var a = kayit[k - 1];
        var b = kayit[k];
        float f = b.t > a.t ? Mathf.Clamp01((rt - a.t) / (b.t - a.t)) : 1f;
        Vector3 p = Vector3.Lerp(a.p, b.p, f);
        Vector3 yon = b.p - a.p;
        yon.y = 0f;
        avatar.position = p;
        if (yon.sqrMagnitude > 0.0004f)
            avatar.rotation = Quaternion.Slerp(avatar.rotation, Quaternion.LookRotation(yon), 12f * Time.deltaTime);
        float hiz = (b.t > a.t ? yon.magnitude / (b.t - a.t) : 0f) / Mathf.Max(0.01f, A.kosucuHizi);
        AnimHiz(Mathf.Clamp01(hiz));

        // Kamera: yukarıdan-çapraz, koşucuyu takip eder (sonuç bandı altta kalır)
        kamera.orthographic = false;
        kamera.fieldOfView = 55f;
        Vector3 hedef = p + new Vector3(0f, 12f, -7.5f);
        kamera.transform.position = Vector3.SmoothDamp(kamera.transform.position, hedef, ref tekrarKamHiz, 0.25f);
        kamera.transform.rotation = Quaternion.Slerp(kamera.transform.rotation,
            Quaternion.LookRotation(p + Vector3.back * 1.2f - kamera.transform.position), 8f * Time.deltaTime);
    }

    void TekrarKapat(DRDunya dunya)
    {
        if (tekrarBas < 0f) return;
        tekrarBas = -1f;
        dunya.hepsiniGoster = false;
        if (iz != null) iz.gameObject.SetActive(false);
        cc.enabled = true;
    }

    // Süre azalınca kalp atışı hızlanır (iki oyuncu da duyar)
    float kalpSayac;
    void KalpAtisi(DROyun oyun)
    {
        if (oyun.SuAnkiAsama != Asama.Oyun || oldum || ciktim || oyun.TurZamani < 0f || oyun.ZamanDurdu) return;
        float kalan = oyun.TurSuresi.Value - oyun.TurZamani;
        if (kalan <= 0f || kalan > A.kalpAtisiSuresi) { kalpSayac = 0f; return; }
        kalpSayac -= Time.deltaTime;
        if (kalpSayac > 0f) return;
        float f = kalan / A.kalpAtisiSuresi;
        kalpSayac = Mathf.Lerp(0.45f, 1.1f, f);
        DRSes.Cal(DRSesTuru.Kalp, Mathf.Lerp(1f, 0.5f, f));
    }

    // ------------------------------------------------------------------ menü arka planı
    // Menü arkası iki sahne arasında gidip gelir (arada siyaha kararır):
    //  1) Yörünge: harita yukarıdan yavaşça döner, bütün tuzaklar görünür
    //  2) Oynanış: koşucu karanlıkta, feneriyle labirentte kendi kendine çıkışa koşar, tuzakları bekleyip geçer
    enum MenuSahne { Yorunge, Oynanis }
    MenuSahne menuSahne = MenuSahne.Yorunge;
    float menuSahneBas;
    readonly System.Collections.Generic.List<Vector2Int> demoYol = new System.Collections.Generic.List<Vector2Int>();
    int demoAdim;
    float demoBitis = -1f;
    Vector3 demoKamHiz;

    // Oynanış sahnesinde sağ üstte Rehber'in gözü (ikinci kamera, aydınlık, +3 sn işaretler)
    Camera rehberKam;
    bool ikiliGoruntu;
    Transform rehberIsaret; // Rehber penceresinde koşucunun yeri (parlayan nokta, koşucu kamerası görmez)

    void RehberKameraOlustur()
    {
        if (rehberKam != null) return;
        rehberKam = new GameObject("RehberOnizlemeKamerasi").AddComponent<Camera>();
        rehberKam.transform.SetParent(transform, false);
        rehberKam.orthographic = true;
        rehberKam.clearFlags = CameraClearFlags.SolidColor;
        rehberKam.backgroundColor = new Color(0.05f, 0.07f, 0.12f);
        rehberKam.depth = kamera.depth + 1;
        rehberKam.nearClipPlane = 0.1f;
        rehberKam.farClipPlane = 200f;
        rehberKam.enabled = false;
    }

    void OnEnable()
    {
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += KameraOncesi;
        DROyun.PingGeldi += IsaretGeldi;
        DROyun.SinyalGeldi += SinyalGeldi;
        DROyun.YolGeldi += YolGeldi;
    }

    void YolGeldi(int[] kareler)
    {
        DRYolIzi.Olustur(kareler, DRDunya.Ornek);
        DRSes.Cal(DRSesTuru.Ping, 0.8f, 0.8f);
    }

    void IsaretGeldi(Vector3 p, int tur)
    {
        DRIsaret.Olustur(p);
        DRSes.Cal(DRSesTuru.Ping);
    }

    void SinyalGeldi(int s)
    {
        DRSes.Cal(s == 0 ? DRSesTuru.Dur : s == 1 ? DRSesTuru.Kos : DRSesTuru.Bekle);
    }

    // İki kamera aynı dünyayı farklı ışıkla çizer: koşucu karanlıkta, Rehber aydınlıkta
    void KameraOncesi(UnityEngine.Rendering.ScriptableRenderContext ctx, Camera cam)
    {
        if (!ikiliGoruntu || gunes == null || fener == null) return;
        bool rehber = cam == rehberKam;
        if (cam != kamera && !rehber) return;
        gunes.enabled = rehber;
        RenderSettings.ambientLight = rehber ? A.rehberOrtamIsigi : A.kosucuOrtamIsigi;
    }

    // Yukarıdan bakışta koşucunun yerini gösteren parlak nokta (sadece işaret katmanını gören kamera görür)
    void KosucuIsareti(bool goster)
    {
        if (rehberIsaret == null)
        {
            if (!goster) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.name = "RehberKosucuIsareti";
            go.layer = DRDunya.IZ_KATMANI;
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * 1.3f;
            go.GetComponent<Renderer>().sharedMaterial = DRDunya.YeniMalzeme(new Color(1f, 0.69f, 0.13f), 2.5f);
            rehberIsaret = go.transform;
        }
        if (rehberIsaret.gameObject.activeSelf != goster) rehberIsaret.gameObject.SetActive(goster);
        if (goster) rehberIsaret.position = avatar.position + Vector3.up * 3f;
    }

    void IkiliGoruntu(DRDunya dunya, bool ac)
    {
        var p = DRRehberPencere.Ornek;
        if (p != null) p.Goster(ac);
        ac = ac && p != null && p.isActiveAndEnabled;
        ikiliGoruntu = ac;
        dunya.izOnsezi = ac ? A.onseziSuresi : 0f;
        dunya.uzaktakiniGizle = ac;
        // Koşucu kamerası Rehber işaretlerini görmez
        kamera.cullingMask = ac ? ~(1 << DRDunya.IZ_KATMANI) : ~0;
        KosucuIsareti(ac);
        if (!ac)
        {
            if (rehberKam != null) rehberKam.enabled = false;
            return;
        }
        RehberKameraOlustur();
        var oran = p.EkranOrani();
        rehberKam.rect = oran;
        rehberKam.enabled = p.Gorunur && oran.width > 0.01f && oran.height > 0.01f;
        Vector3 m = dunya.Merkez;
        rehberKam.transform.SetPositionAndRotation(m + Vector3.up * 40f, Quaternion.Euler(90f, 0f, 0f));
        float aspect = oran.width * Screen.width / Mathf.Max(1f, oran.height * Screen.height);
        rehberKam.orthographicSize = dunya.Boyut * 0.5f * Mathf.Max(1f, 1f / aspect) + 0.5f;
    }

    // Siyah perde (dünyanın üstünde, menünün altında)
    CanvasGroup perde;
    float perdeHedef;
    System.Action perdeKararinca;

    void PerdeOlustur()
    {
        if (perde != null) return;
        var go = new GameObject("MenuPerde", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        go.transform.SetParent(transform, false);
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = -50; // menü (0) üstte kalır
        var img = new GameObject("Siyah", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        img.transform.SetParent(go.transform, false);
        var rt = (RectTransform)img.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var im = img.GetComponent<UnityEngine.UI.Image>();
        im.color = Color.black;
        im.raycastTarget = false;
        perde = go.GetComponent<CanvasGroup>();
        perde.alpha = 0f;
        perde.blocksRaycasts = false;
        perde.interactable = false;
    }

    void PerdeGuncelle()
    {
        if (perde == null) return;
        perde.alpha = Mathf.MoveTowards(perde.alpha, perdeHedef, Time.unscaledDeltaTime / 0.45f);
        if (perdeHedef >= 1f && perde.alpha >= 1f)
        {
            var is_ = perdeKararinca;
            perdeKararinca = null;
            is_?.Invoke();
            perdeHedef = 0f;
        }
    }

    void SahneDegistir(System.Action degis)
    {
        if (perdeKararinca != null) return;
        PerdeOlustur();
        perdeKararinca = degis;
        perdeHedef = 1f;
    }

    void MenuGorunumu(DRDunya dunya)
    {
        if (!menuKurulu)
        {
            menuKurulu = true;
            kurulanSeed = int.MinValue;
            YorungeyeGec(dunya);
        }
        PerdeGuncelle();
        Imlec(false);

        if (menuSahne == MenuSahne.Yorunge)
        {
            IkiliGoruntu(dunya, false);
            Isik(false);
            GovdeGorunur(true);
            dunya.Guncelle(Time.time);
            kamera.orthographic = false;
            kamera.fieldOfView = 50f;
            float r = dunya.Boyut * 0.75f;
            float aci = Time.time * A.menuKameraHizi;
            Vector3 merkez = dunya.Merkez;
            kamera.transform.position = merkez + Quaternion.Euler(0f, aci, 0f) * new Vector3(0f, r * 0.9f, -r);
            kamera.transform.LookAt(merkez);
            if (Time.time - menuSahneBas > A.menuYorungeSuresi)
                SahneDegistir(() => OynanisaGec(dunya));
        }
        else
        {
            DemoKosucu(dunya);
            IkiliGoruntu(dunya, true);
            bool bitti = demoBitis > 0f && Time.time > demoBitis;
            if (bitti || Time.time - menuSahneBas > A.menuOynanisEnFazla)
                SahneDegistir(() => YorungeyeGec(dunya));
        }
    }

    void YorungeyeGec(DRDunya dunya)
    {
        dunya.Kur(MENU_SEED, 3, true, false);
        avatar.gameObject.SetActive(false);
        menuSahne = MenuSahne.Yorunge;
        menuSahneBas = Time.time;
    }

    void OynanisaGec(DRDunya dunya)
    {
        // İşaretli kur: koşucu kamerası işaretleri görmez, Rehber penceresi görür
        dunya.Kur(MENU_SEED, 3, true, false);
        menuSahne = MenuSahne.Oynanis;
        menuSahneBas = Time.time;
        demoBitis = -1f;
        demoAdim = 1;
        YolBul(dunya, dunya.Baslangic, dunya.Cikis, demoYol);

        avatar.gameObject.SetActive(true);
        AnimSifirla();
        Isinla(dunya.KareMerkez(dunya.Baslangic));
        var ilk = demoYol.Count > 1 ? dunya.KareMerkez(demoYol[1]) - avatar.position : Vector3.forward;
        avatar.rotation = Quaternion.LookRotation(ilk);
        kamera.transform.position = avatar.position - avatar.forward * 4f + Vector3.up * 5f;
    }

    // Labirentte en kısa yol (BFS)
    static void YolBul(DRDunya d, Vector2Int bas, Vector2Int son, System.Collections.Generic.List<Vector2Int> yol)
    {
        yol.Clear();
        var once = new System.Collections.Generic.Dictionary<Vector2Int, Vector2Int>();
        var kuyruk = new System.Collections.Generic.Queue<Vector2Int>();
        kuyruk.Enqueue(bas);
        once[bas] = bas;
        var yonler = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (kuyruk.Count > 0)
        {
            var k = kuyruk.Dequeue();
            if (k == son) break;
            foreach (var y in yonler)
            {
                var n = k + y;
                if (!d.ZeminMi(n) || once.ContainsKey(n)) continue;
                once[n] = k;
                kuyruk.Enqueue(n);
            }
        }
        if (!once.ContainsKey(son)) return;
        for (var k = son; k != bas; k = once[k]) yol.Add(k);
        yol.Add(bas);
        yol.Reverse();
    }

    // Menüdeki "yapay zekâ" koşucu: sıradaki karede tuzak çalışacaksa bekler, sonra koşar
    void DemoKosucu(DRDunya dunya)
    {
        float dt = Time.deltaTime;
        float t = Time.time;
        Isik(true);
        GovdeGorunur(true);
        dunya.kosucuKonumu = avatar.position;
        dunya.Guncelle(t);

        float hiz = 0f;
        if (demoAdim < demoYol.Count)
        {
            var sonraki = demoYol[demoAdim];
            Vector3 hedef = dunya.KareMerkez(sonraki);
            Vector3 fark = hedef - avatar.position;
            fark.y = 0f;
            float kareSuresi = dunya.KARE / A.kosucuHizi;

            // Önümüzdeki karede tuzak var mı? (girip çıkana kadar)
            bool tehlike = false;
            if (fark.magnitude > dunya.KARE * 0.55f)
                for (float s = 0f; s <= kareSuresi * 1.6f; s += 0.05f)
                    if (dunya.Olumcul(sonraki, t + s, out _)) { tehlike = true; break; }

            if (!tehlike)
            {
                float adim = A.kosucuHizi * dt;
                if (fark.magnitude <= adim) { Isinla(new Vector3(hedef.x, 0f, hedef.z)); demoAdim++; }
                else avatar.position += fark.normalized * adim;
                hiz = 1f;
            }
            if (fark.sqrMagnitude > 0.001f)
                avatar.rotation = Quaternion.Slerp(avatar.rotation, Quaternion.LookRotation(fark), 10f * dt);
        }
        else if (demoBitis < 0f)
        {
            demoBitis = t + 2.5f;
            if (animZafer) anim.SetTrigger("Zafer");
        }
        AnimHiz(hiz);

        // El feneri: karakterin önüne doğru
        fener.type = LightType.Spot;
        fener.spotAngle = A.elFeneriAcisi;
        fener.range = A.elFeneriMenzili;
        fener.transform.SetPositionAndRotation(avatar.position + Vector3.up * 1.5f + avatar.forward * 0.3f,
                                               Quaternion.LookRotation(avatar.forward * 1f + Vector3.down * 0.35f));

        // Kamera: arkadan-yukarıdan takip; koşucu ekranın sağında kalsın (sol tarafta menü var)
        kamera.orthographic = false;
        kamera.fieldOfView = 60f;
        Vector3 kamHedef = avatar.position - avatar.forward * 3.6f + Vector3.up * 5f;
        kamera.transform.position = Vector3.SmoothDamp(kamera.transform.position, kamHedef, ref demoKamHiz, 0.35f);
        Vector3 bak = avatar.position + Vector3.up * 1f + avatar.forward * 1.5f - kamera.transform.right * 2.4f;
        kamera.transform.rotation = Quaternion.Slerp(kamera.transform.rotation,
            Quaternion.LookRotation(bak - kamera.transform.position), 6f * dt);
    }

    // ------------------------------------------------------------------ ışık
    // FPS'te kendi gövdeni görme (gölgesi kalsın); Rehber'de / menüde görünsün
    void GovdeGorunur(bool gorunur)
    {
        if (govde == null) return;
        var mod = gorunur ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        foreach (var r in govde)
            if (r != null && r.shadowCastingMode != mod) r.shadowCastingMode = mod;
    }

    void Imlec(bool kilitli)
    {
        if (imlecKilitli == kilitli) return;
        imlecKilitli = kilitli;
        Cursor.lockState = kilitli ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !kilitli;
    }

    void OnDisable()
    {
        Imlec(false);
        UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= KameraOncesi;
        DROyun.PingGeldi -= IsaretGeldi;
        DROyun.SinyalGeldi -= SinyalGeldi;
        DROyun.YolGeldi -= YolGeldi;
    }

    void Isik(bool karanlik)
    {
        RenderSettings.ambientLight = karanlik ? A.kosucuOrtamIsigi : A.rehberOrtamIsigi;
        gunes.enabled = !karanlik;
        gunes.intensity = A.gunesSiddeti;
        fener.enabled = karanlik;
        fener.range = A.fenerMenzili;
        fener.intensity = A.fenerSiddeti;
        fener.color = A.fenerRengi;
        kamera.backgroundColor = karanlik ? Color.black : new Color(0.05f, 0.07f, 0.12f);
    }

    // ------------------------------------------------------------------ KOŞUCU
    void Kosucu(DROyun oyun, DRDunya dunya)
    {
        Isik(true);
        float dt = Time.deltaTime;
        bool fps = A.kosucuFPS;
        bool hareket = oyun.SuAnkiAsama == Asama.Oyun && oyun.TurZamani >= 0f && !oldum && !ciktim;

        // DÉJÀ VU: turda bir kez, kısa süreliğine Rehber'in gözünden bak (bu sırada koşamazsın)
        if (hareket && !DRArayuz.Duraklatildi && !DejavuAktif && DejavuHakki > 0 && (DRInput.Basildi(DRTus.E) || DRInput.SagTik()))
        {
            DejavuHakki--;
            dejavuBitis = Time.time + A.dejavuSuresi;
            DRSes.Cal(DRSesTuru.Dejavu);
        }
        bool dejavu = DejavuAktif;
        if (dejavu) hareket = false;

        // Fener pili koştukça değil, zamanla azalır
        if (oyun.SuAnkiAsama == Asama.Oyun && oyun.TurZamani >= 0f && !oldum && !ciktim && !oyun.ZamanDurdu)
            pil = Mathf.Max(0f, pil - dt / Mathf.Max(1f, A.pilSuresi));

        // FPS: fare ile etrafa bak (ESC imleci bırakır, tıklayınca tekrar kilitler)
        if (fps)
        {
            if (DRInput.Basildi(DRTus.Esc) || DRArayuz.Duraklatildi) Imlec(false);
            else if (oyun.SuAnkiAsama == Asama.Oyun && DRInput.SolTik()) Imlec(true);
            if (oyun.SuAnkiAsama != Asama.Oyun) Imlec(false);
            if (imlecKilitli)
            {
                Vector2 d = DRInput.FareHareketi() * A.fareHassasiyeti * DRTercihler.FareCarpani;
                yaw += d.x;
                pitch = Mathf.Clamp(pitch - d.y, -70f, 75f);
            }
            if (!oldum) avatar.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
        GovdeGorunur(!fps);

        float hiz = 0f;
        if (hareket)
        {
            Vector2 v = DRArayuz.Duraklatildi ? Vector2.zero : DRInput.Hareket(); // menü açıkken koşma (tuzaklar yine çalışır!)
            var yon = fps ? Quaternion.Euler(0f, yaw, 0f) * new Vector3(v.x, 0f, v.y) : new Vector3(v.x, 0f, v.y);
            if (yon.sqrMagnitude > 0.01f)
            {
                cc.Move(yon * A.kosucuHizi * dt);
                if (!fps) avatar.rotation = Quaternion.Slerp(avatar.rotation, Quaternion.LookRotation(yon), 15f * dt);
                hiz = yon.magnitude;
            }
            var p = avatar.position;
            if (Mathf.Abs(p.y) > 0.001f) { p.y = 0f; Isinla(p); }
        }
        AnimHiz(hiz);

        // Saklanma köşesinde kıpırdamadan durursan gölge seni göremez
        var buKare = dunya.KareBul(avatar.position);
        Sakli = dunya.SaklanmaMi(buKare) && hiz < 0.1f && hareket;
        if (Sakli && oyun.GolgeAktif.Value) Uyari("SAKLANDIN  ·  kıpırdama...");

        // Ayak sesi
        if (hiz > 0.1f)
        {
            adimSayac -= dt;
            if (adimSayac <= 0f)
            {
                adimSayac = 0.32f;
                DRSes.Cal(DRSesTuru.Ayak, 0.45f, Random.Range(0.88f, 1.12f));
            }
        }
        else adimSayac = 0f;

        // Yerini Rehber'e gönder
        pozSayac -= dt;
        if (pozSayac <= 0f && oyun.SuAnkiAsama == Asama.Oyun)
        {
            pozSayac = A.konumGondermeAraligi;
            oyun.KosucuPozRpc(avatar.position, pil, Sakli);
        }

        // Tuzak / çıkış kontrolü (şimdiki zaman)
        if (hareket)
        {
            var kare = dunya.KareBul(avatar.position);
            if (dunya.Olumcul(kare, oyun.TurZamani, out int sebep))
            {
                oldum = true;
                DRSes.Cal(DRSesTuru.Olum);
                if (animOlum) anim.SetTrigger("Olum");
                oyun.OlumRpc(sebep);
            }
            else if (dunya.SahteVar && kare == dunya.SahteCikis)
            {
                oldum = true;
                DRSes.Cal(DRSesTuru.Olum);
                if (animOlum) anim.SetTrigger("Olum");
                oyun.OlumRpc(5);
            }
            else if (kare == dunya.Cikis)
            {
                if (dunya.AnahtarVar && !(oyun.AnahtarAlindi.Value || yerelAnahtar))
                    Uyari("KİLİTLİ!  Önce ANAHTARI bul");
                else
                {
                    ciktim = true;
                    DRSes.Cal(DRSesTuru.Cikis);
                    if (animZafer) anim.SetTrigger("Zafer");
                    oyun.CikisRpc();
                }
            }

            // Eşyaları topla
            int pi = dunya.PilIndeksi(kare);
            if (pi >= 0 && ((oyun.PilMaske.Value | yerelPilMaske) & (1 << pi)) == 0)
            {
                yerelPilMaske |= 1 << pi;
                pil = Mathf.Min(1f, pil + A.pilDolum);
                oyun.PilRpc(pi);
                DRSes.Cal(DRSesTuru.Topla);
                Uyari("PİL DOLDU");
            }
            if (dunya.AnahtarVar && kare == dunya.Anahtar && !oyun.AnahtarAlindi.Value && !yerelAnahtar)
            {
                yerelAnahtar = true;
                oyun.AnahtarRpc();
                DRSes.Cal(DRSesTuru.Topla, 1f, 0.8f);
                Uyari("ANAHTAR ALINDI!  Şimdi ÇIKIŞA");
            }
        }
        if (oldum && !animOlum)
            avatar.localScale = Vector3.Lerp(avatar.localScale, new Vector3(1f, 0.15f, 1f), 6f * dt);

        if (fps)
        {
            // Birinci şahıs: göz hizasında kamera, fener el feneri gibi baktığın yöne
            kamera.orthographic = false;
            kamera.fieldOfView = A.fpsGorusAcisi;
            float goz = oldum ? 0.4f : A.gozYuksekligi;
            kamera.transform.position = Vector3.Lerp(kamera.transform.position, avatar.position + Vector3.up * goz, oldum ? 3f * dt : 1f);
            kamera.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            fener.type = LightType.Spot;
            fener.spotAngle = A.elFeneriAcisi;
            fener.range = A.elFeneriMenzili;
            fener.transform.SetPositionAndRotation(kamera.transform.position + kamera.transform.right * 0.25f - Vector3.up * 0.15f,
                                                   kamera.transform.rotation);
        }
        else
        {
            // Arkadan takip
            fener.type = LightType.Point;
            fener.transform.localPosition = new Vector3(0f, (A.kosucu.hedefBoyut.y > 0f ? A.kosucu.hedefBoyut.y : 1.8f) + 0.9f, 0.4f);
            fener.transform.localRotation = Quaternion.identity;
            kamera.orthographic = false;
            kamera.fieldOfView = A.kosucuKameraGorusAcisi;
            Vector3 hedef = avatar.position + A.kosucuKameraOfset;
            kamera.transform.position = Vector3.Lerp(kamera.transform.position, hedef, 8f * dt);
            kamera.transform.LookAt(avatar.position + Vector3.up * 0.8f);
        }

        // Pil azaldıkça fener söner; çok azsa titrer
        float guc = Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(pil / 0.6f));
        if (pil < 0.2f) guc *= 0.65f + 0.35f * Mathf.PerlinNoise(Time.time * 9f, 0.3f);
        fener.intensity *= guc;
        fener.range *= Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(pil / 0.6f));

        // Koşucu kamerası Rehber işaretlerini görmez; déjà vu anında yukarıdan, +önsezi ile görür
        if (dejavu)
        {
            Isik(false);
            fener.enabled = false;
            GovdeGorunur(true);
            kamera.cullingMask = ~0;
            kamera.orthographic = true;
            float yarim = dunya.Boyut * 0.5f;
            kamera.orthographicSize = Mathf.Max(yarim, yarim / Mathf.Max(0.1f, kamera.aspect)) * A.rehberKenarPayi;
            kamera.transform.SetPositionAndRotation(dunya.Merkez + Vector3.up * 60f, Quaternion.Euler(90f, 0f, 0f));
            dunya.izOnsezi = oyun.Onsezi;
            dunya.hepsiniGoster = true;
            KosucuIsareti(true);
        }
        else
        {
            kamera.cullingMask = ~(1 << DRDunya.IZ_KATMANI);
            if (dunya.hepsiniGoster && tekrarBas < 0f) DejavuKapat(dunya);
        }
    }

    // ------------------------------------------------------------------ REHBER
    void Rehber(DROyun oyun)
    {
        kamera.cullingMask = ~0;
        Isik(false);
        Imlec(false);
        GovdeGorunur(true);
        cc.enabled = false;

        // Koşucunun ŞİMDİKİ yeri (harita ise 3 sn ileride)
        Vector3 hedef = oyun.KosucuPoz.Value;
        if (Vector3.Distance(avatar.position, hedef) > 4f) avatar.position = hedef;
        else avatar.position = Vector3.Lerp(avatar.position, hedef, 15f * Time.deltaTime);

        Vector3 hareket = avatar.position - oncekiPoz;
        hareket.y = 0f;
        float hiz = Time.deltaTime > 0f ? hareket.magnitude / Time.deltaTime / Mathf.Max(0.01f, A.kosucuHizi) : 0f;
        if (hareket.sqrMagnitude > 0.0001f)
            avatar.rotation = Quaternion.Slerp(avatar.rotation, Quaternion.LookRotation(hareket), 12f * Time.deltaTime);
        oncekiPoz = avatar.position;
        AnimHiz(Mathf.Clamp01(hiz));

        // Yukarıdan, bütün haritayı gören kamera
        var dunya = DRDunya.Ornek;
        kamera.orthographic = true;
        float yarim = dunya.Boyut * 0.5f;
        kamera.orthographicSize = Mathf.Max(yarim, yarim / Mathf.Max(0.1f, kamera.aspect)) * A.rehberKenarPayi;
        kamera.transform.position = dunya.Merkez + Vector3.up * 60f;
        kamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        // İşaret ve sinyaller (sadece tur sürerken)
        if (oyun.SuAnkiAsama != Asama.Oyun || oyun.TurZamani < 0f) return;
        if (DRArayuz.Duraklatildi) return;
        bool arayuzUstunde = UnityEngine.EventSystems.EventSystem.current != null &&
                             UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        // Sol tık: bırakınca İŞARET. Basılı tutup sürükle: YOL çiz.
        if (DRInput.Basildi(DRTus.Q) && FareKaresi(out var qk)) oyun.IsaretRpc(dunya.KareMerkez(qk));
        if (DRInput.SolTik() && !arayuzUstunde && FareKaresi(out var ilk))
        {
            ciziyor = true;
            cizim.Clear();
            cizim.Add(ilk);
        }
        if (ciziyor)
        {
            if (DRInput.SolBasili() && FareKaresi(out var k) && k != cizim[cizim.Count - 1] && cizim.Count < A.yolEnFazlaKare)
            {
                // Fare hızlı kaydıysa aradaki kareleri en kısa yolla doldur
                dunya.YolBul(cizim[cizim.Count - 1], k, araYol);
                for (int i = 1; i < araYol.Count && cizim.Count < A.yolEnFazlaKare; i++) cizim.Add(araYol[i]);
            }
            CizimOnizleme(dunya, true);
            if (!DRInput.SolBasili())
            {
                ciziyor = false;
                CizimOnizleme(dunya, false);
                if (cizim.Count >= 3)
                {
                    var paket = new int[cizim.Count];
                    for (int i = 0; i < cizim.Count; i++) paket[i] = DRYolIzi.Paketle(cizim[i]);
                    oyun.YolRpc(paket);
                }
                else oyun.IsaretRpc(dunya.KareMerkez(cizim[0]));
            }
        }
        if (DRInput.Basildi(DRTus.Bir)) oyun.SinyalRpc(0);
        if (DRInput.Basildi(DRTus.Iki)) oyun.SinyalRpc(1);
        if (DRInput.Basildi(DRTus.Uc)) oyun.SinyalRpc(2);
    }

    // ---- Rehber yol çizimi
    bool ciziyor;
    readonly System.Collections.Generic.List<Vector2Int> cizim = new System.Collections.Generic.List<Vector2Int>();
    readonly System.Collections.Generic.List<Vector2Int> araYol = new System.Collections.Generic.List<Vector2Int>();
    LineRenderer onizleme;

    void CizimOnizleme(DRDunya d, bool goster)
    {
        if (onizleme == null)
        {
            if (!goster) return;
            onizleme = new GameObject("YolOnizleme").AddComponent<LineRenderer>();
            onizleme.transform.SetParent(transform, false);
            onizleme.widthMultiplier = 0.35f;
            onizleme.numCapVertices = 4;
            onizleme.numCornerVertices = 3;
            onizleme.alignment = LineAlignment.TransformZ;
            onizleme.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var m = A.parcacikMalzeme;
            if (m == null) m = new Material(Shader.Find("Sprites/Default"));
            onizleme.sharedMaterial = m;
            onizleme.startColor = onizleme.endColor = new Color(0.22f, 0.88f, 1f, 0.8f);
        }
        onizleme.gameObject.SetActive(goster);
        if (!goster) return;
        onizleme.positionCount = cizim.Count;
        for (int i = 0; i < cizim.Count; i++) onizleme.SetPosition(i, d.KareMerkez(cizim[i]) + Vector3.up * 0.15f);
    }

    // ---- Kovalayan gölge (görüntü; hareketi sunucu yapar)
    Transform golge;
    Renderer[] golgeGozler;
    Light golgeIsik;
    AudioSource golgeNefes;
    float hirlamaSayac;

    void GolgeGoster(DROyun oyun, bool kosucu)
    {
        bool aktif = oyun != null && oyun.GolgeAktif.Value && oyun.SuAnkiAsama == Asama.Oyun;
        if (golge == null)
        {
            if (!aktif) return;
            golge = new GameObject("Golge").transform;
            golge.SetParent(transform, false);
            var siyah = DRDunya.YeniMalzeme(new Color(0.02f, 0.02f, 0.03f));
            var govdeG = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(govdeG.GetComponent<Collider>());
            govdeG.transform.SetParent(golge, false);
            govdeG.transform.localPosition = Vector3.up * 1.05f;
            govdeG.transform.localScale = new Vector3(0.7f, 1.05f, 0.5f);
            govdeG.GetComponent<Renderer>().sharedMaterial = siyah;
            var goz = DRDunya.YeniMalzeme(new Color(1f, 0.1f, 0.08f), 6f);
            golgeGozler = new Renderer[2];
            for (int i = 0; i < 2; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(golge, false);
                g.transform.localPosition = new Vector3(i == 0 ? -0.12f : 0.12f, 1.75f, 0.24f);
                g.transform.localScale = Vector3.one * 0.08f;
                golgeGozler[i] = g.GetComponent<Renderer>();
                golgeGozler[i].sharedMaterial = goz;
            }
            // Rehber'e kırmızı halka (sadece işaret katmanında)
            var halka = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(halka.GetComponent<Collider>());
            halka.layer = DRDunya.IZ_KATMANI;
            halka.transform.SetParent(golge, false);
            halka.transform.localPosition = Vector3.up * 0.05f;
            halka.transform.localScale = new Vector3(1.8f, 0.02f, 1.8f);
            halka.GetComponent<Renderer>().sharedMaterial = DRDunya.YeniMalzeme(new Color(1f, 0.15f, 0.1f), 2.5f);
            golgeIsik = new GameObject("KirmiziIsik").AddComponent<Light>();
            golgeIsik.transform.SetParent(golge, false);
            golgeIsik.transform.localPosition = new Vector3(0f, 1.8f, 0.6f);
            golgeIsik.type = LightType.Point;
            golgeIsik.color = new Color(1f, 0.1f, 0.05f);
            golgeIsik.range = 3f;
            golgeIsik.intensity = 1.5f;
            golgeNefes = DRSes.UcBoyutlu(golge.gameObject, A.golgeDuyulmaMesafesi);
            golgeNefes.clip = DRSes.Klip(DRSesTuru.Nefes);
            golgeNefes.loop = true;
        }
        if (golge.gameObject.activeSelf != aktif) golge.gameObject.SetActive(aktif);
        if (!aktif) return;

        // Sunucudan gelen yere yumuşak git, gittiği yöne dön
        var hedef = oyun.GolgePoz.Value;
        var fark = hedef - golge.position;
        fark.y = 0f;
        if (fark.magnitude > 4f) golge.position = hedef;
        else golge.position = Vector3.Lerp(golge.position, hedef, 10f * Time.deltaTime);
        if (fark.sqrMagnitude > 0.0004f) golge.rotation = Quaternion.Slerp(golge.rotation, Quaternion.LookRotation(fark), 6f * Time.deltaTime);

        // Koşucu: sadece yakındayken gözleri görür, nefesini duyar
        float mesafe = Vector3.Distance(golge.position, avatar.position);
        bool gozGorunur = !kosucu || mesafe < 7f;
        foreach (var g in golgeGozler) if (g.enabled != gozGorunur) g.enabled = gozGorunur;
        golgeIsik.enabled = gozGorunur;
        if (kosucu)
        {
            golgeNefes.volume = A.oyunSesSeviyesi;
            if (!golgeNefes.isPlaying) golgeNefes.Play();
            hirlamaSayac -= Time.deltaTime;
            if (mesafe < 4f && hirlamaSayac <= 0f)
            {
                hirlamaSayac = 2.5f;
                golgeNefes.PlayOneShot(DRSes.Klip(DRSesTuru.Hirlama));
            }
        }
        else if (golgeNefes.isPlaying) golgeNefes.Stop();
    }

    // Rehber ekrana tıklayınca hangi kareye denk geliyor
    public bool FareKaresi(out Vector2Int kare)
    {
        kare = default;
        var dunya = DRDunya.Ornek;
        if (dunya == null || kamera == null) return false;
        var ray = kamera.ScreenPointToRay(DRInput.FarePozisyonu());
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d)) return false;
        kare = dunya.KareBul(ray.GetPoint(d));
        return dunya.ZeminMi(kare);
    }
}
