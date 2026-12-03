// ============================================================================
// DÉJÀ RUN · DRGiris.cs
// Mekanik: Panel açılınca içindeki parçalar sırayla kayarak ve belirerek gelir.
// Neden:   Menü geçişlerini yumuşatmak için; her açılışta yeniden oynar.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

// DÉJÀ RUN - Panel açılınca içindeki parçalar sırayla kayarak + belirerek gelir.
// Panel her açıldığında (OnEnable) yeniden oynar.
public class DRGiris : MonoBehaviour
{
    [Tooltip("Parçalar bu kadar uzaktan kayarak gelir")]
    public Vector2 kayma = new Vector2(-70f, 0f);
    public float sure = 0.5f;
    [Tooltip("İki parça arasındaki gecikme")]
    public float aralik = 0.04f;
    public float baslangicGecikmesi = 0.05f;
    [Tooltip("Boşsa bu nesnenin doğrudan çocukları kullanılır")]
    public List<RectTransform> parcalar = new List<RectTransform>();
    [Tooltip("Bu isimdeki çocuklar animasyona katılmaz (ör. arka plan gölgesi)")]
    public List<string> atla = new List<string>();

    readonly List<Vector2> asil = new List<Vector2>();
    readonly List<CanvasGroup> gruplar = new List<CanvasGroup>();
    float t0;
    bool hazir, bitti;

    void Hazirla()
    {
        if (hazir) return;
        hazir = true;
        if (parcalar.Count == 0)
            foreach (Transform c in transform)
                if (c is RectTransform rt && !atla.Contains(c.name)) parcalar.Add(rt);
        foreach (var p in parcalar)
        {
            asil.Add(p.anchoredPosition);
            var g = p.GetComponent<CanvasGroup>();
            if (g == null) g = p.gameObject.AddComponent<CanvasGroup>();
            gruplar.Add(g);
        }
    }

    void OnEnable()
    {
        Hazirla();
        t0 = Time.unscaledTime + baslangicGecikmesi;
        bitti = false;
        Uygula();
    }

    void OnDisable()
    {
        // Kapanırken yerlerine koy (bir sonraki açılışta doğru başlasın)
        for (int i = 0; i < parcalar.Count; i++)
        {
            if (parcalar[i] == null) continue;
            parcalar[i].anchoredPosition = asil[i];
            gruplar[i].alpha = 1f;
        }
    }

    void Update()
    {
        if (!bitti) Uygula();
    }

    void Uygula()
    {
        bool hepsi = true;
        for (int i = 0; i < parcalar.Count; i++)
        {
            if (parcalar[i] == null) continue;
            float f = Mathf.Clamp01((Time.unscaledTime - t0 - i * aralik) / sure);
            if (f < 1f) hepsi = false;
            float e = 1f - Mathf.Pow(1f - f, 3f); // yavaşlayarak dur
            parcalar[i].anchoredPosition = asil[i] + kayma * (1f - e);
            gruplar[i].alpha = e;
        }
        bitti = hepsi;
    }
}
