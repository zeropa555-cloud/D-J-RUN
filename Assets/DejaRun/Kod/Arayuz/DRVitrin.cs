// ============================================================================
// DÉJÀ RUN · DRVitrin.cs
// Mekanik: Karakter vitrini: dünyanın altında kendi kamerasıyla küçük bir sahne; seçim ekranına
//          RenderTexture olarak çizilir, fareyle döndürülür.
// Neden:   UI içinde gerçek 3D karakter göstermenin hafif bir yolu.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Karakter vitrini: dünyanın çok altında küçük bir sahne, kendi kamerasıyla
// bir RenderTexture'a çizer. Seçim ekranındaki büyük resim budur. Karakter yavaşça döner.
public class DRVitrin : MonoBehaviour
{
    static DRVitrin ornek;
    public static RenderTexture Doku => ornek != null ? ornek.rt : null;

    Camera cam;
    RenderTexture rt;
    Transform sahne, model, halka;
    int kurulu = -1;
    float aci = 160f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() => ornek = null;

    public static void Goster(int karakter)
    {
        if (ornek == null) ornek = new GameObject("DR Vitrin").AddComponent<DRVitrin>();
        ornek.gameObject.SetActive(true);
        ornek.Ayarla(karakter);
    }

    public static void Gizle()
    {
        if (ornek != null) ornek.gameObject.SetActive(false);
    }

    // Fareyle sürükleyince döndürmek için
    public static void Dondur(float derece)
    {
        if (ornek != null) ornek.aci += derece;
    }

    void Awake()
    {
        transform.position = new Vector3(0f, -400f, 0f);
        sahne = transform;

        rt = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { name = "DR_Vitrin", antiAliasing = 4 };
        cam = new GameObject("VitrinKamerasi").AddComponent<Camera>();
        cam.transform.SetParent(sahne, false);
        cam.transform.localPosition = new Vector3(0f, 1.25f, 3.6f);
        cam.transform.LookAt(sahne.position + Vector3.up * 0.95f);
        cam.fieldOfView = 30f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.targetTexture = rt;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 20f;

        Isik(new Vector3(-1.6f, 2.4f, 2.2f), new Color(1f, 0.82f, 0.6f), 9f, 8f);   // ön, sıcak
        Isik(new Vector3(1.2f, 2.0f, -1.8f), new Color(0.22f, 0.88f, 1f), 7f, 6f);  // arka, camgöbeği kenar ışığı
        Isik(new Vector3(0f, 0.6f, 2.5f), new Color(0.6f, 0.65f, 0.8f), 2f, 5f);    // dolgu

        // Kaide: koyu disk + parlayan halka
        var disk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(disk.GetComponent<Collider>());
        disk.transform.SetParent(sahne, false);
        disk.transform.localPosition = new Vector3(0f, -0.04f, 0f);
        disk.transform.localScale = new Vector3(1.9f, 0.04f, 1.9f);
        disk.GetComponent<Renderer>().sharedMaterial = DRDunya.YeniMalzeme(new Color(0.07f, 0.08f, 0.11f));
        var h = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(h.GetComponent<Collider>());
        h.transform.SetParent(sahne, false);
        // Halka diskin ALTINDA: üstten sadece kenarı parlar
        h.transform.localPosition = new Vector3(0f, -0.07f, 0f);
        h.transform.localScale = new Vector3(2.0f, 0.02f, 2.0f);
        h.GetComponent<Renderer>().sharedMaterial = DRDunya.YeniMalzeme(new Color(0.22f, 0.88f, 1f), 1.4f);
        halka = h.transform;
    }

    void Isik(Vector3 yer, Color renk, float siddet, float menzil)
    {
        var l = new GameObject("Isik").AddComponent<Light>();
        l.transform.SetParent(sahne, false);
        l.transform.localPosition = yer;
        l.type = LightType.Point;
        l.color = renk;
        l.intensity = siddet;
        l.range = menzil;
        l.shadows = LightShadows.None;
    }

    void Ayarla(int karakter)
    {
        if (karakter == kurulu && model != null) return;
        kurulu = karakter;
        if (model != null) Destroy(model.gameObject);
        var a = DRAyarlar.Al();
        var y = a.kosucu;
        var asil = y.model;
        y.model = DRYerel.KarakterModeli(karakter);
        var go = y.Olustur("Model", sahne, sahne.position, false, DRDunya.YeniMalzeme(y.yedekRenk, y.yedekIsik));
        y.model = asil;
        model = go.transform;
        var anim = go.GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;
            if (a.kosucuAnimator != null) anim.runtimeAnimatorController = a.kosucuAnimator;
        }
        foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        // Yeni gelen karakter kısa bir "zıplama" ile girsin
        model.localScale = Vector3.one * 0.85f;
    }

    void Update()
    {
        aci += Time.unscaledDeltaTime * 22f;
        if (model != null)
        {
            model.localRotation = Quaternion.Euler(0f, aci, 0f);
            model.localScale = Vector3.MoveTowards(model.localScale, Vector3.one, Time.unscaledDeltaTime * 1.5f);
        }
        if (halka != null)
        {
            float n = 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 3f);
            halka.localScale = new Vector3(1.98f * n, 0.02f, 1.98f * n);
        }
    }

    void OnDestroy()
    {
        if (rt != null) rt.Release();
    }
}
