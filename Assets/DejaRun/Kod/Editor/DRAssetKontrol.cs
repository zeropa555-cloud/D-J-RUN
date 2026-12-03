// ============================================================================
// DÉJÀ RUN · DRAssetKontrol.cs
// Mekanik: Asset Kontrol penceresi: indirilen modellerin boyutunu, pembe malzemeleri, rig'i kontrol
//          eder; tek tıkla oyundaki bir yuvaya atar, URP'ye çevirir.
// Neden:   Takımdaki herkesin getirdiği asset'leri oyuna hızlı ve hatasız sokmak için.
// ============================================================================

#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// DÉJÀ RUN - Asset Kontrol penceresi
// Üst menü: DÉJÀ RUN > Asset Kontrol
// İnternetten indirdiğin modelleri / animasyonları kontrol eder:
//  - Boyutu (çok büyük / çok küçük mü), pembe malzeme var mı, karakter (Humanoid) mi, kaç animasyonu var
//  - Tek tıkla oyundaki bir yuvaya atar (Koşucu, Duvar, Kaya...)
//  - Pembe malzemeleri URP'ye çevirir
//  - Animasyonları bulup Koşucu animator'ünü kurar
//  - Sahnede ÖNİZLEME: bütün objeleri bir kare üzerinde yan yana gösterir, ayar değişince kendini yeniler
public class DRAssetKontrol : EditorWindow
{
    // Yuvaların ayarlar dosyasındaki adları ve ekranda görünen adları
    public static readonly (string alan, string ad)[] Yuvalar =
    {
        ("kosucu", "Koşucu (karakter)"),
        ("duvar", "Duvar"),
        ("zemin", "Zemin karesi"),
        ("baslangicNoktasi", "Başlangıç noktası"),
        ("cikisKapisi", "Çıkış kapısı"),
        ("alev", "Alev"),
        ("kaya", "Düşen kaya"),
        ("diken", "Diken tuzağı"),
    };

    class Kayit
    {
        public string yol;
        public GameObject obje;
        public Vector3 boyut;
        public int pembe;
        public bool humanoid;
        public int animasyon;
        public List<string> uyarilar = new List<string>();
    }

    readonly List<Kayit> kayitlar = new List<Kayit>();
    DRAyarlar ayarlar;
    SerializedObject so;
    Vector2 kaydir;
    bool acikDosyalar = true, acikYuvalar = true, acikAnim = true;
    readonly Dictionary<string, bool> yuvaAcik = new Dictionary<string, bool>();

    [MenuItem("DÉJÀ RUN/Asset Kontrol", priority = 2)]
    public static void Ac()
    {
        var p = GetWindow<DRAssetKontrol>("Asset Kontrol");
        p.minSize = new Vector2(520, 560);
    }

    void OnEnable()
    {
        Tara();
        EditorApplication.projectChanged += Tara;
    }

    void OnDisable() => EditorApplication.projectChanged -= Tara;

    // ================================================================ tarama
    void Tara()
    {
        ayarlar = AssetDatabase.LoadAssetAtPath<DRAyarlar>(DRKurulum.AYAR_YOLU);
        so = ayarlar != null ? new SerializedObject(ayarlar) : null;
        kayitlar.Clear();

        string kok = DRAssetIsleyici.DISARIDAN.TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(kok)) { Repaint(); return; }

        var yollar = AssetDatabase.FindAssets("t:GameObject", new[] { kok })
            .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(y => y);
        foreach (var yol in yollar)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (go == null) continue;
            var k = new Kayit { yol = yol, obje = go };
            k.boyut = Olc(go);
            var mallar = URPCevirici.Malzemeleri(go);
            k.pembe = mallar.Count(URPCevirici.PembeMi);
            var mi = AssetImporter.GetAtPath(yol) as ModelImporter;
            k.humanoid = mi != null && mi.animationType == ModelImporterAnimationType.Human;
            k.animasyon = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().Count(c => !c.name.StartsWith("__preview__"));

            float enBuyuk = Mathf.Max(k.boyut.x, k.boyut.y, k.boyut.z);
            if (go.GetComponentsInChildren<Renderer>(true).Length == 0)
                k.uyarilar.Add(k.animasyon > 0 ? "Sadece animasyon (görünür model yok)" : "Görünür model yok");
            else if (enBuyuk > 20f) k.uyarilar.Add($"Çok büyük ({enBuyuk:0.#} m) — Otomatik ölçek küçültür");
            else if (enBuyuk < 0.05f) k.uyarilar.Add($"Çok küçük ({enBuyuk:0.###} m) — Otomatik ölçek büyütür");
            if (k.pembe > 0) k.uyarilar.Add($"{k.pembe} pembe malzeme (URP'ye çevrilmeli)");
            kayitlar.Add(k);
        }
        Repaint();
    }

    static Vector3 Olc(GameObject asset)
    {
        var g = (GameObject)Instantiate(asset);
        g.hideFlags = HideFlags.HideAndDontSave;
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var b = DRModelYuvasi.DunyaSiniri(g.transform);
        DestroyImmediate(g);
        return b.size;
    }

    // ================================================================ çizim
    void OnGUI()
    {
        if (ayarlar == null)
        {
            EditorGUILayout.HelpBox("Ayarlar dosyası yok. Önce DÉJÀ RUN > Kurulum.", MessageType.Warning);
            if (GUILayout.Button("Kurulumu aç")) DRKurulum.Ac();
            return;
        }
        so.Update();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Yenile", GUILayout.Height(26))) Tara();
            if (GUILayout.Button("Disaridan klasörünü göster", GUILayout.Height(26)))
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<DefaultAsset>(DRAssetIsleyici.DISARIDAN.TrimEnd('/')));
            GUI.backgroundColor = DROnizleme.Acik ? new Color(1f, 0.6f, 0.5f) : new Color(0.5f, 0.8f, 1f);
            if (GUILayout.Button(DROnizleme.Acik ? "Önizlemeyi Kapat" : "Sahnede Önizle", GUILayout.Height(26)))
                DROnizleme.Degistir();
            GUI.backgroundColor = Color.white;
        }

        kaydir = EditorGUILayout.BeginScrollView(kaydir);

        // ---------------------------------------------------- dosyalar
        acikDosyalar = EditorGUILayout.BeginFoldoutHeaderGroup(acikDosyalar, $"İnternetten gelenler ({kayitlar.Count})");
        if (acikDosyalar)
        {
            if (kayitlar.Count == 0)
                EditorGUILayout.HelpBox("Henüz bir şey yok. İndirdiğin modelleri Assets/DejaRun/Disaridan altındaki " +
                                        "klasörlere sürükle (Karakterler, Animasyonlar, Modeller...).", MessageType.Info);
            int toplamPembe = kayitlar.Sum(k => k.pembe);
            if (toplamPembe > 0 && GUILayout.Button($"Bütün pembe malzemeleri URP'ye çevir ({toplamPembe})"))
                TumPembeleriCevir();

            foreach (var k in kayitlar) KayitCiz(k);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ---------------------------------------------------- yuvalar (boyut / yer)
        GUILayout.Space(6);
        acikYuvalar = EditorGUILayout.BeginFoldoutHeaderGroup(acikYuvalar, "Oyundaki objeler (model, boyut, yer)");
        if (acikYuvalar)
        {
            EditorGUILayout.HelpBox("Bir kare " + ayarlar.kareBoyutu + " m. 'Otomatik' ölçek modeli hedef boyuta sığdırır. " +
                                    "Önizleme açıkken değiştirdiğin her şey sahnede hemen görünür.", MessageType.None);
            foreach (var (alan, ad) in Yuvalar)
            {
                var p = so.FindProperty(alan);
                if (p == null) continue;
                yuvaAcik.TryGetValue(alan, out bool acik);
                var model = p.FindPropertyRelative("model").objectReferenceValue;
                acik = EditorGUILayout.Foldout(acik, $"{ad}   —   {(model != null ? model.name : "(basit şekil)")}", true);
                yuvaAcik[alan] = acik;
                if (acik)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(p, GUIContent.none, true);
                    EditorGUI.indentLevel--;
                }
            }
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        // ---------------------------------------------------- animasyon
        GUILayout.Space(6);
        acikAnim = EditorGUILayout.BeginFoldoutHeaderGroup(acikAnim, "Koşucu animasyonları");
        if (acikAnim)
        {
            EditorGUILayout.PropertyField(so.FindProperty("animBekleme"), new GUIContent("Bekleme (idle)"));
            EditorGUILayout.PropertyField(so.FindProperty("animKosma"), new GUIContent("Koşma (run)"));
            EditorGUILayout.PropertyField(so.FindProperty("animOlum"), new GUIContent("Ölüm (death)"));
            EditorGUILayout.PropertyField(so.FindProperty("animZafer"), new GUIContent("Zafer (victory)"));
            EditorGUILayout.PropertyField(so.FindProperty("kosucuAnimator"), new GUIContent("Animator"));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Otomatik Bul"))
                {
                    so.ApplyModifiedProperties();
                    int n = DRAnimatorKurucu.OtomatikBul(ayarlar);
                    ShowNotification(new GUIContent(n > 0 ? $"{n} animasyon bulundu" : "Yeni animasyon bulunamadı"));
                    so.Update();
                }
                if (GUILayout.Button("Animator Oluştur"))
                {
                    so.ApplyModifiedProperties();
                    if (DRAnimatorKurucu.Olustur(ayarlar) != null) ShowNotification(new GUIContent("Animator hazır ✓"));
                    so.Update();
                }
            }
            EditorGUILayout.HelpBox("Mixamo'dan indirirken: karakteri 'With Skin', animasyonları 'Without Skin' indir. " +
                                    "Koşma animasyonunda 'In Place' kutusunu işaretle.", MessageType.None);
        }
        EditorGUILayout.EndFoldoutHeaderGroup();

        EditorGUILayout.EndScrollView();

        if (so.ApplyModifiedProperties()) DROnizleme.Yenile();
    }

    void KayitCiz(Kayit k)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var ikon = AssetPreview.GetMiniThumbnail(k.obje);
                GUILayout.Label(ikon, GUILayout.Width(20), GUILayout.Height(20));
                if (GUILayout.Button(Path.GetFileName(k.yol), EditorStyles.label)) EditorGUIUtility.PingObject(k.obje);
                GUILayout.FlexibleSpace();
                GUILayout.Label($"{k.boyut.x:0.##} × {k.boyut.y:0.##} × {k.boyut.z:0.##} m", EditorStyles.miniLabel);
            }

            var etiketler = new List<string>();
            if (k.humanoid) etiketler.Add("Humanoid");
            if (k.animasyon > 0) etiketler.Add($"{k.animasyon} animasyon");
            if (etiketler.Count > 0) GUILayout.Label(string.Join("  •  ", etiketler), EditorStyles.miniBoldLabel);

            foreach (var u in k.uyarilar)
                EditorGUILayout.LabelField("⚠ " + u, EditorStyles.wordWrappedMiniLabel);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Yuvaya ata ▾", GUILayout.Width(110)))
                {
                    var menu = new GenericMenu();
                    foreach (var (alan, ad) in Yuvalar)
                    {
                        string a = alan;
                        menu.AddItem(new GUIContent(ad), false, () => YuvayaAta(k, a));
                    }
                    menu.ShowAsContext();
                }
                if (k.pembe > 0 && GUILayout.Button("Malzemeleri düzelt", GUILayout.Width(140)))
                {
                    int n = URPCevirici.Malzemeleri(k.obje).Count(m => DuzeltilebilirMi(m) && URPCevirici.Cevir(m));
                    AssetDatabase.SaveAssets();
                    ShowNotification(new GUIContent(n > 0 ? $"{n} malzeme düzeltildi"
                        : "Bu malzemeler modelin içinde. Inspector > Materials > Extract Materials yap, sonra tekrar dene."));
                    Tara();
                }
            }
        }
    }

    static bool DuzeltilebilirMi(Material m) => AssetDatabase.GetAssetPath(m).EndsWith(".mat");

    void TumPembeleriCevir()
    {
        int n = 0;
        foreach (var k in kayitlar)
            foreach (var m in URPCevirici.Malzemeleri(k.obje))
                if (DuzeltilebilirMi(m) && URPCevirici.Cevir(m)) n++;
        AssetDatabase.SaveAssets();
        ShowNotification(new GUIContent($"{n} malzeme URP'ye çevrildi"));
        Tara();
    }

    void YuvayaAta(Kayit k, string alan)
    {
        so.Update();
        var p = so.FindProperty(alan);
        p.FindPropertyRelative("model").objectReferenceValue = k.obje;
        p.FindPropertyRelative("olcekModu").enumValueIndex = (int)DROlcekModu.Otomatik;
        so.ApplyModifiedProperties();
        yuvaAcik[alan] = true;

        // Karakter atandıysa animasyonları da bulmayı dene
        if (alan == "kosucu" && ayarlar.kosucuAnimator == null)
        {
            if (DRAnimatorKurucu.OtomatikBul(ayarlar) > 0 &&
                EditorUtility.DisplayDialog("DÉJÀ RUN", "Animasyonlar bulundu. Koşucu animator'ü kurulsun mu?", "Kur", "Sonra"))
                DRAnimatorKurucu.Olustur(ayarlar);
            so.Update();
        }
        DROnizleme.Yenile();
        ShowNotification(new GUIContent($"{k.obje.name} → {Yuvalar.First(y => y.alan == alan).ad}"));
    }
}

// ======================================================================
//  Sahnede önizleme: objelerin boyutunu ve yerini bir karenin üstünde gösterir
// ======================================================================
[InitializeOnLoad]
public static class DROnizleme
{
    const string AD = "_DEJARUN_ONIZLEME";
    static GameObject kok;
    static readonly List<(Vector3 poz, string ad)> etiketler = new List<(Vector3, string)>();

    public static bool Acik => kok != null;

    static DROnizleme()
    {
        DRAyarlar.Degisti += () => { if (Acik) EditorApplication.delayCall += Yenile; };
        SceneView.duringSceneGui += Etiketler;
        EditorApplication.playModeStateChanged += _ => Kapat();
    }

    public static void Degistir()
    {
        if (Acik) Kapat();
        else { Goster(); Odakla(); }
    }

    public static void Kapat()
    {
        if (kok != null) Object.DestroyImmediate(kok);
        kok = null;
        etiketler.Clear();
        SceneView.RepaintAll();
    }

    // Önizleme açıksa baştan kur (ayar değişince çağrılır)
    public static void Yenile()
    {
        if (Acik) Goster();
    }

    static void Goster()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        Kapat();
        var eski = GameObject.Find(AD); // Unity yeniden derlediyse eskisi kalmış olabilir
        if (eski != null) Object.DestroyImmediate(eski);
        Kur();
    }

    static void Kur()
    {
        var a = DRAyarlar.Al();
        float K = a.kareBoyutu;
        kok = new GameObject(AD) { hideFlags = HideFlags.DontSave };
        var t = kok.transform;
        Vector3 Kare(int x, int z) => new Vector3(x * K, 0f, z * K);

        // 6x3 zemin, üstte ve altta duvar sırası
        for (int x = 0; x < 6; x++)
        {
            for (int z = 0; z < 3; z++)
                a.zemin.Olustur("Zemin", t, Kare(x, z), false, DRDunya.YeniMalzeme(a.zemin.yedekRenk, a.zemin.yedekIsik));
            a.duvar.Olustur("Duvar", t, Kare(x, 3), false, DRDunya.YeniMalzeme(a.duvar.yedekRenk, a.duvar.yedekIsik));
        }
        Koy(a.baslangicNoktasi, "Başlangıç", Kare(0, 1));
        Koy(a.kosucu, "Koşucu", Kare(1, 1));
        Koy(a.alev, "Alev", Kare(2, 1));
        Koy(a.kaya, "Kaya", Kare(3, 1));
        Koy(a.diken, "Diken", Kare(4, 1));
        Koy(a.cikisKapisi, "Çıkış", Kare(5, 1));
        Koy(a.duvar, "Duvar", Kare(4, 2));

        foreach (var tr in kok.GetComponentsInChildren<Transform>(true))
            tr.gameObject.hideFlags = HideFlags.DontSave;
        SceneView.RepaintAll();

        void Koy(DRModelYuvasi y, string ad, Vector3 p)
        {
            var go = y.Olustur(ad, t, p, false, DRDunya.YeniMalzeme(y.yedekRenk, y.yedekIsik));
            var b = DRModelYuvasi.DunyaSiniri(go.transform);
            etiketler.Add((new Vector3(p.x, b.max.y + 0.4f, p.z), $"{ad}\n{b.size.x:0.##}×{b.size.y:0.##}×{b.size.z:0.##}"));
        }
    }

    static void Odakla()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null || kok == null) return;
        sv.Frame(DRModelYuvasi.DunyaSiniri(kok.transform), false);
    }

    static void Etiketler(SceneView sv)
    {
        if (kok == null) return;
        var stil = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
        foreach (var (poz, ad) in etiketler) Handles.Label(poz, ad, stil);
    }
}
#endif
