// ============================================================================
// DÉJÀ RUN · DRNabiz.cs
// Mekanik: Yazının saydamlığını nabız gibi açıp kapatır ('BAĞLANILIYOR' gibi).
// Neden:   Bekleme durumlarını hareketle belli etmek için.
// ============================================================================

using TMPro;
using UnityEngine;

// DÉJÀ RUN - Yazının saydamlığını nabız gibi açıp kapatır ("BAĞLANILIYOR" gibi)
[RequireComponent(typeof(TMP_Text))]
public class DRNabiz : MonoBehaviour
{
    public float hiz = 3f;
    public float enAz = 0.35f;
    TMP_Text yazi;

    void Awake() => yazi = GetComponent<TMP_Text>();

    void Update()
    {
        var c = yazi.color;
        c.a = Mathf.Lerp(enAz, 1f, (Mathf.Sin(Time.unscaledTime * hiz) + 1f) * 0.5f);
        yazi.color = c;
    }
}
