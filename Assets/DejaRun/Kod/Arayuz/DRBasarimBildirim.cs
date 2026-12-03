// ============================================================================
// DÉJÀ RUN · DRBasarimBildirim.cs
// Mekanik: 'BAŞARIM AÇILDI' / 'LEVEL ATLADIN' bildirimi: sağ üstten kayarak gelir.
// Neden:   Ödül anını oyunu kesmeden hissettirmek için.
// ============================================================================

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - "BAŞARIM AÇILDI" / "LEVEL ATLADIN" bildirimi: sağ üstten kayarak gelir, ~3.8 sn kalır
[RequireComponent(typeof(CanvasGroup))]
public class DRBasarimBildirim : MonoBehaviour
{
    public TMP_Text adText, aciklamaText, ustText;
    public Image ikon;
    public Image serit;
    public Sprite[] basarimIkonlari;
    public Sprite levelIkon;

    struct Bildirim { public string ust, ad, aciklama; public Sprite ikon; public Color renk; }

    static readonly Color Kehribar = new Color(1f, 0.69f, 0.13f);
    static readonly Color Camgobegi = new Color(0.22f, 0.88f, 1f);

    readonly Queue<Bildirim> sira = new Queue<Bildirim>();
    CanvasGroup grup;
    RectTransform rt;
    Vector2 asil;
    float bas = -100f;
    const float SURE = 3.8f;

    void Awake()
    {
        grup = GetComponent<CanvasGroup>();
        rt = (RectTransform)transform;
        asil = rt.anchoredPosition;
        grup.alpha = 0f;
        grup.blocksRaycasts = false;
        DRProfil.BasarimAcildi += Geldi;
        DRProfil.LevelAtladi += LevelGeldi;
    }

    void OnDestroy()
    {
        DRProfil.BasarimAcildi -= Geldi;
        DRProfil.LevelAtladi -= LevelGeldi;
    }

    void Geldi(DRProfil.Basarim b)
    {
        int i = System.Array.IndexOf(DRProfil.Basarimlar, b);
        sira.Enqueue(new Bildirim
        {
            ust = "BAŞARIM AÇILDI  ·  +50 XP", ad = b.ad, aciklama = b.aciklama, renk = Kehribar,
            ikon = basarimIkonlari != null && i >= 0 && i < basarimIkonlari.Length ? basarimIkonlari[i] : null
        });
    }

    void LevelGeldi(int lv)
    {
        string aciklama = "";
        for (int i = 1; i < DRYerel.KarakterSayisi; i++)
            if (DRProfil.KarakterLeveli(i) == lv) { aciklama = $"Yeni karakter açıldı: {DRYerel.KarakterAdi(i)}"; break; }
        if (aciklama == "") aciklama = DRKozmetik.LevelleAcilan(lv);
        if (aciklama == "" && DRProfil.Rutbe(lv) != DRProfil.Rutbe(lv - 1)) aciklama = $"Yeni rütbe: {DRProfil.Rutbe(lv)}";
        if (aciklama == "")
        {
            int r = DRProfil.SonrakiRutbeLv(lv);
            aciklama = r > 0 ? $"Sonraki rütbe LV {r}: {DRProfil.Rutbe(r)}" : "Zirvedesin.";
        }
        sira.Enqueue(new Bildirim { ust = "LEVEL ATLADIN", ad = $"LV {lv}  ·  {DRProfil.Rutbe(lv)}", aciklama = aciklama, ikon = levelIkon, renk = Camgobegi });
    }

    void Update()
    {
        float t = Time.unscaledTime - bas;
        if (t > SURE && sira.Count > 0)
        {
            var b = sira.Dequeue();
            if (adText != null) adText.text = DRDil.Cevir(b.ad);
            if (aciklamaText != null) aciklamaText.text = DRDil.Cevir(b.aciklama);
            if (ustText != null) { ustText.text = b.ust; ustText.color = b.renk; }
            if (ikon != null) { if (b.ikon != null) ikon.sprite = b.ikon; ikon.color = b.renk; }
            if (serit != null) serit.color = b.renk;
            bas = Time.unscaledTime;
            t = 0f;
            DRSes.Cal(DRSesTuru.Topla, 1f, b.renk == Camgobegi ? 1.5f : 1.2f);
        }
        float giris = Mathf.Clamp01(t / 0.35f), cikis = Mathf.Clamp01((SURE - t) / 0.4f);
        float g = Mathf.Min(giris, cikis);
        float e = 1f - Mathf.Pow(1f - g, 3f);
        grup.alpha = t < SURE ? e : 0f;
        rt.anchoredPosition = asil + new Vector2(140f * (1f - e), 0f);
        if (ikon != null) ikon.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Exp(-t * 6f) * Mathf.Sin(t * 20f));
    }
}
