// ============================================================================
// DÉJÀ RUN · DRDondur.cs
// Mekanik: Simgeyi yavaşça döndürür, istenirse nabız gibi büyütüp küçültür.
// Neden:   Yükleme ve vurgu simgeleri için basit bir animasyon.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Simgeyi yavaşça döndürür, istenirse nabız gibi büyütüp küçültür
public class DRDondur : MonoBehaviour
{
    public float hiz = 40f;
    public float nabiz = 0.08f;
    public float nabizHizi = 2.2f;

    void Update()
    {
        transform.Rotate(0f, 0f, -hiz * Time.unscaledDeltaTime);
        if (nabiz > 0f)
            transform.localScale = Vector3.one * (1f + nabiz * Mathf.Sin(Time.unscaledTime * nabizHizi * Mathf.PI));
    }
}
