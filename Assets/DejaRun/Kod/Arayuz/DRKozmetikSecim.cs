// ============================================================================
// DÉJÀ RUN · DRKozmetikSecim.cs
// Mekanik: Görünüm seçimi: fener ışığı ve işaret/yol rengi; renkler level ile açılır.
// Neden:   Kozmetik açılımlarını oyuncuya seçtirmek için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Karakter ekranındaki GÖRÜNÜM bölümü: fener ışığı ve işaret / yol rengi seçimi.
// Renkler level ile açılır (DRKozmetik).
public class DRKozmetikSecim : MonoBehaviour
{
    public Image[] fenerHalka, fenerRenk, fenerKilit;
    public Image[] isaretHalka, isaretRenk, isaretKilit;
    public TMP_Text fenerAd, isaretAd;

    float uyariBitis;
    string uyari = "";
    bool uyariFener;

    void OnEnable() { uyariBitis = 0f; Yenile(); }

    public void FenerSec(int i) => Sec(DRKozmetik.Fener, i, true);
    public void IsaretSec(int i) => Sec(DRKozmetik.Isaret, i, false);

    void Sec(DRKozmetik.Secenek[] dizi, int i, bool fener)
    {
        if (i < 0 || i >= dizi.Length) return;
        if (!DRKozmetik.Acik(dizi[i]))
        {
            uyari = $"<color=#FF4D47>KİLİTLİ</color>  ·  LV {dizi[i].lv}'de açılır";
            uyariFener = fener;
            uyariBitis = Time.unscaledTime + 2f;
            DRSes.Cal(DRSesTuru.Dur, 0.5f, 0.8f);
            Yenile();
            return;
        }
        if (fener) DRKozmetik.FenerSecili = i; else DRKozmetik.IsaretSecili = i;
        uyariBitis = 0f;
        DRSes.Cal(DRSesTuru.Topla, 0.5f, 1.3f);
        Yenile();
    }

    void Update()
    {
        if (uyariBitis > 0f && Time.unscaledTime > uyariBitis) { uyariBitis = 0f; Yenile(); }
    }

    void Yenile()
    {
        Doldur(DRKozmetik.Fener, DRKozmetik.FenerSecili, fenerHalka, fenerRenk, fenerKilit, fenerAd, true);
        Doldur(DRKozmetik.Isaret, DRKozmetik.IsaretSecili, isaretHalka, isaretRenk, isaretKilit, isaretAd, false);
    }

    void Doldur(DRKozmetik.Secenek[] dizi, int secili, Image[] halka, Image[] renk, Image[] kilit, TMP_Text ad, bool fener)
    {
        for (int i = 0; i < dizi.Length; i++)
        {
            bool acik = DRKozmetik.Acik(dizi[i]);
            var c = fener && i == 0 ? DRAyarlar.Al().fenerRengi : dizi[i].renk;
            if (renk != null && i < renk.Length && renk[i] != null)
                renk[i].color = acik ? c : new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f, 1f);
            if (halka != null && i < halka.Length && halka[i] != null)
                halka[i].color = i == secili ? Color.white : new Color(1f, 1f, 1f, 0.08f);
            if (kilit != null && i < kilit.Length && kilit[i] != null)
                kilit[i].gameObject.SetActive(!acik);
        }
        if (ad != null)
            ad.text = DRDil.Cevir(uyariBitis > 0f && uyariFener == fener ? uyari : dizi[secili].ad);
    }
}
