// ============================================================================
// DÉJÀ RUN · DRKarakterSecim.cs
// Mekanik: Karakter seçim ekranı: ortada dönen 3D karakter, ◀ ▶ ile gezilir.
// Neden:   Oyuncunun kendi karakterini seçip oyuna bağlanması için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// DÉJÀ RUN - Karakter seçim ekranı (lobiden açılır). Ortada dönen 3D karakter, ◀ ▶ ile gezilir.
public class DRKarakterSecim : MonoBehaviour, IDragHandler
{
    public RawImage goruntu;
    public TMP_Text adText, aciklamaText, sayacText, arkadasText, secButonYazi;
    public RectTransform noktalar;
    public Image noktaOrnek;
    public Button secButon;
    public Image kilitIkon;          // kilitli karakterin üstünde asma kilit

    int secili;
    Image[] nokta = new Image[0];

    static readonly System.Collections.Generic.Dictionary<string, string> Aciklamalar =
        new System.Collections.Generic.Dictionary<string, string>
    {
        { "ROGUE", "Gölgelerin içinden sessizce geçer. Karanlık onun evi." },
        { "WARRIOR", "Ağır zırh, ağır adım. Ama asla geri çekilmez." },
        { "WIZARD", "Labirentin sırlarını okur... çoğu zaman." },
        { "RANGER", "Keskin gözler, hafif ayaklar. Fenerine güvenir." },
        { "MONK", "Nefesini tutmayı en iyi o bilir. Gölge bile duymaz." },
        { "CLERIC", "Karanlıkta bile umudu taşır. Ve fazladan pil." },
    };

    void OnEnable()
    {
        var o = DROyun.Ornek;
        secili = o != null && o.IsSpawned ? o.BenimKarakter : 0;
        NoktalariKur();
        Goster();
    }

    void OnDisable() => DRVitrin.Gizle();

    void NoktalariKur()
    {
        int n = DRYerel.KarakterSayisi;
        if (noktaOrnek == null || nokta.Length == n) return;
        foreach (var x in nokta) if (x != null && x != noktaOrnek) Destroy(x.gameObject);
        nokta = new Image[n];
        for (int i = 0; i < n; i++)
        {
            nokta[i] = i == 0 ? noktaOrnek : Instantiate(noktaOrnek, noktaOrnek.transform.parent);
            ((RectTransform)nokta[i].transform).anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * 26f, 0f);
        }
    }

    bool Kilitli => !DRProfil.KarakterAcik(secili);

    void Goster()
    {
        DRVitrin.Goster(secili);
        bool kilit = Kilitli;
        if (goruntu != null)
        {
            goruntu.texture = DRVitrin.Doku;
            goruntu.color = kilit ? new Color(0.02f, 0.02f, 0.03f, 1f) : Color.white; // kilitliyse siluet
        }
        if (kilitIkon != null) kilitIkon.gameObject.SetActive(kilit);
        string ad = DRYerel.KarakterAdi(secili);
        if (adText != null) adText.text = DRDil.Cevir(kilit ? $"<color=#7C8696>{ad}</color>" : ad);
        if (aciklamaText != null)
            aciklamaText.text = kilit
                ? $"<color=#FFB020>LV {DRProfil.KarakterLeveli(secili)}</color> olunca açılır  ·  şu an LV {DRProfil.Level}"
                : Aciklamalar.TryGetValue(ad, out var a) ? a : "Labirentin yeni koşucusu.";
        if (sayacText != null) sayacText.text = $"{secili + 1} / {DRYerel.KarakterSayisi}";
        for (int i = 0; i < nokta.Length; i++)
            if (nokta[i] != null)
                nokta[i].color = i == secili ? new Color(0.22f, 0.88f, 1f)
                    : DRProfil.KarakterAcik(i) ? new Color(1f, 1f, 1f, 0.2f) : new Color(1f, 0.3f, 0.28f, 0.25f);
    }

    void Update()
    {
        var o = DROyun.Ornek;
        if (o == null || !o.IsSpawned) return;
        if (arkadasText != null)
        {
            int k = o.IsServer ? o.KarakterMisafir.Value : o.KarakterHost.Value;
            arkadasText.text = DRDil.Cevir(o.OyuncuSayisi.Value >= 2 ? $"ARKADAŞIN:  <color=#FFB020>{DRYerel.KarakterAdi(k)}</color>" : "");
        }
        bool kilit = Kilitli;
        if (secButon != null) secButon.interactable = !kilit;
        if (secButonYazi != null)
            secButonYazi.text = DRDil.Cevir(kilit ? $"KİLİTLİ · LV {DRProfil.KarakterLeveli(secili)}" : o.BenimKarakter == secili ? "SEÇİLİ" : "BUNU SEÇ");
        if (DRInput.Basildi(DRTus.Esc)) Kapat();
    }

    public void Sol()
    {
        int n = Mathf.Max(1, DRYerel.KarakterSayisi);
        secili = (secili - 1 + n) % n;
        Goster();
    }

    public void Sag()
    {
        secili = (secili + 1) % Mathf.Max(1, DRYerel.KarakterSayisi);
        Goster();
    }

    public void Sec()
    {
        if (Kilitli) { DRSes.Cal(DRSesTuru.Dur, 0.6f, 0.7f); return; }
        DROyun.Ornek?.KarakterSecRpc(secili);
        Kapat();
    }

    public void Kapat()
    {
        var ui = FindAnyObjectByType<DRArayuz>();
        if (ui != null) ui.KarakterKapat();
    }

    public void OnDrag(PointerEventData e) => DRVitrin.Dondur(-e.delta.x * 0.5f);
}
