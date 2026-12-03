// ============================================================================
// DÉJÀ RUN · DRSahneKurucu.cs
// Mekanik: Editör aracı (DÉJÀ RUN > Sahneyi + Menüyü Kur): oyun sahnesini, ağ objelerini, post-
//          process'i ve bütün menüyü kodla kurar.
// Neden:   Takımda herkesin aynı sahneyle çalışması ve sahne bozulunca tek tıkla geri kurulabilmesi
//          için.
// ============================================================================

#if UNITY_EDITOR
using System.IO;
using System.Linq;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// DÉJÀ RUN - Oyun sahnesini ve bütün menüyü kodla kuran araç
// Üst menü: DÉJÀ RUN > Sahneyi + Menüyü Kur
// Kurduktan sonra panellerin yerini / boyutunu sahnede elle oynatabilirsin.
// Tekrar kurarsan sahne baştan oluşur (elle yaptığın değişiklikler gider).
public static class DRSahneKurucu
{
    public const string SAHNE_YOLU = "Assets/DejaRun/Sahneler/DejaRun.unity";
    const string PROFIL_YOLU = "Assets/DejaRun/Ayarlar/DejaRunPostProcess.asset";

    // Tasarım: "Zaman çizgisi" — siyah zemin, kehribar = ŞİMDİ (koşucu), camgöbeği = +3 SN (rehber)
    static readonly Color Gece      = new Color(0.02f, 0.02f, 0.03f);
    static readonly Color Kehribar  = new Color(1.00f, 0.69f, 0.13f);
    static readonly Color Camgobegi = new Color(0.22f, 0.88f, 1.00f);
    static readonly Color Metin     = new Color(0.91f, 0.93f, 0.95f);
    static readonly Color Soluk     = new Color(0.49f, 0.53f, 0.59f);
    static readonly Color Cizgi     = new Color(1f, 1f, 1f, 0.12f);
    static readonly Color Kirmizi   = new Color(1.00f, 0.33f, 0.33f);
    static readonly Color Gri       = new Color(0.55f, 0.58f, 0.65f);

    const string GRADYAN_YATAY = "Assets/DejaRun/Arayuz/GradyanYatay.png";
    const string GRADYAN_DIKEY = "Assets/DejaRun/Arayuz/GradyanDikey.png";

    static TMP_DefaultControls.Resources kaynak;
    static TMP_FontAsset font;

    [MenuItem("DÉJÀ RUN/Sahneyi + Menüyü Kur", priority = 20)]
    static void MenudenKur()
    {
        if (!EditorUtility.DisplayDialog("DÉJÀ RUN",
                "Oyun sahnesi ve menü baştan kurulacak.\n(Sahnede elle yaptığın değişiklikler gider.)",
                "Kur", "İptal"))
            return;
        Kur();
        EditorUtility.DisplayDialog("DÉJÀ RUN", "Sahne ve menü kuruldu! ▶ Play'e basıp deneyebilirsin.", "Tamam");
    }

    public static bool Kur()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

        DRKurulum.KlasorleriOlustur();
        var ayarlar = DRKurulum.AyarlariHazirla();
        kaynak = Kaynaklar();
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DRKurulum.FONT_YOLU);

        var sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ================= Ağ =================
        var nmGo = new GameObject("NetworkManager");
        var nm = nmGo.AddComponent<NetworkManager>();
        var transport = nmGo.AddComponent<UnityTransport>();
        if (nm.NetworkConfig == null) nm.NetworkConfig = new NetworkConfig();
        nm.NetworkConfig.NetworkTransport = transport;
        nm.NetworkConfig.EnableSceneManagement = false; // tek sahne: herkes aynı sahnede başlıyor
        nm.NetworkConfig.PlayerPrefab = null;           // oyuncu prefab'ı yok, DROyun yönetiyor
        nm.NetworkConfig.ConnectionApproval = true;
        transport.SetConnectionData("127.0.0.1", DRBaglanti.PORT, "0.0.0.0");

        // Oyunun beyni (DROyun) prefab olarak durur, sunucu başlayınca DRAgYonetici oluşturur
        nmGo.AddComponent<DRAgYonetici>().oyunPrefab = OyunPrefabi();

        // ================= Dünya, kamera, ışık =================
        new GameObject("Dunya").AddComponent<DRDunya>();

        var kamGo = new GameObject("Main Camera");
        kamGo.tag = "MainCamera";
        var kam = kamGo.AddComponent<Camera>();
        kamGo.AddComponent<AudioListener>();
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = new Color(0.05f, 0.07f, 0.12f);
        kamGo.transform.position = new Vector3(0f, 20f, -20f);
        kamGo.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
        kam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var gunesGo = new GameObject("Gunes");
        var gunes = gunesGo.AddComponent<Light>();
        gunes.type = LightType.Directional;
        gunes.shadows = LightShadows.Soft;
        gunes.intensity = ayarlar.gunesSiddeti;
        gunesGo.transform.rotation = Quaternion.Euler(55f, 30f, 0f);

        var yerel = new GameObject("Yerel").AddComponent<DRYerel>();
        yerel.kamera = kam;
        yerel.gunes = gunes;

        PostProcessKur();

        // ================= Arayüz =================
        EventSystemKur();
        ArayuzKur();

        // ================= Kaydet =================
        EditorSceneManager.SaveScene(sahne, SAHNE_YOLU);
        BuildAyarlari();

        Debug.Log("[DÉJÀ RUN] Sahne ve menü kuruldu: " + SAHNE_YOLU);
        return true;
    }

    const string OYUN_PREFAB = "Assets/DejaRun/Prefablar/DROyun.prefab";

    static GameObject OyunPrefabi()
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(OYUN_PREFAB);
        if (p != null && p.GetComponent<DROyun>() != null && p.GetComponent<NetworkObject>() != null) return p;

        DRKurulum.KlasorYap("Assets/DejaRun/Prefablar");
        var g = new GameObject("DROyun");
        g.AddComponent<NetworkObject>();
        g.AddComponent<DROyun>();
        p = PrefabUtility.SaveAsPrefabAsset(g, OYUN_PREFAB);
        Object.DestroyImmediate(g);
        return p;
    }

    static void BuildAyarlari()
    {
        var liste = EditorBuildSettings.scenes
            .Where(s => s.path != SAHNE_YOLU && !s.path.EndsWith("SampleScene.unity"))
            .ToList();
        liste.Insert(0, new EditorBuildSettingsScene(SAHNE_YOLU, true));
        EditorBuildSettings.scenes = liste.ToArray();

        // İki oyunu aynı bilgisayarda test edebilmek için
        PlayerSettings.runInBackground = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
    }

    static void PostProcessKur()
    {
        var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PROFIL_YOLU);
        if (profil == null)
        {
            profil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profil, PROFIL_YOLU);
        }
        if (!profil.TryGet<Bloom>(out var bloom))
        {
            bloom = profil.Add<Bloom>(true);
            bloom.name = "Bloom";
            AssetDatabase.AddObjectToAsset(bloom, profil);
        }
        void Ekle<T>() where T : VolumeComponent
        {
            if (profil.TryGet<T>(out _)) return;
            var c = profil.Add<T>(true);
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, profil);
        }
        Ekle<Vignette>();
        Ekle<FilmGrain>();
        Ekle<ChromaticAberration>();
        Ekle<ColorAdjustments>();
        if (profil.TryGet<Vignette>(out var vg)) { vg.intensity.Override(0.3f); vg.smoothness.Override(0.45f); }
        bloom.intensity.Override(1.1f);
        bloom.threshold.Override(0.9f);
        bloom.scatter.Override(0.7f);
        EditorUtility.SetDirty(profil);
        AssetDatabase.SaveAssets();

        var go = new GameObject("PostProcess");
        var v = go.AddComponent<Volume>();
        v.isGlobal = true;
        v.sharedProfile = profil;
    }

    static void EventSystemKur()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ==================================================================== ARAYÜZ
    static void ArayuzKur()
    {
        DRKurulum.KlasorYap("Assets/DejaRun/Arayuz");
        var gYatay = Gradyan(GRADYAN_YATAY, true);
        var gDikey = Gradyan(GRADYAN_DIKEY, false);

        var canvasGo = new GameObject("Arayuz", typeof(RectTransform), typeof(Canvas),
                                      typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var ui = canvasGo.AddComponent<DRArayuz>();
        {
            var ti = canvasGo.AddComponent<DRTusIkon>();
            var liste = new System.Collections.Generic.List<Sprite>();
            foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { UI_KOK + "Tuslar" }))
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g));
                if (sp != null) liste.Add(sp);
            }
            ti.resimler = liste.ToArray();
        }
        var kok = canvasGo.transform;

        // ----------------------------------------------------------------- HUD (oyun içi)
        var hud = Tam("HUD", kok, Color.clear, false);
        ui.hudPanel = hud;
        var h = hud.transform;
        var ustGolge = Resim("UstGolge", h, gDikey, new Color(0, 0, 0, 0.7f));
        Ger(ustGolge.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -230), Vector2.zero);
        var altGolge = Resim("AltGolge", h, gDikey, new Color(0, 0, 0, 0.7f));
        Ger(altGolge.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 150));
        altGolge.rectTransform.localScale = new Vector3(1, -1, 1); // aşağıdan yukarı karart

        ui.hudRol = Yazi("Rol", h, "KOŞUCU", 52, new Vector2(60, -36), new Vector2(800, 64), Kehribar, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 14f);
        ui.hudAciklama = Yazi("Aciklama", h, "", 22, new Vector2(62, -104), new Vector2(820, 70), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
        ui.hudZaman = Yazi("Zaman", h, "ŞİMDİ", 30, new Vector2(0, -38), new Vector2(900, 46), Kehribar, true, Kose(0.5f, 1), TextAlignmentOptions.Center, 18f);
        ui.hudSure = Yazi("Sure", h, "60 sn", 46, new Vector2(0, -88), new Vector2(320, 60), Metin, true, Kose(0.5f, 1), TextAlignmentOptions.Center, 4f);
        ui.hudSkor = Yazi("Skor", h, "Seviye 1\nCan: 3", 30, new Vector2(-60, -38), new Vector2(500, 110), Metin, true, Kose(1, 1), TextAlignmentOptions.TopRight, 6f);
        ui.hudOrta = Yazi("Orta", h, "", 200, Vector2.zero, new Vector2(1400, 280), Metin, true, null, TextAlignmentOptions.Center, 10f);
        ui.hudIpucu = Yazi("Ipucu", h, "", 22, new Vector2(0, 46), new Vector2(1700, 40), Soluk, false, Kose(0.5f, 0), TextAlignmentOptions.Center, 4f);

        // Rehber sinyali (DUR / KOŞ / BEKLE) + koşucuya işaret oku
        ui.hudSinyal = Yazi("Sinyal", h, "DUR!", 150, new Vector2(0, 170), new Vector2(1200, 200), Metin, true, null, TextAlignmentOptions.Center, 18f);
        ui.hudSinyal.gameObject.SetActive(false);
        var okSp = Ikon("arrowUp");
        ui.hudIsaretOk = Resim("IsaretOk", h, okSp, Camgobegi);
        ui.hudIsaretOk.preserveAspect = true;
        ui.hudIsaretOk.rectTransform.sizeDelta = new Vector2(64, 64);
        ui.hudIsaretOk.gameObject.SetActive(false);
        ui.hudIsaretMesafe = Yazi("IsaretMesafe", h, "", 20, Vector2.zero, new Vector2(260, 30), Camgobegi, true, null, TextAlignmentOptions.Center, 6f);
        ui.hudIsaretMesafe.gameObject.SetActive(false);

        ui.hudDurum = Yazi("Durum", h, "", 22, new Vector2(-60, 96), new Vector2(1400, 34), Metin, true, Kose(1, 0), TextAlignmentOptions.MidlineRight, 4f);
        ui.hudYetenek = Yazi("Yetenek", h, "", 20, new Vector2(-60, 134), new Vector2(1400, 30), Metin, true, Kose(1, 0), TextAlignmentOptions.MidlineRight, 3f);
        {
            var ek = new GameObject("Enerji", typeof(RectTransform));
            Yerlestir(ek, h, new Vector2(60, 176), new Vector2(760, 60), new Vector2(0, 0));
            ui.hudEnerjiKok = ek;
            ui.hudEnerjiYazi = Yazi("Yazi", ek.transform, "ENERJİ 100", 22, new Vector2(0, -2), new Vector2(760, 30), Camgobegi, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
            ui.hudEnerjiDolgu = XpCubugu(ek.transform, "Cubuk", new Vector2(0, 8), new Vector2(440, 12), Kose(0, 0));
            ek.SetActive(false);
        }
        {
            const int YUVA = 6;
            var cubuk = new GameObject("YetenekCubugu", typeof(RectTransform));
            Yerlestir(cubuk, h, new Vector2(60, 94), new Vector2(YUVA * 186, 72), new Vector2(0, 0));
            var yc = cubuk.AddComponent<DRYetenekCubugu>();
            yc.yuva = new CanvasGroup[YUVA];
            yc.ikon1 = new Image[YUVA]; yc.ikon2 = new Image[YUVA];
            yc.adYazi = new TMP_Text[YUVA]; yc.degerYazi = new TMP_Text[YUVA];
            yc.dolum = new Image[YUVA]; yc.serit = new Image[YUVA];
            for (int i = 0; i < YUVA; i++)
            {
                var yv = new GameObject("Yuva" + i, typeof(RectTransform), typeof(CanvasGroup));
                Yerlestir(yv, cubuk.transform, new Vector2(i * 186, 0), new Vector2(178, 72), new Vector2(0, 0));
                var cg = yv.GetComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                yc.yuva[i] = cg;
                var arka = Resim("Arka", yv.transform, null, new Color(0.02f, 0.03f, 0.05f, 0.72f));
                arka.raycastTarget = false;
                Ger(arka.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                yc.serit[i] = Resim("Serit", yv.transform, null, Camgobegi);
                Ger(yc.serit[i].rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -3), Vector2.zero);
                yc.dolum[i] = Resim("Dolum", yv.transform, null, new Color(1, 1, 1, 0));
                Ger(yc.dolum[i].rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 4));
                yc.ikon1[i] = Resim("Ikon1", yv.transform, Tus("keyboard_e"), Color.white);
                yc.ikon1[i].preserveAspect = true;
                yc.ikon1[i].rectTransform.Konum(new Vector2(8, -12), new Vector2(46, 46));
                yc.ikon2[i] = Resim("Ikon2", yv.transform, Tus("mouse_right"), Color.white);
                yc.ikon2[i].preserveAspect = true;
                yc.ikon2[i].rectTransform.Konum(new Vector2(36, -38), new Vector2(30, 30));
                yc.adYazi[i] = Yazi("Ad", yv.transform, "DÉJÀ VU", 14, new Vector2(70, -10), new Vector2(104, 22), Soluk, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 2f);
                yc.adYazi[i].enableAutoSizing = true; yc.adYazi[i].fontSizeMin = 9; yc.adYazi[i].fontSizeMax = 14;
                yc.degerYazi[i] = Yazi("Deger", yv.transform, "1 HAK", 19, new Vector2(70, -34), new Vector2(104, 28), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 2f);
                yc.degerYazi[i].enableAutoSizing = true; yc.degerYazi[i].fontSizeMin = 11; yc.degerYazi[i].fontSizeMax = 19;
                yv.SetActive(false);
            }
            ui.hudYetenekCubugu = yc;
        }

        // ---- EĞİTİM kartı (üst ortada, adım adım)
        {
            var eg = new GameObject("EgitimKarti", typeof(RectTransform), typeof(CanvasGroup));
            Yerlestir(eg, h, new Vector2(0, -200), new Vector2(980, 118), new Vector2(0.5f, 1f));
            var de = eg.AddComponent<DREgitim>();
            de.grup = eg.GetComponent<CanvasGroup>();
            de.grup.alpha = 0f; de.grup.blocksRaycasts = false;
            var ea = Resim("Arka", eg.transform, Dilimli(UI_KOK + "SciFi/Extra/panel_glass_notch_tr.png", 20f), new Color(0.02f, 0.03f, 0.05f, 0.88f));
            ea.type = Image.Type.Sliced; ea.pixelsPerUnitMultiplier = 0.5f; ea.raycastTarget = false;
            Ger(ea.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var es = Resim("Serit", eg.transform, null, Kehribar);
            Ger(es.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 12), new Vector2(5, -12));
            de.baslik = Yazi("Baslik", eg.transform, "EĞİTİM", 17, new Vector2(28, -12), new Vector2(760, 26), Kehribar, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);
            de.metin = Yazi("Metin", eg.transform, "", 22, new Vector2(28, -42), new Vector2(860, 58), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
            de.metin.enableAutoSizing = true; de.metin.fontSizeMin = 14; de.metin.fontSizeMax = 22;
            de.noktalar = new Image[9];
            for (int i = 0; i < 9; i++)
            {
                de.noktalar[i] = Resim("Nokta" + i, eg.transform, null, Color.white);
                de.noktalar[i].rectTransform.Konum(new Vector2(-24 - (8 - i) * 18, -18), new Vector2(12, 12), new Vector2(1, 1));
            }
            de.tikIkon = Resim("Tik", eg.transform, Ikon("checkmark"), new Color(0.35f, 1f, 0.5f, 0f));
            de.tikIkon.preserveAspect = true;
            de.tikIkon.rectTransform.Konum(new Vector2(-24, -48), new Vector2(54, 54), new Vector2(1, 1));
        }

        // ---- SUNUM MODU: solda bölüm + geliştirici tuşları paneli, sağ üstte Rehber görünümü
        {
            var sp = new GameObject("SunumPaneli", typeof(RectTransform));
            Ger((RectTransform)sp.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            sp.transform.SetParent(h, false);
            Ger((RectTransform)sp.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var spn = sp.AddComponent<DRSunumPaneli>();
            var kutu = new GameObject("Kutu", typeof(RectTransform));
            Yerlestir(kutu, sp.transform, new Vector2(60, -300), new Vector2(540, 500), new Vector2(0, 1));
            spn.kutu = kutu;
            var kt3 = kutu.transform;
            var pl = Resim("Plaka", kt3, Dilimli(UI_KOK + "SciFi/Extra/panel_glass_notch_tr.png", 20f), new Color(0.02f, 0.03f, 0.05f, 0.86f));
            pl.type = Image.Type.Sliced; pl.pixelsPerUnitMultiplier = 0.5f; pl.raycastTarget = false;
            Ger(pl.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var sr = Resim("Serit", kt3, null, Kehribar);
            Ger(sr.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 14), new Vector2(5, -14));
            Etiket("SunumEtiket", kt3, "SUNUM MODU  ·  GELİŞTİRİCİ", new Vector2(26, -18), Kehribar).rectTransform.sizeDelta = new Vector2(490, 26);
            spn.baslik = Yazi("Baslik", kt3, "BÖLÜM 1/8  ·  TEMELLER", 26, new Vector2(24, -48), new Vector2(496, 36), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 3f);
            spn.baslik.enableAutoSizing = true; spn.baslik.fontSizeMin = 16; spn.baslik.fontSizeMax = 26;
            spn.aciklama = Yazi("Aciklama", kt3, "", 16, new Vector2(24, -90), new Vector2(496, 112), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 0f);
            spn.aciklama.enableAutoSizing = true; spn.aciklama.fontSizeMin = 11; spn.aciklama.fontSizeMax = 16;
            string[] fAd = { "PANELİ GİZLE", "ÖLÜMSÜZLÜK", "İKİLİ GÖRÜNTÜ", "SONRAKİ BÖLÜM", "BAŞTAN BAŞLAT", "ÖNCEKİ BÖLÜM", "ROL DEĞİŞTİR" };
            spn.durum = new TMP_Text[7];
            for (int i = 0; i < 7; i++)
            {
                float yy = -212 - i * 40;
                var ti = Resim("F" + (i + 1), kt3, Tus("keyboard_f" + (i + 1)), Color.white);
                ti.preserveAspect = true; ti.raycastTarget = false;
                ti.rectTransform.Konum(new Vector2(24, yy), new Vector2(36, 36));
                Yazi("Ad" + i, kt3, fAd[i], 16, new Vector2(70, yy - 4), new Vector2(210, 28), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 3f);
                spn.durum[i] = Yazi("Durum" + i, kt3, "", 15, new Vector2(-22, yy - 4), new Vector2(230, 28), Soluk, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 1f);
                spn.durum[i].enableAutoSizing = true; spn.durum[i].fontSizeMin = 10; spn.durum[i].fontSizeMax = 15;
            }
            kutu.SetActive(false);
            var kucuk = new GameObject("KucukIpucu", typeof(RectTransform));
            Yerlestir(kucuk, sp.transform, new Vector2(60, -300), new Vector2(360, 40), new Vector2(0, 1));
            var kf = Resim("F1", kucuk.transform, Tus("keyboard_f1"), Color.white);
            kf.preserveAspect = true; kf.raycastTarget = false;
            kf.rectTransform.Konum(new Vector2(0, -2), new Vector2(36, 36));
            Yazi("Yazi", kucuk.transform, "SUNUM PANELİ", 17, new Vector2(46, -6), new Vector2(300, 28), Kehribar, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);
            kucuk.SetActive(false);
            spn.kucukIpucu = kucuk;

            // Rehber görünümü penceresi (koşucu oynarken F3)
            var pen = new GameObject("SunumPencere", typeof(RectTransform), typeof(CanvasGroup));
            pen.transform.SetParent(h, false);
            Ger((RectTransform)pen.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var sp2 = pen.AddComponent<DRSunumPencere>();
            pen.GetComponent<CanvasGroup>().alpha = 0f;
            const float B = 400f;
            var cer = new GameObject("Cerceve", typeof(RectTransform));
            Yerlestir(cer, pen.transform, new Vector2(-60, -190), new Vector2(B, B), new Vector2(1, 1));
            var cc2 = new Color(Camgobegi.r, Camgobegi.g, Camgobegi.b, 0.7f);
            foreach (var (aMin, aMax, oMin, oMax) in new[] {
                (new Vector2(0, 1), Vector2.one, new Vector2(-2, 0), new Vector2(2, 2)),
                (Vector2.zero, new Vector2(1, 0), new Vector2(-2, -2), new Vector2(2, 0)),
                (Vector2.zero, new Vector2(0, 1), new Vector2(-2, 0), Vector2.zero),
                (new Vector2(1, 0), Vector2.one, Vector2.zero, new Vector2(2, 0)) })
            {
                var k = Resim("Kenar", cer.transform, null, cc2);
                k.raycastTarget = false;
                Ger(k.rectTransform, aMin, aMax, oMin, oMax);
            }
            sp2.alan = (RectTransform)cer.transform;
            sp2.etiket = Yazi("Etiket", cer.transform, "HARİTA", 15, new Vector2(0, 30), new Vector2(700, 26), Camgobegi, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 4f);
            sp2.etiket.raycastTarget = false;

            // Harita renk açıklaması (pencerenin altında, 2 sütun)
            var lj = new GameObject("Lejant", typeof(RectTransform));
            lj.transform.SetParent(cer.transform, false);
            var ljr = (RectTransform)lj.transform;
            ljr.anchorMin = new Vector2(0, 0); ljr.anchorMax = new Vector2(1, 0); ljr.pivot = new Vector2(0.5f, 1f);
            ljr.anchoredPosition = new Vector2(0, -8); ljr.sizeDelta = new Vector2(0, 226);
            var ljArka = Resim("Arka", lj.transform, null, new Color(0.02f, 0.03f, 0.05f, 0.82f));
            ljArka.raycastTarget = false;
            Ger(ljArka.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Etiket("LejantEtiket", lj.transform, "HARİTA RENKLERİ", new Vector2(12, -6), Camgobegi).rectTransform.sizeDelta = new Vector2(376, 22);
            var lc = lj.AddComponent<DRLejant>();
            const int SATIR = 18;
            lc.renk = new Image[SATIR];
            lc.yazi = new TMP_Text[SATIR];
            for (int i = 0; i < SATIR; i++)
            {
                int sut = i / 9, sat = i % 9;
                var sw = Resim("Renk" + i, lj.transform, null, Color.white);
                sw.raycastTarget = false;
                sw.rectTransform.Konum(new Vector2(12 + sut * 196, -34 - sat * 21), new Vector2(15, 15));
                var yz = Yazi("Ad", sw.transform, "", 13, new Vector2(22, 2), new Vector2(170, 20), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 1f);
                yz.raycastTarget = false;
                yz.enableAutoSizing = true; yz.fontSizeMin = 8; yz.fontSizeMax = 13;
                lc.renk[i] = sw;
                lc.yazi[i] = yz;
                sw.gameObject.SetActive(false);
            }
            sp2.lejant = lj;
            lj.SetActive(false);
        }

        ui.hudGorev = Yazi("Gorev", h, "", 24, new Vector2(0, -158), new Vector2(1500, 36), Metin, false, Kose(0.5f, 1), TextAlignmentOptions.Center, 2f);
        ui.hudDejavu = Yazi("Dejavu", h, "DÉJÀ VU", 110, new Vector2(0, 330), new Vector2(1400, 140), Camgobegi, true, null, TextAlignmentOptions.Center, 30f);
        ui.hudDejavu.gameObject.AddComponent<DRNabiz>().hiz = 9f;
        ui.hudDejavu.gameObject.SetActive(false);

        // Eğitim ipucu kartı (ilk turlar)
        var koc = new GameObject("IpucuKarti", typeof(RectTransform), typeof(CanvasGroup));
        Yerlestir(koc, h, new Vector2(0, -205), new Vector2(980, 92), new Vector2(0.5f, 1f));
        var kocArka = Resim("Arka", koc.transform, Dilimli(UI_KOK + "SciFi/Extra/panel_glass_notch_tr.png", 20f), new Color(0.02f, 0.03f, 0.05f, 0.82f));
        kocArka.type = Image.Type.Sliced;
        kocArka.pixelsPerUnitMultiplier = 0.5f;
        Ger(kocArka.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var kocSerit = Resim("Serit", koc.transform, null, Camgobegi);
        Ger(kocSerit.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 10), new Vector2(5, -10));
        var kocIkon = Resim("Ikon", koc.transform, Ikon("information"), Camgobegi);
        kocIkon.preserveAspect = true;
        kocIkon.rectTransform.Konum(new Vector2(26, -30), new Vector2(34, 34));
        ui.hudKocSayac = Yazi("Sayac", koc.transform, "İPUCU 1/5", 15, new Vector2(80, -12), new Vector2(400, 22), Camgobegi, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 8f);
        ui.hudKocYazi = Yazi("Yazi", koc.transform, "", 22, new Vector2(80, -36), new Vector2(880, 48), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
        ui.hudKocYazi.enableAutoSizing = true;
        ui.hudKocYazi.fontSizeMin = 15;
        ui.hudKocYazi.fontSizeMax = 22;
        ui.hudKoc = koc.GetComponent<CanvasGroup>();
        ui.hudKoc.alpha = 0f;
        ui.hudKoc.blocksRaycasts = false;

        // ----------------------------------------------------------------- ANA MENÜ
        var ana = Tam("AnaMenu", kok, new Color(0, 0, 0, 0.001f), true); // dünyaya tıklanmasın
        ui.anaMenu = ana;
        var a = ana.transform;
        var solGolge = Resim("SolGolge", a, gYatay, new Color(0, 0, 0, 0.93f));
        Ger(solGolge.rectTransform, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(1250, 0));

        // Yukarıdan aşağı geçen ince tarama çizgisi
        var tarama = Resim("Tarama", a, gYatay, new Color(Camgobegi.r, Camgobegi.g, Camgobegi.b, 0.3f));
        tarama.rectTransform.Konum(Vector2.zero, new Vector2(1250, 2));
        tarama.gameObject.AddComponent<DRTarama>();

        // Bölüm plakaları (Kenney Sci-Fi cam panel)
        Plaka("OnlinePlaka", a, new Vector2(100, -382), new Vector2(610, 228));
        Plaka("LanPlaka", a, new Vector2(100, -602), new Vector2(610, 148));

        // Başlık + arkasında kayan "yankı" (déjà vu)
        var yanki = Yazi("BaslikYanki", a, "DÉJÀ RUN", 170, new Vector2(134, -100), new Vector2(1300, 200),
                         new Color(Camgobegi.r, Camgobegi.g, Camgobegi.b, 0.33f), true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);
        yanki.gameObject.AddComponent<DRYankiEfekt>().temelOfset = new Vector2(14f, 10f);
        Yazi("Baslik", a, "DÉJÀ <color=#FFB020>RUN</color>", 170, new Vector2(120, -110), new Vector2(1300, 200), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);
        Yazi("Slogan", a, "<color=#FFB020>ŞİMDİ</color>   karanlıkta koşar          <color=#39E0FF>+3 SN</color>   geleceği görür",
             24, new Vector2(126, -305), new Vector2(1200, 40), Soluk, false, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 3f);

        // Rekor
        var kupa = Ikon("trophy");
        if (kupa != null)
        {
            var k = Resim("RekorIkon", a, kupa, Kehribar);
            k.preserveAspect = true;
            k.rectTransform.Konum(new Vector2(126, -352), new Vector2(22, 22));
        }
        ui.anaRekorText = Yazi("RekorText", a, "", 18, new Vector2(156, -350), new Vector2(900, 26), Kehribar, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);

        // Online
        EtiketIkonlu("OnlineEtiket", a, "ONLINE  ·  ODA KODUYLA", new Vector2(126, -400), Camgobegi, "signal3");
        var odaKur = CizgiButon("OdaKurButon", a, "ODA KUR", new Vector2(124, -440), new Vector2(560, 66), Kehribar, 30, ikon: "plus");
        ui.kodInput = Girdi("KodInput", a, "ODA KODU", new Vector2(124, -520), new Vector2(330, 66), Camgobegi, true);
        ui.kodInput.characterLimit = 12;
        var kodKatil = CizgiButon("KodlaKatilButon", a, "KATIL", new Vector2(464, -520), new Vector2(220, 66), Camgobegi, 28, ikon: "arrowRight");

        // LAN
        EtiketIkonlu("LanEtiket", a, "LAN  ·  AYNI AĞ", new Vector2(126, -620), Camgobegi, "menuGrid");
        ui.ipInput = Girdi("IpInput", a, "IP adresi", new Vector2(124, -660), new Vector2(330, 66), Kehribar, false);
        var host = CizgiButon("HostButon", a, "HOST", new Vector2(464, -660), new Vector2(105, 66), Kehribar, 24, 18f);
        var lanKatil = CizgiButon("LanKatilButon", a, "KATIL", new Vector2(579, -660), new Vector2(105, 66), Camgobegi, 24, 18f);

        // Diğer: Nasıl Oynanır + Çıkış (üstteki bölümlerle aynı düzende)
        Plaka("DigerPlaka", a, new Vector2(100, -762), new Vector2(610, 148));
        EtiketIkonlu("DigerEtiket", a, "OYUN  ·  REHBER", new Vector2(126, -780), Gri, "information");
        var nasil = CizgiButon("NasilButon", a, "NASIL OYNANIR", new Vector2(124, -820), new Vector2(230, 66), Kehribar, 20, 20f, ikon: "question");
        var ekipBtn = CizgiButon("EkipButon", a, "EKİP", new Vector2(364, -820), new Vector2(100, 66), Kehribar, 20, 16f);
        var ayarBtn = CizgiButon("AyarlarButon", a, "AYARLAR", new Vector2(474, -820), new Vector2(110, 66), Camgobegi, 18, 14f);
        var cikis = CizgiButon("CikisButon", a, "ÇIKIŞ", new Vector2(594, -820), new Vector2(90, 66), Kirmizi, 18, 14f);

        // Tek kişilik modlar (sağ sütun): Eğitim + Günlük meydan okuma
        Plaka("TekPlaka", a, new Vector2(730, -382), new Vector2(390, 228));
        EtiketIkonlu("TekEtiket", a, "TEK KİŞİLİK", new Vector2(756, -400), Kehribar, "singleplayer");
        var egitimBtn = CizgiButon("EgitimButon", a, "EĞİTİM", new Vector2(754, -440), new Vector2(342, 66), Kehribar, 26, ikon: "information");
        var gunlukBtn = CizgiButon("GunlukButon", a, "GÜNLÜK MEYDAN OKUMA", new Vector2(754, -520), new Vector2(342, 66), Camgobegi, 20, 18f, ikon: "star");
        ui.gunlukText = Yazi("GunlukText", a, "", 15, new Vector2(756, -616), new Vector2(560, 50), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
        ui.gunlukText.enableAutoSizing = true; ui.gunlukText.fontSizeMin = 10; ui.gunlukText.fontSizeMax = 15;
        UnityEventTools.AddPersistentListener(egitimBtn.onClick, ui.EgitimBaslat);
        UnityEventTools.AddPersistentListener(gunlukBtn.onClick, ui.GunlukBaslat);

        ui.bilgiText = Yazi("BilgiText", a, "", 24, new Vector2(740, 56), new Vector2(400, 100), Kehribar, false, Kose(0, 0), TextAlignmentOptions.BottomLeft, 1f);

        ZamanCizgisi(a);
        ui.menuSekilText = Yazi("MenuSekil", a, "", 18, new Vector2(-120, 150), new Vector2(640, 28), Soluk, true, Kose(1, 0), TextAlignmentOptions.MidlineRight, 6f);

        // Profil kartı (tıklanınca profil paneli)
        {
            var kart = Kart(a, "ProfilKarti", new Vector2(100, -928), new Vector2(610, 70));
            kart.raycastTarget = true;
            var pb = kart.gameObject.AddComponent<Button>();
            pb.targetGraphic = kart;
            var pr = pb.colors; pr.highlightedColor = new Color(1.6f, 1.9f, 2.2f, 1f); pr.colorMultiplier = 2f; pb.colors = pr;
            var pnav = pb.navigation; pnav.mode = Navigation.Mode.None; pb.navigation = pnav;
            kart.gameObject.AddComponent<DRArayuzSesi>();
            Avatar(kart.transform, "Avatar", new Vector2(12, -8), 54, Kehribar, Kose(0, 1), false);
            ui.profilAdText = Yazi("Ad", kart.transform, "OYUNCU", 24, new Vector2(76, -8), new Vector2(390, 30), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 8f);
            ui.profilAdText.enableAutoSizing = true; ui.profilAdText.fontSizeMin = 14; ui.profilAdText.fontSizeMax = 24;
            ui.profilAltText = Yazi("Alt", kart.transform, "", 15, new Vector2(76, -38), new Vector2(400, 24), Soluk, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 2f);
            ui.profilAltText.enableAutoSizing = true; ui.profilAltText.fontSizeMin = 10; ui.profilAltText.fontSizeMax = 15;
            ui.profilLevelText = Yazi("Level", kart.transform, "0", 36, new Vector2(-56, -8), new Vector2(100, 54), Camgobegi, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 0f);
            ui.profilXpDolgu = XpCubugu(kart.transform, "XpCubuk", new Vector2(8, 5), new Vector2(594, 3), Kose(0, 0));
            var ok = Resim("Ok", kart.transform, Ikon("arrowRight"), Camgobegi);
            ok.preserveAspect = true;
            ok.rectTransform.Konum(new Vector2(-20, -22), new Vector2(26, 26), new Vector2(1, 1));
            UnityEventTools.AddPersistentListener(pb.onClick, ui.ProfilAc);
        }

        RehberPenceresi(a);

        // Açılış animasyonu: parçalar soldan sırayla kayarak gelir
        var giris = a.gameObject.AddComponent<DRGiris>();
        giris.atla.AddRange(new[] { "SolGolge", "Tarama", "BaslikYanki", "RehberPencere" });
        giris.aralik = 0.035f;

        // ----------------------------------------------------------------- NASIL OYNANIR (sağdan panel)
        var nasilPanel = Tam("NasilPanel", kok, new Color(0, 0, 0, 0.001f), true);
        ui.nasilPanel = nasilPanel;
        var np = SagPanel(nasilPanel.transform, 1000, Kehribar);
        Etiket("NasilEtiket", np, "REHBER + KOŞUCU", new Vector2(70, -70), Kehribar);
        Yazi("NasilBaslik", np, "NASIL OYNANIR", 64, new Vector2(70, -100), new Vector2(880, 90), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 10f);
        TusSatiri(np, new Vector2(70, -205));
        TusSatiri2(np, new Vector2(70, -322));
        var nasilYazi = Yazi("NasilYazi", np, NasilMetni, 24, new Vector2(70, -440), new Vector2(860, 525), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft);
        nasilYazi.lineSpacing = 8;
        nasilYazi.enableAutoSizing = true;
        nasilYazi.fontSizeMin = 12;
        nasilYazi.fontSizeMax = 24;
        var nasilGeri = CizgiButon("GeriButon", np, "GERİ", new Vector2(70, -985), new Vector2(300, 56), Gri, 24, ikon: "arrowLeft");
        PanelGirisi(np);

        // ----------------------------------------------------------------- EKİP (sağdan panel)
        var ekipPanel = Tam("EkipPanel", kok, new Color(0, 0, 0, 0.001f), true);
        ui.ekipPanel = ekipPanel;
        var ep = SagPanel(ekipPanel.transform, 820, Kehribar);
        var ekip = ekipPanel.AddComponent<DREkipPaneli>();
        Etiket("EkipEtiket", ep, "DÉJÀ RUN  ·  SINIF PROJESİ", new Vector2(70, -70), Kehribar);
        Yazi("EkipBaslik", ep, "EKİP", 80, new Vector2(70, -96), new Vector2(680, 100), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 16f);
        {
            string[] roller = { "SES", "KODLAMA", "ASSETLER" };
            string[] ikonlar = { "audioOn", "wrench", "menuGrid" };
            Color[] renkler = { Camgobegi, Kehribar, Camgobegi };
            var adlar = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var k = Kart(ep, "Rol" + i, new Vector2(70, -214 - i * 106), new Vector2(680, 94));
                var ik = Resim("Ikon", k.transform, Ikon(ikonlar[i]), renkler[i]);
                ik.preserveAspect = true;
                ik.rectTransform.Konum(new Vector2(26, -23), new Vector2(48, 48));
                Yazi("Rol", k.transform, roller[i], 15, new Vector2(98, -14), new Vector2(560, 22), renkler[i], true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 10f);
                adlar[i] = Yazi("Ad", k.transform, "", 36, new Vector2(98, -38), new Vector2(560, 46), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);
                adlar[i].enableAutoSizing = true; adlar[i].fontSizeMin = 18; adlar[i].fontSizeMax = 36;
            }
            ekip.sesAd = adlar[0]; ekip.kodAd = adlar[1]; ekip.assetAd = adlar[2];
        }
        BolumBasligi(ep, "KULLANILAN ASSETLER", -552, Kehribar);
        var lisans = Yazi("Lisanslar", ep,
            "<b>Kenney</b>  —  Game Icons, Input Prompts, UI Pack, Sci-Fi UI, UI Audio  <color=#7C8696>(CC0)</color>\n" +
            "<b>Quaternius</b>  —  RPG karakterleri  <color=#7C8696>(CC0)</color>\n" +
            "<b>KayKit</b>  —  zindan meşalesi  <color=#7C8696>(CC0)</color>\n" +
            "<b>Unity</b>  —  Unity 6, URP, Netcode for GameObjects, TextMeshPro",
            19, new Vector2(70, -590), new Vector2(680, 200), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
        lisans.lineSpacing = 14;
        lisans.enableAutoSizing = true; lisans.fontSizeMin = 13; lisans.fontSizeMax = 19;
        ekip.not = Yazi("Not", ep, "", 17, new Vector2(70, -820), new Vector2(680, 60), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
        Yazi("Tesekkur", ep, "Oynadığınız için teşekkürler!", 26, new Vector2(70, -890), new Vector2(680, 40), Kehribar, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
        var ekipGeri = CizgiButon("EkipGeriButon", ep, "GERİ", new Vector2(70, -985), new Vector2(300, 56), Gri, 24, ikon: "arrowLeft");
        PanelGirisi(ep);

        // ----------------------------------------------------------------- AYARLAR (sağdan panel)
        var ayarPanel = Tam("AyarlarPanel", kok, new Color(0, 0, 0, 0.001f), true);
        ui.ayarlarPanel = ayarPanel;
        var ap = SagPanel(ayarPanel.transform, 820, Camgobegi);
        Etiket("AyarEtiket", ap, "TERCİHLER  ·  BU BİLGİSAYAR", new Vector2(70, -60), Camgobegi);
        Yazi("AyarBaslik", ap, "AYARLAR", 68, new Vector2(70, -84), new Vector2(680, 90), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 14f);
        var am = ayarPanel.AddComponent<DRAyarMenusu>();
        am.kutuBos = AssetDatabase.LoadAssetAtPath<Sprite>(UI_KOK + "UIPack/check_square_grey.png");
        am.kutuTik = AssetDatabase.LoadAssetAtPath<Sprite>(UI_KOK + "UIPack/check_square_grey_checkmark.png");

        BolumBasligi(ap, "SES", -190);
        am.genelSes = AyarKarti(ap, "GENEL SES", Ikon("audioOn"), -222, 0f, 1f, out am.genelDeger);
        am.muzikSes = AyarKarti(ap, "MÜZİK", Ikon("musicOn"), -314, 0f, 1f, out am.muzikDeger);
        am.arayuzSes = AyarKarti(ap, "ARAYÜZ SESLERİ", Ikon("barsVertical"), -406, 0f, 1f, out am.arayuzDeger);
        BolumBasligi(ap, "KONTROL", -514);
        am.fare = AyarKarti(ap, "FARE HASSASİYETİ", Tus("mouse_move"), -546, 0.2f, 3f, out am.fareDeger);
        BolumBasligi(ap, "GÖRÜNTÜ  ·  OYUN", -654);
        am.tamEkranButon = AnahtarKarti(ap, "TAM EKRAN", Ikon("larger"), new Vector2(70, -686), out am.tamEkranKutu, out am.tamEkranDurum, am.kutuBos);
        am.ipucuButon = AnahtarKarti(ap, "EĞİTİM İPUÇLARI", Ikon("information"), new Vector2(415, -686), out am.ipucuKutu, out am.ipucuDurum, am.kutuBos);

        // Rekorlar profil panelinde; burada erişilebilirlik + dil
        BolumBasligi(ap, "ERİŞİLEBİLİRLİK  ·  DİL", -790, Kehribar);
        am.renkKoruButon = AnahtarKarti(ap, "RENK KÖRÜ MODU", Ikon("contrast"), new Vector2(70, -808), out am.renkKoruKutu, out am.renkKoruDurum, am.kutuBos);
        {
            var dilKart = Kart(ap, "DilKarti", new Vector2(415, -808), new Vector2(335, 84));
            dilKart.raycastTarget = true;
            var db = dilKart.gameObject.AddComponent<Button>();
            db.targetGraphic = dilKart;
            var dc = db.colors; dc.highlightedColor = new Color(1.6f, 1.9f, 2.2f, 1f); dc.colorMultiplier = 2f; db.colors = dc;
            var dn = db.navigation; dn.mode = Navigation.Mode.None; db.navigation = dn;
            dilKart.gameObject.AddComponent<DRArayuzSesi>();
            var di = Resim("Ikon", dilKart.transform, Ikon("share2"), Camgobegi);
            di.preserveAspect = true;
            di.rectTransform.Konum(new Vector2(20, -24), new Vector2(34, 34));
            Yazi("Etiket", dilKart.transform, "DİL / LANGUAGE", 17, new Vector2(70, -14), new Vector2(240, 26), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
            am.dilYazi = Yazi("Dil", dilKart.transform, "TÜRKÇE", 17, new Vector2(70, -44), new Vector2(200, 26), Camgobegi, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 2f);
            var ok2 = Resim("Ok", dilKart.transform, Ikon("arrowRight"), Camgobegi);
            ok2.preserveAspect = true;
            ok2.rectTransform.Konum(new Vector2(-20, -28), new Vector2(28, 28), new Vector2(1, 1));
            am.dilButon = db;
        }
        var tuslarBtn = CizgiButon("TuslarButon", ap, "TUŞLARI DEĞİŞTİR", new Vector2(70, -900), new Vector2(680, 54), Camgobegi, 22, ikon: "gamepad");
        var ayarGeri = CizgiButon("AyarGeriButon", ap, "GERİ", new Vector2(70, -985), new Vector2(300, 56), Gri, 24, ikon: "arrowLeft");
        PanelGirisi(ap);

        var ta = ayarPanel.AddComponent<DRTusAtama>();
        {
            var tp = Tam("TusPenceresi", ayarPanel.transform, new Color(Gece.r, Gece.g, Gece.b, 0.88f), true);
            ta.pencere = tp;
            var kutu = new GameObject("Kutu", typeof(RectTransform));
            Yerlestir(kutu, tp.transform, Vector2.zero, new Vector2(680, 900), null);
            var kt2 = kutu.transform;
            var pl = Resim("Plaka", kt2, Dilimli(UI_KOK + "SciFi/Extra/panel_glass_notch_tr.png", 20f), new Color(0.75f, 0.9f, 1f, 0.09f));
            pl.type = Image.Type.Sliced; pl.pixelsPerUnitMultiplier = 0.5f;
            Ger(pl.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Etiket("TusEtiket", kt2, "KONTROL", new Vector2(40, -36), Camgobegi);
            Yazi("TusBaslik", kt2, "TUŞLAR", 52, new Vector2(38, -60), new Vector2(600, 64), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 10f);
            int n = DRTuslar.Sayi;
            ta.tusYazi = new TMP_Text[n];
            ta.tusIkon = new Image[n];
            ta.satirArka = new Image[n];
            for (int i = 0; i < n; i++)
            {
                var sat = Resim("Satir" + i, kt2, null, new Color(1f, 1f, 1f, 0.06f));
                sat.raycastTarget = true;
                sat.rectTransform.Konum(new Vector2(40, -134 - i * 50), new Vector2(600, 44));
                var b = sat.gameObject.AddComponent<Button>();
                b.targetGraphic = sat;
                var bc = b.colors; bc.highlightedColor = new Color(1.8f, 1.8f, 1.8f, 1f); bc.colorMultiplier = 2f; b.colors = bc;
                var bn2 = b.navigation; bn2.mode = Navigation.Mode.None; b.navigation = bn2;
                sat.gameObject.AddComponent<DRArayuzSesi>();
                var adY = Yazi("Ad", sat.transform, DRTuslar.Adlar[i], 18, new Vector2(18, -7), new Vector2(390, 30), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 2f);
                adY.enableAutoSizing = true; adY.fontSizeMin = 11; adY.fontSizeMax = 18;
                var kutuTus = Resim("TusKutu", sat.transform, null, new Color(1f, 1f, 1f, 0.08f));
                kutuTus.raycastTarget = false;
                kutuTus.rectTransform.Konum(new Vector2(-8, -5), new Vector2(170, 34), new Vector2(1, 1));
                ta.tusIkon[i] = Resim("Ikon", kutuTus.transform, null, Color.white);
                ta.tusIkon[i].preserveAspect = true;
                ta.tusIkon[i].raycastTarget = false;
                ta.tusIkon[i].rectTransform.Konum(new Vector2(4, -1), new Vector2(32, 32), new Vector2(0, 1));
                ta.tusYazi[i] = Yazi("Tus", kutuTus.transform, "W", 20, new Vector2(18, 0), new Vector2(130, 34), Camgobegi, true, Kose(0.5f, 0.5f), TextAlignmentOptions.Center, 2f);
                ta.tusYazi[i].enableAutoSizing = true; ta.tusYazi[i].fontSizeMin = 11; ta.tusYazi[i].fontSizeMax = 20;
                ta.satirArka[i] = sat;
                UnityEventTools.AddIntPersistentListener(b.onClick, ta.Sec, i);
            }
            ta.bilgi = Yazi("Bilgi", kt2, "", 15, new Vector2(40, -790), new Vector2(600, 36), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 0f);
            ta.bilgi.enableAutoSizing = true; ta.bilgi.fontSizeMin = 10; ta.bilgi.fontSizeMax = 15;
            var vars = CizgiButon("TusVarsayilan", kt2, "VARSAYILAN", new Vector2(40, -832), new Vector2(290, 50), Kirmizi, 18, 18f);
            var tKapat = CizgiButon("TusKapat", kt2, "TAMAM", new Vector2(350, -832), new Vector2(290, 50), Camgobegi, 20, ikon: "checkmark");
            UnityEventTools.AddPersistentListener(vars.onClick, ta.Varsayilan);
            UnityEventTools.AddPersistentListener(tKapat.onClick, ta.Kapat);
            UnityEventTools.AddPersistentListener(tuslarBtn.onClick, ta.Ac);
            tp.SetActive(false);
        }

        // ----------------------------------------------------------------- DURAKLAT (oyun içi ESC)
        var durak = Tam("DuraklatPanel", kok, new Color(Gece.r, Gece.g, Gece.b, 0.72f), true);
        ui.duraklatPanel = durak;
        var dk = new GameObject("Kutu", typeof(RectTransform));
        Yerlestir(dk, durak.transform, Vector2.zero, new Vector2(620, 570), null);
        var dkt = dk.transform;
        var dPlaka = Resim("Plaka", dkt, Dilimli(UI_KOK + "SciFi/Extra/panel_glass_notch_tr.png", 20f), new Color(0.75f, 0.9f, 1f, 0.09f));
        dPlaka.type = Image.Type.Sliced;
        dPlaka.pixelsPerUnitMultiplier = 0.5f;
        Ger(dPlaka.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Etiket("DurEtiket", dkt, "İKİ OYUNCUDA DA DURDU", new Vector2(50, -46), Kehribar);
        Yazi("DurBaslik", dkt, "DURAKLATILDI", 58, new Vector2(48, -76), new Vector2(540, 80), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 10f);
        Yazi("DurAciklama", dkt, "Oyun iki oyuncuda da durdu. İkiniz de DEVAM'a basınca 3 saniye sonra kaldığınız yerden sürer.", 20,
             new Vector2(50, -160), new Vector2(520, 60), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
        var devam = CizgiButon("DevamButon", dkt, "DEVAM", new Vector2(50, -250), new Vector2(520, 74), Kehribar, 32, ikon: "next");
        var dAyar = CizgiButon("DurAyarlarButon", dkt, "AYARLAR", new Vector2(50, -340), new Vector2(520, 62), Camgobegi, 24, ikon: "gear");
        var dMenu = CizgiButon("DurAnaMenuButon", dkt, "ANA MENÜ", new Vector2(50, -418), new Vector2(520, 62), Kirmizi, 24, ikon: "home");
        ui.durakDurumText = Yazi("DurDurum", dkt, "", 20, new Vector2(50, -496), new Vector2(520, 30), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
        ui.devamYazi = devam.GetComponentInChildren<TMP_Text>();
        var dGiris = dk.AddComponent<DRGiris>();
        dGiris.kayma = new Vector2(0f, -40f);
        dGiris.aralik = 0.04f;
        dGiris.atla.Add("Plaka");

        // ----------------------------------------------------------------- PROFİL (sağdan panel)
        var profPanel = Tam("ProfilPanel", kok, new Color(0, 0, 0, 0.001f), true);
        ui.profilPanel = profPanel;
        var pp = SagPanel(profPanel.transform, 820, Kehribar);
        Etiket("ProfEtiket", pp, "OYUNCU  ·  BU BİLGİSAYAR", new Vector2(70, -56), Kehribar);
        Yazi("ProfBaslik", pp, "PROFİL", 64, new Vector2(70, -78), new Vector2(680, 84), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 14f);
        var pm = profPanel.AddComponent<DRProfilPaneli>();
        {
            var av = Avatar(pp, "ProfilFoto", new Vector2(-70, -54), 112, Kehribar, Kose(1, 1), false);
            var avImg = av.GetComponent<Image>();
            avImg.raycastTarget = true;
            var fb = av.gameObject.AddComponent<Button>();
            fb.targetGraphic = avImg;
            var fc = fb.colors; fc.highlightedColor = new Color(1.5f, 1.5f, 1.5f, 1f); fc.colorMultiplier = 2f; fb.colors = fc;
            var fnav = fb.navigation; fnav.mode = Navigation.Mode.None; fb.navigation = fnav;
            av.gameObject.AddComponent<DRArayuzSesi>();
            UnityEventTools.AddPersistentListener(fb.onClick, pm.FotoSec);
            pm.fotoMesaj = Yazi("FotoMesaj", pp, "FOTOĞRAF EKLE", 15, new Vector2(-196, -70), new Vector2(300, 28), Kehribar, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 4f);
            pm.fotoMesaj.enableAutoSizing = true; pm.fotoMesaj.fontSizeMin = 10; pm.fotoMesaj.fontSizeMax = 15;
            Yazi("FotoIpucu", pp, "fotoğrafa tıkla  ·  PNG / JPG", 12, new Vector2(-196, -98), new Vector2(300, 20), Soluk, false, Kose(1, 1), TextAlignmentOptions.MidlineRight, 1f);
            pm.fotoKaldirButon = CizgiButon("FotoKaldir", pp, "KALDIR", new Vector2(488, -124), new Vector2(136, 36), Kirmizi, 14, 16f);
            UnityEventTools.AddPersistentListener(pm.fotoKaldirButon.onClick, pm.FotoKaldir);
        }
        Etiket("AdEtiket", pp, "OYUNCU ADI", new Vector2(70, -172), Soluk);
        pm.adInput = Girdi("AdInput", pp, "ADINI YAZ", new Vector2(70, -200), new Vector2(330, 56), Kehribar, false);
        Etiket("LevelEtiket", pp, "LEVEL  ·  RÜTBE", new Vector2(420, -172), Soluk).rectTransform.sizeDelta = new Vector2(330, 28);
        {
            var lk = Kart(pp, "LevelKart", new Vector2(420, -200), new Vector2(330, 56));
            pm.levelText = Yazi("Lv", lk.transform, "0", 40, new Vector2(14, -4), new Vector2(66, 48), Camgobegi, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 0f);
            pm.levelText.enableAutoSizing = true; pm.levelText.fontSizeMin = 20; pm.levelText.fontSizeMax = 40;
            pm.rutbeText = Yazi("Rutbe", lk.transform, "ÇAYLAK", 18, new Vector2(84, -6), new Vector2(232, 24), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
            pm.rutbeText.enableAutoSizing = true; pm.rutbeText.fontSizeMin = 11; pm.rutbeText.fontSizeMax = 18;
            pm.xpDolgu = XpCubugu(lk.transform, "XpCubuk", new Vector2(84, -38), new Vector2(136, 6));
            pm.xpText = Yazi("Xp", lk.transform, "0 / 100 XP", 13, new Vector2(-12, -28), new Vector2(92, 22), Soluk, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 0f);
            pm.xpText.enableAutoSizing = true; pm.xpText.fontSizeMin = 8; pm.xpText.fontSizeMax = 13;
        }
        pm.sonrakiText = Yazi("Sonraki", pp, "", 12, new Vector2(70, -258), new Vector2(680, 16), Soluk, false, Kose(0, 1), TextAlignmentOptions.MidlineRight, 1f);
        pm.sonrakiText.enableAutoSizing = true; pm.sonrakiText.fontSizeMin = 8; pm.sonrakiText.fontSizeMax = 12;
        pm.adInput.characterLimit = 14;

        BolumBasligi(pp, "İSTATİSTİKLER", -276, Kehribar);
        string[] etiketler = { "OYUN", "TUR", "KAÇIŞ", "ÖLÜM", "EN YÜKSEK SEVİYE", "EN HIZLI ÇIKIŞ", "KOŞUCU / REHBER", "OYUN SÜRESİ", "EN ÇOK ÖLDÜREN" };
        pm.degerler = new TMP_Text[etiketler.Length];
        for (int i = 0; i < etiketler.Length; i++)
        {
            int sx = i % 3, sy = i / 3;
            var k = Kart(pp, "Ist" + i, new Vector2(70 + sx * 230, -306 - sy * 74), new Vector2(220, 66));
            Yazi("E", k.transform, etiketler[i], 13, new Vector2(16, -8), new Vector2(200, 20), Soluk, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
            pm.degerler[i] = Yazi("D", k.transform, "0", 22, new Vector2(16, -30), new Vector2(196, 30), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 2f);
            pm.degerler[i].enableAutoSizing = true;
            pm.degerler[i].fontSizeMin = 12;
            pm.degerler[i].fontSizeMax = 22;
        }

        BolumBasligi(pp, "BAŞARIMLAR", -540, Kehribar);
        pm.rozetSayac = Yazi("RozetSayac", pp, "0 / 12", 18, new Vector2(-70, -528), new Vector2(160, 26), Kehribar, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 4f);
        var rozetler = DRProfil.Basarimlar;
        pm.rozetIkon = new Image[rozetler.Length];
        pm.rozetArka = new Image[rozetler.Length];
        pm.rozetAd = new TMP_Text[rozetler.Length];
        pm.rozetAciklama = new TMP_Text[rozetler.Length];
        pm.basarimIkonlari = new Sprite[rozetler.Length];
        pm.kilitIkon = Ikon("locked");
        for (int i = 0; i < rozetler.Length; i++)
        {
            pm.basarimIkonlari[i] = Ikon(rozetler[i].ikon);
            int sx = i % 4, sy = i / 4;
            var k = Kart(pp, "Rozet" + i, new Vector2(70 + sx * 172, -570 - sy * 128), new Vector2(164, 120));
            pm.rozetArka[i] = k;
            var ik = Resim("Ikon", k.transform, pm.kilitIkon, Metin);
            ik.preserveAspect = true;
            ik.rectTransform.Konum(new Vector2(0, -12), new Vector2(40, 40), new Vector2(0.5f, 1f));
            pm.rozetIkon[i] = ik;
            pm.rozetAd[i] = Yazi("Ad", k.transform, rozetler[i].ad, 13, new Vector2(0, -56), new Vector2(150, 20), Metin, true, Kose(0.5f, 1f), TextAlignmentOptions.Center, 2f);
            pm.rozetAd[i].enableAutoSizing = true; pm.rozetAd[i].fontSizeMin = 9; pm.rozetAd[i].fontSizeMax = 13;
            pm.rozetAciklama[i] = Yazi("Aciklama", k.transform, rozetler[i].aciklama, 11, new Vector2(0, -78), new Vector2(150, 36), Soluk, false, Kose(0.5f, 1f), TextAlignmentOptions.Top, 0f);
            pm.rozetAciklama[i].enableAutoSizing = true; pm.rozetAciklama[i].fontSizeMin = 8; pm.rozetAciklama[i].fontSizeMax = 11;
        }
        pm.sifirlaButon = CizgiButon("ProfSifirla", pp, "SIFIRLA", new Vector2(550, -985), new Vector2(200, 56), Kirmizi, 18, 20f, ikon: "trashcan");
        var profGeri = CizgiButon("ProfGeriButon", pp, "GERİ", new Vector2(70, -985), new Vector2(300, 56), Gri, 24, ikon: "arrowLeft");
        PanelGirisi(pp);

        // ----------------------------------------------------------------- KARAKTER SEÇİMİ (lobiden)
        var karPanel = Tam("KarakterPanel", kok, new Color(Gece.r, Gece.g, Gece.b, 0.94f), true);
        ui.karakterPanel = karPanel;
        var kt = karPanel.transform;
        var ks = karPanel.AddComponent<DRKarakterSecim>();
        // Arka ışık halkası
        var hale = Resim("Hale", kt, kaynak.knob, new Color(Camgobegi.r, Camgobegi.g, Camgobegi.b, 0.06f));
        hale.rectTransform.Konum(new Vector2(0, 90), new Vector2(760, 760), new Vector2(0.5f, 0.5f));
        hale.gameObject.AddComponent<DRDondur>().hiz = 0f;
        Etiket("KarEtiket", kt, "LOBİ  ·  KARAKTERİNİ SEÇ", new Vector2(120, -70), Camgobegi);
        Yazi("KarBaslik", kt, "KARAKTERLER", 64, new Vector2(118, -94), new Vector2(900, 84), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 14f);
        var gor = new GameObject("Goruntu", typeof(RectTransform), typeof(RawImage));
        Yerlestir(gor, kt, new Vector2(0, 90), new Vector2(640, 640), new Vector2(0.5f, 0.5f));
        ks.goruntu = gor.GetComponent<RawImage>();
        ks.goruntu.raycastTarget = true; // sürükleyerek döndür
        ks.adText = Yazi("Ad", kt, "ROGUE", 80, new Vector2(0, 160), new Vector2(1000, 96), Metin, true, Kose(0.5f, 0f), TextAlignmentOptions.Center, 24f);
        ks.aciklamaText = Yazi("Aciklama", kt, "", 22, new Vector2(0, 124), new Vector2(1000, 34), Soluk, false, Kose(0.5f, 0f), TextAlignmentOptions.Center, 1f);
        ks.sayacText = Yazi("Sayac", kt, "1 / 6", 20, new Vector2(-120, -70), new Vector2(300, 28), Camgobegi, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 8f);
        ks.arkadasText = Yazi("Arkadas", kt, "", 22, new Vector2(-120, -100), new Vector2(600, 30), Metin, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 4f);
        var nok = new GameObject("Noktalar", typeof(RectTransform));
        Yerlestir(nok, kt, new Vector2(0, 104), new Vector2(400, 14), new Vector2(0.5f, 0f));
        ks.noktalar = (RectTransform)nok.transform;
        ks.noktaOrnek = Resim("Nokta", nok.transform, kaynak.knob, Camgobegi);
        ks.noktaOrnek.rectTransform.anchorMin = ks.noktaOrnek.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        ks.noktaOrnek.rectTransform.sizeDelta = new Vector2(12, 12);
        var solOk = OkButonu("SolOk", kt, new Vector2(-420, 90), "arrowLeft");
        var sagOk = OkButonu("SagOk", kt, new Vector2(420, 90), "arrowRight");
        var secBtn = CizgiButon("SecButon", kt, "BUNU SEÇ", Vector2.zero, new Vector2(380, 72), Kehribar, 30, ikon: "checkmark");
        var srt = (RectTransform)secBtn.transform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0f); srt.pivot = new Vector2(0.5f, 0f); srt.anchoredPosition = new Vector2(100, 10) + new Vector2(0, 0);
        srt.anchoredPosition = new Vector2(100, 24);
        ks.secButonYazi = secBtn.GetComponentInChildren<TMP_Text>();
        ks.secButon = secBtn;
        ks.kilitIkon = Resim("Kilit", kt, Ikon("locked"), new Color(Kehribar.r, Kehribar.g, Kehribar.b, 0.9f));
        ks.kilitIkon.preserveAspect = true;
        ks.kilitIkon.raycastTarget = false;
        ks.kilitIkon.rectTransform.Konum(new Vector2(0, 90), new Vector2(110, 110), new Vector2(0.5f, 0.5f));
        ks.kilitIkon.gameObject.SetActive(false);
        var karGeri = CizgiButon("KarGeriButon", kt, "GERİ", Vector2.zero, new Vector2(200, 72), Gri, 24, ikon: "arrowLeft");
        var grt = (RectTransform)karGeri.transform;
        grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0f); grt.pivot = new Vector2(0.5f, 0f); grt.anchoredPosition = new Vector2(-200, 24);
        // aşağıda bırakılacak boşluk: sayfa altı
        foreach (var r in new[] { srt, grt }) r.anchoredPosition += new Vector2(0, 0);
        Yazi("KarNot", kt, "Tüm karakterler aynı hızda koşar  ·  fareyle sürükleyip döndürebilirsin  ·  ESC: geri", 17,
             new Vector2(120, -182), new Vector2(900, 26), Soluk, false, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 3f);
        {
            var gk = new GameObject("Gorunum", typeof(RectTransform));
            Yerlestir(gk, kt, new Vector2(-110, 30), new Vector2(320, 360), new Vector2(1, 0.5f));
            var gt = gk.transform;
            var km = gk.AddComponent<DRKozmetikSecim>();
            Etiket("GorunumEtiket", gt, "GÖRÜNÜM", new Vector2(0, 0), Kehribar).rectTransform.sizeDelta = new Vector2(320, 28);
            Yazi("FenerBaslik", gt, "FENER IŞIĞI  ·  koşucuyken", 15, new Vector2(0, -42), new Vector2(320, 22), Soluk, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 3f);
            Yazi("IsaretBaslik", gt, "İŞARET & YOL  ·  rehberken", 15, new Vector2(0, -182), new Vector2(320, 22), Soluk, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 3f);
            km.fenerAd = Yazi("FenerAd", gt, "", 18, new Vector2(0, -128), new Vector2(320, 26), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
            km.isaretAd = Yazi("IsaretAd", gt, "", 18, new Vector2(0, -268), new Vector2(320, 26), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
            Yazi("GorunumNot", gt, "Level atladıkça yeni renkler açılır.", 14, new Vector2(0, -310), new Vector2(320, 22), Soluk, false, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 1f);
            for (int tur = 0; tur < 2; tur++)
            {
                bool fenerMi = tur == 0;
                var dizi = fenerMi ? DRKozmetik.Fener : DRKozmetik.Isaret;
                var halkalar = new Image[dizi.Length];
                var renkler = new Image[dizi.Length];
                var kilitler = new Image[dizi.Length];
                for (int i = 0; i < dizi.Length; i++)
                {
                    var hk = Resim((fenerMi ? "Fener" : "Isaret") + i, gt, kaynak.knob, Color.white);
                    hk.raycastTarget = false;
                    hk.rectTransform.Konum(new Vector2(i * 53, fenerMi ? -70 : -210), new Vector2(46, 46));
                    var r = Resim("Renk", hk.transform, kaynak.knob, dizi[i].renk);
                    r.raycastTarget = true;
                    Ger(r.rectTransform, Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5));
                    var b = r.gameObject.AddComponent<Button>();
                    b.targetGraphic = r;
                    var bn2 = b.navigation; bn2.mode = Navigation.Mode.None; b.navigation = bn2;
                    r.gameObject.AddComponent<DRArayuzSesi>();
                    var kl = Resim("Kilit", r.transform, Ikon("locked"), new Color(1f, 1f, 1f, 0.9f));
                    kl.preserveAspect = true;
                    kl.raycastTarget = false;
                    Ger(kl.rectTransform, new Vector2(0.25f, 0.25f), new Vector2(0.75f, 0.75f), Vector2.zero, Vector2.zero);
                    halkalar[i] = hk; renkler[i] = r; kilitler[i] = kl;
                    if (fenerMi) UnityEventTools.AddIntPersistentListener(b.onClick, km.FenerSec, i);
                    else UnityEventTools.AddIntPersistentListener(b.onClick, km.IsaretSec, i);
                }
                if (fenerMi) { km.fenerHalka = halkalar; km.fenerRenk = renkler; km.fenerKilit = kilitler; }
                else { km.isaretHalka = halkalar; km.isaretRenk = renkler; km.isaretKilit = kilitler; }
            }
        }
        UnityEventTools.AddPersistentListener(solOk.onClick, ks.Sol);
        UnityEventTools.AddPersistentListener(sagOk.onClick, ks.Sag);
        UnityEventTools.AddPersistentListener(secBtn.onClick, ks.Sec);
        UnityEventTools.AddPersistentListener(karGeri.onClick, ks.Kapat);

        // ----------------------------------------------------------------- LOBİ (sağdan panel)
        var lobi = Tam("LobiPanel", kok, new Color(0, 0, 0, 0.001f), true);
        ui.lobiPanel = lobi;
        var lp = SagPanel(lobi.transform, 820, Camgobegi);
        Etiket("OdaEtiket", lp, "ODA", new Vector2(70, -70), Camgobegi);
        Yazi("LobiBaslik", lp, "LOBİ", 80, new Vector2(70, -96), new Vector2(680, 100), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 16f);
        Avatar(lp, "BenimAvatar", new Vector2(-70, -104), 84, Kehribar, Kose(1, 1), false);
        ui.lobiArkadasAvatar = Avatar(lp, "ArkadasAvatar", new Vector2(-166, -104), 84, Camgobegi, Kose(1, 1), true).gameObject;
        ui.lobiOyuncuText = Yazi("Oyuncular", lp, "OYUNCULAR  1/2", 24, new Vector2(70, -210), new Vector2(680, 40), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
        Resim("Cizgi1", lp, null, Cizgi).rectTransform.Konum(new Vector2(70, -268), new Vector2(680, 1));
        Plaka("BaglantiPlaka", lp, new Vector2(50, -278), new Vector2(720, 196));
        ui.lobiBaglantiText = Yazi("Baglanti", lp, "", 34, new Vector2(70, -290), new Vector2(680, 180), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 2f);
        Etiket("ModEtiket", lp, "OYUN MODU", new Vector2(70, -492), Camgobegi);
        ui.isBirligiButon = CizgiButon("IsBirligiButon", lp, "İŞ BİRLİĞİ", new Vector2(70, -525), new Vector2(240, 62), Camgobegi, 21, 18f, ikon: "multiplayer");
        ui.hainButon = CizgiButon("HainButon", lp, "HAİN", new Vector2(320, -525), new Vector2(200, 62), Kirmizi, 21, 18f, ikon: "locked");
        ui.sunumButon = CizgiButon("SunumButon", lp, "SUNUM", new Vector2(530, -525), new Vector2(220, 62), Kehribar, 21, 18f, ikon: "movie");
        ui.lobiAciklamaText = Yazi("Aciklama", lp, "", 20, new Vector2(70, -600), new Vector2(680, 96), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft);
        ui.lobiAciklamaText.enableAutoSizing = true;
        ui.lobiAciklamaText.fontSizeMin = 14;
        ui.lobiAciklamaText.fontSizeMax = 20;
        ui.karakterButon = CizgiButon("KarakterButon", lp, "KARAKTER", new Vector2(70, -700), new Vector2(680, 50), Camgobegi, 20, ikon: "arrowRight");
        ui.karakterText = ui.karakterButon.GetComponentInChildren<TMP_Text>();
        ui.ilkKosucuButon = CizgiButon("IlkKosucuButon", lp, "İLK KOŞUCU:  ARKADAŞIN", new Vector2(70, -760), new Vector2(680, 50), Kehribar, 22, ikon: "singleplayer");
        ui.lobiIlkKosucuText = ui.ilkKosucuButon.GetComponentInChildren<TMP_Text>();
        ui.baslatButon = CizgiButon("BaslatButon", lp, "BAŞLAT", new Vector2(70, -830), new Vector2(680, 86), Kehribar, 42, ikon: "next");
        ui.baslatButon.GetComponent<DRButonEfekt>().seritInce = 8f;
        ui.hazirButon = CizgiButon("HazirButon", lp, "HAZIRIM", new Vector2(70, -830), new Vector2(680, 86), Camgobegi, 40, ikon: "checkmark");
        ui.hazirButon.GetComponent<DRButonEfekt>().seritInce = 8f;
        ui.hazirButonYazi = ui.hazirButon.GetComponentInChildren<TMP_Text>();
        {
            var sk = new GameObject("HizliSohbet", typeof(RectTransform));
            Yerlestir(sk, lobi.transform, new Vector2(60, 60), new Vector2(640, 262), new Vector2(0, 0));
            var st = sk.transform;
            var sArka = Resim("Arka", st, Dilimli(UI_KOK + "SciFi/Extra/panel_glass_notch_tr.png", 20f), new Color(0.02f, 0.03f, 0.05f, 0.82f));
            sArka.type = Image.Type.Sliced; sArka.pixelsPerUnitMultiplier = 0.5f;
            Ger(sArka.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Etiket("SohbetEtiket", st, "HIZLI SOHBET", new Vector2(18, -12), Camgobegi).rectTransform.sizeDelta = new Vector2(600, 24);
            var sh = sk.AddComponent<DRSohbet>();
            sh.mesajlar = Yazi("Mesajlar", st, "", 18, new Vector2(18, -42), new Vector2(604, 104), Metin, false, Kose(0, 1), TextAlignmentOptions.BottomLeft, 1f);
            sh.mesajlar.enableAutoSizing = true; sh.mesajlar.fontSizeMin = 12; sh.mesajlar.fontSizeMax = 18;
            for (int i = 0; i < DROyun.SohbetMesajlari.Length; i++)
            {
                int c = i % 3, r = i / 3;
                var mb = CizgiButon("Sohbet" + i, st, DROyun.SohbetMesajlari[i], new Vector2(18 + c * 204, -156 - r * 52), new Vector2(196, 44), i == 1 ? Kehribar : Camgobegi, 15, 12f);
                UnityEventTools.AddIntPersistentListener(mb.onClick, sh.Gonder, i);
            }
        }
        var ayril = CizgiButon("AyrilButon", lp, "AYRIL", new Vector2(70, -932), new Vector2(680, 52), Gri, 22, ikon: "exitLeft");
        ui.lobiBekleText = Yazi("Bekle", lp, "", 20, new Vector2(70, -996), new Vector2(680, 32), Soluk, false, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 1f);
        ui.lobiMesajText = Yazi("Mesaj", lp, "", 20, new Vector2(70, -1030), new Vector2(680, 32), Kehribar, false, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 1f);
        PanelGirisi(lp);

        // ----------------------------------------------------------------- TUR SONU (alttan şerit)
        var sonuc = Tam("SonucPanel", kok, Color.clear, false);
        ui.sonucPanel = sonuc;
        var bant = Resim("Bant", sonuc.transform, null, new Color(0.02f, 0.02f, 0.03f, 0.93f));
        bant.raycastTarget = true;
        Ger(bant.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 300));
        var bantCizgi = Resim("UstCizgi", bant.transform, null, Kehribar);
        Ger(bantCizgi.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -2), Vector2.zero);
        var tekrarEt = Yazi("TekrarEtiket", sonuc.transform, "<color=#FFB020>●</color>  TEKRAR  ·  SON ANLAR  ·  2x", 22,
                            new Vector2(60, -40), new Vector2(700, 34), Camgobegi, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 8f);
        tekrarEt.gameObject.AddComponent<DRNabiz>();
        ui.sonucTekrarText = tekrarEt;
        ui.sonucBaslik = Yazi("Baslik", bant.transform, "TUR BİTTİ", 64, new Vector2(120, -40), new Vector2(1000, 84), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 14f);
        ui.sonucMesaj = Yazi("Mesaj", bant.transform, "", 28, new Vector2(122, -134), new Vector2(1150, 150), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
        var butonlar = new GameObject("Butonlar", typeof(RectTransform));
        Yerlestir(butonlar, bant.transform, new Vector2(-120, 0), new Vector2(380, 150), new Vector2(1, 0.5f));
        ui.sonucButonlar = butonlar;
        ui.lobiyeDonButon = CizgiButon("LobiyeDonButon", butonlar.transform, "LOBİYE DÖN", new Vector2(0, 0), new Vector2(380, 64), Camgobegi, 26, ikon: "return");
        var anaMenuBtn = CizgiButon("AnaMenuButon", butonlar.transform, "ANA MENÜ", new Vector2(0, -84), new Vector2(380, 64), Gri, 26, ikon: "home");
        {
            var gifTut = new GameObject("GifKayit", typeof(RectTransform));
            Yerlestir(gifTut, bant.transform, new Vector2(-540, 0), new Vector2(260, 110), new Vector2(1, 0.5f));
            var gif = CizgiButon("GifButon", gifTut.transform, "GIF KAYDET", new Vector2(0, 0), new Vector2(260, 64), Kehribar, 22, ikon: "video");
            var kb = gif.gameObject.AddComponent<DRKayitButonu>();
            kb.durum = Yazi("Durum", gifTut.transform, "", 15, new Vector2(0, -72), new Vector2(260, 30), Soluk, false, Kose(0, 1), TextAlignmentOptions.Center, 1f);
            kb.durum.enableAutoSizing = true; kb.durum.fontSizeMin = 9; kb.durum.fontSizeMax = 15;
        }
        // Tur özeti kartı (bandın üstünde, sağda)
        {
            var oz = Kart(sonuc.transform, "OzetKart", Vector2.zero, new Vector2(430, 420));
            var ort = oz.rectTransform;
            ort.anchorMin = ort.anchorMax = ort.pivot = new Vector2(1, 0);
            ort.anchoredPosition = new Vector2(-60, 320);
            var ozArka = Resim("Arka", oz.transform, null, new Color(0.02f, 0.03f, 0.05f, 0.85f));
            Ger(ozArka.rectTransform, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
            ozArka.transform.SetAsFirstSibling();
            Etiket("OzetEtiket", oz.transform, "TUR ÖZETİ", new Vector2(24, -18), Kehribar).rectTransform.sizeDelta = new Vector2(380, 26);
            Yazi("Etiketler", oz.transform, "SONUÇ\nSÜRE\nTUZAK YANINDAN GEÇİŞ\nTOPLANAN PİL\nİŞARET  /  YOL\nSİNYAL\nSAKLANMA\nDÉJÀ VU", 17,
                 new Vector2(24, -52), new Vector2(260, 236), Soluk, true, Kose(0, 1), TextAlignmentOptions.TopLeft, 3f).lineSpacing = 6;
            ui.ozetDegerler = Yazi("Degerler", oz.transform, "", 17, new Vector2(-24, -52), new Vector2(160, 236), Metin, true, Kose(1, 1), TextAlignmentOptions.TopRight, 2f);
            ui.ozetDegerler.lineSpacing = 6;
            var ayir = Resim("XpAyirac", oz.transform, null, new Color(1f, 1f, 1f, 0.1f));
            ayir.rectTransform.Konum(new Vector2(24, -298), new Vector2(382, 1));
            ui.ozetXpText = Yazi("Xp", oz.transform, "+0 XP", 30, new Vector2(24, -306), new Vector2(150, 40), Kehribar, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 2f);
            ui.ozetXpText.enableAutoSizing = true; ui.ozetXpText.fontSizeMin = 16; ui.ozetXpText.fontSizeMax = 30;
            ui.ozetLevelText = Yazi("Level", oz.transform, "", 15, new Vector2(-24, -306), new Vector2(226, 40), Metin, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 1f);
            ui.ozetLevelText.enableAutoSizing = true; ui.ozetLevelText.fontSizeMin = 9; ui.ozetLevelText.fontSizeMax = 15;
            ui.ozetXpDolgu = XpCubugu(oz.transform, "XpCubuk", new Vector2(24, -352), new Vector2(382, 8));
            ui.ozetXpSatirlar = Yazi("XpSatirlar", oz.transform, "", 13, new Vector2(24, -368), new Vector2(382, 40), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 0f);
            ui.ozetXpSatirlar.enableAutoSizing = true; ui.ozetXpSatirlar.fontSizeMin = 8; ui.ozetXpSatirlar.fontSizeMax = 13;
            ui.ozetKart = oz.gameObject;
        }
        var sonucGiris = bant.gameObject.AddComponent<DRGiris>();
        sonucGiris.kayma = new Vector2(0f, -50f);
        sonucGiris.aralik = 0.08f;

        // ----------------------------------------------------------------- BAŞARIM BİLDİRİMİ
        {
            var bb = new GameObject("BasarimBildirim", typeof(RectTransform), typeof(CanvasGroup));
            Yerlestir(bb, kok, new Vector2(-60, -170), new Vector2(470, 96), new Vector2(1, 1));
            var arka = Resim("Arka", bb.transform, Dilimli(UI_KOK + "SciFi/Extra/panel_glass_notch_tr.png", 20f), new Color(0.03f, 0.03f, 0.04f, 0.92f));
            arka.type = Image.Type.Sliced; arka.pixelsPerUnitMultiplier = 0.5f;
            Ger(arka.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cz = Resim("Serit", bb.transform, null, Kehribar);
            Ger(cz.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 10), new Vector2(5, -10));
            var bn = bb.AddComponent<DRBasarimBildirim>();
            bn.ikon = Resim("Ikon", bb.transform, Ikon("trophy"), Kehribar);
            bn.ikon.preserveAspect = true;
            bn.ikon.rectTransform.Konum(new Vector2(24, -24), new Vector2(48, 48));
            bn.ustText = Yazi("Ust", bb.transform, "BAŞARIM AÇILDI", 15, new Vector2(90, -14), new Vector2(360, 20), Kehribar, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);
            bn.serit = cz;
            bn.levelIkon = Ikon("medal2");
            bn.adText = Yazi("Ad", bb.transform, "", 24, new Vector2(90, -34), new Vector2(360, 30), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
            bn.aciklamaText = Yazi("Aciklama", bb.transform, "", 15, new Vector2(90, -64), new Vector2(360, 22), Soluk, false, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 1f);
            bn.basarimIkonlari = new Sprite[DRProfil.Basarimlar.Length];
            for (int i = 0; i < bn.basarimIkonlari.Length; i++) bn.basarimIkonlari[i] = Ikon(DRProfil.Basarimlar[i].ikon);
            bb.GetComponent<CanvasGroup>().alpha = 0f;
        }

        // ----------------------------------------------------------------- BAĞLANIYOR (en üstte)
        var bag = Tam("BaglaniyorPanel", kok, new Color(Gece.r, Gece.g, Gece.b, 0.9f), true);
        ui.baglaniyorPanel = bag;
        ui.baglaniyorText = Yazi("Yazi", bag.transform, "BAĞLANILIYOR", 44, Vector2.zero, new Vector2(1400, 80), Camgobegi, true, null, TextAlignmentOptions.Center, 20f);
        ui.baglaniyorText.gameObject.AddComponent<DRNabiz>();

        // ================= Buton bağlantıları =================
        UnityEventTools.AddPersistentListener(odaKur.onClick, ui.OnlineOdaKur);
        UnityEventTools.AddPersistentListener(kodKatil.onClick, ui.KodlaKatil);
        UnityEventTools.AddPersistentListener(host.onClick, ui.LanHost);
        UnityEventTools.AddPersistentListener(lanKatil.onClick, ui.LanKatil);
        UnityEventTools.AddPersistentListener(nasil.onClick, ui.NasilAc);
        UnityEventTools.AddPersistentListener(nasilGeri.onClick, ui.NasilKapat);
        UnityEventTools.AddPersistentListener(ayarBtn.onClick, ui.AyarlarAc);
        UnityEventTools.AddPersistentListener(ayarGeri.onClick, ui.AyarlarKapat);
        UnityEventTools.AddPersistentListener(devam.onClick, ui.DevamEt);
        UnityEventTools.AddPersistentListener(dAyar.onClick, ui.AyarlarAc);
        UnityEventTools.AddPersistentListener(dMenu.onClick, ui.Ayril);
        UnityEventTools.AddPersistentListener(cikis.onClick, ui.OyundanCik);
        UnityEventTools.AddPersistentListener(ui.isBirligiButon.onClick, ui.ModIsBirligi);
        UnityEventTools.AddPersistentListener(ui.hainButon.onClick, ui.ModHain);
        UnityEventTools.AddPersistentListener(ui.sunumButon.onClick, ui.ModSunum);
        UnityEventTools.AddPersistentListener(ui.ilkKosucuButon.onClick, ui.IlkKosucuDegistir);
        UnityEventTools.AddPersistentListener(ui.karakterButon.onClick, ui.KarakterAc);
        UnityEventTools.AddPersistentListener(profGeri.onClick, ui.ProfilKapat);
        UnityEventTools.AddPersistentListener(ui.baslatButon.onClick, ui.Baslat);
        UnityEventTools.AddPersistentListener(ui.hazirButon.onClick, ui.HazirDegistir);
        UnityEventTools.AddPersistentListener(ekipBtn.onClick, ui.EkipAc);
        UnityEventTools.AddPersistentListener(ekipGeri.onClick, ui.EkipKapat);
        UnityEventTools.AddPersistentListener(ayril.onClick, ui.Ayril);
        UnityEventTools.AddPersistentListener(ui.lobiyeDonButon.onClick, ui.LobiyeDon);
        UnityEventTools.AddPersistentListener(anaMenuBtn.onClick, ui.Ayril);

        KatmaniAyarla(canvasGo, LayerMask.NameToLayer("UI"));
        nasilPanel.SetActive(false);
        ekipPanel.SetActive(false);
        ayarPanel.SetActive(false);
        durak.SetActive(false);
        profPanel.SetActive(false);
        karPanel.SetActive(false);
        karPanel.transform.SetSiblingIndex(bag.transform.GetSiblingIndex()); // lobinin ÜSTÜNDE görünsün
        lobi.SetActive(false);
        hud.SetActive(false);
        sonuc.SetActive(false);
        bag.SetActive(false);
    }

    // Sağ altta: ŞİMDİ ──●──── +3 SN
    static void ZamanCizgisi(Transform ebeveyn)
    {
        const float G = 640f;
        var kap = new GameObject("ZamanCizgisi", typeof(RectTransform));
        Yerlestir(kap, ebeveyn, new Vector2(-120, 70), new Vector2(G, 70), new Vector2(1, 0));
        var t = kap.transform;

        Resim("Cizgi", t, null, new Color(1, 1, 1, 0.25f)).rectTransform.Konum(new Vector2(0, 35), new Vector2(G, 2), new Vector2(0, 0));
        Resim("SolCentik", t, null, Kehribar).rectTransform.Konum(new Vector2(0, 25), new Vector2(3, 22), new Vector2(0, 0));
        Resim("SagCentik", t, null, Camgobegi).rectTransform.Konum(new Vector2(G - 3, 25), new Vector2(3, 22), new Vector2(0, 0));
        Yazi("Simdi", t, "ŞİMDİ", 18, new Vector2(0, 0), new Vector2(220, 22), Kehribar, true, Kose(0, 0), TextAlignmentOptions.BottomLeft, 8f);
        Yazi("Sonra", t, "+3 SN", 18, new Vector2(G - 220, 0), new Vector2(220, 22), Camgobegi, true, Kose(0, 0), TextAlignmentOptions.BottomRight, 8f);

        var nokta = Resim("Nokta", t, kaynak.knob, Kehribar);
        var nrt = nokta.rectTransform;
        nrt.anchorMin = nrt.anchorMax = Vector2.zero;
        nrt.pivot = new Vector2(0.5f, 0.5f);
        nrt.sizeDelta = new Vector2(18, 18);
        nrt.anchoredPosition = new Vector2(0, 36);

        var hedef = Ikon("target");
        if (hedef != null)
        {
            var h = Resim("Hedef", t, hedef, Camgobegi);
            h.rectTransform.anchorMin = h.rectTransform.anchorMax = Vector2.zero;
            h.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            h.rectTransform.sizeDelta = new Vector2(30, 30);
            h.rectTransform.anchoredPosition = new Vector2(G + 26, 36);
            h.gameObject.AddComponent<DRDondur>();
        }

        var zc = kap.AddComponent<DRZamanCizgisi>();
        zc.nokta = nrt;
        zc.noktaResim = nokta;
        zc.genislik = G;
        zc.basRenk = Kehribar;
        zc.sonRenk = Camgobegi;
    }

    const string NasilMetni =
        "<color=#FFB020><b>KOŞUCU</b></color>  karanlık labirentte sadece fenerinin aydınlattığını görür; tuzakları ancak dibine gelince görür ama <b>sesini duyar</b>. " +
        "Pilleri topla, gerekirse <b>E</b> ile bir kez <color=#39E0FF>DÉJÀ VU</color> yap.\n" +
        "<color=#39E0FF><b>REHBER</b></color>  bütün haritayı yukarıdan ama <b>3 SANİYE İLERİDEN</b> görür. Tıkla: <b>işaret</b>, sürükle: <b>yol</b>, " +
        "<b>1/2/3</b>: <color=#FF4D47>DUR</color>/<color=#59FF80>KOŞ</color>/<color=#FFB020>BEKLE</color>. Her yardım <color=#39E0FF>ENERJİ</color> harcar, enerji kendiliğinden dolar.\n\n" +
        "<color=#B380FF><b>ZAMAN</b></color>   <b>F</b>: koşucu <color=#FFC24D>ZAMAN ÇAPASI</color> bırakır, ölürse orada dirilir ama zaman 10 sn ileri atlar. " +
        "<b>Sağ tık</b>: Rehber gördüğü andan itibaren bir tuzağı <color=#8CD9FF>DONDURUR</color>. " +
        "<color=#73D9FF>Yankı kapısı</color> sadece koşucunun birkaç saniye önceki <b>yankısı</b> plakaya basınca açılır. " +
        "Arada bir Rehber'in gördüğü gelecek <color=#B380FF>KIRILIR</color> ve bazı tuzaklar yalan söyler.\n" +
        "<color=#B380FF><b>HARİTA</b></color>   Anahtar, sahte çıkış, zamanlı kapılar, kovalayan <color=#FF4D47>gölge</color> (mor köşelere saklan), " +
        "inip kalkan <color=#B380FF>mor duvarlar</color>, Rehber'in göremediği <color=#A066FF>kör nokta</color>, fenerin söndüğü " +
        "<color=#A066FF>karanlık bölge</color>. <b>R</b> ile <color=#9BEAFF>ışık kristali</color> bırakabilirsin.\n\n" +
        "<color=#7C8696>İŞ BİRLİĞİ</color>   3 can, her çıkışta seviye atlanır, roller değişir; önsezi kısalır: 3 → 2 → 1 SN.\n" +
        "<color=#7C8696>HAİN</color>   Rehber bazı turlarda gizlice haindir ve bir kez <b>T</b> ile sahte işaret koyabilir. " +
        "Koşucu şüphelenirse <b>H</b>'ye iki kez basıp SUÇLAR: haklıysa +2, haksızsa −1.\n\n" +
        "<color=#7C8696>ONLINE</color>  ODA KUR → kodu arkadaşına ver, o KATIL der.   <color=#7C8696>LAN</color>  HOST → IP'yi arkadaşına ver.   <b>ESC</b>: ikiniz için de duraklat.";

    // ==================================================================== yardımcılar
    static TMP_DefaultControls.Resources Kaynaklar()
    {
        var r = new TMP_DefaultControls.Resources();
        r.standard   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        r.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        r.inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
        r.knob       = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        r.checkmark  = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        r.dropdown   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
        r.mask       = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd");
        return r;
    }

    static Vector2? Kose(float x, float y) => new Vector2(x, y);

    static RectTransform Yerlestir(GameObject go, Transform ebeveyn, Vector2 konum, Vector2 boyut, Vector2? kose = null)
    {
        go.transform.SetParent(ebeveyn, false);
        var rt = (RectTransform)go.transform;
        var k = kose ?? new Vector2(0.5f, 0.5f);
        rt.anchorMin = rt.anchorMax = rt.pivot = k;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
        return rt;
    }

    // Sol üst köşeye göre yerleştir (varsayılan) ya da verilen köşeye göre
    static void Konum(this RectTransform rt, Vector2 konum, Vector2 boyut, Vector2? kose = null)
    {
        var k = kose ?? new Vector2(0, 1);
        rt.anchorMin = rt.anchorMax = rt.pivot = k;
        rt.anchoredPosition = konum;
        rt.sizeDelta = boyut;
    }

    static void Ger(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
    }

    // Tam ekran panel (engel = arkasındaki dünyaya tıklanmasın)
    static GameObject Tam(string ad, Transform ebeveyn, Color renk, bool engel)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(ebeveyn, false);
        Ger((RectTransform)go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var img = go.GetComponent<Image>();
        img.color = renk;
        img.raycastTarget = engel;
        return go;
    }

    static Image Resim(string ad, Transform ebeveyn, Sprite sprite, Color renk)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(ebeveyn, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = renk;
        img.raycastTarget = false;
        return img;
    }

    // Sağdan açılan koyu panel + solunda ince renkli çizgi
    static Transform SagPanel(Transform ebeveyn, float genislik, Color kenarRengi)
    {
        var p = Resim("SagPanel", ebeveyn, null, new Color(Gece.r, Gece.g, Gece.b, 0.9f));
        p.raycastTarget = true;
        Ger(p.rectTransform, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-genislik, 0), Vector2.zero);
        var kenar = Resim("Kenar", p.transform, null, kenarRengi);
        Ger(kenar.rectTransform, Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(2, 0));
        return p.transform;
    }

    static TextMeshProUGUI Yazi(string ad, Transform ebeveyn, string metin, float boyut, Vector2 konum, Vector2 alan,
                                Color renk, bool kalin = false, Vector2? kose = null,
                                TextAlignmentOptions hiza = TextAlignmentOptions.Center, float aralik = 0f)
    {
        var go = TMP_DefaultControls.CreateText(kaynak);
        go.name = ad;
        Yerlestir(go, ebeveyn, konum, alan, kose);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = metin;
        t.fontSize = boyut;
        t.alignment = hiza;
        t.color = renk;
        t.raycastTarget = false;
        t.richText = true;
        t.characterSpacing = aralik;
        if (kalin) t.fontStyle = FontStyles.Bold;
        return t;
    }

    // Küçük, aralıklı bölüm etiketi
    static TextMeshProUGUI Etiket(string ad, Transform ebeveyn, string metin, Vector2 konum, Color renk) =>
        Yazi(ad, ebeveyn, metin, 18, konum, new Vector2(680, 28), renk, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 12f);

    // Çizgi buton: saydam zemin + solda ışıklı şerit + sola yaslı yazı (efekti DRButonEfekt yapar)
    static Button CizgiButon(string ad, Transform ebeveyn, string metin, Vector2 konum, Vector2 boyut, Color vurgu,
                             int yaziBoyutu = 28, float ic = 28f, string ikon = null)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button));
        Yerlestir(go, ebeveyn, konum, boyut, new Vector2(0, 1));
        var arka = go.GetComponent<Image>();
        arka.color = new Color(1f, 1f, 1f, 0.05f);

        var b = go.GetComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = arka;
        var nav = b.navigation;
        nav.mode = Navigation.Mode.None;
        b.navigation = nav;

        var serit = Resim("Serit", go.transform, null, vurgu);
        var srt = serit.rectTransform;
        srt.anchorMin = new Vector2(0, 0);
        srt.anchorMax = new Vector2(0, 1);
        srt.pivot = new Vector2(0, 0.5f);
        srt.anchoredPosition = Vector2.zero;
        srt.sizeDelta = new Vector2(5, 0);

        var t = Yazi("Yazi", go.transform, metin, yaziBoyutu, Vector2.zero, Vector2.zero, Metin, true, null,
                     TextAlignmentOptions.MidlineLeft, 5f);
        Ger(t.rectTransform, Vector2.zero, Vector2.one, new Vector2(ic, 0), new Vector2(-8, 0));
        // Tek satır; sığmazsa yazı küçülür (dar butonlarda alt satıra kaymasın)
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12;
        t.fontSizeMax = yaziBoyutu;
        if (boyut.x < 200f) t.characterSpacing = 2f;

        var e = go.AddComponent<DRButonEfekt>();
        e.vurgu = vurgu;
        e.arka = arka;
        e.serit = srt;
        e.yazi = t;

        // Sağda simge (Kenney Game Icons)
        var sp = ikon != null ? Ikon(ikon) : null;
        if (sp != null)
        {
            float s = Mathf.Min(boyut.y * 0.52f, 40f);
            var ik = Resim("Ikon", go.transform, sp, new Color(Metin.r, Metin.g, Metin.b, 0.45f));
            ik.preserveAspect = true;
            var irt = ik.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(1f, 0.5f);
            irt.pivot = new Vector2(1f, 0.5f);
            irt.sizeDelta = new Vector2(s, s);
            irt.anchoredPosition = new Vector2(-18f, 0f);
            t.rectTransform.offsetMax = new Vector2(-(s + 26f), 0f);
            e.ikon = ik;
        }
        return b;
    }

    // ---- Kenney arayüz resimleri (yoksa null döner, menü yine kurulur)
    const string UI_KOK = "Assets/DejaRun/Disaridan/Arayuz/";
    static Sprite Ikon(string ad) => AssetDatabase.LoadAssetAtPath<Sprite>(UI_KOK + "Ikonlar/" + ad + ".png");
    static Sprite Tus(string ad) => AssetDatabase.LoadAssetAtPath<Sprite>(UI_KOK + "Tuslar/" + ad + ".png");

    // 9 parçalı (kenarları esnemeyen) sprite: panel köşeleri bozulmasın
    static Sprite Dilimli(string yol, float kenar)
    {
        var ti = AssetImporter.GetAtPath(yol) as TextureImporter;
        if (ti == null) return null;
        if (ti.spriteBorder == Vector4.zero)
        {
            ti.spriteBorder = new Vector4(kenar, kenar, kenar, kenar);
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(yol);
    }

    // Bölüm arkasındaki hafif cam plaka (köşesi kesik)
    static void Plaka(string ad, Transform ebeveyn, Vector2 konum, Vector2 boyut)
    {
        var sp = Dilimli(UI_KOK + "SciFi/Extra/panel_glass_notch_tr.png", 20f);
        if (sp == null) return;
        var p = Resim(ad, ebeveyn, sp, new Color(0.75f, 0.9f, 1f, 0.07f));
        p.type = Image.Type.Sliced;
        p.pixelsPerUnitMultiplier = 0.5f; // köşeler biraz büyük görünsün
        p.rectTransform.Konum(konum, boyut);
        p.transform.SetAsFirstSibling();
        p.transform.SetSiblingIndex(Mathf.Min(2, ebeveyn.childCount - 1)); // gölgenin üstünde, yazıların altında
    }

    // Simgeli bölüm etiketi
    static void EtiketIkonlu(string ad, Transform ebeveyn, string metin, Vector2 konum, Color renk, string ikon)
    {
        var sp = Ikon(ikon);
        if (sp == null) { Etiket(ad, ebeveyn, metin, konum, renk); return; }
        var ik = Resim(ad + "Ikon", ebeveyn, sp, renk);
        ik.preserveAspect = true;
        ik.rectTransform.Konum(konum + new Vector2(0, -2), new Vector2(24, 24));
        Etiket(ad, ebeveyn, metin, konum + new Vector2(34, 0), renk);
    }

    // Nasıl Oynanır: W A S D + fare + ESC, sırayla basılıyormuş gibi yanıp söner
    static void TusSatiri(Transform ebeveyn, Vector2 konum)
    {
        var kap = new GameObject("Tuslar", typeof(RectTransform));
        Yerlestir(kap, ebeveyn, konum, new Vector2(860, 110), new Vector2(0, 1));
        var anim = kap.AddComponent<DRTusAnimasyon>();
        float x = 0f;
        void Grup(string[] tuslar, string aciklama)
        {
            float bas = x;
            foreach (var t in tuslar)
            {
                var sp = Tus(t);
                if (sp == null) continue;
                var img = Resim(t, kap.transform, sp, Color.white);
                img.preserveAspect = true;
                img.rectTransform.Konum(new Vector2(x, 0), new Vector2(56, 56));
                anim.tuslar.Add(img);
                x += 58f;
            }
            Yazi(aciklama, kap.transform, aciklama, 18, new Vector2(bas, -64), new Vector2(x - bas + 40, 26), Soluk, true,
                 Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);
            x += 40f;
        }
        Grup(new[] { "keyboard_w", "keyboard_a", "keyboard_s", "keyboard_d" }, "HAREKET");
        Grup(new[] { "mouse_move" }, "BAK");
        Grup(new[] { "mouse_left" }, "KİLİTLE");
        Grup(new[] { "keyboard_escape" }, "BIRAK");
    }

    // Yeni yetenek tuşları (koşucu: E F R H · rehber: sol / sağ tık, 1-2-3, T)
    static void TusSatiri2(Transform ebeveyn, Vector2 konum)
    {
        var kap = new GameObject("Tuslar2", typeof(RectTransform));
        Yerlestir(kap, ebeveyn, konum, new Vector2(880, 100), new Vector2(0, 1));
        float x = 0f;
        void Grup(string[] tuslar, string aciklama, Color renk)
        {
            float bas = x;
            foreach (var t in tuslar)
            {
                var sp = Tus(t);
                if (sp == null) continue;
                var img = Resim(t, kap.transform, sp, Color.white);
                img.preserveAspect = true;
                img.rectTransform.Konum(new Vector2(x, 0), new Vector2(44, 44));
                x += 46f;
            }
            var y = Yazi(aciklama, kap.transform, aciklama, 13, new Vector2(bas, -50), new Vector2(Mathf.Max(86f, x - bas + 14f), 40), renk, true,
                         Kose(0, 1), TextAlignmentOptions.TopLeft, 3f);
            y.enableAutoSizing = true; y.fontSizeMin = 9; y.fontSizeMax = 13;
            x = Mathf.Max(x, bas + 86f) + 16f;
        }
        Grup(new[] { "keyboard_e" }, "DÉJÀ VU", Camgobegi);
        Grup(new[] { "keyboard_f" }, "ZAMAN\nÇAPASI", Kehribar);
        Grup(new[] { "keyboard_r" }, "IŞIK\nKRİSTALİ", Camgobegi);
        Grup(new[] { "keyboard_h" }, "SUÇLA\n(hain modu)", Kirmizi);
        Grup(new[] { "mouse_left", "keyboard_q" }, "İŞARET\n(rehber)", Camgobegi);
        Grup(new[] { "mouse_right" }, "DONDUR\n(rehber)", Camgobegi);
        Grup(new[] { "keyboard_1", "keyboard_2", "keyboard_3" }, "DUR / KOŞ / BEKLE", Kehribar);
        Grup(new[] { "keyboard_t" }, "SAHTE\nİŞARET", Kirmizi);
    }

    // Menüdeki oynanış sahnesi: sağ üstte Rehber'in +3 sn görüntüsü (kamerayı DRYerel çizer)
    static void RehberPenceresi(Transform ebeveyn)
    {
        var go = new GameObject("RehberPencere", typeof(RectTransform), typeof(CanvasGroup));
        Ger((RectTransform)go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        go.transform.SetParent(ebeveyn, false);
        Ger((RectTransform)go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var p = go.AddComponent<DRRehberPencere>();
        go.GetComponent<CanvasGroup>().alpha = 0f; // sadece oynanış sahnesinde görünür
        var t = go.transform;

        const float B = 440f;
        var kap = new GameObject("Cerceve", typeof(RectTransform));
        Yerlestir(kap, t, new Vector2(-70, -70), new Vector2(B, B), new Vector2(1, 1));

        // İnce camgöbeği çerçeve (4 kenar) + köşe vurguları
        void Kenar(string ad, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color c)
        {
            var k = Resim(ad, kap.transform, null, c);
            Ger(k.rectTransform, aMin, aMax, oMin, oMax);
        }
        var cc = new Color(Camgobegi.r, Camgobegi.g, Camgobegi.b, 0.55f);
        Kenar("Ust", new Vector2(0, 1), Vector2.one, new Vector2(-2, 0), new Vector2(2, 2), cc);
        Kenar("Alt", Vector2.zero, new Vector2(1, 0), new Vector2(-2, -2), new Vector2(2, 0), cc);
        Kenar("Sol", Vector2.zero, new Vector2(0, 1), new Vector2(-2, 0), new Vector2(0, 0), cc);
        Kenar("Sag", new Vector2(1, 0), Vector2.one, new Vector2(0, 0), new Vector2(2, 0), cc);
        Kenar("KoseSU", new Vector2(0, 1), new Vector2(0, 1), new Vector2(-6, -40), new Vector2(0, 6), Camgobegi);
        Kenar("KoseSU2", new Vector2(0, 1), new Vector2(0, 1), new Vector2(-6, 0), new Vector2(40, 6), Camgobegi);
        Kenar("KoseSA", new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, -6), new Vector2(6, 40), Camgobegi);
        Kenar("KoseSA2", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, -6), new Vector2(6, 0), Camgobegi);
        p.alan = (RectTransform)kap.transform;

        var ik = Ikon("target");
        float x = 0f;
        if (ik != null)
        {
            var i = Resim("Ikon", t, ik, Camgobegi);
            i.rectTransform.Konum(new Vector2(-70 - B + 26, -30), new Vector2(26, 26), new Vector2(1, 1));
            x = 36f;
        }
        Yazi("RehberEtiket", t, "REHBER  ·  <b>+3 SN</b> İLERİYİ GÖRÜR", 18, new Vector2(-70, -28), new Vector2(B - x, 30),
             Camgobegi, true, Kose(1, 1), TextAlignmentOptions.MidlineLeft, 8f);
        var kosEt = Yazi("KosucuEtiket", t, "KOŞUCU  ·  <b>ŞİMDİ</b>  ·  KARANLIKTA", 18, Vector2.zero, new Vector2(B + 40, 30),
             Kehribar, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 8f);
        kosEt.rectTransform.Konum(new Vector2(-70, -70 - B - 16), new Vector2(B + 40, 30), new Vector2(1, 1));
    }

    // Büyük yuvarlak ok butonu (karakter seçimi)
    static Button OkButonu(string ad, Transform ebeveyn, Vector2 konum, string ikon)
    {
        var go = new GameObject(ad, typeof(RectTransform), typeof(Image), typeof(Button));
        Yerlestir(go, ebeveyn, konum, new Vector2(110, 110), new Vector2(0.5f, 0.5f));
        var img = go.GetComponent<Image>();
        img.sprite = Dilimli(UI_KOK + "UIPack/button_square_line.png", 14f);
        img.type = Image.Type.Sliced;
        img.color = new Color(1f, 1f, 1f, 0.12f);
        var b = go.GetComponent<Button>();
        var c = b.colors; c.highlightedColor = new Color(2.2f, 2.6f, 3f, 1f); c.pressedColor = new Color(3f, 2.4f, 1f, 1f); c.colorMultiplier = 3f; b.colors = c;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        var ik = Resim("Ikon", go.transform, Ikon(ikon), Camgobegi);
        ik.preserveAspect = true;
        ik.rectTransform.anchorMin = ik.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        ik.rectTransform.sizeDelta = new Vector2(56, 56);
        go.AddComponent<DRArayuzSesi>();
        return b;
    }

    // ---- Ayarlar paneli parçaları (Kenney UI Pack + Sci-Fi)
    static void BolumBasligi(Transform ebeveyn, string metin, float y, Color? renk = null)
    {
        var c = renk ?? Camgobegi;
        Etiket(metin + "Bolum", ebeveyn, metin, new Vector2(70, y), c);
        var ayir = AssetDatabase.LoadAssetAtPath<Sprite>(UI_KOK + "UIPack/divider_edges.png");
        var cz = Resim(metin + "Cizgi", ebeveyn, ayir, new Color(c.r, c.g, c.b, 0.35f));
        if (ayir != null) { cz.type = Image.Type.Sliced; }
        cz.rectTransform.Konum(new Vector2(70 + 26 + metin.Length * 15f, y - 12), new Vector2(680 - 26 - metin.Length * 15f, 3));
    }

    // Yuvarlak avatar: renkli halka + maske + foto (yoksa simge)
    static DRAvatar Avatar(Transform ebeveyn, string ad, Vector2 konum, float boyut, Color halka, Vector2? kose, bool arkadas)
    {
        var h = Resim(ad, ebeveyn, kaynak.knob, halka);
        h.raycastTarget = false;
        h.rectTransform.Konum(konum, new Vector2(boyut, boyut), kose);
        var ic = Resim("Maske", h.transform, kaynak.knob, new Color(0.05f, 0.06f, 0.08f, 1f));
        ic.raycastTarget = false;
        Ger(ic.rectTransform, Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
        ic.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var yedek = Resim("Simge", ic.transform, Ikon("singleplayer"), new Color(halka.r, halka.g, halka.b, 0.85f));
        yedek.preserveAspect = true;
        yedek.raycastTarget = false;
        Ger(yedek.rectTransform, new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), Vector2.zero, Vector2.zero);
        var fgo = new GameObject("Foto", typeof(RectTransform), typeof(RawImage));
        fgo.transform.SetParent(ic.transform, false);
        Ger((RectTransform)fgo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var foto = fgo.GetComponent<RawImage>();
        foto.raycastTarget = false;
        foto.enabled = false;
        var av = h.gameObject.AddComponent<DRAvatar>();
        av.foto = foto;
        av.yedek = yedek.gameObject;
        av.arkadas = arkadas;
        return av;
    }

    // XP çubuğu: soluk zemin + camgöbeği dolgu (dolgunun anchorMax.x'i = oran) + parlak uç
    static RectTransform XpCubugu(Transform ebeveyn, string ad, Vector2 konum, Vector2 boyut, Vector2? kose = null)
    {
        var arka = Resim(ad, ebeveyn, null, new Color(1f, 1f, 1f, 0.08f));
        arka.raycastTarget = false;
        arka.rectTransform.Konum(konum, boyut, kose);
        var d = Resim("Dolgu", arka.transform, null, Camgobegi);
        d.raycastTarget = false;
        Ger(d.rectTransform, Vector2.zero, new Vector2(0.3f, 1f), Vector2.zero, Vector2.zero);
        var uc = Resim("Uc", d.transform, null, Color.white);
        uc.raycastTarget = false;
        uc.rectTransform.anchorMin = new Vector2(1f, 0f);
        uc.rectTransform.anchorMax = new Vector2(1f, 1f);
        uc.rectTransform.pivot = new Vector2(1f, 0.5f);
        uc.rectTransform.anchoredPosition = Vector2.zero;
        uc.rectTransform.sizeDelta = new Vector2(3f, 0f);
        return d.rectTransform;
    }

    static Image Kart(Transform ebeveyn, string ad, Vector2 konum, Vector2 boyut)
    {
        var sp = Dilimli(UI_KOK + "UIPack/button_rectangle_line.png", 14f);
        var k = Resim(ad, ebeveyn, sp, new Color(1f, 1f, 1f, 0.09f));
        if (sp != null) { k.type = Image.Type.Sliced; k.pixelsPerUnitMultiplier = 1.4f; }
        k.rectTransform.Konum(konum, boyut);
        // ince sol vurgu
        var s = Resim("Vurgu", k.transform, null, new Color(Camgobegi.r, Camgobegi.g, Camgobegi.b, 0.6f));
        Ger(s.rectTransform, Vector2.zero, new Vector2(0, 1), new Vector2(0, 14), new Vector2(3, -14));
        return k;
    }

    // Kart: simge + başlık + değer + Kenney kaydırıcı
    static Slider AyarKarti(Transform ebeveyn, string etiket, Sprite ikon, float y, float min, float max, out TMP_Text deger)
    {
        var kart = Kart(ebeveyn, etiket + "Karti", new Vector2(70, y), new Vector2(680, 80));
        var t = kart.transform;
        if (ikon != null)
        {
            var ik = Resim("Ikon", t, ikon, Camgobegi);
            ik.preserveAspect = true;
            ik.rectTransform.Konum(new Vector2(22, -22), new Vector2(36, 36));
        }
        Yazi("Etiket", t, etiket, 19, new Vector2(76, -10), new Vector2(400, 28), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 6f);
        deger = Yazi("Deger", t, "", 22, new Vector2(-22, -10), new Vector2(160, 28), Camgobegi, true, Kose(1, 1), TextAlignmentOptions.MidlineRight, 3f);

        // Kaydırıcı: Kenney UI Pack ray + dolgu + tutamak
        var go = new GameObject("Kaydirici", typeof(RectTransform), typeof(Slider));
        Yerlestir(go, t, new Vector2(76, -46), new Vector2(582, 22), new Vector2(0, 1));
        var ray = Dilimli(UI_KOK + "UIPack/slide_horizontal_grey.png", 8f);
        var dolgu = Dilimli(UI_KOK + "UIPack/slide_horizontal_color.png", 8f);
        var tutamak = AssetDatabase.LoadAssetAtPath<Sprite>(UI_KOK + "UIPack/slide_hangle.png");

        var arka = Resim("Ray", go.transform, ray, new Color(1f, 1f, 1f, 0.22f));
        if (ray != null) arka.type = Image.Type.Sliced;
        Ger(arka.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -6), new Vector2(0, 6));

        var alan = new GameObject("Dolgu Alani", typeof(RectTransform));
        alan.transform.SetParent(go.transform, false);
        Ger((RectTransform)alan.transform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -6), new Vector2(0, 6));
        var f = Resim("Dolgu", alan.transform, dolgu, Camgobegi);
        if (dolgu != null) f.type = Image.Type.Sliced;
        Ger(f.rectTransform, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);

        var hAlan = new GameObject("Tutamak Alani", typeof(RectTransform));
        hAlan.transform.SetParent(go.transform, false);
        Ger((RectTransform)hAlan.transform, Vector2.zero, Vector2.one, new Vector2(8, 0), new Vector2(-8, 0));
        var hnd = Resim("Tutamak", hAlan.transform, tutamak != null ? tutamak : kaynak.knob, Metin);
        hnd.preserveAspect = true;
        hnd.raycastTarget = true;
        var hrt = hnd.rectTransform;
        hrt.anchorMin = new Vector2(0, 0); hrt.anchorMax = new Vector2(0, 1);
        hrt.pivot = new Vector2(0.5f, 0.5f);
        hrt.sizeDelta = new Vector2(20, 8);
        hrt.anchoredPosition = Vector2.zero;

        var sl = go.GetComponent<Slider>();
        sl.fillRect = f.rectTransform;
        sl.handleRect = hrt;
        sl.targetGraphic = hnd;
        sl.direction = Slider.Direction.LeftToRight;
        sl.minValue = min;
        sl.maxValue = max;
        var nav = sl.navigation; nav.mode = Navigation.Mode.None; sl.navigation = nav;
        var renk = sl.colors;
        renk.highlightedColor = Camgobegi;
        renk.pressedColor = Kehribar;
        sl.colors = renk;

        // Rayın tamamı tıklanabilir olsun
        arka.raycastTarget = true;
        return sl;
    }

    // Kart: simge + başlık + açık/kapalı + Kenney onay kutusu (kartın tamamı buton)
    static Button AnahtarKarti(Transform ebeveyn, string etiket, Sprite ikon, Vector2 konum,
                               out Image kutu, out TMP_Text durum, Sprite bos)
    {
        var kart = Kart(ebeveyn, etiket + "Karti", konum, new Vector2(335, 84));
        kart.raycastTarget = true;
        var b = kart.gameObject.AddComponent<Button>();
        b.targetGraphic = kart;
        var renk = b.colors;
        renk.normalColor = Color.white;
        renk.highlightedColor = new Color(1.6f, 1.9f, 2.2f, 1f);
        renk.pressedColor = new Color(2.2f, 2.2f, 2.2f, 1f);
        renk.colorMultiplier = 2f;
        b.colors = renk;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        var t = kart.transform;
        if (ikon != null)
        {
            var ik = Resim("Ikon", t, ikon, Camgobegi);
            ik.preserveAspect = true;
            ik.rectTransform.Konum(new Vector2(20, -24), new Vector2(34, 34));
        }
        Yazi("Etiket", t, etiket, 17, new Vector2(70, -14), new Vector2(200, 26), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
        durum = Yazi("Durum", t, "", 17, new Vector2(70, -44), new Vector2(200, 26), Soluk, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
        kutu = Resim("Kutu", t, bos, Camgobegi);
        kutu.preserveAspect = true;
        kutu.rectTransform.Konum(new Vector2(-20, -22), new Vector2(40, 40), new Vector2(1, 1));
        b.gameObject.AddComponent<DRArayuzSesi>();
        return b;
    }

    // Sağ panelin içeriği sağdan sırayla kayarak gelir
    static void PanelGirisi(Transform panel)
    {
        var g = panel.gameObject.AddComponent<DRGiris>();
        g.kayma = new Vector2(90f, 0f);
        g.aralik = 0.03f;
        g.atla.Add("Kenar");
    }

    // Koyu kutu + altında renkli çizgi
    static TMP_InputField Girdi(string ad, Transform ebeveyn, string ipucu, Vector2 konum, Vector2 boyut, Color vurgu, bool ortala)
    {
        var go = TMP_DefaultControls.CreateInputField(kaynak);
        go.name = ad;
        Yerlestir(go, ebeveyn, konum, boyut, new Vector2(0, 1));

        var arka = go.GetComponent<Image>();
        arka.sprite = null;
        arka.color = new Color(0f, 0f, 0f, 0.55f);
        var alt = Resim("AltCizgi", go.transform, null, vurgu);
        Ger(alt.rectTransform, Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 2));

        var yaziAlani = go.transform.Find("Text Area") as RectTransform;
        if (yaziAlani != null)
        {
            yaziAlani.offsetMin = new Vector2(20f, 6f);
            yaziAlani.offsetMax = new Vector2(-20f, -6f);
        }

        var girdi = go.GetComponent<TMP_InputField>();
        girdi.pointSize = 28;
        var hiza = ortala ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        if (girdi.textComponent != null)
        {
            if (font != null) girdi.textComponent.font = font;
            girdi.textComponent.alignment = hiza;
            girdi.textComponent.color = Metin;
            girdi.textComponent.characterSpacing = ortala ? 10f : 2f;
        }
        if (girdi.placeholder is TMP_Text ph)
        {
            if (font != null) ph.font = font;
            ph.text = ipucu;
            ph.alignment = hiza;
            ph.fontStyle = FontStyles.Normal;
            ph.color = new Color(Soluk.r, Soluk.g, Soluk.b, 0.8f);
            ph.characterSpacing = 4f;
        }
        girdi.customCaretColor = true;
        girdi.caretColor = vurgu;
        girdi.caretWidth = 3;
        girdi.selectionColor = new Color(vurgu.r, vurgu.g, vurgu.b, 0.35f);
        return girdi;
    }

    // Saydamlık geçişi resmi (yatay: soldan sağa azalır, dikey: alttan üste artar)
    static Sprite Gradyan(string yol, bool yatay)
    {
        if (!File.Exists(yol))
        {
            const int n = 256;
            var t = new Texture2D(yatay ? n : 1, yatay ? 1 : n, TextureFormat.RGBA32, false);
            for (int i = 0; i < n; i++)
            {
                float f = i / (float)(n - 1);
                float al = yatay ? 1f - f : f;
                al = al * al * (3f - 2f * al);
                t.SetPixel(yatay ? i : 0, yatay ? 0 : i, new Color(1f, 1f, 1f, al));
            }
            t.Apply();
            File.WriteAllBytes(yol, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(yol);
            var ti = (TextureImporter)AssetImporter.GetAtPath(yol);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(yol);
    }

    static void KatmaniAyarla(GameObject go, int katman)
    {
        if (katman < 0) return;
        go.layer = katman;
        foreach (Transform c in go.transform) KatmaniAyarla(c.gameObject, katman);
    }
}
#endif
