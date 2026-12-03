// ============================================================================
// DÉJÀ RUN · DRCeviri.cs
// Mekanik: Bir TMP metnini seçili dile çevirir; kod metni değiştirirse yeni hâlini kaynak alıp
//          tekrar çevirir.
// Neden:   Sahnedeki tüm yazılara otomatik eklenir; çeviri için her yazıya kod yazmamak için.
// ============================================================================

using TMPro;
using UnityEngine;

// DÉJÀ RUN - Bir TMP metnini seçili dile çevirir. Metin kod tarafından değiştirilirse
// yeni hâlini kaynak kabul edip tekrar çevirir; dil değişince kaynaktan yeniden çevirir.
[DisallowMultipleComponent]
public class DRCeviri : MonoBehaviour
{
    TMP_Text t;
    string kaynak, son;
    int dil = -1;

    void OnEnable() => Kontrol();
    void LateUpdate() => Kontrol();

    void Kontrol()
    {
        if (t == null && (t = GetComponent<TMP_Text>()) == null) { enabled = false; return; }
        string su = t.text;
        if (!ReferenceEquals(su, son) && su != son) { kaynak = su; dil = -1; }
        int d = DRDil.Secili;
        if (dil == d) return;
        dil = d;
        string c = DRDil.Cevir(kaynak);
        if (c != su) t.text = c;
        son = t.text;
    }
}
