// ============================================================================
// DÉJÀ RUN · DRMuzik.cs
// Mekanik: Müzik: menü, Koşucu (karanlık uğultu) ve Rehber (sakin arpej) parçaları; yumuşak geçiş,
//          seviyeye göre hızlanır.
// Neden:   İki rolün farklı duygusunu müzikle de ayırmak için.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Müzik ve ortam sesi
// Üç parça: MENÜ (yumuşak pad), KOŞUCU (karanlık uğultu + damlayan su), REHBER (sakin elektronik arpej).
// Ayarlar'da parça yoksa kodla üretilir. Parça değişince yumuşak geçiş yapar, seviyeye göre hızlanır.
public enum DRParca { Yok, Menu, Kosucu, Rehber }

public class DRMuzik : MonoBehaviour
{
    static DRMuzik ornek;
    const int HZ = 22050;
    const float GECIS = 1.5f;

    AudioSource a, b;          // iki kaynak arasında yumuşak geçiş
    DRParca simdiki = DRParca.Yok;
    float perde = 1f;
    static AudioClip menu, kosucu, rehber;

    static DRAyarlar A => DRAyarlar.Al();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla()
    {
        ornek = null;
        menu = kosucu = rehber = null;
    }

    public static void Cal(DRParca p, float hiz = 1f)
    {
        if (ornek == null)
        {
            var go = new GameObject("DR Muzik");
            DontDestroyOnLoad(go);
            ornek = go.AddComponent<DRMuzik>();
        }
        ornek.Iste(p, hiz);
    }

    void Awake()
    {
        a = Kaynak();
        b = Kaynak();
    }

    AudioSource Kaynak()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        s.volume = 0f;
        return s;
    }

    void Iste(DRParca p, float hiz)
    {
        perde = hiz;
        if (p == simdiki) return;
        simdiki = p;
        // a: çalan, b: yeni gelen -> yer değiştir
        (a, b) = (b, a);
        a.clip = Klip(p);
        if (a.clip != null) { a.time = 0f; a.Play(); }
    }

    void Update()
    {
        float hedef = A.muzikSesSeviyesi * DRTercihler.MuzikSes;
        float adim = Time.unscaledDeltaTime / GECIS;
        a.volume = Mathf.MoveTowards(a.volume, a.clip != null ? hedef : 0f, adim * Mathf.Max(0.01f, hedef));
        b.volume = Mathf.MoveTowards(b.volume, 0f, adim * Mathf.Max(0.01f, hedef));
        if (b.volume <= 0f && b.isPlaying) b.Stop();
        a.pitch = Mathf.MoveTowards(a.pitch, perde, Time.unscaledDeltaTime * 0.1f);
    }

    static AudioClip Klip(DRParca p)
    {
        switch (p)
        {
            case DRParca.Menu: return A.muzikMenu != null ? A.muzikMenu : (menu != null ? menu : menu = Uret("menu", 24f, Menu));
            case DRParca.Kosucu: return A.muzikKosucu != null ? A.muzikKosucu : (kosucu != null ? kosucu : kosucu = Uret("kosucu", 24f, Kosucu));
            case DRParca.Rehber: return A.muzikRehber != null ? A.muzikRehber : (rehber != null ? rehber : rehber = Uret("rehber", 19.2f, Rehber));
        }
        return null;
    }

    // ---------------------------------------------------------------- üretim
    delegate void Doldur(float[] v, System.Random r);

    static AudioClip Uret(string ad, float sure, Doldur f)
    {
        int n = Mathf.CeilToInt(sure * HZ);
        var v = new float[n];
        f(v, new System.Random(ad.GetHashCode()));
        // Döngü noktası tıklamasın: başı ile sonu karıştır
        int k = HZ / 2;
        for (int i = 0; i < k; i++)
        {
            float g = i / (float)k;
            v[i] = v[i] * g + v[n - k + i] * (1f - g);
        }
        var c = AudioClip.Create("DR_Muzik_" + ad, n - k, 1, HZ, false);
        var kes = new float[n - k];
        System.Array.Copy(v, kes, n - k);
        for (int i = 0; i < kes.Length; i++) kes[i] = Mathf.Clamp(kes[i], -1f, 1f);
        c.SetData(kes, 0);
        return c;
    }

    static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
    static float Nota(int yarimTon) => 220f * Mathf.Pow(2f, yarimTon / 12f); // 0 = La (A3)

    // Su damlası: kısa, aşağı kayan tiz ton
    static void Damla(float[] v, int bas, float hz, float ses)
    {
        int n = Mathf.Min(v.Length - bas, HZ / 3);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)HZ;
            float f = hz * (1f + 0.6f * Mathf.Exp(-t * 40f));
            v[bas + i] += Mathf.Sin(2f * Mathf.PI * f * t) * ses * Mathf.Exp(-t * 18f);
        }
    }

    // Yumuşak akor (yavaş giriş-çıkış)
    static void Akor(float[] v, int bas, int uzun, int[] notalar, float ses)
    {
        for (int i = 0; i < uzun && bas + i < v.Length; i++)
        {
            float t = (bas + i) / (float)HZ;
            float zarf = Mathf.Sin(Mathf.PI * i / uzun);
            float s = 0f;
            foreach (var no in notalar)
            {
                float f = Nota(no);
                s += Sin(f, t) + 0.3f * Sin(f * 2.003f, t) + 0.15f * Sin(f * 0.5f, t);
            }
            v[bas + i] += s / notalar.Length * ses * zarf;
        }
    }

    static void Menu(float[] v, System.Random r)
    {
        int[][] akorlar = { new[] { 0, 3, 7 }, new[] { -5, 0, 3 }, new[] { -4, 0, 3 }, new[] { -2, 2, 5 } }; // Am Em F G
        int parca = v.Length / akorlar.Length;
        for (int i = 0; i < akorlar.Length; i++) Akor(v, i * parca, (int)(parca * 1.4f), akorlar[i], 0.16f);
        for (int d = 0; d < 9; d++) Damla(v, r.Next(v.Length - HZ), 1400f + (float)r.NextDouble() * 900f, 0.05f);
    }

    static void Kosucu(float[] v, System.Random r)
    {
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < v.Length; i++)
        {
            float t = i / (float)HZ;
            // Derin, nefes alan uğultu
            float lfo = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * t / 8f);
            float dron = (Sin(55f, t) + 0.7f * Sin(55.6f, t) + 0.4f * Sin(82.4f, t)) * 0.11f * lfo;
            // Rüzgâr: süzülmüş gürültü
            lp += ((float)(r.NextDouble() * 2 - 1) - lp) * 0.015f;
            lp2 += (lp - lp2) * 0.05f;
            float ruzgar = lp2 * 1.6f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 6f + 1f));
            v[i] = dron + ruzgar;
        }
        // Damlayan su ve uzaktan metal tıkırtı
        for (int d = 0; d < 14; d++) Damla(v, r.Next(v.Length - HZ), 1100f + (float)r.NextDouble() * 1300f, 0.07f + (float)r.NextDouble() * 0.05f);
        for (int d = 0; d < 3; d++) Damla(v, r.Next(v.Length - HZ), 310f + (float)r.NextDouble() * 120f, 0.05f);
    }

    static void Rehber(float[] v, System.Random r)
    {
        // 100 BPM, 4 akor x 2 ölçü; sekizlik arpej + pad
        int[][] akorlar = { new[] { 0, 3, 7, 12 }, new[] { -4, 0, 3, 8 }, new[] { -9, -5, -2, 3 }, new[] { -2, 2, 5, 10 } }; // Am F C(Em-ish) G
        int parca = v.Length / akorlar.Length;
        int sekizlik = (int)(HZ * 0.3f);
        for (int i = 0; i < akorlar.Length; i++)
        {
            Akor(v, i * parca, parca, akorlar[i], 0.09f);
            for (int s = 0; s * sekizlik < parca; s++)
            {
                int bas = i * parca + s * sekizlik;
                float f = Nota(akorlar[i][s % 4] + 12);
                int n = Mathf.Min(sekizlik, v.Length - bas);
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)HZ;
                    v[bas + k] += (Sin(f, t) * 0.7f + Sin(f * 2f, t) * 0.15f) * 0.09f * Mathf.Exp(-t * 7f);
                }
            }
        }
    }
}
