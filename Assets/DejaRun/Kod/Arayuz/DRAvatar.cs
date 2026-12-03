// ============================================================================
// DÉJÀ RUN · DRAvatar.cs
// Mekanik: Yuvarlak profil fotoğrafı; foto yoksa simge, istenirse lobideki arkadaşın fotoğrafı.
// Neden:   Lobide iki oyuncuyu görsel olarak ayırmak için.
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Yuvarlak profil fotoğrafı. Foto yoksa simge görünür.
// arkadas = true ise lobideki arkadaşın fotoğrafını gösterir.
public class DRAvatar : MonoBehaviour
{
    public RawImage foto;
    public GameObject yedek;      // foto yokken görünen simge
    public bool arkadas;

    int surum = -1;

    void OnEnable() => surum = -1;

    void Update()
    {
        if (surum == DRFoto.Surum) return;
        surum = DRFoto.Surum;
        var t = arkadas ? DRFoto.Arkadas : DRFoto.Benim;
        if (foto != null)
        {
            foto.texture = t;
            foto.enabled = t != null;
        }
        if (yedek != null) yedek.SetActive(t == null);
    }
}
