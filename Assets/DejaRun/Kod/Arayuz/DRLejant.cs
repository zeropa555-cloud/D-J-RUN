// ============================================================================
// DÉJÀ RUN · DRLejant.cs
// Mekanik: Harita renk açıklaması: o haritada olan her rengin ne olduğu.
// Neden:   Rehber'in haritayı hızlı okuyup Koşucu'ya doğru tarif edebilmesi için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Harita renk açıklaması: haritadaki her rengin ne olduğu (sadece bu haritada olanlar)
public class DRLejant : MonoBehaviour
{
    public Image[] renk;
    public TMP_Text[] yazi;

    float sayac;
    int sonSeed = int.MinValue;

    void OnEnable() => sonSeed = int.MinValue;

    void Update()
    {
        var o = DROyun.Ornek;
        var d = DRDunya.Ornek;
        if (o == null || d == null || !d.Kurulu) return;
        sayac -= Time.unscaledDeltaTime;
        if (sayac > 0f && sonSeed == o.Seed.Value) return;
        sayac = 1f;
        sonSeed = o.Seed.Value;

        var A = DRAyarlar.Al();
        int i = 0;
        void Ekle(Color c, string ad)
        {
            if (renk == null || i >= renk.Length) return;
            renk[i].gameObject.SetActive(true);
            renk[i].color = c;
            yazi[i].text = DRDil.Cevir(ad);
            i++;
        }
        bool rk = DRTercihler.RenkKoru;
        void Tuzak(TehlikeTuru t, string ad)
        {
            if (d.TurVar(t)) Ekle(DRDunya.IzRengi(t), rk ? $"{DRDunya.SembolYazi(t)}  {ad}" : ad);
        }
        Tuzak(TehlikeTuru.CokenZemin, "ÇÖKEN ZEMİN");
        Tuzak(TehlikeTuru.Alev, "ALEV");
        Tuzak(TehlikeTuru.Kaya, "DÜŞEN KAYA");
        Tuzak(TehlikeTuru.Diken, "DİKEN");
        Tuzak(TehlikeTuru.Bicak, "SALLANAN BIÇAK");
        Ekle(DRDunya.AktifRengi, o.BenIzleyiciyim ? "ŞU AN ÇALIŞIYOR" : $"{o.Onsezi:0} SN SONRA ÇALIŞIR");
        Ekle(new Color(0.55f, 0.85f, 1f), "DONMUŞ TUZAK");
        Ekle(A.cikisKapisi.yedekRenk, "ÇIKIŞ");
        if (d.Piller.Count > 0) Ekle(new Color(0.3f, 1f, 0.45f), "PİL");
        if (d.AnahtarVar) Ekle(new Color(1f, 0.78f, 0.2f), "ANAHTAR");
        if (d.SahteVar) Ekle(new Color(1f, 0.15f, 0.15f), "SAHTE ÇIKIŞ");
        if (d.KapiVar) Ekle(new Color(0.3f, 0.9f, 0.5f), "KAPI AÇIK / KAPALI");
        if (d.GolgeVar) Ekle(new Color(0.62f, 0.35f, 1f), "SAKLANMA KÖŞESİ");
        if (d.EkoVar) Ekle(new Color(0.45f, 0.85f, 1f), "YANKI PLAKASI");
        if (d.KayanVar) Ekle(new Color(0.7f, 0.4f, 1f), "KAYAN DUVAR");
        if (d.KorNoktaVar && !o.BenKosucuyum && !o.BenIzleyiciyim) Ekle(new Color(0.35f, 0.2f, 0.55f), "KÖR NOKTA");
        if (d.KaranlikVar) Ekle(new Color(0.5f, 0.2f, 0.9f), "KARANLIK BÖLGE");
        for (int j = i; renk != null && j < renk.Length; j++)
            if (renk[j].gameObject.activeSelf) renk[j].gameObject.SetActive(false);
    }
}
