// ============================================================================
// DÉJÀ RUN · DRButonEfekt.cs
// Mekanik: Çizgi buton efekti: üstüne gelince ışıklı şerit genişler, yazı kayar; seçili buton
//          vurgulu kalır; geri butonları 'geri' sesi çalar.
// Neden:   Menünün 'zaman çizgisi' tasarım diliyle tutarlı, canlı butonlar için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// DÉJÀ RUN - Çizgi buton efekti
// Üzerine gelince: soldaki ışıklı şerit genişler, yazı sağa kayar, arka plan vurgu rengine döner.
// Secili = true ise (ör. seçili oyun modu) buton vurgulu kalır.
[RequireComponent(typeof(Button))]
public class DRButonEfekt : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public Color vurgu = new Color(1f, 0.69f, 0.13f);
    public Image arka;
    public RectTransform serit;
    public TMP_Text yazi;
    [Tooltip("Sağdaki simge (üzerine gelince kayar ve renklenir)")]
    public Image ikon;
    public float seritInce = 5f;
    public float seritKalin = 14f;

    public bool Secili { get; set; }
    [Tooltip("Açıksa tıklayınca 'geri' sesi çalar (Geri, Kapat, Çık gibi butonlar)")]
    public bool geriButonu;

    static readonly Color ArkaNormal = new Color(1f, 1f, 1f, 0.05f);
    static readonly Color YaziNormal = new Color(0.91f, 0.93f, 0.95f);

    Button buton;
    bool ustunde, basili;
    float h;
    float yaziX0 = float.NaN;
    float ikonX0 = float.NaN;

    static readonly string[] GeriAdlari = { "Geri", "Ayril", "Cikis", "AnaMenu", "LobiyeDon", "Kapat" };

    void Awake()
    {
        buton = GetComponent<Button>();
        if (yazi != null)
        {
            yazi.textWrappingMode = TextWrappingModes.NoWrap;
            yazi.overflowMode = TextOverflowModes.Overflow;
        }
        // Adı geri/çıkış olan butonlar kendiliğinden "geri" sesi çalar
        foreach (var ad in GeriAdlari)
            if (name.Contains(ad)) geriButonu = true;
    }

    void OnDisable()
    {
        ustunde = basili = false;
        h = 0f;
        Uygula();
    }

    public void OnPointerEnter(PointerEventData e)
    {
        ustunde = true;
        if (buton == null || buton.interactable) Cal(DRAyarlar.Al().sesUstunde, 0.5f);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (buton != null && !buton.interactable) return;
        var a = DRAyarlar.Al();
        Cal(geriButonu && a.sesGeri != null ? a.sesGeri : a.sesTik, 1f);
    }

    // Tüm butonlar tek bir ses kaynağını paylaşır
    static AudioSource kaynak;
    public static void Cal(AudioClip k, float carpan)
    {
        if (k == null) return;
        if (kaynak == null)
        {
            var go = new GameObject("DR Arayuz Sesi");
            DontDestroyOnLoad(go);
            kaynak = go.AddComponent<AudioSource>();
            kaynak.playOnAwake = false;
            kaynak.spatialBlend = 0f;
        }
        kaynak.PlayOneShot(k, DRAyarlar.Al().arayuzSesSeviyesi * DRTercihler.ArayuzSes * carpan);
    }
    public void OnPointerExit(PointerEventData e) { ustunde = false; basili = false; }
    public void OnPointerDown(PointerEventData e) => basili = true;
    public void OnPointerUp(PointerEventData e) => basili = false;

    // Yazının sağında ne kadar boş yer var (kaydırma bunu aşmasın)
    float Bosluk()
    {
        if (yazi == null) return 0f;
        float w = yazi.rectTransform.rect.width;
        return Mathf.Max(0f, w - yazi.preferredWidth);
    }

    void Update()
    {
        bool aktif = buton == null || buton.interactable;
        float hedef = !aktif ? 0f : basili ? 1.3f : ustunde ? 1f : 0f;
        h = Mathf.MoveTowards(h, hedef, Time.unscaledDeltaTime * 9f);
        Uygula();
    }

    void Uygula()
    {
        bool aktif = buton == null || buton.interactable;
        float s = Secili ? 1f : 0f;
        float g = Mathf.Max(Mathf.Clamp01(h), s);

        if (arka != null)
            arka.color = Color.Lerp(ArkaNormal, new Color(vurgu.r, vurgu.g, vurgu.b, basili ? 0.32f : 0.2f), g);
        if (serit != null)
            serit.sizeDelta = new Vector2(Mathf.Lerp(seritInce, seritKalin, g), serit.sizeDelta.y);
        if (yazi != null)
        {
            // Yazının alanını daraltmadan bütün olarak kaydır (dar butonlarda alt satıra kaymasın)
            var rt = yazi.rectTransform;
            if (float.IsNaN(yaziX0)) yaziX0 = rt.anchoredPosition.x;
            float kay = Mathf.Min(10f, Bosluk() * 0.5f);
            rt.anchoredPosition = new Vector2(yaziX0 + kay * Mathf.Clamp01(h), rt.anchoredPosition.y);
            yazi.color = !aktif ? new Color(1f, 1f, 1f, 0.3f) : Secili ? vurgu : Color.Lerp(YaziNormal, Color.white, h);
        }
        if (ikon != null)
        {
            var rt = ikon.rectTransform;
            if (float.IsNaN(ikonX0)) ikonX0 = rt.anchoredPosition.x;
            float hh = Mathf.Clamp01(h);
            rt.anchoredPosition = new Vector2(ikonX0 - 8f * hh, rt.anchoredPosition.y);
            rt.localScale = Vector3.one * (h > 1f ? 1f - (h - 1f) * 0.5f : 1f + 0.12f * hh);
            var normal = new Color(YaziNormal.r, YaziNormal.g, YaziNormal.b, 0.45f);
            ikon.color = !aktif ? new Color(1f, 1f, 1f, 0.15f) : Color.Lerp(normal, vurgu, g);
        }
    }
}
