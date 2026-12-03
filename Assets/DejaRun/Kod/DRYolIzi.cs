// ============================================================================
// DÉJÀ RUN · DRYolIzi.cs
// Mekanik: Rehber'in çizdiği yol: yerde sırayla yanan camgöbeği oklar, birkaç saniye sonra söner.
// Neden:   Sesli konuşmadan da 'buradan git' diyebilmek için.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

// DÉJÀ RUN - Rehber'in haritaya çizdiği yol: yerde sırayla yanan camgöbeği oklar.
// Karanlıkta koşucu tarafından da görülür; birkaç saniye sonra söner.
public class DRYolIzi : MonoBehaviour
{
    static readonly Color Varsayilan = new Color(0.22f, 0.88f, 1f);
    static readonly Dictionary<Color, Material> malzemeler = new Dictionary<Color, Material>();
    static Material malzeme;

    readonly List<Transform> oklar = new List<Transform>();
    float bas, sure;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() { malzeme = null; malzemeler.Clear(); }

    public static int Paketle(Vector2Int k) => k.x * 1000 + k.y;
    public static Vector2Int Ac(int v) => new Vector2Int(v / 1000, v % 1000);

    public static void Olustur(int[] kareler, DRDunya d, Color? renk = null)
    {
        if (d == null || kareler == null || kareler.Length < 2) return;
        var Renk = renk ?? Varsayilan;
        if (!malzemeler.TryGetValue(Renk, out malzeme) || malzeme == null)
            malzemeler[Renk] = malzeme = DRDunya.YeniMalzeme(Renk, 3f);
        var go = new GameObject("RehberYolu");
        var iz = go.AddComponent<DRYolIzi>();
        iz.bas = Time.time;
        iz.sure = DRAyarlar.Al().yolSuresi;

        // Her kare arası iki ok (kare merkezi + ara nokta)
        for (int i = 0; i < kareler.Length - 1; i++)
        {
            Vector3 a = d.KareMerkez(Ac(kareler[i])), b = d.KareMerkez(Ac(kareler[i + 1]));
            var yon = Quaternion.LookRotation(b - a);
            iz.OkKoy(go.transform, a, yon);
            iz.OkKoy(go.transform, Vector3.Lerp(a, b, 0.5f), yon);
        }
        var son = d.KareMerkez(Ac(kareler[kareler.Length - 1]));
        iz.OkKoy(go.transform, son, Quaternion.LookRotation(son - d.KareMerkez(Ac(kareler[kareler.Length - 2]))));
    }

    void OkKoy(Transform ebeveyn, Vector3 p, Quaternion yon)
    {
        var ok = new GameObject("Ok").transform;
        ok.SetParent(ebeveyn, false);
        ok.SetPositionAndRotation(p + Vector3.up * 0.06f, yon);
        // ">" şeklinde iki ince çubuk
        Cubuk(ok, new Vector3(-0.16f, 0f, -0.05f), Quaternion.Euler(0f, 45f, 0f));
        Cubuk(ok, new Vector3(0.16f, 0f, -0.05f), Quaternion.Euler(0f, -45f, 0f));
        ok.localScale = Vector3.zero;
        oklar.Add(ok);
    }

    static void Cubuk(Transform ebeveyn, Vector3 yer, Quaternion don)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(g.GetComponent<Collider>());
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = malzeme;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yer;
        g.transform.localRotation = don;
        g.transform.localScale = new Vector3(0.08f, 0.03f, 0.5f);
    }

    void Update()
    {
        float t = Time.time - bas;
        if (t > sure) { Destroy(gameObject); return; }
        float son = Mathf.Clamp01((sure - t) / 0.8f);
        for (int i = 0; i < oklar.Count; i++)
        {
            // Baştan sona sırayla yanar, sonra dalga gibi nabız atar
            float gecikme = i * 0.04f;
            float giris = Mathf.Clamp01((t - gecikme) / 0.2f);
            float dalga = 1f + 0.25f * Mathf.Sin((t * 6f) - i * 0.5f);
            oklar[i].localScale = Vector3.one * giris * son * dalga;
        }
    }
}
