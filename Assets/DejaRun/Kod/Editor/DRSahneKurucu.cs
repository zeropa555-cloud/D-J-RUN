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
        var nasil = CizgiButon("NasilButon", a, "NASIL OYNANIR", new Vector2(124, -820), new Vector2(330, 66), Kehribar, 24, ikon: "question");
        var cikis = CizgiButon("CikisButon", a, "ÇIKIŞ", new Vector2(464, -820), new Vector2(220, 66), Kirmizi, 24, ikon: "power");

        ui.bilgiText = Yazi("BilgiText", a, "", 24, new Vector2(126, 56), new Vector2(1100, 100), Kehribar, false, Kose(0, 0), TextAlignmentOptions.BottomLeft, 1f);

        ZamanCizgisi(a);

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
        var nasilYazi = Yazi("NasilYazi", np, NasilMetni, 24, new Vector2(70, -330), new Vector2(860, 630), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft);
        nasilYazi.lineSpacing = 8;
        nasilYazi.enableAutoSizing = true;
        nasilYazi.fontSizeMin = 17;
        nasilYazi.fontSizeMax = 24;
        var nasilGeri = CizgiButon("GeriButon", np, "GERİ", new Vector2(70, -985), new Vector2(300, 56), Gri, 24, ikon: "arrowLeft");
        PanelGirisi(np);

        // ----------------------------------------------------------------- LOBİ (sağdan panel)
        var lobi = Tam("LobiPanel", kok, new Color(0, 0, 0, 0.001f), true);
        ui.lobiPanel = lobi;
        var lp = SagPanel(lobi.transform, 820, Camgobegi);
        Etiket("OdaEtiket", lp, "ODA", new Vector2(70, -70), Camgobegi);
        Yazi("LobiBaslik", lp, "LOBİ", 80, new Vector2(70, -96), new Vector2(680, 100), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 16f);
        ui.lobiOyuncuText = Yazi("Oyuncular", lp, "OYUNCULAR  1/2", 24, new Vector2(70, -210), new Vector2(680, 40), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 4f);
        Resim("Cizgi1", lp, null, Cizgi).rectTransform.Konum(new Vector2(70, -268), new Vector2(680, 1));
        Plaka("BaglantiPlaka", lp, new Vector2(50, -278), new Vector2(720, 196));
        ui.lobiBaglantiText = Yazi("Baglanti", lp, "", 34, new Vector2(70, -290), new Vector2(680, 180), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 2f);
        Etiket("ModEtiket", lp, "OYUN MODU", new Vector2(70, -492), Camgobegi);
        ui.isBirligiButon = CizgiButon("IsBirligiButon", lp, "İŞ BİRLİĞİ", new Vector2(70, -525), new Vector2(335, 62), Camgobegi, 26, ikon: "multiplayer");
        ui.hainButon = CizgiButon("HainButon", lp, "HAİN · YAKINDA", new Vector2(415, -525), new Vector2(335, 62), Kirmizi, 22, ikon: "locked");
        ui.lobiAciklamaText = Yazi("Aciklama", lp, "", 22, new Vector2(70, -605), new Vector2(680, 120), Soluk, false, Kose(0, 1), TextAlignmentOptions.TopLeft);
        ui.ilkKosucuButon = CizgiButon("IlkKosucuButon", lp, "İLK KOŞUCU:  ARKADAŞIN", new Vector2(70, -740), new Vector2(680, 58), Kehribar, 24, ikon: "singleplayer");
        ui.lobiIlkKosucuText = ui.ilkKosucuButon.GetComponentInChildren<TMP_Text>();
        ui.baslatButon = CizgiButon("BaslatButon", lp, "BAŞLAT", new Vector2(70, -830), new Vector2(680, 86), Kehribar, 42, ikon: "next");
        ui.baslatButon.GetComponent<DRButonEfekt>().seritInce = 8f;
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
        ui.sonucBaslik = Yazi("Baslik", bant.transform, "TUR BİTTİ", 64, new Vector2(120, -40), new Vector2(1000, 84), Metin, true, Kose(0, 1), TextAlignmentOptions.MidlineLeft, 14f);
        ui.sonucMesaj = Yazi("Mesaj", bant.transform, "", 28, new Vector2(122, -134), new Vector2(1150, 150), Metin, false, Kose(0, 1), TextAlignmentOptions.TopLeft, 1f);
        var butonlar = new GameObject("Butonlar", typeof(RectTransform));
        Yerlestir(butonlar, bant.transform, new Vector2(-120, 0), new Vector2(380, 150), new Vector2(1, 0.5f));
        ui.sonucButonlar = butonlar;
        ui.lobiyeDonButon = CizgiButon("LobiyeDonButon", butonlar.transform, "LOBİYE DÖN", new Vector2(0, 0), new Vector2(380, 64), Camgobegi, 26, ikon: "return");
        var anaMenuBtn = CizgiButon("AnaMenuButon", butonlar.transform, "ANA MENÜ", new Vector2(0, -84), new Vector2(380, 64), Gri, 26, ikon: "home");
        var sonucGiris = bant.gameObject.AddComponent<DRGiris>();
        sonucGiris.kayma = new Vector2(0f, -50f);
        sonucGiris.aralik = 0.08f;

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
        UnityEventTools.AddPersistentListener(cikis.onClick, ui.OyundanCik);
        UnityEventTools.AddPersistentListener(ui.isBirligiButon.onClick, ui.ModIsBirligi);
        UnityEventTools.AddPersistentListener(ui.hainButon.onClick, ui.ModHain);
        UnityEventTools.AddPersistentListener(ui.ilkKosucuButon.onClick, ui.IlkKosucuDegistir);
        UnityEventTools.AddPersistentListener(ui.baslatButon.onClick, ui.Baslat);
        UnityEventTools.AddPersistentListener(ayril.onClick, ui.Ayril);
        UnityEventTools.AddPersistentListener(ui.lobiyeDonButon.onClick, ui.LobiyeDon);
        UnityEventTools.AddPersistentListener(anaMenuBtn.onClick, ui.Ayril);

        KatmaniAyarla(canvasGo, LayerMask.NameToLayer("UI"));
        nasilPanel.SetActive(false);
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
        "<b>İki oyuncu var: KOŞUCU ve REHBER.</b>\n\n" +
        "<color=#FFB020><b>KOŞUCU</b></color>  karanlık bir labirentte, sadece fenerinin aydınlattığı kadarını görür. " +
        "Tuzakları (çöken zemin, alev, düşen kaya, diken) ancak dibine gelince görür.\n\n" +
        "<color=#39E0FF><b>REHBER</b></color>  bütün haritayı yukarıdan görür ama <b>3 SANİYE İLERİDEN</b>. " +
        "Gördüğü her tuzak aslında 3 saniye sonra olacak.\n\n" +
        "Rehber haritaya <b>tıklayarak İŞARET</b> koyar, <b>1 / 2 / 3</b> ile <color=#FF4D47>DUR</color> / <color=#59FF80>KOŞ</color> / <color=#FFB020>BEKLE</color> der. " +
        "Koşucu tuzakları göremez ama yaklaşınca <b>sesini duyar</b>.\n\n" +
        "<color=#7C8696>İŞ BİRLİĞİ</color>   3 can. Çıkışa ulaşınca seviye atlarsınız, roller değişir.\n\n" +
        "<color=#7C8696>ONLINE</color>   Biri ODA KUR'a basar, lobide kod çıkar. Diğeri kodu yazıp KATIL'a basar.\n" +
        "<color=#7C8696>LAN</color>   Biri HOST'a basar, lobide IP çıkar. Diğeri IP'yi yazıp KATIL'a basar.";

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
