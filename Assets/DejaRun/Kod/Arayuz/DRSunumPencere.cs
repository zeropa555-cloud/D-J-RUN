// ============================================================================
// DÉJÀ RUN · DRSunumPencere.cs
// Mekanik: Sağ üstteki küçük pencere: Rehber'de harita ya da Koşucu'nun gözü; Tab basılıyken büyür.
// Neden:   Rehber'in hem haritayı hem Koşucu'nun gördüğünü takip edebilmesi için.
// ============================================================================

using TMPro;
using UnityEngine;

// DÉJÀ RUN - Sağ üstteki küçük pencere (kamerayı DRYerel çizer):
//  Rehber: haritası (+önsezi) ya da koşucunun gözü · İzleyici: harita · Sunumda koşucu: Rehber görünümü
// Tab basılıyken ekranın ortasına büyür. Altında harita renk açıklaması durur.
[RequireComponent(typeof(CanvasGroup))]
public class DRSunumPencere : MonoBehaviour
{
    public static DRSunumPencere Ornek { get; private set; }
    public RectTransform alan;     // çerçeve (kameranın çizdiği yer)
    public TMP_Text etiket;
    public GameObject lejant;

    public bool Buyuk { get; set; }
    public bool LejantGoster { get; set; }

    CanvasGroup grup;
    bool goster;
    Vector2 kucukKonum, kucukBoyut;
    float buyukluk; // 0 küçük, 1 büyük

    static readonly Vector2 BuyukBoyut = new Vector2(860f, 860f);
    static readonly Vector2 BuyukKonum = new Vector2(-530f, -110f);

    void Awake()
    {
        Ornek = this;
        grup = GetComponent<CanvasGroup>();
        grup.alpha = 0f;
        grup.blocksRaycasts = false;
        if (alan != null) { kucukKonum = alan.anchoredPosition; kucukBoyut = alan.sizeDelta; }
    }

    void OnDestroy() { if (Ornek == this) Ornek = null; }

    public void Goster(bool g) => goster = g;
    public bool Gorunur => isActiveAndEnabled && grup.alpha > 0.5f;

    public void Etiket(string s)
    {
        s = DRDil.Cevir(s);
        if (etiket != null && etiket.text != s) etiket.text = s;
    }

    void Update()
    {
        grup.alpha = Mathf.MoveTowards(grup.alpha, goster ? 1f : 0f, Time.unscaledDeltaTime / 0.25f);
        buyukluk = Mathf.MoveTowards(buyukluk, goster && Buyuk ? 1f : 0f, Time.unscaledDeltaTime / 0.18f);
        if (alan != null)
        {
            float e = buyukluk * buyukluk * (3f - 2f * buyukluk);
            alan.anchoredPosition = Vector2.Lerp(kucukKonum, BuyukKonum, e);
            alan.sizeDelta = Vector2.Lerp(kucukBoyut, BuyukBoyut, e);
        }
        bool lj = LejantGoster && buyukluk < 0.05f;
        if (lejant != null && lejant.activeSelf != lj) lejant.SetActive(lj);
    }

    public Rect EkranOrani()
    {
        var c = new Vector3[4];
        (alan != null ? alan : (RectTransform)transform).GetWorldCorners(c);
        float w = Screen.width, h = Screen.height;
        return Rect.MinMaxRect(c[0].x / w, c[0].y / h, c[2].x / w, c[2].y / h);
    }
}
