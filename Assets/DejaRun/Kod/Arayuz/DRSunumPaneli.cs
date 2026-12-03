// ============================================================================
// DÉJÀ RUN · DRSunumPaneli.cs
// Mekanik: Sunum modu paneli: bölüm adı, açıklama ve geliştirici tuşları.
// Neden:   Sunumda hangi mekaniğin gösterildiğini ekranda yazmak için.
// ============================================================================

using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// DÉJÀ RUN - Sunum modu paneli (HUD, solda): bölüm adı, açıklama ve geliştirici tuşları.
public class DRSunumPaneli : MonoBehaviour
{
    public GameObject kutu;
    public GameObject kucukIpucu;      // panel gizliyken "F1: SUNUM PANELİ"
    public TMP_Text baslik, aciklama;
    public TMP_Text[] durum;           // F1..F7 satırlarının sağındaki durum yazısı

    public static bool IkiliAcik { get; private set; } = true;
    static bool panelAcik = true;

    void Update()
    {
        var o = DROyun.Ornek;
        bool sunum = o != null && o.IsSpawned && o.Mod == OyunModu.Sunum &&
                     (o.SuAnkiAsama == Asama.Oyun || o.SuAnkiAsama == Asama.TurSonu);
        if (kutu != null && kutu.activeSelf != (sunum && panelAcik)) kutu.SetActive(sunum && panelAcik);
        if (kucukIpucu != null && kucukIpucu.activeSelf != (sunum && !panelAcik)) kucukIpucu.SetActive(sunum && !panelAcik);
        if (!sunum) return;

        // ---- geliştirici tuşları
        if (!DRArayuz.Duraklatildi && !DRTuslar.Dinliyor)
        {
            if (Bas(1)) panelAcik = !panelAcik;
            if (Bas(2)) o.SunumKomutRpc(3);
            if (Bas(3)) IkiliAcik = !IkiliAcik;
            if (Bas(4)) o.SunumKomutRpc(0);
            if (Bas(5)) o.SunumKomutRpc(2);
            if (Bas(6)) o.SunumKomutRpc(1);
            if (Bas(7)) o.SunumKomutRpc(4);
        }

        var b = DRSunum.Al(o.SunumBolum.Value);
        Yaz(baslik, $"BÖLÜM {o.SunumBolum.Value}/{DRSunum.Sayi}  ·  {b.ad}");
        Yaz(aciklama, b.aciklama);
        if (durum != null && durum.Length >= 7)
        {
            Yaz(durum[0], "GİZLE");
            Yaz(durum[1], o.SunumOlumsuz.Value ? "<color=#59FF80>AÇIK</color>" : "<color=#7C8696>KAPALI</color>");
            Yaz(durum[2], o.BenKosucuyum ? (IkiliAcik ? "<color=#59FF80>AÇIK</color>" : "<color=#7C8696>KAPALI</color>") : "<color=#7C8696>sadece koşucu</color>");
            Yaz(durum[3], DRSunum.Al(o.SunumBolum.Value % DRSunum.Sayi + 1).ad);
            Yaz(durum[4], "YENİ HARİTA");
            Yaz(durum[5], DRSunum.Al((o.SunumBolum.Value + DRSunum.Sayi - 2) % DRSunum.Sayi + 1).ad);
            Yaz(durum[6], o.BenKosucuyum ? "<color=#FFB020>KOŞUCU</color>" : "<color=#39E0FF>REHBER</color>");
        }
    }

    static void Yaz(TMP_Text t, string s)
    {
        if (t == null) return;
        s = DRDil.Cevir(s);
        if (t.text != s) t.text = s;
    }

    static bool Bas(int f)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        switch (f)
        {
            case 1: return k.f1Key.wasPressedThisFrame;
            case 2: return k.f2Key.wasPressedThisFrame;
            case 3: return k.f3Key.wasPressedThisFrame;
            case 4: return k.f4Key.wasPressedThisFrame;
            case 5: return k.f5Key.wasPressedThisFrame;
            case 6: return k.f6Key.wasPressedThisFrame;
            case 7: return k.f7Key.wasPressedThisFrame;
        }
        return false;
#else
        return Input.GetKeyDown(KeyCode.F1 + (f - 1));
#endif
    }
}
