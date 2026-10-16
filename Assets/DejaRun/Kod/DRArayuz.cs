using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// DÉJÀ RUN - Menü, lobi, oyun içi yazılar (HUD) ve tur sonu ekranı
// Arayüzün kendisi editörde kuruluyor (DÉJÀ RUN > Sahneyi + Menüyü Kur); bu script sadece yönetir.
// Panellerin yerini / boyutunu sahnede elle değiştirebilirsin, bağlantılar bozulmaz.

public class DRArayuz : MonoBehaviour
{
    [Header("Paneller")]
    public GameObject anaMenu;
    public GameObject nasilPanel;
    public GameObject baglaniyorPanel;
    public GameObject lobiPanel;
    public GameObject hudPanel;
    public GameObject sonucPanel;

    [Header("Ana menü")]
    public TMP_InputField ipInput;
    public TMP_InputField kodInput;
    public TMP_Text bilgiText;
    public TMP_Text baglaniyorText;

    [Header("Lobi")]
    public TMP_Text lobiOyuncuText;
    public TMP_Text lobiBaglantiText;
    public TMP_Text lobiAciklamaText;
    public TMP_Text lobiIlkKosucuText;
    public TMP_Text lobiBekleText;
    public TMP_Text lobiMesajText;
    public Button isBirligiButon;
    public Button hainButon;
    public Button ilkKosucuButon;
    public Button baslatButon;

    [Header("Oyun içi (HUD)")]
    public TMP_Text hudRol;
    public TMP_Text hudAciklama;
    public TMP_Text hudZaman;
    public TMP_Text hudSure;
    public TMP_Text hudSkor;
    public TMP_Text hudOrta;
    public TMP_Text hudIpucu;
    [Tooltip("Rehber'in DUR / KOŞ / BEKLE sinyali (ekranın ortasında büyük)")]
    public TMP_Text hudSinyal;
    [Tooltip("Koşucuya Rehber işaretinin yönünü gösteren ok")]
    public Image hudIsaretOk;
    public TMP_Text hudIsaretMesafe;

    [Header("Tur sonu")]
    public TMP_Text sonucBaslik;
    public TMP_Text sonucMesaj;
    public GameObject sonucButonlar;
    public Button lobiyeDonButon;

    // Tasarım renkleri: kehribar = ŞİMDİ (koşucu), camgöbeği = +3 SN (rehber)
    public static readonly Color Kehribar = new Color(1f, 0.69f, 0.13f);
    public static readonly Color Camgobegi = new Color(0.22f, 0.88f, 1f);

    const string IP_ANAHTAR = "dejarun_ip";
    static string bekleyenMesaj = "";

    bool mesgul, ayriliyor, nasilAcik;
    string hostIp = "";

    static DRAyarlar A => DRAyarlar.Al();

    int sonSinyal = -1;
    float sinyalZamani = -100f;

    void OnEnable() => DROyun.SinyalGeldi += SinyalGeldi;
    void OnDisable() => DROyun.SinyalGeldi -= SinyalGeldi;

    void SinyalGeldi(int s)
    {
        sonSinyal = s;
        sinyalZamani = Time.unscaledTime;
    }

    static readonly string[] SinyalYazilari = { "DUR!", "KOŞ!", "BEKLE" };
    static readonly Color[] SinyalRenkleri =
    {
        new Color(1f, 0.3f, 0.28f), new Color(0.35f, 1f, 0.5f), new Color(1f, 0.69f, 0.13f)
    };

    void SinyalGoster(bool kosucu)
    {
        if (hudSinyal == null) return;
        float t = Time.unscaledTime - sinyalZamani;
        bool goster = sonSinyal >= 0 && t < 1.8f;
        if (hudSinyal.gameObject.activeSelf != goster) hudSinyal.gameObject.SetActive(goster);
        if (!goster) return;
        hudSinyal.text = SinyalYazilari[sonSinyal];
        var c = SinyalRenkleri[sonSinyal];
        c.a = Mathf.Clamp01((1.8f - t) / 0.4f);
        hudSinyal.color = c;
        // Koşucuda büyük ve "patlayarak", Rehber'de küçük onay
        float temel = kosucu ? 1f : 0.45f;
        hudSinyal.rectTransform.localScale = Vector3.one * temel * (1f + 0.35f * Mathf.Exp(-t * 9f));
    }

    // Koşucu: Rehber işaretine doğru ok + uzaklık
    void IsaretOku(bool kosucu)
    {
        if (hudIsaretOk == null) return;
        var cam = Camera.main;
        bool goster = kosucu && DRIsaret.Aktif && cam != null && DRYerel.Ornek != null;
        if (hudIsaretOk.gameObject.activeSelf != goster) hudIsaretOk.gameObject.SetActive(goster);
        if (hudIsaretMesafe != null && hudIsaretMesafe.gameObject.activeSelf != goster) hudIsaretMesafe.gameObject.SetActive(goster);
        if (!goster) return;

        var hedef = DRIsaret.SonKonum + Vector3.up * 1f;
        var ekran = cam.WorldToScreenPoint(hedef);
        var merkez = new Vector2(Screen.width, Screen.height) * 0.5f;
        var yon = (Vector2)ekran - merkez;
        if (ekran.z < 0f) yon = -yon; // arkamızda
        float kenar = Mathf.Min(Screen.width, Screen.height) * 0.42f;
        bool ekranda = ekran.z > 0f && Mathf.Abs(yon.x) < Screen.width * 0.45f && Mathf.Abs(yon.y) < Screen.height * 0.45f;
        Vector2 nokta = ekranda ? (Vector2)ekran + Vector2.up * 60f
                                : merkez + yon.normalized * kenar;
        float aci = ekranda ? 180f : Mathf.Atan2(yon.y, yon.x) * Mathf.Rad2Deg - 90f;

        var ebeveyn = (RectTransform)hudIsaretOk.rectTransform.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(ebeveyn, nokta, null, out var yerel);
        hudIsaretOk.rectTransform.anchoredPosition = yerel;
        hudIsaretOk.rectTransform.localRotation = Quaternion.Euler(0f, 0f, aci);
        float nabiz = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 10f);
        hudIsaretOk.rectTransform.localScale = Vector3.one * nabiz;

        if (hudIsaretMesafe != null)
        {
            var av = DRYerel.Ornek.KosucuKonumu;
            float m = Vector2.Distance(new Vector2(av.x, av.z), new Vector2(DRIsaret.SonKonum.x, DRIsaret.SonKonum.z));
            hudIsaretMesafe.text = $"İŞARET  {m:0} m";
            hudIsaretMesafe.rectTransform.anchoredPosition = yerel + (ekranda ? Vector2.up * 50f : -yon.normalized * 70f);
        }
    }

    // ================================================================ başlangıç
    void Start()
    {
        var nm = NetworkManager.Singleton;
        if (nm == null)
        {
            Bilgi("NetworkManager bulunamadı! Üst menüden: DÉJÀ RUN > Sahneyi + Menüyü Kur");
            return;
        }
        DRBaglanti.OnayAyarla();
        nm.OnClientDisconnectCallback += BaglantiKoptu;

        if (ipInput != null) ipInput.text = PlayerPrefs.GetString(IP_ANAHTAR, "127.0.0.1");
        if (kodInput != null)
            kodInput.onValidateInput += (metin, sira, harf) =>
                char.IsLetterOrDigit(harf) ? char.ToUpperInvariant(harf) : '\0';

        Bilgi(bekleyenMesaj);
        bekleyenMesaj = "";
    }

    void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= BaglantiKoptu;
    }

    // ================================================================ butonlar: ana menü
    public async void OnlineOdaKur()
    {
        if (mesgul || Mesgulmu()) return;
        mesgul = true;
        Bilgi("Online oda kuruluyor...");
        try
        {
            await DRBaglanti.OnlineOdaKur();
            Bilgi("");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Hata("Oda kurulamadı: " + e.Message +
                 "\n(Proje Unity Cloud'a bağlı mı? Edit > Project Settings > Services)");
        }
        mesgul = false;
    }

    public async void KodlaKatil()
    {
        if (mesgul || Mesgulmu()) return;
        string kod = kodInput != null ? kodInput.text.Trim() : "";
        if (string.IsNullOrEmpty(kod)) { Bilgi("Önce arkadaşının oda kodunu yaz."); return; }

        mesgul = true;
        Bilgi($"{kod} odasına bağlanılıyor...");
        try
        {
            await DRBaglanti.OnlineKatil(kod);
            Bilgi("");
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Hata("Odaya girilemedi. Kod doğru mu?");
        }
        mesgul = false;
    }

    public void LanHost()
    {
        if (mesgul || Mesgulmu()) return;
        hostIp = DRBaglanti.YerelIp();
        if (!DRBaglanti.LanHost()) Bilgi("Oyun kurulamadı. 7777 portunu başka bir program kullanıyor olabilir.");
    }

    public void LanKatil()
    {
        if (mesgul || Mesgulmu()) return;
        string ip = ipInput != null ? ipInput.text : "";
        PlayerPrefs.SetString(IP_ANAHTAR, ip);
        if (DRBaglanti.LanKatil(ip)) Bilgi($"{ip} adresine bağlanılıyor...");
        else Bilgi("Bağlantı başlatılamadı.");
    }

    public void NasilAc() => nasilAcik = true;
    public void NasilKapat() => nasilAcik = false;

    public void OyundanCik()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ================================================================ butonlar: lobi
    public void ModIsBirligi() => DROyun.Ornek?.SunucuModSec(OyunModu.IsBirligi);
    public void ModHain() { /* 2. adımda açılacak */ }
    public void IlkKosucuDegistir() => DROyun.Ornek?.SunucuIlkKosucuDegistir();
    public void Baslat() => DROyun.Ornek?.SunucuOyunuBaslat();
    public void LobiyeDon() => DROyun.Ornek?.SunucuLobiyeDon();
    public void Ayril() => AnaMenuyeDon("");

    // ================================================================ ekranı güncelle
    void Update()
    {
        var nm = NetworkManager.Singleton;
        var oyun = DROyun.Ornek;
        bool aktif = nm != null && nm.IsListening && !ayriliyor;
        bool hazir = aktif && oyun != null && oyun.IsSpawned;
        var a = hazir ? oyun.SuAnkiAsama : Asama.Lobi;

        Ac(anaMenu, !aktif && !ayriliyor); // "Nasıl oynanır" paneli menünün üstüne açılır
        Ac(nasilPanel, !aktif && nasilAcik);
        Ac(baglaniyorPanel, (aktif && !hazir) || ayriliyor || (mesgul && !aktif));
        Ac(lobiPanel, hazir && a == Asama.Lobi);
        Ac(hudPanel, hazir && (a == Asama.Oyun || a == Asama.TurSonu));
        Ac(sonucPanel, hazir && (a == Asama.TurSonu || a == Asama.OyunBitti));

        if (baglaniyorText != null)
            baglaniyorText.text = ayriliyor ? "Menüye dönülüyor..." : "Bağlanılıyor...";

        if (!hazir) return;
        if (a == Asama.Lobi) Lobi(oyun);
        else
        {
            if (a != Asama.OyunBitti) Hud(oyun);
            if (a == Asama.TurSonu || a == Asama.OyunBitti) Sonuc(oyun, a);
        }
    }

    void Lobi(DROyun oyun)
    {
        bool host = oyun.IsServer;
        int n = oyun.OyuncuSayisi.Value;

        Yaz(lobiOyuncuText, $"OYUNCULAR  {n}/2" + (n < 2 ? "   <color=#7C8696>arkadaşın bekleniyor...</color>" : "   <color=#39E0FF>hazır</color>"));

        string baglanti;
        if (DRBaglanti.OnlineMi)
            baglanti = $"<size=60%><color=#7C8696>ODA KODU</color></size>\n<size=180%><color=#FFB020><b>{DRBaglanti.Kod}</b></color></size>\n<size=70%><color=#7C8696>Arkadaşın bu kodu yazıp KATIL'a bassın</color></size>";
        else if (host)
            baglanti = $"<size=60%><color=#7C8696>IP ADRESİN</color></size>\n<size=150%><color=#FFB020><b>{hostIp}</b></color></size>\n<size=70%><color=#7C8696>Arkadaşın bu adresi yazıp KATIL'a bassın (aynı ağ)</color></size>";
        else
            baglanti = "Host'a bağlandın!";
        Yaz(lobiBaglantiText, baglanti);

        var mod = oyun.Mod;
        Secili(isBirligiButon, mod == OyunModu.IsBirligi);
        Secili(hainButon, mod == OyunModu.Hain);
        if (isBirligiButon != null) isBirligiButon.interactable = host;
        if (hainButon != null) hainButon.interactable = false; // 2. adımda açılacak

        Yaz(lobiAciklamaText, mod == OyunModu.IsBirligi
            ? "İkiniz bir takımsınız. Rehber haritayı 3 saniye İLERİDEN görür, koşucu karanlıkta koşar.\n" +
              $"Çıkışa ulaşınca seviye atlarsınız ve roller değişir. {A.baslangicCan} canınız var."
            : "Hain modu yakında!");

        bool benIlk = host ? oyun.IlkKosucuHost.Value : !oyun.IlkKosucuHost.Value;
        Yaz(lobiIlkKosucuText, "İLK KOŞUCU:  " + (benIlk ? "SEN" : "ARKADAŞIN"));
        if (ilkKosucuButon != null) ilkKosucuButon.interactable = host;

        if (baslatButon != null)
        {
            baslatButon.gameObject.SetActive(host);
            baslatButon.interactable = n >= 2;
        }
        Yaz(lobiBekleText, host ? (n < 2 ? "Başlatmak için 2 oyuncu gerekli." : "") : "Host'un oyunu başlatması bekleniyor...");
        Yaz(lobiMesajText, oyun.Mesaj.Value.ToString());
    }

    void Hud(DROyun oyun)
    {
        bool kosucu = oyun.BenKosucuyum;
        float tz = oyun.TurZamani;

        Yaz(hudRol, kosucu ? "KOŞUCU" : "REHBER");
        if (hudRol != null) hudRol.color = kosucu ? Kehribar : Camgobegi;
        Yaz(hudAciklama, kosucu
            ? "Sadece fenerinin aydınlattığını görüyorsun. Tuzaklar sana görünmez!"
            : $"Haritayı {A.onseziSuresi:0} saniye İLERİDEN görüyorsun. Karakter koşucunun ŞİMDİKİ yeri.");
        Yaz(hudZaman, kosucu ? "ŞİMDİ" : $"+{A.onseziSuresi:0} SANİYE SONRASI");
        if (hudZaman != null) hudZaman.color = kosucu ? Kehribar : Camgobegi;

        float kalan = Mathf.Max(0f, oyun.TurSuresi.Value - Mathf.Max(0f, tz));
        Yaz(hudSure, $"{Mathf.CeilToInt(kalan)} sn");
        if (hudSure != null) hudSure.color = kalan < 10f ? new Color(1f, 0.35f, 0.3f) : Color.white;

        Yaz(hudSkor, $"Seviye {oyun.Zorluk.Value}\nCan: {oyun.Can.Value}");

        string orta = "";
        if (oyun.SuAnkiAsama == Asama.Oyun)
        {
            if (tz < 0f) orta = Mathf.CeilToInt(-tz).ToString();
            else if (tz < 0.8f) orta = "BAŞLA!";
        }
        Yaz(hudOrta, orta);

        Yaz(hudIpucu, kosucu
            ? (A.kosucuFPS ? "WASD: Hareket   •   Fare: Bak (tıkla, ESC bırakır)   •   Tuzakları göremezsin ama DUYARSIN!"
                           : "WASD / Ok tuşları: Hareket   •   Tuzakları göremezsin ama DUYARSIN!")
            : $"Sol tık / Q: İŞARET koy   •   <color=#FF4D47>1</color> DUR   •   <color=#59FF80>2</color> KOŞ   •   <color=#FFB020>3</color> BEKLE   •   Gördüğün her şey {A.onseziSuresi:0} sn sonra olacak!");

        SinyalGoster(kosucu);
        IsaretOku(kosucu);
    }

    void Sonuc(DROyun oyun, Asama a)
    {
        bool bitti = a == Asama.OyunBitti;
        Yaz(sonucBaslik, bitti ? "OYUN BİTTİ" : "TUR BİTTİ");
        Yaz(sonucMesaj, oyun.Mesaj.Value.ToString());
        Ac(sonucButonlar, bitti);
        if (lobiyeDonButon != null)
        {
            lobiyeDonButon.interactable = oyun.IsServer;
            var t = lobiyeDonButon.GetComponentInChildren<TMP_Text>();
            if (t != null) t.text = oyun.IsServer ? "LOBİYE DÖN" : "HOST BEKLENİYOR";
        }
    }

    // ================================================================ menüye dönüş
    void BaglantiKoptu(ulong id)
    {
        var nm = NetworkManager.Singleton;
        if (nm == null || nm.IsServer || ayriliyor) return; // host için: arkadaş çıktı, DROyun halleder
        string sebep = string.IsNullOrEmpty(nm.DisconnectReason) ? "" : nm.DisconnectReason;
        bool hicBaglanmadi = DROyun.Ornek == null || !DROyun.Ornek.IsSpawned;
        AnaMenuyeDon(sebep != "" ? sebep
            : hicBaglanmadi ? "Bağlanılamadı. Adres / kod doğru mu, aynı ağda mısınız?"
            : "Host ile bağlantı koptu.");
    }

    public void AnaMenuyeDon(string mesaj)
    {
        if (ayriliyor) return;
        ayriliyor = true;
        bekleyenMesaj = mesaj;

        DRBaglanti.OturumdanCik(); // online oyundaysak Unity oturumundan da çık
        var nm = NetworkManager.Singleton;
        if (nm != null)
        {
            nm.OnClientDisconnectCallback -= BaglantiKoptu;
            nm.Shutdown();
            Destroy(nm.gameObject); // sahne yeniden yüklenince yenisi gelecek, çift olmasın
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // ================================================================ yardımcılar
    bool Mesgulmu()
    {
        var nm = NetworkManager.Singleton;
        return nm == null || nm.IsListening;
    }

    void Hata(string m)
    {
        Bilgi(m);
        DRBaglanti.OturumdanCik();
    }

    void Bilgi(string m) => Yaz(bilgiText, m);

    static void Yaz(TMP_Text t, string s)
    {
        if (t != null && t.text != s) t.text = s;
    }

    static void Ac(GameObject go, bool acik)
    {
        if (go != null && go.activeSelf != acik) go.SetActive(acik);
    }

    static void Secili(Button b, bool secili)
    {
        if (b == null) return;
        var e = b.GetComponent<DRButonEfekt>();
        if (e != null) e.Secili = secili;
    }
}
