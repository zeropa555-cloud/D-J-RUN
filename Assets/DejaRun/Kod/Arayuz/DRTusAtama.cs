// ============================================================================
// DÉJÀ RUN · DRTusAtama.cs
// Mekanik: Ayarlar > TUŞLAR: bir eyleme tıkla, yeni tuşa bas; ESC = vazgeç.
// Neden:   Farklı klavye düzenleri ve erişilebilirlik için tuşları değiştirilebilir yapmak.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// DÉJÀ RUN - Ayarlar > TUŞLAR penceresi. Bir eyleme tıkla, yeni tuşa bas. ESC = vazgeç.
public class DRTusAtama : MonoBehaviour
{
    public GameObject pencere;
    public TMP_Text[] tusYazi;       // DRAksiyon sırasıyla
    public Image[] tusIkon;          // tuşun Kenney resmi
    public Image[] satirArka;
    public TMP_Text bilgi;

    int bekleyen = -1;
    float acilis;

    static readonly Color Normal = new Color(1f, 1f, 1f, 0.06f);
    static readonly Color Bekliyor = new Color(1f, 0.69f, 0.13f, 0.28f);

    public void Ac()
    {
        if (pencere != null) pencere.SetActive(true);
        bekleyen = -1;
        Yenile();
    }

    public void Kapat()
    {
        bekleyen = -1;
        DRTuslar.Dinliyor = false;
        if (pencere != null) pencere.SetActive(false);
    }

    public void Sec(int i)
    {
        bekleyen = i;
        acilis = Time.unscaledTime;
        DRTuslar.Dinliyor = true;
        Yenile();
    }

    public void Varsayilan()
    {
        DRTuslar.Varsayilana();
        bekleyen = -1;
        DRTuslar.Dinliyor = false;
        Yenile();
    }

    void OnDisable()
    {
        bekleyen = -1;
        DRTuslar.Dinliyor = false;
        if (pencere != null) pencere.SetActive(false);
    }

    void Update()
    {
        if (pencere == null || !pencere.activeSelf || bekleyen < 0) return;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return;
        if (Time.unscaledTime - acilis < 0.1f) return; // tıklama karesinde hemen yakalamasın
        if (k.escapeKey.wasPressedThisFrame)
        {
            bekleyen = -1;
            DRTuslar.Dinliyor = false;
            Yenile();
            return;
        }
        var t = DRTuslar.BasilanTus();
        if (t == Key.None) return;
        DRTuslar.Ata((DRAksiyon)bekleyen, t);
        bekleyen = -1;
        DRTuslar.Dinliyor = false;
        DRSes.Cal(DRSesTuru.Topla, 0.5f, 1.4f);
        Yenile();
#endif
    }

    void Yenile()
    {
        for (int i = 0; i < tusYazi.Length && i < DRTuslar.Sayi; i++)
        {
            if (tusYazi[i] != null)
                tusYazi[i].text = DRDil.Cevir(i == bekleyen ? "<color=#FFB020>TUŞA BAS...</color>" : DRTuslar.Ad((DRAksiyon)i));
            if (tusIkon != null && i < tusIkon.Length && tusIkon[i] != null)
            {
                var sp = i == bekleyen ? null : DRTusIkon.Eylem((DRAksiyon)i);
                tusIkon[i].sprite = sp;
                tusIkon[i].enabled = sp != null;
            }
            if (satirArka != null && i < satirArka.Length && satirArka[i] != null)
                satirArka[i].color = i == bekleyen ? Bekliyor : Normal;
        }
        if (bilgi != null)
            bilgi.text = bekleyen >= 0
                ? $"<color=#FFB020>{DRTuslar.Adlar[bekleyen]}</color> için yeni tuşa bas  ·  ESC: vazgeç"
                : "Değiştirmek istediğin tuşa tıkla. Aynı tuş başka yerdeyse ikisi yer değiştirir. Ok tuşları hep çalışır.";
    }
}
