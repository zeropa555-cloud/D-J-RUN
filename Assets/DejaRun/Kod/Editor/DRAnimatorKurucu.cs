// ============================================================================
// DÉJÀ RUN · DRAnimatorKurucu.cs
// Mekanik: Koşucu için Animator Controller'ı otomatik kurar: Bekle ↔ Koş (Hız parametresi), Ölüm ve
//          Zafer tetikleyicileri.
// Neden:   Animasyon klipleri değiştikçe controller'ı elle yeniden kurmamak için.
// ============================================================================

#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// DÉJÀ RUN - Koşucu için Animator Controller'ı otomatik kurar
// Durumlar: Bekle <-> Kos (Hiz parametresi), herhangi bir durumdan -> Olum / Zafer (tetikleyici)
// DRYerel bu parametreleri kullanıyor: "Hiz" (float 0..1), "Olum" (trigger), "Zafer" (trigger)
public static class DRAnimatorKurucu
{
    public const string YOL = DRKurulum.KOK + "/Animatorler/KosucuAnimator.controller";

    static readonly string[] Bekleme = { "idle", "bekle", "breath", "stand" };
    static readonly string[] Kosma = { "run", "sprint", "jog", "kos", "koş" };
    static readonly string[] Yurume = { "walk", "yuru", "yürü" };
    static readonly string[] Olum = { "death", "die", "dying", "dead", "olum", "ölüm", "fall" };
    static readonly string[] Zafer = { "victory", "win", "cheer", "dance", "celebrat", "zafer", "happy" };

    // Disaridan klasöründeki bütün animasyon klipleri
    public static List<AnimationClip> TumKlipler()
    {
        var liste = new List<AnimationClip>();
        if (!AssetDatabase.IsValidFolder(DRAssetIsleyici.DISARIDAN.TrimEnd('/'))) return liste;
        foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { DRAssetIsleyici.DISARIDAN.TrimEnd('/') }))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            foreach (var k in AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>())
                if (!k.name.StartsWith("__preview__") && !liste.Contains(k)) liste.Add(k);
        }
        return liste;
    }

    // Önce adı tam eşleşen klip ("CharacterArmature|Idle" -> "idle"), yoksa adında geçen
    static AnimationClip Bul(List<AnimationClip> klipler, string[] kelimeler)
    {
        foreach (var k in klipler)
        {
            string kisa = k.name.Substring(k.name.LastIndexOf('|') + 1).ToLowerInvariant();
            if (kelimeler.Any(w => kisa == w)) return k;
        }
        foreach (var k in klipler)
        {
            string ad = (k.name + " " + System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(k))).ToLowerInvariant();
            if (kelimeler.Any(w => ad.Contains(w))) return k;
        }
        return null;
    }

    // Boş olan animasyon alanlarını klip isimlerine bakarak doldurur
    public static int OtomatikBul(DRAyarlar a)
    {
        var klipler = TumKlipler();
        int n = 0;
        Undo.RecordObject(a, "Animasyonları bul");
        if (a.animBekleme == null && (a.animBekleme = Bul(klipler, Bekleme)) != null) n++;
        if (a.animKosma == null && (a.animKosma = Bul(klipler, Kosma) ?? Bul(klipler, Yurume)) != null) n++;
        if (a.animOlum == null && (a.animOlum = Bul(klipler, Olum)) != null) n++;
        if (a.animZafer == null && (a.animZafer = Bul(klipler, Zafer)) != null) n++;
        EditorUtility.SetDirty(a);
        return n;
    }

    public static bool DonguYap(AnimationClip k)
    {
        if (k == null || k.isLooping) return false;
        string yol = AssetDatabase.GetAssetPath(k);
        if (!(AssetImporter.GetAtPath(yol) is ModelImporter mi)) return false;
        var klipler = mi.clipAnimations;
        if (klipler == null || klipler.Length == 0) klipler = mi.defaultClipAnimations;
        bool bulundu = false;
        foreach (var c in klipler)
        {
            if (c.name != k.name && c.takeName != k.name) continue;
            c.loopTime = true;
            c.loopPose = true;
            bulundu = true;
        }
        if (!bulundu) return false;
        mi.clipAnimations = klipler;
        mi.SaveAndReimport();
        Debug.Log($"[DÉJÀ RUN] '{k.name}' animasyonu döngüye alındı.");
        return true;
    }

    // Yeniden içe aktarınca klip nesnesi yenilenir: aynı isimli klibi tekrar yükle
    static AnimationClip DonguYapVeYenile(AnimationClip k)
    {
        if (k == null) return null;
        string yol = AssetDatabase.GetAssetPath(k);
        string ad = k.name;
        if (!DonguYap(k)) return k;
        var yeni = AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>().FirstOrDefault(c => c.name == ad);
        return yeni != null ? yeni : k;
    }

    public static AnimatorController Olustur(DRAyarlar a)
    {
        if (a.animBekleme == null && a.animKosma == null)
        {
            EditorUtility.DisplayDialog("DÉJÀ RUN", "En azından Bekleme ya da Koşma animasyonu gerekli.\n" +
                "Animasyon FBX'lerini Disaridan/Animasyonlar klasörüne koy, sonra 'Otomatik Bul'a bas.", "Tamam");
            return null;
        }

        // Bekleme ve koşma sürekli dönmeli: döngüsü kapalıysa aç (yoksa bir kere oynayıp donar)
        a.animBekleme = DonguYapVeYenile(a.animBekleme);
        a.animKosma = DonguYapVeYenile(a.animKosma);

        DRKurulum.KlasorYap(DRKurulum.KOK + "/Animatorler");
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(YOL) != null) AssetDatabase.DeleteAsset(YOL);

        var ac = AnimatorController.CreateAnimatorControllerAtPath(YOL);
        ac.AddParameter("Hiz", AnimatorControllerParameterType.Float);
        ac.AddParameter("Olum", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Zafer", AnimatorControllerParameterType.Trigger);

        var sm = ac.layers[0].stateMachine;
        var bekle = sm.AddState("Bekle", new Vector3(300, 0, 0));
        bekle.motion = a.animBekleme != null ? a.animBekleme : a.animKosma;
        sm.defaultState = bekle;

        if (a.animKosma != null)
        {
            var kos = sm.AddState("Kos", new Vector3(300, 120, 0));
            kos.motion = a.animKosma;

            var git = bekle.AddTransition(kos);
            git.hasExitTime = false;
            git.duration = 0.1f;
            git.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Hiz");

            var don = kos.AddTransition(bekle);
            don.hasExitTime = false;
            don.duration = 0.15f;
            don.AddCondition(AnimatorConditionMode.Less, 0.1f, "Hiz");
        }

        if (a.animOlum != null)
        {
            var olum = sm.AddState("Olum", new Vector3(600, 0, 0));
            olum.motion = a.animOlum;
            var t = sm.AddAnyStateTransition(olum);
            t.hasExitTime = false;
            t.duration = 0.1f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Olum");
        }

        if (a.animZafer != null)
        {
            var zafer = sm.AddState("Zafer", new Vector3(600, 120, 0));
            zafer.motion = a.animZafer;
            var t = sm.AddAnyStateTransition(zafer);
            t.hasExitTime = false;
            t.duration = 0.15f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, "Zafer");
        }

        Undo.RecordObject(a, "Animator oluştur");
        a.kosucuAnimator = ac;
        EditorUtility.SetDirty(a);
        AssetDatabase.SaveAssets();
        Debug.Log("[DÉJÀ RUN] Koşucu animator'ü oluşturuldu: " + YOL);
        return ac;
    }
}
#endif
