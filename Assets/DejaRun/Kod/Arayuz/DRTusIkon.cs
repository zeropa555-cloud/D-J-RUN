// ============================================================================
// DÉJÀ RUN · DRTusIkon.cs
// Mekanik: Klavye/fare tuş görselleri (Kenney Input Prompts, CC0); tuş atamasına göre doğru resim
//          gösterilir.
// Neden:   İpuçlarında tuşu yazı yerine tanıdık bir simgeyle göstermek için.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

// DÉJÀ RUN - Klavye / fare tuş görselleri (Kenney Input Prompts, CC0).
// Kurulum aracı Tuslar klasöründeki bütün resimleri buraya bağlar; oyun sırasında adla bulunur.
public class DRTusIkon : MonoBehaviour
{
    public Sprite[] resimler;

    static readonly Dictionary<string, Sprite> sozluk = new Dictionary<string, Sprite>();

    void Awake()
    {
        if (resimler == null) return;
        foreach (var s in resimler)
            if (s != null) sozluk[s.name] = s;
    }

    // "keyboard_f", "mouse_right" gibi; yoksa null
    public static Sprite Al(string ad) => !string.IsNullOrEmpty(ad) && sozluk.TryGetValue(ad, out var s) ? s : null;

    // Bir eylemin şu anki tuşunun resmi (tuş atamasına göre değişir)
    public static Sprite Eylem(DRAksiyon a) => Al(DRTuslar.IkonAdi(a));
}
