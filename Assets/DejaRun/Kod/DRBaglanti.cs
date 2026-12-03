// ============================================================================
// DÉJÀ RUN · DRBaglanti.cs
// Mekanik: Bağlantı: online'da Unity Relay oturumu (kodla katıl), LAN'da Host / IP ile katıl; en
//          fazla 2 oyuncu.
// Neden:   Farklı internetlerden port açmadan oynanabilsin diye; DECKORATE'teki bağlantı koduyla
//          aynı mantık.
// ============================================================================

using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using Random = UnityEngine.Random;

// DÉJÀ RUN - Bağlantı (DECKORATE'teki BaglantiMenusu ile aynı mantık)
// ONLINE: Unity Relay oturumu, kodla katılınır (farklı internetlerden oynanır)
// LAN:    Host / IP ile katıl (aynı ağ)
public static class DRBaglanti
{
    public const ushort PORT = 7777;
    public const int MAX_OYUNCU = 2;

    public static ISession Oturum { get; private set; }
    public static string Kod => Oturum?.Code;
    public static bool OnlineMi => Oturum != null;

    static NetworkManager NM => NetworkManager.Singleton;

    // Play'e her basışta eski oturum bilgisini temizle (Enter Play Mode Options açık olsa bile)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Sifirla() => Oturum = null;

    // 2 kişiden fazlasını ve oyun başladıktan sonra geleni içeri alma
    public static void OnayAyarla()
    {
        if (NM == null) return;
        NM.NetworkConfig.ConnectionApproval = true;
        NM.ConnectionApprovalCallback = (istek, cevap) =>
        {
            var nm = NetworkManager.Singleton;
            var oyun = DROyun.Ornek;
            bool yerVar = nm.ConnectedClientsIds.Count < MAX_OYUNCU;
            bool basladi = oyun != null && oyun.IsSpawned && oyun.SuAnkiAsama != Asama.Lobi;
            cevap.Approved = yerVar && !basladi;
            cevap.CreatePlayerObject = false;
            if (!yerVar) cevap.Reason = "Oda dolu (en fazla 2 kişi).";
            else if (basladi) cevap.Reason = "Oyun zaten başladı.";
        };
    }

    // ------------------------------------------------------------------ LAN
    public static bool LanHost()
    {
        NM.GetComponent<UnityTransport>().SetConnectionData("127.0.0.1", PORT, "0.0.0.0");
        return NM.StartHost();
    }

    public static bool LanKatil(string ip)
    {
        if (string.IsNullOrWhiteSpace(ip)) ip = "127.0.0.1";
        NM.GetComponent<UnityTransport>().SetConnectionData(ip.Trim(), PORT);
        return NM.StartClient();
    }

    // ------------------------------------------------------------------ ONLINE (Relay)
    public static async Task OnlineOdaKur()
    {
        await ServisleriHazirla();
        var secenekler = new SessionOptions
        {
            Name = "DejaRun " + Random.Range(100, 1000),
            MaxPlayers = MAX_OYUNCU,
            IsPrivate = true // listede görünmez, sadece kodla girilir
        }.WithRelayNetwork();
        Oturum = await MultiplayerService.Instance.CreateSessionAsync(secenekler);
    }

    public static async Task OnlineKatil(string kod)
    {
        await ServisleriHazirla();
        Oturum = await MultiplayerService.Instance.JoinSessionByCodeAsync(kod.Trim().ToUpperInvariant());
    }

    public static async void OturumdanCik()
    {
        var oturum = Oturum;
        Oturum = null;
        if (oturum == null) return;
        try { await oturum.LeaveAsync(); }
        catch (Exception e) { Debug.LogWarning("Oturumdan çıkarken: " + e.Message); }
    }

    // Unity servislerini başlat ve anonim giriş yap (hesap gerektirmez)
    static async Task ServisleriHazirla()
    {
        if (string.IsNullOrEmpty(Application.cloudProjectId))
            throw new Exception("Proje Unity Cloud'a bağlı değil (Edit > Project Settings > Services). " +
                                "Bağladıktan sonra Play'i durdurup tekrar başlat.");

        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            // Her açılışta farklı profil: Multiplayer Play Mode'da kimlikler karışmasın
            var secenek = new InitializationOptions().SetProfile("oyuncu" + Random.Range(0, 1000000));
            await UnityServices.InitializeAsync(secenek);
        }


        while (UnityServices.State == ServicesInitializationState.Initializing)
            await Task.Yield();

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    // ------------------------------------------------------------------ yardımcı
    public static string YerelIp()
    {
        // Önce internete çıkan ana ağ kartının IP'si (paket gönderilmez)
        try
        {
            using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
            {
                s.Connect("8.8.8.8", 65530);
                if (s.LocalEndPoint is IPEndPoint ep) return ep.Address.ToString();
            }
        }
        catch { /* internet yoksa aşağıdakine düş */ }

        try
        {
            var ip = Dns.GetHostEntry(Dns.GetHostName()).AddressList
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a));
            if (ip != null) return ip.ToString();
        }
        catch { }
        return "bulunamadı (cmd > ipconfig)";
    }
}
