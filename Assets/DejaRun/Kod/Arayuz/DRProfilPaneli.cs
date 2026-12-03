// ============================================================================
// DÉJÀ RUN · DRProfilPaneli.cs
// Mekanik: Profil paneli: oyuncu adı, fotoğraf, istatistikler, başarım rozetleri.
// Neden:   İlerlemeyi oyuncuya göstermek için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Profil paneli: oyuncu adı, istatistikler, başarım rozetleri
public class DRProfilPaneli : MonoBehaviour
{
    public TMP_InputField adInput;
    public TMP_Text[] degerler;       // istatistik kartlarının değerleri (sırası aşağıda)
    public Image[] rozetIkon;
    public Image[] rozetArka;
    public TMP_Text[] rozetAd;
    public TMP_Text[] rozetAciklama;
    public Sprite kilitIkon;
    public Sprite[] basarimIkonlari;  // DRProfil.Basarimlar sırasıyla
    public TMP_Text rozetSayac;
    public Button sifirlaButon;
    [Header("Fotoğraf")]
    public TMP_Text fotoMesaj;
    public Button fotoKaldirButon;
    [Header("Level")]
    public TMP_Text levelText, rutbeText, xpText, sonrakiText;
    public RectTransform xpDolgu;

    static readonly Color Acik = new Color(1f, 0.69f, 0.13f);
    static readonly Color Kapali = new Color(1f, 1f, 1f, 0.18f);

    void Awake()
    {
        if (adInput != null) adInput.onEndEdit.AddListener(v => { DRProfil.Ad = v; adInput.SetTextWithoutNotify(DRProfil.Ad); });
        if (sifirlaButon != null) sifirlaButon.onClick.AddListener(() => { DRProfil.Sifirla(); Yenile(); });
    }

    void OnEnable() { Yenile(); if (fotoMesaj != null) fotoMesaj.text = "FOTOĞRAF EKLE"; }

    public void FotoSec()
    {
        string m = DRFoto.Sec();
        if (m == null) return; // vazgeçti
        if (fotoMesaj != null) fotoMesaj.text = DRDil.Cevir(m == "" ? "DEĞİŞTİR" : $"<color=#FF4D47>{m}</color>");
        if (m == "") DRSes.Cal(DRSesTuru.Topla, 0.8f, 1.3f);
        Yenile();
    }

    public void FotoKaldir()
    {
        DRFoto.Kaldir();
        if (fotoMesaj != null) fotoMesaj.text = DRDil.Cevir("FOTOĞRAF EKLE");
        Yenile();
    }

    public void Yenile()
    {
        if (adInput != null) adInput.SetTextWithoutNotify(DRProfil.Ad);
        bool foto = DRFoto.Benim != null;
        if (fotoKaldirButon != null) fotoKaldirButon.gameObject.SetActive(foto);
        if (fotoMesaj != null && foto && fotoMesaj.text == DRDil.Cevir("FOTOĞRAF EKLE")) fotoMesaj.text = DRDil.Cevir("DEĞİŞTİR");
        int xp = DRProfil.XP;
        int lv = DRProfil.LevelHesapla(xp, out int ilerleme, out int gereken);
        if (levelText != null) levelText.text = lv.ToString();
        if (rutbeText != null) rutbeText.text = DRDil.Cevir(DRProfil.Rutbe(lv));
        if (xpText != null) xpText.text = DRDil.Cevir(gereken > 0 ? $"{ilerleme} / {gereken} XP" : "MAKS LEVEL");
        if (xpDolgu != null) xpDolgu.anchorMax = new Vector2(DRProfil.Oran(xp), xpDolgu.anchorMax.y);
        if (sonrakiText != null)
        {
            int r = DRProfil.SonrakiRutbeLv(lv);
            string kar = "";
            for (int i = 0; i < DRYerel.KarakterSayisi; i++)
                if (DRProfil.KarakterLeveli(i) > lv) { kar = $"{DRYerel.KarakterAdi(i)}: LV {DRProfil.KarakterLeveli(i)}"; break; }
            sonrakiText.text = (r > 0 ? $"SONRAKİ RÜTBE: {DRProfil.Rutbe(r)} (LV {r})" : "EN YÜKSEK RÜTBE") +
                               (kar != "" ? $"   ·   {kar}" : "");
        }
        string[] d =
        {
            DRProfil.Oyun.ToString(),
            DRProfil.Tur.ToString(),
            DRProfil.Kacis.ToString(),
            DRProfil.Olum.ToString(),
            DRTercihler.RekorSeviye > 0 ? DRTercihler.RekorSeviye.ToString() : "—",
            DRTercihler.RekorSure > 0f ? $"{DRTercihler.RekorSure:0.0} sn" : "—",
            $"{DRProfil.KosucuTur} / {DRProfil.RehberTur}",
            DRProfil.SureYazisi(DRProfil.Sure),
            DRProfil.EnCokOldugun(),
        };
        for (int i = 0; i < degerler.Length && i < d.Length; i++) if (degerler[i] != null) degerler[i].text = DRDil.Cevir(d[i]);

        var b = DRProfil.Basarimlar;
        for (int i = 0; i < b.Length; i++)
        {
            bool acik = DRProfil.Acik(b[i].id);
            if (i < rozetIkon.Length && rozetIkon[i] != null)
            {
                rozetIkon[i].sprite = acik && basarimIkonlari != null && i < basarimIkonlari.Length ? basarimIkonlari[i] : kilitIkon;
                rozetIkon[i].color = acik ? Acik : Kapali;
            }
            if (i < rozetArka.Length && rozetArka[i] != null)
                rozetArka[i].color = acik ? new Color(1f, 0.69f, 0.13f, 0.16f) : new Color(1f, 1f, 1f, 0.05f);
            if (i < rozetAd.Length && rozetAd[i] != null)
            {
                rozetAd[i].text = DRDil.Cevir(b[i].ad);
                rozetAd[i].color = acik ? Color.white : new Color(1f, 1f, 1f, 0.45f);
            }
            if (i < rozetAciklama.Length && rozetAciklama[i] != null) rozetAciklama[i].text = DRDil.Cevir(b[i].aciklama);
        }
        if (rozetSayac != null) rozetSayac.text = $"{DRProfil.AcikSayisi} / {b.Length}";
    }
}
