// ============================================================================
// DÉJÀ RUN · DRTarama.cs
// Mekanik: Ekranda yukarıdan aşağı geçen ince tarama çizgisi.
// Neden:   Radar / zaman hissi veren görsel dil için.
// ============================================================================

using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Ekranda yukarıdan aşağı yavaşça geçen ince tarama çizgisi (radar / zaman hissi)
[RequireComponent(typeof(Image))]
public class DRTarama : MonoBehaviour
{
    public float sure = 6f;
    public float ust = 0f;
    public float alt = -1080f;
    public float enFazlaAlfa = 0.35f;

    Image img;
    RectTransform rt;
    Color renk;

    void Awake()
    {
        img = GetComponent<Image>();
        rt = (RectTransform)transform;
        renk = img.color;
    }

    void Update()
    {
        float f = Mathf.Repeat(Time.unscaledTime / sure, 1f);
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, Mathf.Lerp(ust, alt, f));
        // Başta ve sonda sönük, ortada parlak
        renk.a = enFazlaAlfa * Mathf.Sin(f * Mathf.PI);
        img.color = renk;
    }
}
