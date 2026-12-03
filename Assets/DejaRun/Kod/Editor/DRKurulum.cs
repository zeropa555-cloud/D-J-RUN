// ============================================================================
// DÉJÀ RUN · DRKurulum.cs
// Mekanik: Kurulum sihirbazı: paketler, TextMesh Pro, klasörler, Türkçe font, ayarlar ve sahneyi
//          sırayla kurar; proje ilk açıldığında kendiliğinden açılır.
// Neden:   Projeyi yeni bilgisayarda klonlayan takım arkadaşının dakikalar içinde çalıştırabilmesi
//          için.
// ============================================================================

#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// DÉJÀ RUN - Kurulum sihirbazı
// Üst menü: DÉJÀ RUN > Kurulum
// "HEPSİNİ KUR" butonu eksik olan her şeyi sırayla kurar:
//  1) Paketler  2) TextMesh Pro dosyaları  3) Klasörler  4) Türkçe font
//  5) Ayarlar + malzemeler  6) Sahne + menü
// Proje ilk açıldığında bu pencere kendiliğinden açılır.
[InitializeOnLoad]
public class DRKurulum : EditorWindow
{
    public const string KOK = "Assets/DejaRun";
    public const string FONT_YOLU = KOK + "/Fontlar/DejaRunFont SDF.asset";
    public const string AYAR_YOLU = KOK + "/Resources/" + DRAyarlar.RESOURCES_ADI + ".asset";
    const string NORMAL_MAT = KOK + "/Malzemeler/Normal.mat";
    const string ISIKLI_MAT = KOK + "/Malzemeler/Isikli.mat";

    const string DEVAM_ANAHTARI = "DejaRun.KurulumDevam";
    static string AcildiAnahtari => "DejaRun.KurulumAcildi." + Application.dataPath.GetHashCode();

    static readonly string[] GerekliPaketler =
    {
        "com.unity.netcode.gameobjects",
        "com.unity.services.multiplayer",
        "com.unity.multiplayer.playmode",
        "com.unity.inputsystem",
        "com.unity.ugui",
        "com.unity.render-pipelines.universal",
    };

    // Klasör yapısı (+ içine konan açıklama dosyası)
    static readonly (string yol, string aciklama)[] Klasorler =
    {
        (KOK + "/Kod", "Oyunun kodları. Editör araçları Kod/Editor içinde."),
        (KOK + "/Kod/Editor", "Sadece Unity editöründe çalışan araçlar (kurulum, menü kurucu, asset kontrol)."),
        (KOK + "/Resources", "DejaRunAyarlar dosyası burada. Oyun ayarları buradan değişir."),
        (KOK + "/Ayarlar", "Post-process profili gibi ayar dosyaları."),
        (KOK + "/Sahneler", "Oyunun sahnesi: DejaRun.unity"),
        (KOK + "/Malzemeler", "Oyunun kendi malzemeleri (otomatik oluşur)."),
        (KOK + "/Fontlar", "Türkçe harfleri içeren TextMesh Pro fontu."),
        (KOK + "/Prefablar", "Hazırladığın prefablar."),
        (KOK + "/Animatorler", "Asset Kontrol penceresinin oluşturduğu Animator Controller'lar."),
        (KOK + "/Disaridan", "İNTERNETTEN İNDİRDİĞİN HER ŞEY BURAYA.\nAlt klasörlere koyarsan ayarları otomatik yapılır.\nSonra: DÉJÀ RUN > Asset Kontrol"),
        (KOK + "/Disaridan/Karakterler", "Karakter modelleri (Mixamo vb. FBX). Otomatik Humanoid yapılır."),
        (KOK + "/Disaridan/Animasyonlar", "Animasyon FBX'leri (idle, run, death...). Otomatik Humanoid yapılır,\nidle/run/walk isimliler döngüye alınır."),
        (KOK + "/Disaridan/Modeller", "Duvar, kaya, kapı, zemin gibi objeler."),
        (KOK + "/Disaridan/Dokular", "Resimler / texture'lar. Adında 'normal' geçenler normal map yapılır."),
        (KOK + "/Disaridan/Sesler", "Kısa efekt sesleri (mono yapılır)."),
        (KOK + "/Disaridan/Muzik", "Müzikler (streaming yapılır)."),
    };

    static DRKurulum()
    {
        EditorApplication.delayCall += () =>
        {
            PlayModeAyari();
            if (SessionState.GetBool(DEVAM_ANAHTARI, false))
            {
                SessionState.SetBool(DEVAM_ANAHTARI, false);
                HepsiniKur();
                return;
            }
            // Multiplayer Play Mode'un sanal oyuncularında (Library/VP) pencere açma
            if (Application.dataPath.Replace('\\', '/').Contains("/Library/VP/")) return;
            if (!EditorPrefs.GetBool(AcildiAnahtari, false))
            {
                EditorPrefs.SetBool(AcildiAnahtari, true);
                Ac();
            }
        };
    }

    [MenuItem("DÉJÀ RUN/Kurulum", priority = 0)]
    public static void Ac()
    {
        var p = GetWindow<DRKurulum>("DÉJÀ RUN Kurulum");
        p.minSize = new Vector2(460, 520);
    }

    // ================================================================ durum kontrolleri
    static bool PaketVar(string ad) => UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + ad) != null;
    static bool PaketlerTamam() => GerekliPaketler.All(PaketVar);
    static bool TmpTamam() => AssetDatabase.FindAssets("t:TMP_Settings").Length > 0;
    static bool KlasorlerTamam() => Klasorler.All(k => AssetDatabase.IsValidFolder(k.yol));
    static bool FontTamam() => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_YOLU) != null;
    static bool AyarlarTamam()
    {
        var a = AssetDatabase.LoadAssetAtPath<DRAyarlar>(AYAR_YOLU);
        return a != null && a.normalMalzeme != null && a.isikliMalzeme != null && a.parcacikMalzeme != null;
    }
    static bool SahneTamam() => File.Exists(DRSahneKurucu.SAHNE_YOLU);
    static bool BulutTamam() => !string.IsNullOrEmpty(CloudProjectSettings.projectId);

    // ================================================================ pencere
    Vector2 kaydir;

    void OnGUI()
    {
        kaydir = EditorGUILayout.BeginScrollView(kaydir);
        var baslik = new GUIStyle(EditorStyles.boldLabel) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
        GUILayout.Space(8);
        GUILayout.Label("DÉJÀ RUN — Kurulum", baslik, GUILayout.Height(32));
        EditorGUILayout.HelpBox("Eksik olanları sırayla kurar. Paket ya da TMP kurulurken Unity biraz düşünür, " +
                                "bitince kurulum kendiliğinden devam eder.", MessageType.Info);
        GUILayout.Space(6);

        Satir("1) Paketler (Netcode, Multiplayer, Input, URP)", PaketlerTamam(), PaketleriKur);
        Satir("2) TextMesh Pro dosyaları", TmpTamam(), TmpKur);
        Satir("3) Klasörler (+ Disaridan klasörü)", KlasorlerTamam(), KlasorleriOlustur);
        Satir("4) Türkçe font (ğ ü ş ı ö ç İ)", FontTamam(), () => FontOlustur());
        Satir("5) Ayarlar + malzemeler", AyarlarTamam(), () => AyarlariHazirla());
        Satir("6) Sahne + menü", SahneTamam(), () => DRSahneKurucu.Kur());

        GUILayout.Space(10);
        GUI.backgroundColor = new Color(0.4f, 0.9f, 0.5f);
        if (GUILayout.Button("HEPSİNİ KUR", GUILayout.Height(44))) HepsiniKur();
        GUI.backgroundColor = Color.white;

        GUILayout.Space(14);
        EditorGUILayout.LabelField("Online oyun (Relay)", EditorStyles.boldLabel);
        if (BulutTamam())
            EditorGUILayout.HelpBox("Proje Unity Cloud'a bağlı ✓ Online oda kurulabilir.", MessageType.None);
        else
        {
            EditorGUILayout.HelpBox("ONLINE için proje Unity Cloud'a bağlı olmalı.\n" +
                                    "Services ayarlarında bir Cloud projesi seç / oluştur (DECKORATE'te yaptığın gibi). " +
                                    "LAN bağlantı bunsuz da çalışır.", MessageType.Warning);
            if (GUILayout.Button("Services ayarlarını aç")) SettingsService.OpenProjectSettings("Project/Services");
        }

        GUILayout.Space(14);
        EditorGUILayout.LabelField("Diğer araçlar", EditorStyles.boldLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Ayarları Aç")) AyarlariSec();
            if (GUILayout.Button("Asset Kontrol")) DRAssetKontrol.Ac();
            if (GUILayout.Button("Kod Güncelle")) KodGuncellePenceresi.Ac();
        }
        if (SahneTamam() && GUILayout.Button("Oyun sahnesini aç"))
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(DRSahneKurucu.SAHNE_YOLU);

        EditorGUILayout.EndScrollView();
    }

    static void Satir(string ad, bool tamam, System.Action kur)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            var stil = new GUIStyle(EditorStyles.label) { richText = true };
            GUILayout.Label((tamam ? "<color=#5BD16E>✓</color>  " : "<color=#F0B040>●</color>  ") + ad, stil);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(tamam ? "Tekrar" : "Kur", GUILayout.Width(70))) kur();
        }
    }

    // ================================================================ HEPSİNİ KUR
    public static void HepsiniKur()
    {
        // Paket kurulumu ve TMP içe aktarma Unity'yi yeniden derletir: bitince buradan devam et
        if (!PaketlerTamam())
        {
            SessionState.SetBool(DEVAM_ANAHTARI, true);
            PaketleriKur();
            return;
        }
        if (!TmpTamam())
        {
            SessionState.SetBool(DEVAM_ANAHTARI, true);
            TmpKur();
            return;
        }

        PlayModeAyari();
        KlasorleriOlustur();
        if (!FontTamam()) FontOlustur(sessiz: true);
        AyarlariHazirla();
        if (!SahneTamam()) DRSahneKurucu.Kur();
        else UnityEditor.SceneManagement.EditorSceneManager.OpenScene(DRSahneKurucu.SAHNE_YOLU);

        Debug.Log("[DÉJÀ RUN] Kurulum tamam! ▶ Play'e basıp deneyebilirsin.");
        EditorUtility.DisplayDialog("DÉJÀ RUN", "Kurulum tamam! ✓\n\n▶ Play'e basıp deneyebilirsin.\n\n" +
            "İki oyunculu test için: Window > Multiplayer > Multiplayer Play Mode\n" +
            "(bir sanal oyuncu aç, biri HOST diğeri KATIL)", "Tamam");
    }

    // Unity 6'da "Enter Play Mode Options" açık geliyor: Play'e basınca kod sıfırlanmıyor.
    // Unity servisleri (Relay / oda kodu) bir kere hata verince hata hafızada kalıyor. Kapatıyoruz.
    public static void PlayModeAyari()
    {
        if (!EditorSettings.enterPlayModeOptionsEnabled) return;
        EditorSettings.enterPlayModeOptionsEnabled = false;
        AssetDatabase.SaveAssets();
        Debug.Log("[DÉJÀ RUN] 'Enter Play Mode Options' kapatıldı: Play'e her basışta oyun temiz başlayacak " +
                  "(online servisler için gerekli).");
    }

    // ================================================================ 1) paketler
    static void PaketleriKur()
    {
        var eksik = GerekliPaketler.Where(p => !PaketVar(p)).ToArray();
        if (eksik.Length == 0) { Debug.Log("[DÉJÀ RUN] Paketler zaten kurulu."); return; }
        Debug.Log("[DÉJÀ RUN] Paketler kuruluyor: " + string.Join(", ", eksik));
        Client.AddAndRemove(eksik, null);
    }

    // ================================================================ 2) TextMesh Pro
    static void TmpKur()
    {
        string paket = Directory.GetFiles(Path.GetFullPath("Packages/com.unity.ugui"),
                                          "TMP Essential Resources.unitypackage", SearchOption.AllDirectories)
                                .FirstOrDefault();
        if (paket == null)
        {
            SessionState.SetBool(DEVAM_ANAHTARI, false);
            EditorUtility.DisplayDialog("DÉJÀ RUN",
                "TMP dosyaları bulunamadı.\nWindow > TextMeshPro > Import TMP Essential Resources ile elle kur.", "Tamam");
            return;
        }

        AssetDatabase.importPackageCompleted -= TmpBitti;
        AssetDatabase.importPackageCompleted += TmpBitti;
#pragma warning disable CS0618 // eski ama bitiş olayıyla (importPackageCompleted) birlikte çalışan yol
        AssetDatabase.ImportPackage(paket, false);
#pragma warning restore CS0618
    }

    static void TmpBitti(string ad)
    {
        AssetDatabase.importPackageCompleted -= TmpBitti;
        Debug.Log("[DÉJÀ RUN] TextMesh Pro dosyaları kuruldu.");
        if (SessionState.GetBool(DEVAM_ANAHTARI, false))
        {
            SessionState.SetBool(DEVAM_ANAHTARI, false);
            EditorApplication.delayCall += HepsiniKur;
        }
    }

    // ================================================================ 3) klasörler
    public static void KlasorleriOlustur()
    {
        foreach (var (yol, aciklama) in Klasorler)
        {
            KlasorYap(yol);
            string dosya = yol + "/_BENI_OKU.txt";
            if (!File.Exists(dosya)) File.WriteAllText(dosya, aciklama + "\n", new UTF8Encoding(false));
        }
        AssetDatabase.Refresh();
    }

    public static void KlasorYap(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/');
        KlasorYap(ust);
        AssetDatabase.CreateFolder(ust, Path.GetFileName(yol));
    }

    // ================================================================ 4) Türkçe font (DECKORATE'teki düzeltmenin aynısı)
    [MenuItem("DÉJÀ RUN/Fontu Düzelt (Türkçe)", priority = 41)]
    static void FontMenu() => FontOlustur();

    public static void FontOlustur(bool sessiz = false)
    {
        Font kaynak = KaynakFontuBul();
        if (kaynak == null)
        {
            if (!sessiz)
                EditorUtility.DisplayDialog("DÉJÀ RUN", "Projede .ttf font bulunamadı.\nÖnce TextMesh Pro dosyalarını kur.", "Tamam");
            Debug.LogWarning("[DÉJÀ RUN] Font oluşturulamadı: .ttf bulunamadı.");
            return;
        }

        KlasorYap(KOK + "/Fontlar");
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_YOLU) != null) AssetDatabase.DeleteAsset(FONT_YOLU);

        var fontAsset = TMP_FontAsset.CreateFontAsset(kaynak, 64, 7, GlyphRenderMode.SDFAA,
                                                      2048, 2048, AtlasPopulationMode.Dynamic, true);
        fontAsset.name = "DejaRunFont SDF";
        AssetDatabase.CreateAsset(fontAsset, FONT_YOLU);
        fontAsset.atlasTextures[0].name = "DejaRunFont Atlas";
        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
        fontAsset.material.name = "DejaRunFont Material";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

        fontAsset.TryAddCharacters(Karakterler(), out string _);
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();

        // Yeni oluşturulan bütün yazılar bu fontu kullansın
        var ayarlar = TMP_Settings.instance;
        if (ayarlar != null)
        {
            var so = new SerializedObject(ayarlar);
            var varsayilan = so.FindProperty("m_defaultFontAsset");
            if (varsayilan != null) varsayilan.objectReferenceValue = fontAsset;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(ayarlar);
            AssetDatabase.SaveAssets();
        }

        // Açık sahnedeki yazılara da uygula
        foreach (var yazi in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            yazi.font = fontAsset;
            EditorUtility.SetDirty(yazi);
        }

        Debug.Log($"[DÉJÀ RUN] Türkçe font hazır: {FONT_YOLU} (kaynak: {kaynak.name})");
        if (!sessiz) EditorUtility.DisplayDialog("DÉJÀ RUN", "Font hazır! ✓\nSahne açıksa Ctrl+S ile kaydet.", "Tamam");
    }

    static Font KaynakFontuBul()
    {
        string[] tercihler = { "LiberationSans", "arial", "Arial", "segoeui" };
        foreach (var ad in tercihler)
            foreach (var guid in AssetDatabase.FindAssets($"{ad} t:Font"))
            {
                string yol = AssetDatabase.GUIDToAssetPath(guid);
                if (!yol.EndsWith(".ttf") && !yol.EndsWith(".otf")) continue;
                var f = AssetDatabase.LoadAssetAtPath<Font>(yol);
                if (f != null) return f;
            }

        var herhangi = AssetDatabase.FindAssets("t:Font")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(y => y.EndsWith(".ttf") || y.EndsWith(".otf"));
        return herhangi != null ? AssetDatabase.LoadAssetAtPath<Font>(herhangi) : null;
    }

    static string Karakterler()
    {
        var sb = new StringBuilder();
        void Aralik(int bas, int son) { for (int c = bas; c <= son; c++) sb.Append((char)c); }
        Aralik(0x0020, 0x007E); // İngilizce harfler, rakamlar, işaretler
        Aralik(0x00A0, 0x00FF); // Latin-1 (Ç Ö Ü ç ö ü É À...)
        Aralik(0x0100, 0x017F); // Latin Extended-A (Ğ ğ İ ı Ş ş...)
        sb.Append("Əə");        // Azerbaycan harfleri
        sb.Append("•–—…‘’“”✓▶♥");
        return sb.ToString();
    }

    // ================================================================ 5) ayarlar + malzemeler
    [MenuItem("DÉJÀ RUN/Ayarları Aç", priority = 1)]
    public static void AyarlariSec()
    {
        var a = AyarlariHazirla();
        Selection.activeObject = a;
        EditorGUIUtility.PingObject(a);
    }

    public static DRAyarlar AyarlariHazirla()
    {
        KlasorYap(KOK + "/Resources");
        KlasorYap(KOK + "/Malzemeler");

        var a = AssetDatabase.LoadAssetAtPath<DRAyarlar>(AYAR_YOLU);
        if (a == null)
        {
            a = CreateInstance<DRAyarlar>();
            AssetDatabase.CreateAsset(a, AYAR_YOLU);
        }

        // Build'de ışıklı (emission) shader çeşidinin kaybolmaması için malzemeler dosya olarak duruyor
        if (a.normalMalzeme == null) a.normalMalzeme = MalzemeYap(NORMAL_MAT, false);
        if (a.isikliMalzeme == null) a.isikliMalzeme = MalzemeYap(ISIKLI_MAT, true);
        if (a.parcacikMalzeme == null) a.parcacikMalzeme = ParcacikMalzemesiYap();

        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssets();
        return a;
    }

    // Ateş için eklemeli (additive) parlayan parçacık malzemesi
    static Material ParcacikMalzemesiYap()
    {
        const string yol = KOK + "/Malzemeler/Parcacik.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m != null) return m;
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) return null;
        m = new Material(sh);
        m.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f); // eklemeli
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }

    static Material MalzemeYap(string yol, bool isikli)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shader = g.GetComponent<Renderer>().sharedMaterial.shader;
                DestroyImmediate(g);
            }
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, yol);
        }
        if (isikli)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.white);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // ================================================================ test build
    [MenuItem("DÉJÀ RUN/Test İçin Build Al (Windows)", priority = 60)]
    static void BuildAl()
    {
        if (!SahneTamam()) { EditorUtility.DisplayDialog("DÉJÀ RUN", "Önce kurulumu yap.", "Tamam"); return; }
        const string yol = "Build/DejaRun.exe";
        var rapor = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { DRSahneKurucu.SAHNE_YOLU },
            locationPathName = yol,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (rapor.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorUtility.RevealInFinder(yol);
    }
}
#endif
