// ============================================================================
// DÉJÀ RUN · DRSohbet.cs
// Mekanik: Lobide hazır mesajlarla hızlı sohbet; iki tarafta da görünür.
// Neden:   Sesli konuşma olmadan da lobide iletişim kurabilmek için.
// ============================================================================

using System.Collections.Generic;
using TMPro;
using UnityEngine;

// DÉJÀ RUN - Lobide hızlı sohbet: hazır mesajlar, iki tarafta da görünür.
public class DRSohbet : MonoBehaviour
{
    public TMP_Text mesajlar;

    struct Satir { public bool ben; public int mesaj; public float zaman; }
    static readonly List<Satir> satirlar = new List<Satir>();
    static int surum;
    int gorulen = -1;
    float sonGonderim = -10f;
    const int EN_FAZLA = 5;
    const float SILINME = 25f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { satirlar.Clear(); surum = 0; }

    void OnEnable() { DROyun.SohbetGeldi += Geldi; gorulen = -1; }
    void OnDisable() => DROyun.SohbetGeldi -= Geldi;

    static void Geldi(bool ben, int mesaj)
    {
        satirlar.Add(new Satir { ben = ben, mesaj = mesaj, zaman = Time.unscaledTime });
        while (satirlar.Count > EN_FAZLA) satirlar.RemoveAt(0);
        surum++;
        DRSes.Cal(DRSesTuru.Ping, ben ? 0.35f : 0.7f, ben ? 1.5f : 1.25f);
    }

    public void Gonder(int mesaj)
    {
        var o = DROyun.Ornek;
        if (o == null || !o.IsSpawned) return;
        if (Time.unscaledTime - sonGonderim < 0.8f) return; // art arda basmasın
        sonGonderim = Time.unscaledTime;
        o.SohbetRpc(mesaj);
    }

    void Update()
    {
        var o = DROyun.Ornek;
        if (o == null || !o.IsSpawned) { if (satirlar.Count > 0) { satirlar.Clear(); surum++; } }
        // eski mesajlar silinsin
        if (satirlar.Count > 0 && Time.unscaledTime - satirlar[0].zaman > SILINME) { satirlar.RemoveAt(0); surum++; }
        if (mesajlar == null || gorulen == surum) return;
        gorulen = surum;
        if (satirlar.Count == 0)
        {
            mesajlar.text = DRDil.Cevir("<color=#7C8696>Arkadaşına hızlı mesaj gönder</color>");
            return;
        }
        var sb = new System.Text.StringBuilder();
        foreach (var s in satirlar)
        {
            string ad = o == null ? "" : s.ben ? o.BenimAdim : o.ArkadasAdi;
            if (string.IsNullOrEmpty(ad)) ad = s.ben ? "SEN" : "ARKADAŞIN";
            string renk = s.ben ? "#FFB020" : "#39E0FF";
            sb.Append($"<color={renk}><b>{ad}</b></color>  {DROyun.SohbetMesajlari[s.mesaj]}\n");
        }
        mesajlar.text = DRDil.Cevir(sb.ToString().TrimEnd('\n'));
    }
}
