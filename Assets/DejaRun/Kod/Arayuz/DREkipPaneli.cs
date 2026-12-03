// ============================================================================
// DÉJÀ RUN · DREkipPaneli.cs
// Mekanik: EKİP (jenerik) ekranı; isimler ayarlar dosyasından gelir.
// Neden:   Takım üyelerini oyunda göstermek için.
// ============================================================================

using TMPro;
using UnityEngine;

// DÉJÀ RUN - EKİP (jenerik) ekranı. İsimler DRAyarlar'dan gelir (Ayarlar dosyasında "Ekip" bölümü).
public class DREkipPaneli : MonoBehaviour
{
    public TMP_Text sesAd, kodAd, assetAd, not;

    void OnEnable()
    {
        var A = DRAyarlar.Al();
        if (sesAd != null) sesAd.text = A.ekipSes;
        if (kodAd != null) kodAd.text = A.ekipKod;
        if (assetAd != null) assetAd.text = A.ekipAsset;
        if (not != null) not.text = A.ekipNot;
    }
}
