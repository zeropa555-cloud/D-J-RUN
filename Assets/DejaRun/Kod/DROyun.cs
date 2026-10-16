using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// DÉJÀ RUN - Oyunun beyni (sunucu yönetir, herkes okur)
// Sahnedeki tek NetworkObject üzerinde durur. Oyuncu prefab'ı yok:
// - harita seed'den iki bilgisayarda da birebir aynı kurulur
// - koşucunun yeri bir NetworkVariable ile paylaşılır
//
// 1. ADIM: lobi, tur döngüsü, İş Birliği modu (can + seviye), roller her tur değişir.
// 2. ADIM (sonra): Hain modu, Rehber işaretleri (ping / DUR-KOŞ sinyalleri).

public enum Asama { Lobi = 0, Oyun = 1, TurSonu = 2, OyunBitti = 3 }
public enum OyunModu { IsBirligi = 0, Hain = 1 }

public class DROyun : NetworkBehaviour
{
    public static DROyun Ornek { get; private set; }

    static readonly string[] Sebepler = { "çöken zemine düştü", "alevlerde yandı", "kayanın altında kaldı", "dikenlere saplandı" };

    // Yerel ekranlara giden olaylar (Rehber işareti / sinyali)
    public static event Action<Vector3, int> PingGeldi;
    public static event Action<int> SinyalGeldi;

    // ---- Herkesin gördüğü durum (yalnızca sunucu değiştirir)
    public NetworkVariable<int> AsamaNV = new NetworkVariable<int>(0);
    public NetworkVariable<int> ModNV = new NetworkVariable<int>(0);
    public NetworkVariable<bool> IlkKosucuHost = new NetworkVariable<bool>(false);
    public NetworkVariable<int> OyuncuSayisi = new NetworkVariable<int>(1);
    public NetworkVariable<ulong> KosucuId = new NetworkVariable<ulong>(0);
    public NetworkVariable<int> Seed = new NetworkVariable<int>(0);
    public NetworkVariable<int> Tur = new NetworkVariable<int>(0);
    public NetworkVariable<int> Zorluk = new NetworkVariable<int>(1);
    public NetworkVariable<int> Can = new NetworkVariable<int>(3);
    public NetworkVariable<int> PuanHost = new NetworkVariable<int>(0);
    public NetworkVariable<int> PuanMisafir = new NetworkVariable<int>(0);
    public NetworkVariable<double> TurBaslangic = new NetworkVariable<double>(0);
    public NetworkVariable<float> TurSuresi = new NetworkVariable<float>(60f);
    public NetworkVariable<FixedString512Bytes> Mesaj = new NetworkVariable<FixedString512Bytes>();
    public NetworkVariable<Vector3> KosucuPoz = new NetworkVariable<Vector3>(Vector3.zero);

    // ---- Sunucu tarafı
    bool turBitti, oyunBitecek, sonrakiKosucuHost;
    double turSonuZamani;

    // ---- Kısayollar
    static DRAyarlar A => DRAyarlar.Al();
    public Asama SuAnkiAsama => (Asama)AsamaNV.Value;
    public OyunModu Mod => (OyunModu)ModNV.Value;
    public double Simdi => NetworkManager.ServerTime.Time;
    public float TurZamani => IsSpawned ? (float)(Simdi - TurBaslangic.Value) : 0f;
    public bool BenKosucuyum => IsSpawned && KosucuId.Value == NetworkManager.LocalClientId;
    public int BenimPuan => IsServer ? PuanHost.Value : PuanMisafir.Value;
    public int RakipPuan => IsServer ? PuanMisafir.Value : PuanHost.Value;

    void Awake() => Ornek = this;

    public override void OnDestroy()
    {
        if (Ornek == this) Ornek = null;
        base.OnDestroy();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        NetworkManager.OnClientDisconnectCallback += Ayrildi;
        AsamaNV.Value = (int)Asama.Lobi;
        Mesaj.Value = default;
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer && NetworkManager != null)
            NetworkManager.OnClientDisconnectCallback -= Ayrildi;
    }

    void Update()
    {
        if (!IsSpawned || !IsServer) return;

        int sayi = NetworkManager.ConnectedClientsIds.Count;
        if (OyuncuSayisi.Value != sayi) OyuncuSayisi.Value = sayi;

        var a = SuAnkiAsama;
        if (a == Asama.Oyun && !turBitti && TurZamani > TurSuresi.Value)
            SureDoldu();
        else if (a == Asama.TurSonu && Simdi > turSonuZamani)
        {
            if (oyunBitecek) OyunuBitir();
            else YeniTur();
        }
    }

    // ================================================================ LOBİ (host çağırır)
    public void SunucuModSec(OyunModu m)
    {
        if (IsServer && SuAnkiAsama == Asama.Lobi) ModNV.Value = (int)m;
    }

    public void SunucuIlkKosucuDegistir()
    {
        if (IsServer && SuAnkiAsama == Asama.Lobi) IlkKosucuHost.Value = !IlkKosucuHost.Value;
    }

    public void SunucuOyunuBaslat()
    {
        if (!IsServer || MisafirId() == ulong.MaxValue) return;
        PuanHost.Value = 0;
        PuanMisafir.Value = 0;
        Can.Value = A.baslangicCan;
        Zorluk.Value = 1;
        Tur.Value = 0;
        oyunBitecek = false;
        sonrakiKosucuHost = IlkKosucuHost.Value;
        YeniTur();
    }

    public void SunucuLobiyeDon()
    {
        if (!IsServer) return;
        AsamaNV.Value = (int)Asama.Lobi;
        Mesaj.Value = default;
    }

    // ================================================================ TUR AKIŞI
    void YeniTur()
    {
        ulong misafir = MisafirId();
        if (misafir == ulong.MaxValue) { SunucuLobiyeDon(); return; }

        Tur.Value++;
        bool kosucuHost = sonrakiKosucuHost;
        sonrakiKosucuHost = !sonrakiKosucuHost; // roller her tur değişir
        KosucuId.Value = kosucuHost ? NetworkManager.ServerClientId : misafir;

        Seed.Value = UnityEngine.Random.Range(1, int.MaxValue);
        TurSuresi.Value = A.TurSuresi(Zorluk.Value);
        TurBaslangic.Value = Simdi + A.geriSayim;
        Mesaj.Value = default;
        turBitti = false;
        AsamaNV.Value = (int)Asama.Oyun;
    }

    void TurBitir(string metin)
    {
        turBitti = true;
        Mesaj.Value = Yazi(metin);
        AsamaNV.Value = (int)Asama.TurSonu;
        turSonuZamani = Simdi + 4.5;
    }

    void OyunuBitir()
    {
        AsamaNV.Value = (int)Asama.OyunBitti;
        Mesaj.Value = Yazi($"{Zorluk.Value - 1} seviye geçtiniz!");
    }

    void CanKaybet(string metin)
    {
        Can.Value--;
        if (Can.Value <= 0)
        {
            oyunBitecek = true;
            TurBitir(metin + "\nCanınız bitti!");
        }
        else TurBitir(metin + $"\nKalan can: {Can.Value}. Roller değişiyor...");
    }

    void SureDoldu() => CanKaybet("Süre doldu!");

    // ================================================================ KOŞUCUDAN GELENLER
    bool Gecerli(RpcParams p) =>
        SuAnkiAsama == Asama.Oyun && !turBitti && p.Receive.SenderClientId == KosucuId.Value && TurZamani >= -0.5f;

    [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
    public void KosucuPozRpc(Vector3 poz, RpcParams p = default)
    {
        if (p.Receive.SenderClientId == KosucuId.Value) KosucuPoz.Value = poz;
    }

    [Rpc(SendTo.Server)]
    public void CikisRpc(RpcParams p = default)
    {
        if (!Gecerli(p)) return;
        Zorluk.Value++;
        TurBitir($"ÇIKIŞA ULAŞTINIZ!\nSeviye {Zorluk.Value - 1} geçildi. Roller değişiyor...");
    }

    [Rpc(SendTo.Server)]
    public void OlumRpc(int sebep, RpcParams p = default)
    {
        if (!Gecerli(p)) return;
        CanKaybet("Koşucu " + Sebepler[Mathf.Clamp(sebep, 0, Sebepler.Length - 1)] + "!");
    }

    // ================================================================ REHBER'DEN GELENLER (işaret + sinyal)
    double sonIsaret;

    bool RehberGecerli(RpcParams p) =>
        SuAnkiAsama == Asama.Oyun && !turBitti && p.Receive.SenderClientId != KosucuId.Value;

    // Rehber haritada bir yere tıkladı: herkes o noktada işaret görür
    [Rpc(SendTo.Server)]
    public void IsaretRpc(Vector3 nokta, RpcParams p = default)
    {
        if (!RehberGecerli(p) || Simdi - sonIsaret < A.isaretAraligi) return;
        sonIsaret = Simdi;
        IsaretYayinRpc(nokta);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void IsaretYayinRpc(Vector3 nokta) => PingOlayi(nokta, 0);

    // 0 = DUR, 1 = KOŞ, 2 = BEKLE
    [Rpc(SendTo.Server)]
    public void SinyalRpc(int sinyal, RpcParams p = default)
    {
        if (!RehberGecerli(p) || sinyal < 0 || sinyal > 2) return;
        SinyalYayinRpc(sinyal);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void SinyalYayinRpc(int sinyal) => SinyalOlayi(sinyal);

    // ================================================================ BAĞLANTI
    void Ayrildi(ulong id)
    {
        if (id == NetworkManager.ServerClientId) return;
        if (SuAnkiAsama != Asama.Lobi)
        {
            AsamaNV.Value = (int)Asama.Lobi;
            Mesaj.Value = Yazi("Arkadaşın oyundan ayrıldı.");
        }
    }

    ulong MisafirId()
    {
        foreach (var id in NetworkManager.ConnectedClientsIds)
            if (id != NetworkManager.ServerClientId) return id;
        return ulong.MaxValue;
    }

    static FixedString512Bytes Yazi(string s)
    {
        if (s.Length > 200) s = s.Substring(0, 200);
        return new FixedString512Bytes(s);
    }

    protected static void PingOlayi(Vector3 p, int t) => PingGeldi?.Invoke(p, t);
    protected static void SinyalOlayi(int s) => SinyalGeldi?.Invoke(s);
}
