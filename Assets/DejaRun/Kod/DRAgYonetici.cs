// ============================================================================
// DÉJÀ RUN · DRAgYonetici.cs
// Mekanik: NetworkManager yardımcısı: sunucu başlayınca oyunun beyni DROyun prefabını oluşturup iki
//          bilgisayara gönderir.
// Neden:   Sahnede hazır duran ağ objeleri karşı tarafta eşleşmeyebiliyordu; prefab olarak
//          oluşturmak bu hatayı çözdü.
// ============================================================================

using Unity.Netcode;
using UnityEngine;

// DÉJÀ RUN - Ağ yöneticisi yardımcısı (NetworkManager objesinin üstünde durur)
// Oyunun beyni DROyun bir prefab: sahnede hazır durmaz, oyun kurulunca sunucu oluşturur ve
// iki bilgisayara da gönderir. (Sahnede hazır duran ağ objeleri karşı tarafta eşleşmeyebiliyor.)
[RequireComponent(typeof(NetworkManager))]
public class DRAgYonetici : MonoBehaviour
{
    [Tooltip("Kurulum aracı bağlar: Assets/DejaRun/Prefablar/DROyun.prefab")]
    public GameObject oyunPrefab;

    NetworkManager nm;

    void Awake() => nm = GetComponent<NetworkManager>();

    void Start()
    {
        // Prefab ağ listesinde yoksa ekle (host da client da bilmeli)
        if (oyunPrefab != null && !nm.NetworkConfig.Prefabs.Contains(oyunPrefab))
            nm.AddNetworkPrefab(oyunPrefab);
    }

    void OnEnable()
    {
        if (nm == null) nm = GetComponent<NetworkManager>();
        nm.OnServerStarted += SunucuBasladi;
    }

    void OnDisable()
    {
        if (nm != null) nm.OnServerStarted -= SunucuBasladi;
    }

    void SunucuBasladi()
    {
        if (oyunPrefab == null)
        {
            Debug.LogError("[DÉJÀ RUN] DROyun prefab'ı bağlı değil. DÉJÀ RUN > Sahneyi + Menüyü Kur'u çalıştır.");
            return;
        }
        var go = Instantiate(oyunPrefab);
        go.name = "DROyun";
        go.GetComponent<NetworkObject>().Spawn();
    }
}
