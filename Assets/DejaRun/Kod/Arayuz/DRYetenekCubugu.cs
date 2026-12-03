// ============================================================================
// DÉJÀ RUN · DRYetenekCubugu.cs
// Mekanik: HUD yetenek çubuğu: her yetenek için tuş resmi, ad, kalan hak / maliyet / bekleme.
// Neden:   Oyuncu hangi yeteneği ne zaman kullanabileceğini bir bakışta görsün diye.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - HUD yetenek çubuğu: her yetenek için tuş resmi + ad + kalan hak / maliyet / bekleme.
// Doldurmayı DRArayuz yapar (rolüne göre koşucu ya da Rehber yetenekleri).
public class DRYetenekCubugu : MonoBehaviour
{
    public CanvasGroup[] yuva;
    public Image[] ikon1, ikon2;
    public TMP_Text[] adYazi, degerYazi;
    public Image[] dolum;      // bekleme çubuğu (anchorMax.x)
    public Image[] serit;      // üstte renkli ince şerit

    int kullanilan;

    public void Basla() => kullanilan = 0;

    // ikon: "keyboard_f" gibi resim adı (boşsa gizlenir); bekleme 0..1 (1 = hazır)
    public void Ekle(string i1, string i2, string ad, string deger, bool aktif, Color renk, float hazirlik = 1f)
    {
        int i = kullanilan++;
        if (yuva == null || i >= yuva.Length) return;
        if (!yuva[i].gameObject.activeSelf) yuva[i].gameObject.SetActive(true);
        Resim(ikon1[i], i1);
        Resim(ikon2[i], i2);
        ad = DRDil.Cevir(ad);
        if (adYazi[i].text != ad) adYazi[i].text = ad;
        deger = DRDil.Cevir(deger);
        if (degerYazi[i].text != deger) degerYazi[i].text = deger;
        degerYazi[i].color = aktif ? renk : new Color(0.49f, 0.53f, 0.59f);
        yuva[i].alpha = Mathf.MoveTowards(yuva[i].alpha, aktif ? 1f : 0.45f, Time.unscaledDeltaTime * 4f);
        if (serit[i] != null) serit[i].color = new Color(renk.r, renk.g, renk.b, aktif ? 0.9f : 0.3f);
        if (dolum[i] != null)
        {
            var rt = dolum[i].rectTransform;
            rt.anchorMax = new Vector2(Mathf.Clamp01(hazirlik), rt.anchorMax.y);
            dolum[i].color = new Color(renk.r, renk.g, renk.b, hazirlik < 1f ? 0.55f : 0f);
        }
    }

    public void Bitir()
    {
        if (yuva == null) return;
        for (int i = kullanilan; i < yuva.Length; i++)
            if (yuva[i].gameObject.activeSelf) yuva[i].gameObject.SetActive(false);
    }

    public void Gizle()
    {
        Basla();
        Bitir();
    }

    static void Resim(Image img, string ad)
    {
        if (img == null) return;
        var s = DRTusIkon.Al(ad);
        bool goster = s != null;
        if (img.gameObject.activeSelf != goster) img.gameObject.SetActive(goster);
        if (goster && img.sprite != s) img.sprite = s;
    }
}
