// ============================================================================
// DÉJÀ RUN · DROyun.cs
// Mekanik: Oyunun beyni (sunucu yönetir): lobi, tur döngüsü, roller (her tur Koşucu/Rehber
//          değişir), İş Birliği modunda can ve seviye, hain modu, sonuç.
// Neden:   Oyuncu prefabı yerine tek bir ağ objesi: harita seed'den iki bilgisayarda aynı kurulduğu
//          için ağdan sadece koşucunun yeri ve oyun durumu gidiyor.
// ============================================================================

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
public enum OyunModu { IsBirligi = 0, Hain = 1, Sunum = 2, Egitim = 3, Gunluk = 4 }

public class DROyun : NetworkBehaviour
{
    public static DROyun Ornek { get; private set; }

    static readonly string[] Sebepler = { "çöken zemine düştü", "alevlerde yandı", "kayanın altında kaldı", "dikenlere saplandı", "bıçağa yakalandı", "SAHTE çıkışa girdi", "GÖLGEYE yakalandı" };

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
    public NetworkVariable<float> KosucuPil = new NetworkVariable<float>(1f);
    // Koşucunun baktığı yön (x = sağa sola, y = yukarı aşağı): Rehber onun gözünden görür
    public NetworkVariable<Vector2> KosucuBakis = new NetworkVariable<Vector2>(new Vector2(0f, 10f));
    // Lobide seçilen karakterler (DRYerel.KarakterModeli sırası)
    public NetworkVariable<FixedString32Bytes> AdHost = new NetworkVariable<FixedString32Bytes>();
    public NetworkVariable<FixedString32Bytes> AdMisafir = new NetworkVariable<FixedString32Bytes>();
    public string BenimAdim => (IsServer ? AdHost.Value : AdMisafir.Value).ToString();
    public string ArkadasAdi => (IsServer ? AdMisafir.Value : AdHost.Value).ToString();

    public NetworkVariable<int> LevelHost = new NetworkVariable<int>(0);
    public NetworkVariable<int> LevelMisafir = new NetworkVariable<int>(0);
    public int ArkadasLeveli => IsServer ? LevelMisafir.Value : LevelHost.Value;

    // Profil fotoğrafı (küçük JPG) doğrudan arkadaşa gider; boş dizi = foto yok
    [Rpc(SendTo.NotMe)]
    public void FotoRpc(byte[] veri) => DRFoto.ArkadasAyarla(veri);

    // Kozmetik paket (DRKozmetik.Paket): fener | işaret << 8
    public NetworkVariable<int> KozmetikHost = new NetworkVariable<int>(0);
    public NetworkVariable<int> KozmetikMisafir = new NetworkVariable<int>(0);
    // Rehberin seçtiği işaret / yol rengi (koşucu da bu renkte görür)
    public Color RehberIsaretRengi =>
        DRKozmetik.IsaretRengi(DRKozmetik.PaketIsaret(KosucuId.Value == NetworkManager.ServerClientId ? KozmetikMisafir.Value : KozmetikHost.Value));

    [Rpc(SendTo.Server)]
    public void AdRpc(FixedString32Bytes ad, int level, int kozmetik, RpcParams p = default)
    {
        level = Mathf.Clamp(level, 0, DRProfil.MaksLevel);
        if (p.Receive.SenderClientId == NetworkManager.ServerClientId) { AdHost.Value = ad; LevelHost.Value = level; KozmetikHost.Value = kozmetik; }
        else { AdMisafir.Value = ad; LevelMisafir.Value = level; KozmetikMisafir.Value = kozmetik; }
    }

    // ---------------------------------------------------------------- lobi: hazır + hızlı sohbet
    public NetworkVariable<bool> MisafirHazir = new NetworkVariable<bool>(false);

    [Rpc(SendTo.Server)]
    public void HazirRpc(bool hazir, RpcParams p = default)
    {
        if (p.Receive.SenderClientId == NetworkManager.ServerClientId || SuAnkiAsama != Asama.Lobi) return;
        MisafirHazir.Value = hazir;
    }

    public static readonly string[] SohbetMesajlari = { "SELAM!", "HAZIRIM", "BİR DAKİKA", "HADİ BAŞLAYALIM!", "İYİ ŞANSLAR", "GG" };
    public static event Action<bool, int> SohbetGeldi; // (benden mi, mesaj)

    [Rpc(SendTo.Everyone)]
    public void SohbetRpc(int mesaj, RpcParams p = default)
    {
        if (mesaj < 0 || mesaj >= SohbetMesajlari.Length) return;
        SohbetGeldi?.Invoke(p.Receive.SenderClientId == NetworkManager.LocalClientId, mesaj);
    }

    // Tur sonucu herkese: profil istatistikleri ve başarımlar için
    public static event Action<int, int, float, int, bool, bool> TurSonucuGeldi;
    public static event Action OyunBasladiOlayi;

    [Rpc(SendTo.ClientsAndHost)]
    void SonucYayinRpc(int sonuc, int sebep, float sure, int seviye, bool hainTuru, bool rehberHaindi)
        => TurSonucuGeldi?.Invoke(sonuc, sebep, sure, seviye, hainTuru, rehberHaindi);

    [Rpc(SendTo.ClientsAndHost)]
    void OyunBaslaYayinRpc() => OyunBasladiOlayi?.Invoke();

    void Sonuc(int sonuc, int sebep)
    {
        if (Tek) return; // sunum / eğitim / günlük turları profile ve rekora sayılmaz
        SonucYayinRpc(sonuc, sebep, TurZamani, Zorluk.Value, Mod == OyunModu.Hain, rehberHain);
    }

    public NetworkVariable<int> KarakterHost = new NetworkVariable<int>(0);
    public NetworkVariable<int> KarakterMisafir = new NetworkVariable<int>(0);
    public int BenimKarakter => IsServer ? KarakterHost.Value : KarakterMisafir.Value;
    public int KosucuKarakteri => KosucuId.Value == NetworkManager.ServerClientId ? KarakterHost.Value : KarakterMisafir.Value;

    [Rpc(SendTo.Server)]
    public void KarakterSecRpc(int karakter, RpcParams p = default)
    {
        if (SuAnkiAsama != Asama.Lobi || karakter < 0 || karakter > 64) return;
        if (p.Receive.SenderClientId == NetworkManager.ServerClientId) KarakterHost.Value = karakter;
        else KarakterMisafir.Value = karakter;
    }
    public NetworkVariable<bool> AnahtarAlindi = new NetworkVariable<bool>(false);
    public NetworkVariable<int> PilMaske = new NetworkVariable<int>(0);

    // Hain modu: bu turda Rehber hain mi (sadece sunucu bilir; Rehber'e gizlice söylenir)
    bool rehberHain;
    public static bool BenimGorevimHain { get; private set; }
    public static int GorevTuru { get; private set; } = -1;

    // ---- Sunum modu (geliştirici gösterimi)
    public NetworkVariable<int> SunumBolum = new NetworkVariable<int>(1);
    public NetworkVariable<bool> SunumOlumsuz = new NetworkVariable<bool>(false);
    bool sunumHostRehber;
    const ulong SUNUM_YOK = 9999; // tek kişi Rehber olunca koşucu yok
    bool Sunum => Mod == OyunModu.Sunum;
    // Tek kişiyle başlayabilen modlar: ölünce aynı yer baştan, can / puan yok
    bool Tek => Mod == OyunModu.Sunum || Mod == OyunModu.Egitim || Mod == OyunModu.Gunluk;
    public static event Action<float> GunlukBitti;   // süre
    public static event Action GunlukDeneme;
    // Sunum modunda ikinci oyuncu (hoca) oynamaz: serbest kamerayla izler
    public bool BenIzleyiciyim => IsSpawned && Mod == OyunModu.Sunum && !IsServer;

    // ---- Zaman çapası / hain suçlaması (herkes görür)
    public NetworkVariable<bool> CapaVar = new NetworkVariable<bool>(false);
    public NetworkVariable<Vector3> CapaPoz = new NetworkVariable<Vector3>(Vector3.zero);
    public NetworkVariable<int> SuclamaDurum = new NetworkVariable<int>(0); // 0 yok, 1 haklıydı, 2 haksızdı
    public static event Action<Vector3> Dirildi;
    public static event Action<bool> SuclamaGeldi;
    public static event Action<Vector2Int> DondurmaGeldi;
    int kristalSayac, kosucuPozSeed;
    bool sahteKullanildi, rehberIfsa;
    double sonDondur = -100;

    // ---- Sunucu tarafı
    bool turBitti, oyunBitecek, sonrakiKosucuHost;
    double turSonuZamani;

    // ---- Kısayollar
    static DRAyarlar A => DRAyarlar.Al();
    public Asama SuAnkiAsama => (Asama)AsamaNV.Value;
    public OyunModu Mod => (OyunModu)ModNV.Value;
    public double Simdi => NetworkManager.ServerTime.Time;
    public float TurZamani => !IsSpawned ? 0f
        : (float)((DurakDurum.Value >= (int)Durak.Duraklatildi ? DurakBaslangic.Value : Simdi) - TurBaslangic.Value);

    // ---- Ortak duraklatma: biri durdurursa ikisinde de durur, ikisi de DEVAM deyince sürer
    public enum Durak { Yok = 0, Durduruluyor = 1, Duraklatildi = 2, Basliyor = 3 }
    public NetworkVariable<int> DurakDurum = new NetworkVariable<int>(0);
    public NetworkVariable<double> DurakZaman = new NetworkVariable<double>(0);     // geri sayımın bittiği an
    public NetworkVariable<double> DurakBaslangic = new NetworkVariable<double>(0); // zamanın donduğu an
    public NetworkVariable<int> HazirMaske = new NetworkVariable<int>(0);           // 1 = host, 2 = misafir DEVAM dedi
    public Durak DurakHali => (Durak)DurakDurum.Value;
    public bool ZamanDurdu => DurakDurum.Value >= (int)Durak.Duraklatildi;
    public float DurakGeriSayim => Mathf.Max(0f, (float)(DurakZaman.Value - Simdi));
    public bool BenHazirim => (HazirMaske.Value & BenimBit) != 0;
    public bool ArkadasHazir => (HazirMaske.Value & (3 & ~BenimBit)) != 0;
    int BenimBit => IsServer ? 1 : 2;
    const float DURAK_SAYIM = 3f;

    // ---- Kovalayan gölge (sunucu yürütür)
    public NetworkVariable<bool> GolgeAktif = new NetworkVariable<bool>(false);
    public NetworkVariable<Vector3> GolgePoz = new NetworkVariable<Vector3>(Vector3.zero);
    public NetworkVariable<bool> KosucuSakli = new NetworkVariable<bool>(false);
    public float Onsezi => A.Onsezi(Zorluk.Value);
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
        if (sayi < 2 && MisafirHazir.Value) MisafirHazir.Value = false;

        var a = SuAnkiAsama;
        // Yeni harita kurulunca koşucunun ilk yeri = başlangıç karesi (harita şekli her tur değişir)
        var dk = DRDunya.Ornek;
        if (a == Asama.Oyun && dk != null && dk.Kurulu && dk.KurulanSeed == Seed.Value && kosucuPozSeed != Seed.Value)
        {
            kosucuPozSeed = Seed.Value;
            KosucuPoz.Value = dk.KareMerkez(dk.Baslangic);
        }
        DurakGuncelle(a);
        if (a == Asama.Oyun && !turBitti && !ZamanDurdu) GolgeGuncelle();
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
        if (!IsServer) return;
        if (!Tek && (MisafirId() == ulong.MaxValue || !MisafirHazir.Value)) return;
        PuanHost.Value = 0;
        PuanMisafir.Value = 0;
        Can.Value = Mod == OyunModu.Hain ? 1 : A.baslangicCan;
        Zorluk.Value = 1;
        Tur.Value = 0;
        oyunBitecek = false;
        MisafirHazir.Value = false; // lobiye dönünce yeniden HAZIR'a basılsın
        sonrakiKosucuHost = IlkKosucuHost.Value;
        if (Sunum)
        {
            SunumBolum.Value = 1;
            Zorluk.Value = DRSunum.Al(1).zorluk;
            sunumHostRehber = false;
        }
        else if (Mod == OyunModu.Egitim) Zorluk.Value = 1;
        else if (Mod == OyunModu.Gunluk) Zorluk.Value = DRGunluk.ZORLUK;
        else OyunBaslaYayinRpc();
        YeniTur();
    }

    public void SunucuLobiyeDon()
    {
        if (!IsServer) return;
        DurakDurum.Value = 0;
        GolgeAktif.Value = false;
        AsamaNV.Value = (int)Asama.Lobi;
        Mesaj.Value = default;
    }

    // ================================================================ TUR AKIŞI
    void YeniTur()
    {
        ulong misafir = MisafirId();
        if (misafir == ulong.MaxValue && !Tek) { SunucuLobiyeDon(); return; }

        Tur.Value++;
        bool kosucuHost = sonrakiKosucuHost;
        sonrakiKosucuHost = !sonrakiKosucuHost; // roller her tur değişir
        if (Sunum) KosucuId.Value = SunumKosucu(misafir); // sunumda roller sadece F7 ile değişir
        else if (Tek) KosucuId.Value = NetworkManager.ServerClientId; // eğitim / günlük: host koşar
        else KosucuId.Value = kosucuHost ? NetworkManager.ServerClientId : misafir;
        KosucuPoz.Value = new Vector3(A.kareBoyutu, 0f, A.kareBoyutu); // başlangıç karesi (1,1)

        Seed.Value = Mod == OyunModu.Gunluk ? DRGunluk.Seed : UnityEngine.Random.Range(1, int.MaxValue);
        TurSuresi.Value = Sunum || Mod == OyunModu.Egitim ? 999f : A.TurSuresi(Zorluk.Value);
        TurBaslangic.Value = Simdi + A.geriSayim;
        Mesaj.Value = default;
        turBitti = false;
        AnahtarAlindi.Value = false;
        PilMaske.Value = 0;
        DurakDurum.Value = 0;
        HazirMaske.Value = 0;
        GolgeAktif.Value = false;
        KosucuSakli.Value = false;
        golgeYol.Clear();
        KosucuPil.Value = 1f;
        CapaVar.Value = false;
        SuclamaDurum.Value = 0;
        kristalSayac = 0;
        sahteKullanildi = rehberIfsa = false;
        sonDondur = -100;
        AsamaNV.Value = (int)Asama.Oyun;

        if (Mod == OyunModu.Hain && misafir != ulong.MaxValue)
        {
            rehberHain = UnityEngine.Random.value < A.hainOlasiligi;
            ulong rehberId = kosucuHost ? misafir : NetworkManager.ServerClientId;
            GorevRpc(rehberHain, Tur.Value, RpcTarget.Single(rehberId, RpcTargetUse.Temp));
        }
    }

    // Rehber'e gizli görev (sadece ona gider)
    [Rpc(SendTo.SpecifiedInParams)]
    void GorevRpc(bool hain, int tur, RpcParams p = default)
    {
        BenimGorevimHain = hain;
        GorevTuru = tur;
    }

    ulong RehberId() => KosucuId.Value == NetworkManager.ServerClientId ? MisafirId() : NetworkManager.ServerClientId;

    void PuanEkle(ulong id, int puan)
    {
        if (id == NetworkManager.ServerClientId) PuanHost.Value = Mathf.Max(0, PuanHost.Value + puan);
        else PuanMisafir.Value = Mathf.Max(0, PuanMisafir.Value + puan);
    }

    string HainAciklama() => rehberHain
        ? "\n<color=#FF4D47>Rehber bu tur HAİNDİ!</color>"
        : "\n<color=#59FF80>Rehber bu tur dürüsttü.</color>";

    // Hain modu tur sonucu: kosucuKazandi = çıkışa ulaştı, oldu = tuzak / sahte çıkış
    void HainSonucu(string olay, bool kosucuKazandi, bool oldu)
    {
        ulong kosucu = KosucuId.Value, rehber = RehberId();
        if (kosucuKazandi)
        {
            PuanEkle(kosucu, 2);
            if (!rehberHain) PuanEkle(rehber, 1);
        }
        else if (rehberHain) PuanEkle(rehber, oldu && !rehberIfsa ? 2 : 1); // suçlanıp yakalanan hain az kazanır
        Zorluk.Value++;
        if (Tur.Value >= A.hainTurSayisi) oyunBitecek = true;
        TurBitir(olay + HainAciklama() + (oyunBitecek ? "\nSon tur bitti!" : $"\nTur {Tur.Value}/{A.hainTurSayisi}. Roller değişiyor..."));
    }

    void TurBitir(string metin)
    {
        turBitti = true;
        Mesaj.Value = Yazi(metin);
        AsamaNV.Value = (int)Asama.TurSonu;
        turSonuZamani = Simdi + 6.5; // tekrar (replay) izlensin
    }

    void OyunuBitir()
    {
        AsamaNV.Value = (int)Asama.OyunBitti;
        if (Mod == OyunModu.Hain)
        {
            int h = PuanHost.Value, m = PuanMisafir.Value;
            Mesaj.Value = Yazi(h == m ? $"BERABERE!  {h} - {m}" : $"{(h > m ? "HOST" : "MİSAFİR")} KAZANDI!  {h} - {m}");
        }
        else if (Mod == OyunModu.Egitim) Mesaj.Value = Yazi("EĞİTİM TAMAMLANDI!");
        else if (Mod == OyunModu.Gunluk) Mesaj.Value = Yazi("GÜNLÜK MEYDAN OKUMA TAMAM! Yarın yeni harita.");
        else Mesaj.Value = Yazi($"{Zorluk.Value - 1} seviye geçtiniz!");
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

    void SureDoldu()
    {
        if (Tek)
        {
            if (Mod == OyunModu.Gunluk) GunlukDenemeRpc();
            TurBitir("Süre doldu!\nAynı harita, tekrar dene!");
            return;
        }
        Sonuc(2, -1);
        if (Mod == OyunModu.Hain) HainSonucu("Süre doldu!", false, false);
        else CanKaybet("Süre doldu!");
    }

    // ================================================================ KOŞUCUDAN GELENLER
    bool Gecerli(RpcParams p) =>
        SuAnkiAsama == Asama.Oyun && !turBitti && p.Receive.SenderClientId == KosucuId.Value && TurZamani >= -0.5f;

    [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
    public void KosucuPozRpc(Vector3 poz, float pil, bool sakli, Vector2 bakis, RpcParams p = default)
    {
        if (p.Receive.SenderClientId != KosucuId.Value) return;
        KosucuPoz.Value = poz;
        KosucuBakis.Value = bakis;
        if (KosucuSakli.Value != sakli) KosucuSakli.Value = sakli;
        if (Mathf.Abs(KosucuPil.Value - pil) > 0.01f) KosucuPil.Value = pil;
    }

    [Rpc(SendTo.Server)]
    public void AnahtarRpc(RpcParams p = default)
    {
        if (Gecerli(p)) AnahtarAlindi.Value = true;
    }

    [Rpc(SendTo.Server)]
    public void PilRpc(int indeks, RpcParams p = default)
    {
        if (Gecerli(p) && indeks >= 0 && indeks < 31) PilMaske.Value |= 1 << indeks;
    }

    // Çıkış kilitli mi (bu seviyede anahtar var ve alınmadı)
    public bool CikisKilitli => DRDunya.Ornek != null && DRDunya.Ornek.AnahtarVar && !AnahtarAlindi.Value;

    // Rekorlar: herkes kendi bilgisayarına kaydeder
    [Rpc(SendTo.ClientsAndHost)]
    void CikisYayinRpc(int seviye, float sure, int tur) => DRTercihler.CikisKaydet(seviye, sure, tur);

    [Rpc(SendTo.Server)]
    public void CikisRpc(RpcParams p = default)
    {
        if (!Gecerli(p) || CikisKilitli) return;
        if (Mod == OyunModu.Egitim)
        {
            oyunBitecek = true;
            TurBitir("EĞİTİM TAMAMLANDI!\nArtık bir arkadaşınla gerçek oyuna hazırsın.");
            return;
        }
        if (Mod == OyunModu.Gunluk)
        {
            oyunBitecek = true;
            float sure = TurZamani;
            GunlukYayinRpc(sure);
            TurBitir($"GÜNLÜK MEYDAN OKUMA TAMAM!\nSüren: {sure:0.0} sn");
            return;
        }
        if (Sunum)
        {
            int sonraki = SunumBolum.Value % DRSunum.Sayi + 1;
            TurBitir($"BÖLÜM TAMAMLANDI!\nSıradaki: {DRSunum.Al(sonraki).ad}");
            SunumBolum.Value = sonraki;
            Zorluk.Value = DRSunum.Al(sonraki).zorluk;
            return;
        }
        Sonuc(0, -1);
        if (Mod == OyunModu.IsBirligi) CikisYayinRpc(Zorluk.Value, TurZamani, Tur.Value);
        if (Mod == OyunModu.Hain) { HainSonucu("ÇIKIŞA ULAŞILDI!", true, false); return; }
        Zorluk.Value++;
        TurBitir($"ÇIKIŞA ULAŞTINIZ!\nSeviye {Zorluk.Value - 1} geçildi. Roller değişiyor...");
    }

    [Rpc(SendTo.Server)]
    public void OlumRpc(int sebep, RpcParams p = default)
    {
        if (!Gecerli(p)) return;
        KosucuOldu(sebep);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void GunlukYayinRpc(float sure) => GunlukBitti?.Invoke(sure);

    [Rpc(SendTo.ClientsAndHost)]
    void GunlukDenemeRpc() => GunlukDeneme?.Invoke();

    void KosucuOldu(int sebep)
    {
        if ((Mod == OyunModu.Egitim || Mod == OyunModu.Gunluk) && !CapaVar.Value)
        {
            if (Mod == OyunModu.Gunluk) GunlukDenemeRpc();
            TurBitir("Koşucu " + Sebepler[Mathf.Clamp(sebep, 0, Sebepler.Length - 1)] + "!\n" +
                     (Mod == OyunModu.Gunluk ? "Aynı harita, tekrar dene!" : "Sorun değil, tekrar dene!"));
            return;
        }
        if (Sunum)
        {
            // Ölümsüzse ya da ortada koşucu yoksa tur bitmez
            if (SunumOlumsuz.Value || KosucuId.Value == SUNUM_YOK)
            {
                if (sebep == 6 && DRDunya.Ornek != null) GolgePoz.Value = DRDunya.Ornek.KareMerkez(DRDunya.Ornek.GolgeBaslangic);
                return;
            }
            if (!CapaVar.Value)
            {
                TurBitir("Koşucu " + Sebepler[Mathf.Clamp(sebep, 0, Sebepler.Length - 1)] + "!\nBölüm baştan başlıyor...");
                return;
            }
        }
        // Zaman çapası: ölmek yerine çapada diril, zaman ileri atlar
        if (CapaVar.Value)
        {
            CapaVar.Value = false;
            TurBaslangic.Value -= A.capaCezasi;
            DirilRpc(CapaPoz.Value);
            return;
        }
        Sonuc(1, sebep);
        string olay = "Koşucu " + Sebepler[Mathf.Clamp(sebep, 0, Sebepler.Length - 1)] + "!";
        if (Mod == OyunModu.Hain) HainSonucu(olay, false, true);
        else CanKaybet(olay);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void DirilRpc(Vector3 poz) => Dirildi?.Invoke(poz);

    // ---------------------------------------------------------------- SUNUM KOMUTLARI
    ulong SunumKosucu(ulong misafir)
    {
        // İkinci oyuncu izleyicidir; koşucu ya host ya da kimse (host Rehber gözüyle bakarken)
        return sunumHostRehber ? SUNUM_YOK : NetworkManager.ServerClientId;
    }

    // 0 sonraki bölüm, 1 önceki, 2 baştan, 3 ölümsüz aç/kapa, 4 rol değiştir
    [Rpc(SendTo.Server)]
    public void SunumKomutRpc(int komut)
    {
        if (!Sunum || (SuAnkiAsama != Asama.Oyun && SuAnkiAsama != Asama.TurSonu)) return;
        int b = SunumBolum.Value;
        switch (komut)
        {
            case 0: b = b % DRSunum.Sayi + 1; break;
            case 1: b = (b + DRSunum.Sayi - 2) % DRSunum.Sayi + 1; break;
            case 2: break;
            case 3: SunumOlumsuz.Value = !SunumOlumsuz.Value; return;
            case 4:
                sunumHostRehber = !sunumHostRehber;
                KosucuId.Value = SunumKosucu(MisafirId());
                CapaVar.Value = false;
                return;
            default: return;
        }
        SunumBolum.Value = b;
        Zorluk.Value = DRSunum.Al(b).zorluk;
        YeniTur();
    }

    // Koşucu zaman çapası bıraktı (turda bir kez)
    [Rpc(SendTo.Server)]
    public void CapaRpc(Vector3 poz, RpcParams p = default)
    {
        if (!Gecerli(p) || CapaVar.Value) return;
        CapaPoz.Value = poz;
        CapaVar.Value = true;
    }

    // Koşucu ışık kristali bıraktı
    [Rpc(SendTo.Server)]
    public void KristalRpc(Vector3 poz, RpcParams p = default)
    {
        if (!Gecerli(p) || kristalSayac >= A.kristalSayisi) return;
        kristalSayac++;
        KristalYayinRpc(poz);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void KristalYayinRpc(Vector3 poz)
    {
        DRDunya.Ornek?.KristalEkle(poz);
        DRSes.Cal(DRSesTuru.Topla, 0.6f, 1.6f);
    }

    // Hain modu: koşucu Rehber'i suçlar (turda bir kez)
    [Rpc(SendTo.Server)]
    public void SuclaRpc(RpcParams p = default)
    {
        if (!Gecerli(p) || Mod != OyunModu.Hain || SuclamaDurum.Value != 0) return;
        ulong kosucu = KosucuId.Value, rehber = RehberId();
        if (rehberHain)
        {
            SuclamaDurum.Value = 1;
            rehberIfsa = true;
            PuanEkle(kosucu, A.suclamaOdul);
        }
        else
        {
            SuclamaDurum.Value = 2;
            PuanEkle(kosucu, -A.suclamaCeza);
            PuanEkle(rehber, 1);
        }
        SuclamaYayinRpc(rehberHain);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void SuclamaYayinRpc(bool hakli) => SuclamaGeldi?.Invoke(hakli);

    // ================================================================ DURAKLATMA
    [Rpc(SendTo.Server)]
    public void DuraklatRpc(RpcParams p = default)
    {
        if (SuAnkiAsama != Asama.Oyun || turBitti || DurakHali != Durak.Yok || TurZamani < 0f) return;
        DurakDurum.Value = (int)Durak.Durduruluyor;
        DurakZaman.Value = Simdi + DURAK_SAYIM;
        HazirMaske.Value = 0;
        Mesaj.Value = Yazi(p.Receive.SenderClientId == NetworkManager.ServerClientId ? "HOST" : "MİSAFİR");
    }

    [Rpc(SendTo.Server)]
    public void DevamRpc(RpcParams p = default)
    {
        if (DurakHali != Durak.Duraklatildi) return;
        int bit = p.Receive.SenderClientId == NetworkManager.ServerClientId ? 1 : 2;
        HazirMaske.Value ^= bit; // tekrar basarsa "hazır değilim"
    }

    void DurakGuncelle(Asama a)
    {
        if (a != Asama.Oyun) { if (DurakDurum.Value != 0) DurakDurum.Value = 0; return; }
        switch (DurakHali)
        {
            case Durak.Durduruluyor:
                if (Simdi >= DurakZaman.Value)
                {
                    DurakBaslangic.Value = Simdi;
                    DurakDurum.Value = (int)Durak.Duraklatildi;
                }
                break;
            case Durak.Duraklatildi:
                if (HazirMaske.Value == 3)
                {
                    DurakZaman.Value = Simdi + DURAK_SAYIM;
                    DurakDurum.Value = (int)Durak.Basliyor;
                }
                break;
            case Durak.Basliyor:
                if (Simdi >= DurakZaman.Value)
                {
                    // Duraklamada geçen süre turdan sayılmasın: başlangıcı ileri kaydır
                    TurBaslangic.Value += Simdi - DurakBaslangic.Value;
                    DurakDurum.Value = 0;
                    HazirMaske.Value = 0;
                    Mesaj.Value = default;
                }
                break;
        }
    }

    // ================================================================ GÖLGE
    readonly System.Collections.Generic.List<Vector2Int> golgeYol = new System.Collections.Generic.List<Vector2Int>();
    float golgeYolSayac;
    Vector2Int golgeHedef;

    void GolgeGuncelle()
    {
        var d = DRDunya.Ornek;
        if (d == null || !d.GolgeVar || d.N == 0) { if (GolgeAktif.Value) GolgeAktif.Value = false; return; }
        if (TurZamani < A.golgeGecikme) return;
        if (!GolgeAktif.Value)
        {
            GolgeAktif.Value = true;
            GolgePoz.Value = d.KareMerkez(d.GolgeBaslangic);
            golgeYol.Clear();
        }

        var simdi = GolgePoz.Value;
        var kosucuKare = d.KareBul(KosucuPoz.Value);
        bool sakli = KosucuSakli.Value && d.SaklanmaMi(kosucuKare);

        // Hedef: koşucu (saklıysa rastgele dolaş)
        golgeYolSayac -= Time.deltaTime;
        if (golgeYolSayac <= 0f || golgeYol.Count == 0)
        {
            golgeYolSayac = 0.5f;
            var kare = d.KareBul(simdi);
            if (sakli)
            {
                if (golgeYol.Count == 0 || kare == golgeHedef)
                    golgeHedef = d.RastgeleZemin(new System.Random((int)(Simdi * 10)));
            }
            else golgeHedef = kosucuKare;
            d.YolBul(kare, golgeHedef, golgeYol);
            if (golgeYol.Count > 0 && golgeYol[0] == kare) golgeYol.RemoveAt(0);
        }

        float hiz = A.golgeHizi + A.golgeHizArtisi * (Zorluk.Value - A.golgeSeviyesi);
        if (sakli) hiz *= 0.6f;
        if (golgeYol.Count > 0)
        {
            var hedef = d.KareMerkez(golgeYol[0]);
            var yeni = Vector3.MoveTowards(simdi, hedef, hiz * Time.deltaTime);
            if ((yeni - hedef).sqrMagnitude < 0.0004f) golgeYol.RemoveAt(0);
            GolgePoz.Value = yeni;
        }

        // Yakaladı mı? (saklanan koşucuyu göremez)
        var fark = GolgePoz.Value - KosucuPoz.Value;
        fark.y = 0f;
        if (!sakli && fark.magnitude < A.golgeYakalamaMesafesi && TurZamani > 0.5f)
        {
            GolgeAktif.Value = false;
            KosucuOldu(6);
        }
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
        IsaretYayinRpc(nokta, 0);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void IsaretYayinRpc(Vector3 nokta, int tur) => PingOlayi(nokta, tur);

    // Hain Rehber'in sahte işareti: turda bir kez, gerçeğinden zor ayırt edilir (tur = 1)
    [Rpc(SendTo.Server)]
    public void SahteIsaretRpc(Vector3 nokta, RpcParams p = default)
    {
        if (!RehberGecerli(p) || !rehberHain || sahteKullanildi) return;
        sahteKullanildi = true;
        IsaretYayinRpc(nokta, 1);
    }

    // Rehber bir tuzağı dondurur: Rehber'in GÖRDÜĞÜ zamandan itibaren (yani birkaç saniye sonra) çalışmaz
    [Rpc(SendTo.Server)]
    public void DondurRpc(int x, int y, RpcParams p = default)
    {
        var d = DRDunya.Ornek;
        if (!RehberGecerli(p) || d == null || Simdi - sonDondur < A.dondurBekleme) return;
        var k = new Vector2Int(x, y);
        if (!d.TehlikeMi(k)) return;
        sonDondur = Simdi;
        float bas = TurZamani + Onsezi - 0.15f;
        DondurYayinRpc(x, y, bas, bas + A.dondurSuresi);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void DondurYayinRpc(int x, int y, float bas, float son)
    {
        var k = new Vector2Int(x, y);
        DRDunya.Ornek?.Dondur(k, bas, son);
        DondurmaGeldi?.Invoke(k);
    }

    // Rehber haritaya yol çizdi: koşucu yerde parlayan izleri görür
    public static event Action<int[]> YolGeldi;
    double sonYol;

    [Rpc(SendTo.Server)]
    public void YolRpc(int[] kareler, RpcParams p = default)
    {
        if (!RehberGecerli(p) || kareler == null || kareler.Length < 2 || kareler.Length > 64 || Simdi - sonYol < 0.5) return;
        sonYol = Simdi;
        YolYayinRpc(kareler);
    }

    [Rpc(SendTo.ClientsAndHost)]
    void YolYayinRpc(int[] kareler) => YolGeldi?.Invoke(kareler);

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
            DurakDurum.Value = 0;
            GolgeAktif.Value = false;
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
