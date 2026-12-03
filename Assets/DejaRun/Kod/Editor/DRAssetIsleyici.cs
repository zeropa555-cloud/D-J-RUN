// ============================================================================
// DÉJÀ RUN · DRAssetIsleyici.cs
// Mekanik: İçe aktarma kuralları: Disaridan klasörüne gelen karakterlere Humanoid rig,
//          animasyonlara döngü, dokulara normal map gibi ayarları otomatik verir.
// Neden:   İnternetten gelen her model için aynı ayarları elle tekrar yapmamak için.
// ============================================================================

#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

// DÉJÀ RUN - İnternetten gelen dosyaları içe aktarılırken otomatik ayarlar
// Sadece Assets/DejaRun/Disaridan altındaki dosyalara dokunur:
//  Karakterler/   -> Humanoid rig, avatar oluşturulur
//  Animasyonlar/  -> Humanoid rig, idle/run/walk... isimliler döngü (loop) yapılır
//  Modeller/      -> malzemeler modelin içinden çıkarılır
//  Dokular/       -> adında normal geçenler Normal Map
//  Sesler/        -> mono, küçük boyut
//  Muzik/         -> streaming
//  .mat dosyaları -> pembe görünen (eski Standard shader) malzemeler URP'ye çevrilir
public class DRAssetIsleyici : AssetPostprocessor
{
    public const string DISARIDAN = "Assets/DejaRun/Disaridan/";

    static readonly string[] DonguKelimeleri =
        { "idle", "run", "walk", "jog", "sprint", "loop", "bekle", "kos", "koş", "yuru", "yürü", "breath" };

    bool Bizim => assetPath.StartsWith(DISARIDAN);
    bool Klasor(string ad) => assetPath.StartsWith(DISARIDAN + ad + "/");

    // ---------------------------------------------------------------- modeller
    void OnPreprocessModel()
    {
        if (!Bizim) return;
        var mi = (ModelImporter)assetImporter;
        if (!mi.importSettingsMissing) return; // sadece ilk içe aktarmada: sonradan elle değiştirdiğin ayar ezilmesin

        if (Klasor("Karakterler") || Klasor("Animasyonlar"))
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
        if (Klasor("Animasyonlar"))
        {
            mi.importAnimation = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None; // animasyon dosyasında malzeme gereksiz
        }
        if (Klasor("Modeller"))
        {
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
        }
    }

    void OnPreprocessAnimation()
    {
        if (!Bizim) return;
        var mi = (ModelImporter)assetImporter;
        if (!mi.importSettingsMissing) return;
        KlipleriAyarla(mi, assetPath);
    }

    // idle / run / walk gibi isimli klipleri döngüye alır, karakter animasyonla kayıp gitmesin diye kökü kilitler
    public static void KlipleriAyarla(ModelImporter mi, string yol)
    {
        var klipler = mi.clipAnimations;
        if (klipler == null || klipler.Length == 0) klipler = mi.defaultClipAnimations;
        if (klipler == null || klipler.Length == 0) return;
        string dosyaAdi = Path.GetFileNameWithoutExtension(yol).ToLowerInvariant();
        foreach (var k in klipler)
        {
            string ad = (k.name + " " + dosyaAdi).ToLowerInvariant();
            if (DonguKelimeleri.Any(w => ad.Contains(w)))
            {
                k.loopTime = true;
                k.loopPose = true;
            }
            k.lockRootPositionXZ = true;
            k.keepOriginalPositionXZ = true;
            k.lockRootRotation = true;
            k.keepOriginalOrientation = true;
            k.lockRootHeightY = true;
            k.keepOriginalPositionY = true;
        }
        mi.clipAnimations = klipler;
    }

    // ---------------------------------------------------------------- model malzemeleri
    // URP kendi malzeme ayarını yaptıktan sonra çalışsın
    public override int GetPostprocessOrder() => 100;

    // Bazı FBX'lerde doku yolu yazmaz, sadece malzeme adı vardır (ör. "Rogue_Texture").
    // Aynı adda bir resim modelin klasöründe (ya da Textures / Dokular klasöründe) varsa onu takar.
    void OnPreprocessMaterialDescription(MaterialDescription aciklama, Material malzeme, AnimationClip[] animasyonlar)
    {
        if (!Bizim) return;
        if (malzeme.HasProperty("_BaseMap") && malzeme.GetTexture("_BaseMap") != null) return;
        if (malzeme.HasProperty("_MainTex") && malzeme.GetTexture("_MainTex") != null) return;

        string dokuYolu = DokuBul(Path.GetDirectoryName(assetPath).Replace('\\', '/'), aciklama.materialName);
        if (dokuYolu == null) return;
        context.DependsOnSourceAsset(dokuYolu);
        var doku = AssetDatabase.LoadAssetAtPath<Texture2D>(dokuYolu);
        if (doku == null) return;

        if (malzeme.HasProperty("_BaseMap")) malzeme.SetTexture("_BaseMap", doku);
        if (malzeme.HasProperty("_MainTex")) malzeme.SetTexture("_MainTex", doku);
        if (malzeme.HasProperty("_BaseColor")) malzeme.SetColor("_BaseColor", Color.white);
        if (malzeme.HasProperty("_Color")) malzeme.SetColor("_Color", Color.white);
    }

    static string DokuBul(string klasor, string malzemeAdi)
    {
        if (string.IsNullOrEmpty(malzemeAdi)) return null;
        var klasorler = new[] { klasor, klasor + "/Textures", klasor + "/Dokular", DISARIDAN + "Dokular" }
            .Where(AssetDatabase.IsValidFolder).Distinct().ToArray();
        if (klasorler.Length == 0) return null;

        var yollar = AssetDatabase.FindAssets("t:Texture2D", klasorler).Select(AssetDatabase.GUIDToAssetPath).ToList();
        string aranan = malzemeAdi.ToLowerInvariant();
        string tam = yollar.FirstOrDefault(y => Path.GetFileNameWithoutExtension(y).ToLowerInvariant() == aranan);
        if (tam != null) return tam;
        string kok = aranan.Split('_', ' ', '.')[0];
        var adaylar = yollar.Where(y => Path.GetFileNameWithoutExtension(y).ToLowerInvariant().StartsWith(kok)).ToList();
        return adaylar.Count == 1 ? adaylar[0] : null;
    }

    // Dokusu boş kalan malzemeler için aynı adlı resmi bulup kalıcı bir .mat dosyası yapar ve modele eşler.
    // (Eşleme modelin .meta dosyasında durur, yeniden içe aktarmada kaybolmaz.)
    [MenuItem("DÉJÀ RUN/Dışarıdan Gelenleri Yeniden İşle", priority = 4)]
    static void HepsiniYenidenIsle()
    {
        string kok = DISARIDAN.TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(kok)) return;
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { kok }))
        {
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            n++;
        }
        Debug.Log($"[DÉJÀ RUN] {n} model yeniden işlendi (doku, iskelet, animasyon ayarları kontrol edildi).");
    }

    static bool MalzemeleriKaliciBagla(string yol)
    {
        if (!(AssetImporter.GetAtPath(yol) is ModelImporter mi)) return false;
        string klasor = Path.GetDirectoryName(yol).Replace('\\', '/');
        var mevcut = mi.GetExternalObjectMap();
        bool degisti = false;
        foreach (var m in AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Material>())
        {
            var kimlik = new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name);
            if (mevcut.ContainsKey(kimlik)) continue;
            string dokuYolu = DokuBul(klasor, m.name);
            if (dokuYolu == null) continue;

            string matYolu = $"{klasor}/{m.name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matYolu);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader != null ? shader : m.shader);
                AssetDatabase.CreateAsset(mat, matYolu);
            }
            var doku = AssetDatabase.LoadAssetAtPath<Texture2D>(dokuYolu);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", doku);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", doku);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
            EditorUtility.SetDirty(mat);
            mi.AddRemap(kimlik, mat);
            degisti = true;
            Debug.Log($"[DÉJÀ RUN] {Path.GetFileName(yol)}: '{m.name}' malzemesine {Path.GetFileName(dokuYolu)} kalıcı olarak bağlandı.");
        }
        if (!degisti) return false;
        AssetDatabase.SaveAssets();
        mi.SaveAndReimport();
        return true;
    }

    // ---------------------------------------------------------------- dokular
    void OnPreprocessTexture()
    {
        if (!Bizim) return;
        var ti = (TextureImporter)assetImporter;
        if (!ti.importSettingsMissing) return;
        string ad = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
        if (ad.Contains("normal") || ad.EndsWith("_n") || ad.EndsWith("_nrm") || ad.Contains("_normal"))
            ti.textureType = TextureImporterType.NormalMap;
        ti.maxTextureSize = Mathf.Min(ti.maxTextureSize, 2048);

        // Arayuz klasörü: simge / buton / panel resimleri -> UI Sprite
        if (Klasor("Arayuz"))
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.maxTextureSize = 512;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }

    // ---------------------------------------------------------------- sesler
    void OnPreprocessAudio()
    {
        if (!Bizim) return;
        var ai = (AudioImporter)assetImporter;
        if (!ai.importSettingsMissing) return;
        var s = ai.defaultSampleSettings;
        if (Klasor("Muzik"))
        {
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.6f;
        }
        else
        {
            ai.forceToMono = true;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
        }
        ai.defaultSampleSettings = s;
    }

    // ---------------------------------------------------------------- arayüz sesleri
    // Disaridan/Sesler/Arayuz içindeki seslerden: üzerine gelme = rollover, tıklama = click, geri = switch
    public static void ArayuzSesleriniBagla()
    {
        var a = AssetDatabase.LoadAssetAtPath<DRAyarlar>(DRKurulum.AYAR_YOLU);
        const string klasor = DISARIDAN + "Sesler/Arayuz";
        if (a == null || !AssetDatabase.IsValidFolder(klasor)) return;
        AudioClip Bul(string ad)
        {
            foreach (var g in AssetDatabase.FindAssets(ad + " t:AudioClip", new[] { klasor }))
            {
                var yol = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileNameWithoutExtension(yol) == ad) return AssetDatabase.LoadAssetAtPath<AudioClip>(yol);
            }
            return null;
        }
        int n = 0;
        if (a.sesUstunde == null && (a.sesUstunde = Bul("rollover2")) != null) n++;
        if (a.sesTik == null && (a.sesTik = Bul("click1")) != null) n++;
        if (a.sesGeri == null && (a.sesGeri = Bul("switch7")) != null) n++;
        if (n == 0) return;
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssets();
        Debug.Log($"[DÉJÀ RUN] {n} arayüz sesi ayarlara bağlandı (Ayarlar > Arayüz sesleri'nden değiştirebilirsin).");
    }

    // ---------------------------------------------------------------- içe aktarma bitince
    static readonly string[] ModelUzantilari = { ".fbx", ".obj", ".blend", ".dae", ".3ds", ".prefab" };

    static void OnPostprocessAllAssets(string[] eklenen, string[] silinen, string[] tasinan, string[] eskiYerler)
    {
        var gelenler = eklenen.Concat(tasinan).Where(y => y.StartsWith(DISARIDAN)).Distinct().ToList();
        if (gelenler.Count == 0) return;

        var modeller = gelenler.Where(y => ModelUzantilari.Any(u => y.ToLowerInvariant().EndsWith(u))).ToList();
        if (modeller.Count > 0)
        {
            EditorApplication.delayCall += () =>
            {
                foreach (var yol in modeller)
                {
                    if (HumanoidUymadiysaGenericYap(yol)) continue; // yeniden içe aktarılacak, sonra tekrar buraya gelir
                    if (MalzemeleriKaliciBagla(yol)) continue;        // malzeme eşlendi, yeniden içe aktarılıyor
                    OtomatikYuva(yol);
                }
            };
        }

        // Doku sonradan geldiyse aynı klasördeki modelleri yeniden içe aktar: dokusunu bulsun (beyaz kalmasın)
        var dokular = gelenler.Where(y => DokuUzantilari.Any(u => y.ToLowerInvariant().EndsWith(u))).ToList();
        if (dokular.Count > 0)
            EditorApplication.delayCall += () => ModelleriTazele(dokular);

        // Arayüz sesleri geldiyse boş ses yuvalarını doldur
        if (gelenler.Any(y => y.StartsWith(DISARIDAN + "Sesler/Arayuz/")))
            EditorApplication.delayCall += ArayuzSesleriniBagla;

        var maller = gelenler.Where(y => y.EndsWith(".mat")).ToList();
        if (maller.Count == 0) return;

        EditorApplication.delayCall += () =>
        {
            int n = 0;
            foreach (var yol in maller)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
                if (m != null && URPCevirici.Cevir(m)) n++;
            }
            if (n > 0)
            {
                AssetDatabase.SaveAssets();
                Debug.Log($"[DÉJÀ RUN] {n} malzeme URP'ye çevrildi (pembe görünmesin diye).");
            }
        };
    }

    static readonly string[] DokuUzantilari = { ".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".tiff" };

    static void ModelleriTazele(List<string> dokular)
    {
        var klasorler = new HashSet<string>();
        foreach (var d in dokular)
        {
            string k = Path.GetDirectoryName(d).Replace('\\', '/');
            klasorler.Add(k);
            string ust = Path.GetDirectoryName(k)?.Replace('\\', '/'); // doku "Textures" alt klasöründeyse
            if (!string.IsNullOrEmpty(ust) && ust.StartsWith(DISARIDAN.TrimEnd('/'))) klasorler.Add(ust);
        }
        foreach (var k in klasorler)
        {
            if (!AssetDatabase.IsValidFolder(k)) continue;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { k }))
            {
                string y = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetDirectoryName(y).Replace('\\', '/') != k) continue;
                AssetDatabase.ImportAsset(y, ImportAssetOptions.ForceUpdate);
                Debug.Log($"[DÉJÀ RUN] {Path.GetFileName(y)} dokuları için yeniden içe aktarıldı.");
            }
        }
    }

    // Humanoid avatar oluşmadıysa (iskelet uymadı) modeli Generic yap: kendi animasyonları yine çalışır
    static bool HumanoidUymadiysaGenericYap(string yol)
    {
        if (!(AssetImporter.GetAtPath(yol) is ModelImporter mi)) return false;
        if (mi.animationType != ModelImporterAnimationType.Human) return false;
        var avatar = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Avatar>().FirstOrDefault();
        if (avatar != null && avatar.isValid && avatar.isHuman) return false;

        Debug.Log($"[DÉJÀ RUN] {Path.GetFileName(yol)}: iskelet Humanoid'e uymadı, Generic yapılıyor (kendi animasyonları çalışır).");
        mi.animationType = ModelImporterAnimationType.Generic;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        KlipleriAyarla(mi, yol); // tür değişince Unity klip ayarlarını sıfırlıyor: döngüleri tekrar aç
        mi.SaveAndReimport();
        return true;
    }

    // Dosya adına / klasörüne bakarak modeli oyundaki yuvaya takar (yuva boşsa)
    static readonly (string alan, string[] kelimeler)[] YuvaKelimeleri =
    {
        ("kosucu", new[] { "kosucu", "koşucu", "runner", "player", "oyuncu" }),
        ("diken", new[] { "diken", "spike" }),
        ("mesale", new[] { "mesale", "meşale", "torch" }),
        ("duvar", new[] { "duvar", "wall" }),
        ("zemin", new[] { "zemin", "floor", "tile", "ground" }),
        ("kaya", new[] { "kaya", "rock", "boulder", "stone", "tas", "taş" }),
        ("alev", new[] { "alev", "fire", "flame", "ates", "ateş" }),
        ("cikisKapisi", new[] { "cikis", "çıkış", "exit", "door", "portal", "kapi", "kapı" }),
        ("baslangicNoktasi", new[] { "baslangic", "başlangıç", "start", "spawn" }),
    };

    static void OtomatikYuva(string yol)
    {
        var a = AssetDatabase.LoadAssetAtPath<DRAyarlar>(DRKurulum.AYAR_YOLU);
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (a == null || go == null) return;
        if (go.GetComponentsInChildren<Renderer>(true).Length == 0) return; // sadece animasyon dosyası

        string ad = Path.GetFileNameWithoutExtension(yol).ToLowerInvariant();
        string alan = yol.StartsWith(DISARIDAN + "Karakterler/") ? "kosucu"
                    : YuvaKelimeleri.FirstOrDefault(y => y.kelimeler.Any(k => ad.Contains(k))).alan;
        if (alan == null) return;

        var so = new SerializedObject(a);
        var p = so.FindProperty(alan);
        var model = p.FindPropertyRelative("model");
        if (model.objectReferenceValue != null)
        {
            // Koşucu yuvası doluysa yeni karakteri lobide seçilebilecekler listesine ekle
            if (alan == "kosucu" && model.objectReferenceValue != go)
            {
                var liste = so.FindProperty("karakterler");
                for (int i = 0; i < liste.arraySize; i++)
                    if (liste.GetArrayElementAtIndex(i).objectReferenceValue == go) return;
                liste.arraySize++;
                liste.GetArrayElementAtIndex(liste.arraySize - 1).objectReferenceValue = go;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[DÉJÀ RUN] {go.name} → lobide seçilebilir karakter olarak eklendi.");
            }
            return; // dolu yuvayı ezme
        }
        model.objectReferenceValue = go;
        p.FindPropertyRelative("olcekModu").enumValueIndex = (int)DROlcekModu.Otomatik;
        if (alan == "duvar" || alan == "zemin")
        {
            // Duvar ve zemin kareyi tam doldurmalı (aralarında boşluk kalmasın)
            p.FindPropertyRelative("olcekModu").enumValueIndex = (int)DROlcekModu.Esnet;
        }
        else if (alan == "cikisKapisi")
        {
            // Kapı / kemer karenin içine sığsın
            p.FindPropertyRelative("hedefBoyut").vector3Value = new Vector3(2f, 2.4f, 2f);
        }
        if (alan == "kosucu")
        {
            // Karakter: sadece boyuna göre ölçekle (kollar / silah enini bozmasın)
            var hb = p.FindPropertyRelative("hedefBoyut");
            hb.vector3Value = new Vector3(0f, hb.vector3Value.y > 0f ? hb.vector3Value.y : 1.8f, 0f);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        Debug.Log($"[DÉJÀ RUN] {go.name} → '{alan}' yuvasına otomatik takıldı. (DÉJÀ RUN > Asset Kontrol'den değiştirebilirsin)");

        if (alan == "kosucu" && a.kosucuAnimator == null)
        {
            DRAnimatorKurucu.OtomatikBul(a);
            if (a.animBekleme != null || a.animKosma != null) DRAnimatorKurucu.Olustur(a);
        }
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssets();
    }
}

// Eski (Built-in) malzemeleri URP Lit'e çevirir
public static class URPCevirici
{
    public static bool PembeMi(Material m)
    {
        if (m == null) return false;
        var s = m.shader;
        if (s == null || !s.isSupported) return true;
        string ad = s.name;
        return ad == "Hidden/InternalErrorShader" || ad == "Standard" || ad == "Standard (Specular setup)" ||
               ad.StartsWith("Legacy Shaders/") || ad.StartsWith("Mobile/");
    }

    public static bool Cevir(Material m)
    {
        if (!PembeMi(m)) return false;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return false;

        // Eski değerleri al
        Texture ana = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
        Color renk = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
        Texture normal = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
        Texture isik = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
        Color isikRenk = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        float parlaklik = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.3f;
        float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
        Vector2 tekrar = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one;
        bool seffaf = m.renderQueue >= 3000;

        Undo.RecordObject(m, "URP'ye çevir");
        m.shader = lit;
        if (ana != null) { m.SetTexture("_BaseMap", ana); m.SetTextureScale("_BaseMap", tekrar); }
        m.SetColor("_BaseColor", renk);
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        if (isik != null || isikRenk.maxColorComponent > 0.01f)
        {
            if (isik != null) m.SetTexture("_EmissionMap", isik);
            m.SetColor("_EmissionColor", isikRenk);
            m.EnableKeyword("_EMISSION");
        }
        m.SetFloat("_Smoothness", parlaklik);
        m.SetFloat("_Metallic", metal);
        if (seffaf)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3000;
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        EditorUtility.SetDirty(m);
        return true;
    }

    // Bir modelin / prefab'ın kullandığı bütün malzemeler
    public static List<Material> Malzemeleri(GameObject go)
    {
        var liste = new List<Material>();
        if (go == null) return liste;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m != null && !liste.Contains(m)) liste.Add(m);
        return liste;
    }
}
#endif
