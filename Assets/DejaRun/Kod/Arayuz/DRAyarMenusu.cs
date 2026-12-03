// ============================================================================
// DÉJÀ RUN · DRAyarMenusu.cs
// Mekanik: Ayarlar paneli: ses, müzik, fare hassasiyeti, tam ekran, eğitim ipuçları, rekorlar.
// Neden:   Oyuncunun deneyimi kendine göre ayarlayabilmesi için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Ayarlar paneli: ses, müzik, fare hassasiyeti, tam ekran, eğitim ipuçları, rekorlar.
// Değerler bu bilgisayarda saklanır (DRTercihler / PlayerPrefs).
public class DRAyarMenusu : MonoBehaviour
{
    public Slider genelSes, muzikSes, arayuzSes, fare;
    public TMP_Text genelDeger, muzikDeger, arayuzDeger, fareDeger;
    public Button tamEkranButon, ipucuButon;
    public Image tamEkranKutu, ipucuKutu;
    public TMP_Text tamEkranDurum, ipucuDurum;
    public Sprite kutuBos, kutuTik;
    public TMP_Text rekorText;
    public Button renkKoruButon, dilButon;
    public Image renkKoruKutu;
    public TMP_Text renkKoruDurum, dilYazi;
    public Button rekorSilButon;

    static readonly Color Acik = new Color(0.22f, 0.88f, 1f);
    static readonly Color Kapali = new Color(1f, 1f, 1f, 0.35f);
    bool hazir;

    void Awake()
    {
        Bagla(genelSes, v => DRTercihler.GenelSes = v);
        Bagla(muzikSes, v => DRTercihler.MuzikSes = v);
        Bagla(arayuzSes, v => DRTercihler.ArayuzSes = v);
        Bagla(fare, v => DRTercihler.FareCarpani = v);
        if (tamEkranButon != null) tamEkranButon.onClick.AddListener(() => { DRTercihler.TamEkran = !DRTercihler.TamEkran; Yenile(); });
        if (ipucuButon != null) ipucuButon.onClick.AddListener(() => { DRTercihler.Ipuclari = !DRTercihler.Ipuclari; Yenile(); });
        if (renkKoruButon != null) renkKoruButon.onClick.AddListener(() => { DRTercihler.RenkKoru = !DRTercihler.RenkKoru; Yenile(); });
        if (dilButon != null) dilButon.onClick.AddListener(() => { DRDil.Sonraki(); Yenile(); });
        if (rekorSilButon != null) rekorSilButon.onClick.AddListener(() =>
        {
            PlayerPrefs.DeleteKey("dr_rekorSeviye");
            PlayerPrefs.DeleteKey("dr_rekorSure");
            Yenile();
        });
    }

    void Bagla(Slider s, System.Action<float> yaz)
    {
        if (s != null) s.onValueChanged.AddListener(v => { if (hazir) yaz(v); Yenile(); });
    }

    void OnEnable()
    {
        hazir = false;
        if (genelSes != null) genelSes.SetValueWithoutNotify(DRTercihler.GenelSes);
        if (muzikSes != null) muzikSes.SetValueWithoutNotify(DRTercihler.MuzikSes);
        if (arayuzSes != null) arayuzSes.SetValueWithoutNotify(DRTercihler.ArayuzSes);
        if (fare != null) fare.SetValueWithoutNotify(DRTercihler.FareCarpani);
        hazir = true;
        Yenile();
    }

    void OnDisable() => PlayerPrefs.Save();

    static string Yuzde(float v) => $"%{Mathf.RoundToInt(v * 100f)}";

    void Kutu(Image kutu, TMP_Text durum, bool acik, string ek = "")
    {
        if (kutu != null)
        {
            if (kutuTik != null) kutu.sprite = acik ? kutuTik : kutuBos;
            kutu.color = acik ? Acik : Kapali;
        }
        if (durum != null)
            durum.text = DRDil.Cevir((acik ? "<color=#39E0FF>AÇIK</color>" : "<color=#7C8696>KAPALI</color>") + ek);
    }

    void Yenile()
    {
        if (genelDeger != null) genelDeger.text = Yuzde(DRTercihler.GenelSes);
        if (muzikDeger != null) muzikDeger.text = Yuzde(DRTercihler.MuzikSes);
        if (arayuzDeger != null) arayuzDeger.text = Yuzde(DRTercihler.ArayuzSes);
        if (fareDeger != null) fareDeger.text = $"{DRTercihler.FareCarpani:0.0}x";
        Kutu(tamEkranKutu, tamEkranDurum, DRTercihler.TamEkran,
             Application.isEditor ? "  <size=75%><color=#7C8696>(build'de)</color></size>" : "");
        Kutu(ipucuKutu, ipucuDurum, DRTercihler.Ipuclari);
        Kutu(renkKoruKutu, renkKoruDurum, DRTercihler.RenkKoru, "  <size=75%><color=#7C8696>(yeni haritada)</color></size>");
        if (dilYazi != null) dilYazi.text = DRDil.Ad(DRDil.Secili);
        if (rekorText != null)
            rekorText.text = DRTercihler.RekorSeviye > 0
                ? $"Seviye <color=#FFB020><b>{DRTercihler.RekorSeviye}</b></color>     En hızlı çıkış <color=#FFB020><b>{DRTercihler.RekorSure:0.0} sn</b></color>"
                : "<color=#7C8696>Henüz rekor yok</color>";
    }
}
