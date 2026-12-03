// ============================================================================
// DÉJÀ RUN · DRSes.cs
// Mekanik: Oyun sesleri: ayak, kalp atışı, tuzak, sinyal; ses yuvası boşsa sesler kodla üretilir;
//          3D sesler yaklaşınca duyulur.
// Neden:   Karanlıkta oynayan Koşucu için ses bir bilgi kaynağı; ayrıca lisans derdi olmadan ses
//          üretmek için.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

// DÉJÀ RUN - Oyun sesleri
// Ayarlar'daki ses yuvaları boşsa sesler KODLA ÜRETİLİR (internetten bir şey gerekmez).
// Kendi sesini koymak istersen: Ayarlar > Oyun sesleri.
public enum DRSesTuru
{
    Ping, Dur, Kos, Bekle, Ayak, Ates, KayaGurultu, KayaCarpma, Diken, Cokme, Kalp, Olum, Cikis, Bicak, Topla, Kapi, Dejavu, Nefes, Hirlama
}

public static class DRSes
{
    const int HZ = 44100;
    static readonly Dictionary<DRSesTuru, AudioClip[]> uretilen = new Dictionary<DRSesTuru, AudioClip[]>();
    static AudioSource kaynak2D;
    static System.Random rng = new System.Random(7);

    static DRAyarlar A => DRAyarlar.Al();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla()
    {
        uretilen.Clear();
        kaynak2D = null;
    }

    // ---------------------------------------------------------------- çalma
    public static AudioClip Klip(DRSesTuru t)
    {
        var elle = Ayardaki(t);
        if (elle != null) return elle;
        if (!uretilen.TryGetValue(t, out var dizi)) uretilen[t] = dizi = Uret(t);
        return dizi[rng.Next(dizi.Length)];
    }

    static AudioClip Ayardaki(DRSesTuru t)
    {
        var a = A;
        switch (t)
        {
            case DRSesTuru.Ping: return a.sesPing;
            case DRSesTuru.Ayak: return a.sesAyak;
            case DRSesTuru.Ates: return a.sesAtes;
            case DRSesTuru.KayaCarpma: return a.sesKaya;
            case DRSesTuru.Diken: return a.sesDiken;
            case DRSesTuru.Cokme: return a.sesCokme;
            case DRSesTuru.Kalp: return a.sesKalp;
        }
        return null;
    }

    // Ekrandan (2D) çal: sinyaller, ayak sesi, kalp atışı
    public static void Cal(DRSesTuru t, float ses = 1f, float perde = 1f)
    {
        if (kaynak2D == null)
        {
            var go = new GameObject("DR Oyun Sesi");
            Object.DontDestroyOnLoad(go);
            kaynak2D = go.AddComponent<AudioSource>();
            kaynak2D.playOnAwake = false;
            kaynak2D.spatialBlend = 0f;
        }
        kaynak2D.pitch = perde;
        kaynak2D.PlayOneShot(Klip(t), ses * A.oyunSesSeviyesi);
    }

    // Dünyada bir yere bağlı 3D ses kaynağı (yaklaşınca duyulur)
    public static AudioSource UcBoyutlu(GameObject go, float duyulmaMesafesi)
    {
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 1f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 1f;
        s.maxDistance = duyulmaMesafesi;
        s.dopplerLevel = 0f;
        s.volume = A.oyunSesSeviyesi;
        return s;
    }

    // ---------------------------------------------------------------- üretim
    static AudioClip[] Uret(DRSesTuru t)
    {
        switch (t)
        {
            case DRSesTuru.Ping: return new[] { Yap("ping", 0.32f, Ping) };
            case DRSesTuru.Dur: return new[] { Yap("dur", 0.42f, Dur) };
            case DRSesTuru.Kos: return new[] { Yap("kos", 0.32f, Kos) };
            case DRSesTuru.Bekle: return new[] { Yap("bekle", 0.5f, Bekle) };
            case DRSesTuru.Ayak:
                return new[] { Yap("ayak1", 0.12f, Ayak), Yap("ayak2", 0.12f, Ayak), Yap("ayak3", 0.12f, Ayak), Yap("ayak4", 0.12f, Ayak) };
            case DRSesTuru.Ates: return new[] { Yap("ates", 2f, Ates) };
            case DRSesTuru.KayaGurultu: return new[] { Yap("kayaGurultu", 0.8f, KayaGurultu) };
            case DRSesTuru.KayaCarpma: return new[] { Yap("kayaCarpma", 0.7f, KayaCarpma) };
            case DRSesTuru.Diken: return new[] { Yap("diken", 0.45f, Diken) };
            case DRSesTuru.Cokme: return new[] { Yap("cokme", 0.8f, Cokme) };
            case DRSesTuru.Kalp: return new[] { Yap("kalp", 0.5f, Kalp) };
            case DRSesTuru.Olum: return new[] { Yap("olum", 0.8f, Olum) };
            case DRSesTuru.Bicak: return new[] { Yap("bicak", 0.5f, Bicak) };
            case DRSesTuru.Topla: return new[] { Yap("topla", 0.35f, Topla) };
            case DRSesTuru.Kapi: return new[] { Yap("kapi", 0.45f, Kapi) };
            case DRSesTuru.Dejavu: return new[] { Yap("dejavu", 1.2f, Dejavu) };
            case DRSesTuru.Nefes: return new[] { Yap("nefes", 3.2f, Nefes) };
            case DRSesTuru.Hirlama: return new[] { Yap("hirlama", 1.1f, Hirlama) };
            default: return new[] { Yap("cikis", 0.7f, Cikis) };
        }
    }

    delegate float Ornek(float t, float sure, System.Random r);

    static AudioClip Yap(string ad, float sure, Ornek f)
    {
        int n = Mathf.CeilToInt(sure * HZ);
        var v = new float[n];
        var r = new System.Random(ad.GetHashCode() ^ rng.Next());
        for (int i = 0; i < n; i++) v[i] = Mathf.Clamp(f(i / (float)HZ, sure, r), -1f, 1f);
        // Başta / sonda tık sesi olmasın
        int k = Mathf.Min(220, n / 4);
        for (int i = 0; i < k; i++) { float g = i / (float)k; v[i] *= g; v[n - 1 - i] *= g; }
        var c = AudioClip.Create("DR_" + ad, n, 1, HZ, false);
        c.SetData(v, 0);
        return c;
    }

    static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
    static float Gurultu(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

    // Filtre durumları (her klip sırayla üretildiği için tek değişken yeter)
    static float lp1, lp2;

    static float Ping(float t, float s, System.Random r)
    {
        if (t < 0.0001f) lp1 = 0f;
        float a = t < 0.11f ? Sin(1320f, t) * Mathf.Exp(-t * 18f) : 0f;
        float t2 = t - 0.13f;
        float b = t2 > 0f ? Sin(1760f, t2) * Mathf.Exp(-t2 * 14f) : 0f;
        return (a + b) * 0.45f;
    }

    static float Dur(float t, float s, System.Random r)
    {
        // İki kısa, kalın "bıp bıp" (dur!)
        float p = t % 0.2f;
        if (p > 0.13f) return 0f;
        float kare = Mathf.Sign(Sin(196f, t)) * 0.5f + Sin(392f, t) * 0.3f;
        return kare * 0.32f * Mathf.Exp(-p * 6f);
    }

    static float Kos(float t, float s, System.Random r)
    {
        // Yukarı çıkan cıvıltı (koş!)
        float f = Mathf.Lerp(420f, 1250f, t / s);
        return Mathf.Sin(2f * Mathf.PI * (420f * t + (1250f - 420f) * t * t / (2f * s))) * 0.4f * (1f - t / s * 0.5f)
               + Sin(f * 2f, t) * 0.05f;
    }

    static float Bekle(float t, float s, System.Random r)
    {
        // Yumuşak, sabit uyarı tonu (bekle)
        float tit = 1f + 0.4f * Sin(9f, t);
        return Sin(660f, t) * 0.3f * tit * Mathf.Min(1f, t * 20f) * Mathf.Min(1f, (s - t) * 6f);
    }

    static float Ayak(float t, float s, System.Random r)
    {
        if (t < 0.0001f) { lp1 = 0f; lp2 = 0f; }
        float g = Gurultu(r);
        lp1 += (g - lp1) * 0.18f;          // alçak geçiren: boğuk adım
        lp2 += (lp1 - lp2) * 0.3f;
        float vurus = Sin(90f, t) * Mathf.Exp(-t * 40f) * 0.6f;
        return (lp2 * 2.2f + vurus) * Mathf.Exp(-t * 32f) * 0.7f;
    }

    static float Ates(float t, float s, System.Random r)
    {
        if (t < 0.0001f) { lp1 = 0f; lp2 = 0f; }
        float g = Gurultu(r);
        lp1 += (g - lp1) * 0.05f;          // uğultu
        float citirti = r.NextDouble() < 0.0009 ? Gurultu(r) * 0.9f : 0f;
        lp2 = lp2 * 0.93f + citirti;        // çıtırtı kıvılcımları
        return lp1 * 1.6f + lp2 * 0.5f;
    }

    static float KayaGurultu(float t, float s, System.Random r)
    {
        if (t < 0.0001f) lp1 = 0f;
        lp1 += (Gurultu(r) - lp1) * 0.02f;
        return lp1 * 4f * (t / s);          // gittikçe yaklaşan gürültü
    }

    static float KayaCarpma(float t, float s, System.Random r)
    {
        if (t < 0.0001f) lp1 = 0f;
        lp1 += (Gurultu(r) - lp1) * 0.12f;
        float gum = Sin(Mathf.Lerp(70f, 38f, t / s), t) * Mathf.Exp(-t * 7f);
        return (gum * 0.8f + lp1 * Mathf.Exp(-t * 10f) * 1.4f) * 0.8f;
    }

    static float Diken(float t, float s, System.Random r)
    {
        // Metalik "şing"
        float m = Sin(1870f, t) * 0.5f + Sin(2630f, t) * 0.35f + Sin(3710f, t) * 0.25f;
        float vurus = Gurultu(r) * Mathf.Exp(-t * 90f) * 0.6f;
        return (m * Mathf.Exp(-t * 9f) + vurus) * 0.35f;
    }

    static float Cokme(float t, float s, System.Random r)
    {
        if (t < 0.0001f) { lp1 = 0f; lp2 = 0f; }
        float tane = r.NextDouble() < 0.004 * (1f - t / s) ? Gurultu(r) : 0f;
        lp2 = lp2 * 0.96f + tane;
        lp1 += (Gurultu(r) - lp1) * 0.06f;
        return (lp1 * 1.4f * Mathf.Exp(-t * 3f) + lp2 * 0.6f + Sin(55f, t) * Mathf.Exp(-t * 6f) * 0.5f) * 0.8f;
    }

    static float Kalp(float t, float s, System.Random r)
    {
        float Vur(float x) => x > 0f ? Sin(55f, x) * Mathf.Exp(-x * 22f) : 0f;
        return (Vur(t) + 0.7f * Vur(t - 0.17f)) * 0.9f;
    }

    static float Bicak(float t, float s, System.Random r)
    {
        // "Vuuş": yükselip alçalan hava sesi
        if (t < 0.0001f) { lp1 = 0f; lp2 = 0f; }
        float zarf = Mathf.Sin(Mathf.PI * t / s);
        float k = Mathf.Lerp(0.05f, 0.35f, zarf);       // ortada daha tiz
        lp1 += (Gurultu(r) - lp1) * k;
        lp2 += (lp1 - lp2) * k;
        return (lp1 - lp2) * 3.2f * zarf * zarf;
    }

    static float Topla(float t, float s, System.Random r)
    {
        // Parlak "tring": iki hızlı yükselen nota
        float f = t < 0.09f ? 988f : 1480f;
        float p = t < 0.09f ? t : t - 0.09f;
        return (Sin(f, t) + 0.3f * Sin(f * 2f, t)) * 0.3f * Mathf.Exp(-p * 12f);
    }

    static float Kapi(float t, float s, System.Random r)
    {
        // Ağır metal kapı: gürültülü sürtünme + sonda "küt"
        if (t < 0.0001f) lp1 = 0f;
        lp1 += (Gurultu(r) - lp1) * 0.08f;
        float surt = lp1 * 1.5f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 0.32f));
        float kut = t > 0.32f ? Sin(62f, t) * Mathf.Exp(-(t - 0.32f) * 25f) : 0f;
        return (surt + kut) * 0.6f;
    }

    static float Dejavu(float t, float s, System.Random r)
    {
        // Rüya gibi, titreyen geri sarma tonu
        float f = Mathf.Lerp(880f, 330f, t / s);
        float tit = 1f + 0.5f * Sin(7f, t);
        return (Sin(f, t) * 0.25f + Sin(f * 1.5f, t) * 0.12f) * tit * Mathf.Sin(Mathf.PI * t / s);
    }

    static float Nefes(float t, float s, System.Random r)
    {
        // Ağır, hırıltılı nefes: içeri (1.4 sn) - dışarı (1.6 sn), döngü
        if (t < 0.0001f) { lp1 = 0f; lp2 = 0f; }
        float faz = t < 1.4f ? Mathf.Sin(Mathf.PI * t / 1.4f) : Mathf.Sin(Mathf.PI * (t - 1.4f) / 1.8f);
        float k = t < 1.4f ? 0.12f : 0.07f;
        lp1 += (Gurultu(r) - lp1) * k;
        lp2 += (lp1 - lp2) * 0.3f;
        float hirilti = 1f + 0.6f * Mathf.Sin(2f * Mathf.PI * 38f * t);
        return (lp1 - lp2) * 2.6f * faz * faz * hirilti;
    }

    static float Hirlama(float t, float s, System.Random r)
    {
        // Alçak, titreyen hırlama
        if (t < 0.0001f) lp1 = 0f;
        lp1 += (Gurultu(r) - lp1) * 0.05f;
        float zarf = Mathf.Sin(Mathf.PI * t / s);
        float ton = Mathf.Sign(Sin(48f + 10f * Sin(3f, t), t)) * 0.25f + Sin(96f, t) * 0.2f;
        return (ton * (0.6f + 0.4f * Sin(23f, t)) + lp1 * 1.2f) * zarf * 0.7f;
    }

    static float Olum(float t, float s, System.Random r)
    {
        float f = Mathf.Lerp(380f, 70f, t / s);
        return Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.18f * (1f - t / s);
    }

    static float Cikis(float t, float s, System.Random r)
    {
        float[] notalar = { 523f, 659f, 784f, 1047f };
        int i = Mathf.Min(3, (int)(t / 0.12f));
        float p = t - i * 0.12f;
        return Sin(notalar[i], t) * 0.35f * Mathf.Exp(-p * (i == 3 ? 4f : 10f));
    }
}
