// ============================================================================
// DÉJÀ RUN · DRTusAnimasyon.cs
// Mekanik: Nasıl Oynanır ekranında tuş simgeleri sırayla 'basılır'.
// Neden:   Kontrolleri metin okumadan anlatmak için.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Tuş simgeleri sırayla "basılır" (Nasıl Oynanır ekranı için)
public class DRTusAnimasyon : MonoBehaviour
{
    public List<Image> tuslar = new List<Image>();
    public Color normal = new Color(1f, 1f, 1f, 0.75f);
    public Color basili = new Color(1f, 0.69f, 0.13f);
    public float adim = 0.35f;
    public float bekleme = 0.8f;

    void Update()
    {
        if (tuslar.Count == 0) return;
        float tur = tuslar.Count * adim + bekleme;
        float t = Mathf.Repeat(Time.unscaledTime, tur);
        int aktif = Mathf.FloorToInt(t / adim);
        float ic = (t % adim) / adim;
        for (int i = 0; i < tuslar.Count; i++)
        {
            if (tuslar[i] == null) continue;
            bool bu = i == aktif;
            float b = bu ? Mathf.Sin(ic * Mathf.PI) : 0f;
            tuslar[i].color = Color.Lerp(normal, basili, b);
            tuslar[i].rectTransform.localScale = Vector3.one * (1f - 0.12f * b);
        }
    }
}
