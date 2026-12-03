// ============================================================================
// DÉJÀ RUN · DRZamanCizgisi.cs
// Mekanik: Menüdeki zaman çizgisi: nokta ŞİMDİ'den +3 SN'ye akar, renk kehribardan camgöbeğine
//          döner.
// Neden:   Oyunun iki rolünü (şimdi ve +3 sn) tek bir görselle anlatmak için.
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Menüdeki zaman çizgisi: nokta ŞİMDİ'den +3 SN'ye akar, renk kehribardan camgöbeğine döner
public class DRZamanCizgisi : MonoBehaviour
{
    public RectTransform nokta;
    public Image noktaResim;
    public float genislik = 640f;
    public float sure = 3f;
    public Color basRenk = new Color(1f, 0.69f, 0.13f);
    public Color sonRenk = new Color(0.22f, 0.88f, 1f);

    void Update()
    {
        if (nokta == null) return;
        float f = (Time.unscaledTime % sure) / sure;
        nokta.anchoredPosition = new Vector2(f * genislik, nokta.anchoredPosition.y);
        if (noktaResim != null)
        {
            var c = Color.Lerp(basRenk, sonRenk, f);
            c.a = Mathf.Clamp01(Mathf.Min(f, 1f - f) * 8f);
            noktaResim.color = c;
        }
    }
}
