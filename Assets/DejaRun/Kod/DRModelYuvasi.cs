// ============================================================================
// DÉJÀ RUN · DRModelYuvasi.cs
// Mekanik: Model yuvası: her obje bir yuvadan oluşur; yuvaya model konursa o kullanılır, boşsa
//          basit şekil çıkar. 'Otomatik' ölçek modeli hedef boyuta sığdırır.
// Neden:   İnternetten gelen modellerin boyutları hep farklıydı; elle tek tek ölçeklemek yerine
//          otomatik oturtmak için.
// ============================================================================

using System;
using UnityEngine;

// DÉJÀ RUN - Model yuvası
// Oyundaki her obje (duvar, zemin, koşucu, kaya...) bir "yuva"dan oluşturulur.
// Yuvaya internetten indirdiğin bir model koyarsan o kullanılır; boşsa basit bir şekil (küp, silindir...) çıkar.
// İnternetten gelen modellerin boyutu hep farklıdır: "Otomatik" ölçek modu modeli hedef boyuta sığdırır,
// zemine oturtur ve karenin ortasına koyar. Sonra konum / dönüş ayarıyla ince ayar yapılır.

public enum DROlcekModu
{
    Otomatik,   // modeli hedefBoyut'a sığdır, oranları bozma
    Esnet,      // modeli hedefBoyut'a tam uydur (en/boy/yükseklik ayrı ayrı)
    Elle        // sadece "olcek" değerini kullan
}

[Serializable]
public class DRModelYuvasi
{
    [Tooltip("İnternetten gelen model / prefab. Boş bırakırsan yedek şekil kullanılır.")]
    public GameObject model;

    [Header("Boyut")]
    public DROlcekModu olcekModu = DROlcekModu.Otomatik;
    [Tooltip("Dünya biriminde hedef boyut (x = en, y = yükseklik, z = derinlik). 0 olan eksen hesaba katılmaz.")]
    public Vector3 hedefBoyut = new Vector3(2f, 2f, 2f);
    [Tooltip("Elle modunda kullanılır. Otomatik/Esnet modunda sonucu ayrıca çarpar.")]
    public Vector3 olcek = Vector3.one;

    [Header("Yer")]
    [Tooltip("Modelin altını zemine (y = 0) oturt ve karenin ortasına al")]
    public bool zemineOturt = true;
    public Vector3 konumOfset = Vector3.zero;
    public Vector3 donus = Vector3.zero;

    [Header("Model yoksa")]
    public PrimitiveType yedekSekil = PrimitiveType.Cube;
    public Color yedekRenk = Color.gray;
    [Tooltip("0'dan büyükse yedek şekil kendi ışığını yayar (karanlıkta görünür)")]
    public float yedekIsik = 0f;

    public DRModelYuvasi() { }

    public DRModelYuvasi(PrimitiveType sekil, Vector3 boyut, Color renk, float isik = 0f)
    {
        yedekSekil = sekil;
        hedefBoyut = boyut;
        yedekRenk = renk;
        yedekIsik = isik;
    }

    /// <summary>
    /// Yuvadan bir obje oluşturur. Dönen obje "kök"tür: hareket ettirmek / gizlemek için kökü kullan.
    /// carpisma = true ise köke hedef boyutta bir BoxCollider eklenir (modelin kendi collider'ları silinir).
    /// </summary>
    public GameObject Olustur(string ad, Transform ebeveyn, Vector3 merkez, bool carpisma, Material yedekMalzeme = null)
    {
        var kok = new GameObject(ad);
        kok.transform.SetParent(ebeveyn, false);
        kok.transform.position = merkez;

        GameObject icerik;
        if (model != null)
        {
            icerik = UnityEngine.Object.Instantiate(model, kok.transform);
            icerik.name = model.name;
            icerik.transform.localPosition = Vector3.zero;
            icerik.transform.localRotation = Quaternion.Euler(donus);
            icerik.transform.localScale = Vector3.one;
            ModeliYerlestir(kok.transform, icerik.transform);
            foreach (var c in icerik.GetComponentsInChildren<Collider>(true))
                Sil(c);
        }
        else
        {
            icerik = GameObject.CreatePrimitive(yedekSekil);
            icerik.name = "Sekil";
            Sil(icerik.GetComponent<Collider>());
            icerik.transform.SetParent(kok.transform, false);
            icerik.transform.localRotation = Quaternion.Euler(donus);
            Vector3 b = Vector3.Scale(YedekBoyut(), olcek);
            // Silindir ve kapsül Unity'de 2 birim boyunda: istenen yüksekliğin yarısı kadar ölçeklenir
            bool uzun = yedekSekil == PrimitiveType.Cylinder || yedekSekil == PrimitiveType.Capsule;
            icerik.transform.localScale = new Vector3(b.x, uzun ? b.y * 0.5f : b.y, b.z);
            icerik.transform.localPosition = (zemineOturt ? Vector3.up * b.y * 0.5f : Vector3.zero) + konumOfset;
            if (yedekMalzeme != null) icerik.GetComponent<Renderer>().sharedMaterial = yedekMalzeme;
        }

        if (carpisma)
        {
            var bc = kok.AddComponent<BoxCollider>();
            Vector3 b = YedekBoyut();
            bc.size = b;
            bc.center = zemineOturt ? Vector3.up * b.y * 0.5f : Vector3.zero;
        }
        return kok;
    }

    Vector3 YedekBoyut() => new Vector3(
        hedefBoyut.x > 0f ? hedefBoyut.x : 1f,
        hedefBoyut.y > 0f ? hedefBoyut.y : 1f,
        hedefBoyut.z > 0f ? hedefBoyut.z : 1f);

    void ModeliYerlestir(Transform kok, Transform icerik)
    {
        // 1) Ölçek
        Bounds sinir = DunyaSiniri(icerik);
        Vector3 boyut = sinir.size;
        Vector3 s = Vector3.one;

        if (olcekModu == DROlcekModu.Otomatik && boyut.sqrMagnitude > 0f)
        {
            float oran = float.MaxValue;
            if (hedefBoyut.x > 0f && boyut.x > 0.0001f) oran = Mathf.Min(oran, hedefBoyut.x / boyut.x);
            if (hedefBoyut.y > 0f && boyut.y > 0.0001f) oran = Mathf.Min(oran, hedefBoyut.y / boyut.y);
            if (hedefBoyut.z > 0f && boyut.z > 0.0001f) oran = Mathf.Min(oran, hedefBoyut.z / boyut.z);
            if (oran == float.MaxValue) oran = 1f;
            s = Vector3.one * oran;
        }
        else if (olcekModu == DROlcekModu.Esnet && boyut.sqrMagnitude > 0f)
        {
            s = new Vector3(
                hedefBoyut.x > 0f && boyut.x > 0.0001f ? hedefBoyut.x / boyut.x : 1f,
                hedefBoyut.y > 0f && boyut.y > 0.0001f ? hedefBoyut.y / boyut.y : 1f,
                hedefBoyut.z > 0f && boyut.z > 0.0001f ? hedefBoyut.z / boyut.z : 1f);
        }
        icerik.localScale = Vector3.Scale(s, olcek);

        // 2) Yer: ortası karenin ortasına; zemineOturt açıksa altı zemine, kapalıysa ortası köke
        sinir = DunyaSiniri(icerik);
        Vector3 hedef = kok.position;
        float yFark = zemineOturt ? hedef.y - sinir.min.y : hedef.y - sinir.center.y;
        icerik.position += new Vector3(hedef.x - sinir.center.x, yFark, hedef.z - sinir.center.z);
        icerik.localPosition += konumOfset;
    }

    // Oyunda Destroy, editörde (önizlemede) DestroyImmediate
    static void Sil(UnityEngine.Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(o);
        else UnityEngine.Object.DestroyImmediate(o);
    }

    public static Bounds DunyaSiniri(Transform t)
    {
        var rendererlar = t.GetComponentsInChildren<Renderer>(true);
        if (rendererlar.Length == 0) return new Bounds(t.position, Vector3.zero);
        Bounds b = rendererlar[0].bounds;
        for (int i = 1; i < rendererlar.Length; i++) b.Encapsulate(rendererlar[i].bounds);
        return b;
    }
}
