// ============================================================================
// DÉJÀ RUN · DRRehberPencere.cs
// Mekanik: Menüdeki oynanış sahnesinde Rehber'in gözünden küçük pencere çerçevesi.
// Neden:   Menüde oyunun iki bakışlı fikrini ilk bakışta göstermek için.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - Menüdeki oynanış sahnesinde Rehber'in gözünden küçük pencere.
// Bu arayüz parçası sadece çerçeveyi ve yazıları çizer; içindeki görüntüyü DRYerel'in
// ikinci kamerası buraya (çerçevenin ekrandaki yerine) çizer.
[RequireComponent(typeof(CanvasGroup))]
public class DRRehberPencere : MonoBehaviour
{
    public static DRRehberPencere Ornek { get; private set; }

    [Tooltip("Kameranın çizeceği alan (çerçevenin iç kısmı)")]
    public RectTransform alan;

    CanvasGroup grup;
    bool goster;

    void Awake()
    {
        Ornek = this;
        grup = GetComponent<CanvasGroup>();
        grup.alpha = 0f;
        grup.blocksRaycasts = false;
        grup.interactable = false;
    }

    void OnDestroy()
    {
        if (Ornek == this) Ornek = null;
    }

    public void Goster(bool g) => goster = g;

    // Pencere ekranda mı (menü açık ve oynanış sahnesindeyiz)
    public bool Gorunur => isActiveAndEnabled && grup.alpha > 0.01f;

    void Update()
    {
        grup.alpha = Mathf.MoveTowards(grup.alpha, goster ? 1f : 0f, Time.unscaledDeltaTime / 0.35f);
    }

    // Kameranın viewport'u (0..1)
    public Rect EkranOrani()
    {
        var c = new Vector3[4];
        (alan != null ? alan : (RectTransform)transform).GetWorldCorners(c);
        float w = Screen.width, h = Screen.height;
        return Rect.MinMaxRect(c[0].x / w, c[0].y / h, c[2].x / w, c[2].y / h);
    }
}
