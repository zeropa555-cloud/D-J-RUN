// ============================================================================
// DÉJÀ RUN · DRKayitButonu.cs
// Mekanik: Tur sonu 'GIF KAYDET' butonu: son 8 saniyeyi kaydeder, durumu yazar.
// Neden:   Kayıt özelliğini oyuncuya görünür yapmak için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// DÉJÀ RUN - Tur sonu "GIF KAYDET" butonu: son 8 saniyeyi kaydeder, durumu yazar.
[RequireComponent(typeof(Button))]
public class DRKayitButonu : MonoBehaviour
{
    public TMP_Text yazi;
    public TMP_Text durum;
    Button buton;

    void Awake()
    {
        buton = GetComponent<Button>();
        buton.onClick.AddListener(DRKayit.Kaydet);
        if (yazi == null) yazi = GetComponentInChildren<TMP_Text>(true);
    }

    void Update()
    {
        buton.interactable = !DRKayit.Kaydediyor;
        if (durum != null)
            durum.text = DRDil.Cevir(Time.unscaledTime - DRKayit.DurumZamani < 5f ? DRKayit.Durum : "<color=#7C8696>F9 · son 8 sn</color>");
    }
}
