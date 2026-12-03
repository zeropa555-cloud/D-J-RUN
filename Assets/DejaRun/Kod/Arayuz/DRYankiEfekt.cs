// ============================================================================
// DÉJÀ RUN · DRYankiEfekt.cs
// Mekanik: Başlığın arkasındaki 'yankı' (déjà vu) efekti: yavaşça kayar, arada sıçrar.
// Neden:   Oyunun adını ve zaman temasını menüde görselleştirmek için.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Başlığın arkasındaki "yankı" (déjà vu): yavaşça kayar, arada bir sıçrar
public class DRYankiEfekt : MonoBehaviour
{
    public Vector2 temelOfset = new Vector2(14f, 10f);
    public float genlik = 6f;
    public float hiz = 1.2f;

    RectTransform rt;
    Vector2 baslangic;
    float sicramaBitis, sonrakiSicrama;
    Vector2 sicrama;

    void Awake()
    {
        rt = (RectTransform)transform;
        baslangic = rt.anchoredPosition - temelOfset;
        sonrakiSicrama = Time.unscaledTime + Random.Range(1.5f, 3.5f);
    }

    void Update()
    {
        float t = Time.unscaledTime;
        if (t > sonrakiSicrama)
        {
            sicrama = new Vector2(Random.Range(-18f, 26f), Random.Range(-6f, 6f));
            sicramaBitis = t + 0.08f;
            sonrakiSicrama = t + Random.Range(1.5f, 4f);
        }
        Vector2 dalga = new Vector2(Mathf.Sin(t * hiz) * genlik, Mathf.Sin(t * hiz * 0.7f) * genlik * 0.4f);
        rt.anchoredPosition = baslangic + temelOfset + dalga + (t < sicramaBitis ? sicrama : Vector2.zero);
    }
}
