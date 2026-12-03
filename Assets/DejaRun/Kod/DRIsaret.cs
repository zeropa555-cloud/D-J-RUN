// ============================================================================
// DÉJÀ RUN · DRIsaret.cs
// Mekanik: Rehber'in haritaya koyduğu işaret: gökyüzüne uzanan ışık sütunu ve yerde genişleyen
//          halka; hain modunda sahte işaret 'takılır'.
// Neden:   Karanlıktaki Koşucu'nun Rehber'in yönlendirmesini uzaktan görebilmesi için.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Rehber'in haritaya koyduğu işaret: gökyüzüne uzanan ışık sütunu,
// yerde genişleyen halka ve etrafı aydınlatan camgöbeği ışık. Karanlıktaki koşucu uzaktan görür.
public class DRIsaret : MonoBehaviour
{
    public static Vector3 SonKonum { get; private set; }
    public static float SonZaman { get; private set; } = -100f;
    public static bool Aktif => Time.time - SonZaman < DRAyarlar.Al().isaretSuresi;

    static readonly Color Varsayilan = new Color(0.22f, 0.88f, 1f);
    static readonly System.Collections.Generic.Dictionary<Color, Material> malzemeler = new System.Collections.Generic.Dictionary<Color, Material>();
    static Material malzeme;

    Transform sutun, halka;
    Light isik;
    float bas, sure;
    bool sahte; // hain Rehber'in sahte işareti: biraz farklı (düzensiz) titrer

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla()
    {
        SonZaman = -100f;
        malzeme = null;
        malzemeler.Clear();
    }

    // renk: rehberin seçtiği kozmetik renk (yoksa camgöbeği)
    public static void Olustur(Vector3 p, Color? renk = null, bool sahte = false)
    {
        SonKonum = p;
        SonZaman = Time.time;
        var Renk = renk ?? Varsayilan;
        if (!malzemeler.TryGetValue(Renk, out malzeme) || malzeme == null)
            malzemeler[Renk] = malzeme = DRDunya.YeniMalzeme(Renk, 4f);

        var go = new GameObject("RehberIsareti");
        go.transform.position = new Vector3(p.x, 0f, p.z);
        var i = go.AddComponent<DRIsaret>();

        i.sutun = Parca(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 6f, 0f), new Vector3(0.18f, 6f, 0.18f));
        i.halka = Parca(PrimitiveType.Cylinder, go.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.2f, 0.01f, 0.2f));

        i.isik = new GameObject("Isik").AddComponent<Light>();
        i.isik.transform.SetParent(go.transform, false);
        i.isik.transform.localPosition = Vector3.up * 1.6f;
        i.isik.type = LightType.Point;
        i.isik.color = Renk;
        i.isik.range = 7f;
        i.isik.intensity = 5f;
        i.isik.shadows = LightShadows.None;

        i.sahte = sahte;
        i.bas = Time.time;
        i.sure = DRAyarlar.Al().isaretSuresi;
    }

    static Transform Parca(PrimitiveType tur, Transform ebeveyn, Vector3 yer, Vector3 olcek)
    {
        var g = GameObject.CreatePrimitive(tur);
        Destroy(g.GetComponent<Collider>());
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = malzeme;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yer;
        g.transform.localScale = olcek;
        return g.transform;
    }

    void Update()
    {
        float t = Time.time - bas;
        if (t > sure) { Destroy(gameObject); return; }
        float son = Mathf.Clamp01((sure - t) / 0.5f);           // son yarım saniyede söner
        float giris = Mathf.Clamp01(t / 0.15f);                 // hızlıca belirir

        float kalinlik = 0.18f * giris * son * (1f + 0.25f * Mathf.Sin(t * 12f));
        // Sahte işaret: ara ara "takılır" (dikkatli koşucu fark eder)
        if (sahte && Mathf.PerlinNoise(t * 5f, 1.7f) > 0.62f) kalinlik *= 0.35f;
        sutun.localScale = new Vector3(kalinlik, 6f, kalinlik);

        float dalga = (t % 0.9f) / 0.9f;                        // yerde genişleyen halka
        float r = Mathf.Lerp(0.3f, 3.2f, dalga);
        halka.localScale = new Vector3(r, 0.01f, r) * son;

        isik.intensity = 5f * son * giris * (sahte ? 0.75f + 0.25f * Mathf.PerlinNoise(t * 9f, 0.3f) : 1f);
    }
}
