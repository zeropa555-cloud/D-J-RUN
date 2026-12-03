// ============================================================================
// DÉJÀ RUN · DRArayuzSesi.cs
// Mekanik: Buton olmayan tıklanabilir parçalara (ayar kartları vb.) arayüz sesi.
// Neden:   Tüm tıklanabilir öğelerin aynı sesi vermesi için.
// ============================================================================

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// DÉJÀ RUN - Çizgi buton olmayan tıklanabilir parçalara da (ayar kartları vb.) arayüz sesi
public class DRArayuzSesi : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    Selectable s;
    void Awake() => s = GetComponent<Selectable>();

    public void OnPointerEnter(PointerEventData e)
    {
        if (s == null || s.interactable) DRButonEfekt.Cal(DRAyarlar.Al().sesUstunde, 0.5f);
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (s == null || s.interactable) DRButonEfekt.Cal(DRAyarlar.Al().sesTik, 1f);
    }
}
