// ============================================================================
// DÉJÀ RUN · DRZipAcici.cs
// Mekanik: Editör aracı: _Gelen klasörüne konan zip'leri Assets/DejaRun/Disaridan içine açar,
//          işlenmişleri ayırır.
// Neden:   İndirilen asset paketlerini tek tıkla doğru klasöre almak için.
// ============================================================================

#if UNITY_EDITOR
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

// DÉJÀ RUN - Proje kökündeki _Gelen klasörüne konan .zip dosyalarını
// Assets/DejaRun/Disaridan içine açar (zip içindeki klasör yapısı korunur).
// Açılan zip _Gelen/Islenmis klasörüne taşınır. Menü: DÉJÀ RUN > _Gelen Zip'lerini Aç
[InitializeOnLoad]
public static class DRZipAcici
{
    static string Kok => Path.GetDirectoryName(Application.dataPath);
    static string Gelen => Path.Combine(Kok, "_Gelen");

    static DRZipAcici() => EditorApplication.delayCall += () => Ac(false);

    [MenuItem("DÉJÀ RUN/_Gelen Zip'lerini Aç", priority = 60)]
    static void MenudenAc() => Ac(true);

    static void Ac(bool elle)
    {
        if (!Directory.Exists(Gelen))
        {
            if (elle) EditorUtility.DisplayDialog("DÉJÀ RUN", "Proje klasöründe _Gelen klasörü yok.", "Tamam");
            return;
        }
        var ziplar = Directory.GetFiles(Gelen, "*.zip");
        if (ziplar.Length == 0) return;

        string hedef = Path.Combine(Kok, DRAssetIsleyici.DISARIDAN.TrimEnd('/'));
        string islenmis = Path.Combine(Gelen, "Islenmis");
        Directory.CreateDirectory(islenmis);
        int dosya = 0;
        foreach (var zip in ziplar)
        {
            using (var arsiv = ZipFile.OpenRead(zip))
            {
                foreach (var e in arsiv.Entries)
                {
                    if (string.IsNullOrEmpty(e.Name)) continue; // klasör satırı
                    string yol = Path.GetFullPath(Path.Combine(hedef, e.FullName));
                    if (!yol.StartsWith(Path.GetFullPath(hedef))) continue; // zip dışına yazma
                    Directory.CreateDirectory(Path.GetDirectoryName(yol));
                    e.ExtractToFile(yol, true);
                    dosya++;
                }
            }
            string son = Path.Combine(islenmis, Path.GetFileName(zip));
            if (File.Exists(son)) File.Delete(son);
            File.Move(zip, son);
            Debug.Log($"[DÉJÀ RUN] {Path.GetFileName(zip)} açıldı → Disaridan/");
        }
        AssetDatabase.Refresh();
        Debug.Log($"[DÉJÀ RUN] Toplam {dosya} dosya içe aktarıldı.");
    }
}
#endif
