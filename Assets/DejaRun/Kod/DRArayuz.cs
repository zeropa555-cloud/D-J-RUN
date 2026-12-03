// ============================================================================
// DÉJÀ RUN · DRArayuz.cs
// Mekanik: Arayüz yöneticisi: menü, lobi, oyun içi yazılar (HUD), Rehber sinyalleri ve tur sonu
//          ekranı.
// Neden:   Arayüz editörde kuruluyor, bu script sadece yönetiyor; paneller elle taşınsa da
//          bağlantılar bozulmuyor.
// ============================================================================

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
    public GameObject ayarlarPanel;
    [Tooltip("Oyun içinde ESC ile açılan menü")]
    public GameObject duraklatPanel;
    public GameObject karakterPanel;
    public GameObject profilPanel;
    public GameObject ekipPanel;

    [Header("Profil kartı (ana menü)")]
    public TMP_Text profilAdText;
    public TMP_Text profilAltText;
    public TMP_Text profilLevelText;     // kartın sağındaki "LV 7" rozeti
    public RectTransform profilXpDolgu;  // kartın altındaki ince XP çubuğu (anchorMax.x = oran)

    public TMP_Text sonucTekrarText;     // "TEKRAR · SON ANLAR" / "ÖLÜM ANI · YAVAŞ ÇEKİM"

    [Header("Tur özeti (sonuç ekranı)")]
    public GameObject ozetKart;
    public TMP_Text ozetDegerler;
    public TMP_Text ozetXpText;          // "+135 XP"
    public TMP_Text ozetLevelText;       // "LV 4  ·  GEZGİN" / "LEVEL ATLADIN!"
    public TMP_Text ozetXpSatirlar;      // XP dökümü
    public RectTransform ozetXpDolgu;

    [Header("Ana menü")]
    public TMP_InputField ipInput;
    public TMP_InputField kodInput;
    public TMP_Text bilgiText;
    public TMP_Text baglaniyorText;
    public TMP_Text anaRekorText;
    public TMP_Text menuSekilText;       // arkada dönen haritanın şekli
    public TMP_Text gunlukText;          // günlük meydan okuma: tarih, rekor, deneme

    [Header("Lobi")]
    public TMP_Text lobiOyuncuText;
    public GameObject lobiArkadasAvatar;
    public Button hazirButon;            // misafir: HAZIRIM
    public TMP_Text hazirButonYazi;
    public TMP_Text lobiBaglantiText;
    public TMP_Text lobiAciklamaText;
    public TMP_Text lobiIlkKosucuText;
    public TMP_Text lobiBekleText;
    public TMP_Text lobiMesajText;
    public Button isBirligiButon;
    public Button hainButon;
    public Button ilkKosucuButon;
    public Button baslatButon;
    public Button karakterButon;
    public TMP_Text karakterText;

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
    [Tooltip("Pil / anahtar / déjà vu durumu (sağ alt)")]
    public TMP_Text hudDurum;
    public TMP_Text hudYetenek;          // koşucu: çapa / kristal / suçla, rehber: dondurma / sahte işaret
    public DRYetenekCubugu hudYetenekCubugu;
    public Button sunumButon;
    public GameObject hudEnerjiKok;      // rehber enerji çubuğu
    public TMP_Text hudEnerjiYazi;
    public RectTransform hudEnerjiDolgu;
    [Tooltip("Hain modunda Rehber'in gizli görevi / koşucuya uyarı")]
    public TMP_Text hudGorev;
    [Tooltip("Déjà vu anında ekranda büyük yazı")]
    public TMP_Text hudDejavu;
    [Tooltip("İlk turlarda çıkan eğitim ipucu kartı")]
    public CanvasGroup hudKoc;
    public TMP_Text hudKocYazi;
    public TMP_Text hudKocSayac;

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

    bool mesgul, ayriliyor, nasilAcik, ayarlarAcik, karakterAcik, profilAcik, adGonderildi, menudeydi;
    int gonderilenLevel, ozetGorulenTur = -1, ozetSonLv;
    bool fotoGonderildi, fotoCevaplandi, ekipAcik;
    int gonderilenKozmetik = -1;
    float ozetBas;

    public void KarakterAc() => karakterAcik = true;
    public void KarakterKapat() => karakterAcik = false;
    public void ProfilAc() { profilAcik = true; nasilAcik = ayarlarAcik = ekipAcik = false; }
    public void EkipAc() { ekipAcik = true; nasilAcik = ayarlarAcik = profilAcik = false; }
    public void EkipKapat() => ekipAcik = false;
    public void ProfilKapat() { profilAcik = false; ProfilKartiYenile(); }

    void ProfilKartiYenile()
    {
        int xp = DRProfil.XP;
        int lv = DRProfil.LevelHesapla(xp, out int ilerleme, out int gereken);
        Yaz(profilAdText, $"{DRProfil.Ad}   <size=62%><color=#39E0FF>{DRProfil.Rutbe(lv)}</color></size>");
        Yaz(profilLevelText, $"<size=55%><color=#7C8696>LV</color></size>{lv}");
        Yaz(profilAltText, (gereken > 0 ? $"<color=#39E0FF>{ilerleme}/{gereken} XP</color>   ·   " : "<color=#39E0FF>MAKS LEVEL</color>   ·   ") +
            $"{DRProfil.Kacis} KAÇIŞ   ·   <color=#FFB020>{DRProfil.AcikSayisi}/{DRProfil.Basarimlar.Length}</color> BAŞARIM");
        Doldur(profilXpDolgu, DRProfil.Oran(xp));
    }

    static void Doldur(RectTransform r, float oran)
    {
        if (r == null) return;
        r.anchorMax = new Vector2(Mathf.Clamp01(oran), r.anchorMax.y);
    }
    // Ortak duraklatma (ağdan): zaman durduysa iki oyuncuda da girdi kapalı
    public static bool Duraklatildi => DROyun.Ornek != null && DROyun.Ornek.IsSpawned && DROyun.Ornek.ZamanDurdu;

    public void DevamEt() => DROyun.Ornek?.DevamRpc();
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

    // ---------------------------------------------------------------- duraklatma paneli
    [Header("Duraklatma")]
    public TMP_Text durakDurumText;
    public TMP_Text devamYazi;

    void DurakPaneli(DROyun oyun)
    {
        string Durum(bool h) => h ? "<color=#59FF80><b>HAZIR</b></color>" : "<color=#7C8696>bekliyor...</color>";
        Yaz(durakDurumText, $"SEN  {Durum(oyun.BenHazirim)}          ARKADAŞIN  {Durum(oyun.ArkadasHazir)}");
        Yaz(devamYazi, oyun.BenHazirim ? "HAZIRIM  (iptal)" : "DEVAM");
    }

    // ---------------------------------------------------------------- eğitim ipuçları
    static readonly string[] KosucuIpuclari =
    {
        "<b>{HAREKET}</b> ile yürü, <b>fare</b> ile etrafa bak. Ekrana tıklayınca fare kilitlenir, <b>ESC</b> menüyü açar.",
        "Tuzakları <b>göremezsin</b> ama yaklaşınca <b>DUYARSIN</b>. Ateş çıtırdar, bıçak vınlar, kaya gürler.",
        "Rehberin <color=#39E0FF>ışık sütunu</color> koyarsa oraya git, yerde <color=#39E0FF>oklar</color> belirirse takip et. <color=#FF4D47>DUR</color> derse hemen dur!",
        "Fenerin pili azalıyor. Yerdeki <color=#59FF80>yeşil pilleri</color> topla.",
        "Sıkışınca <b>{DEJAVU}</b> tuşuna bas: <color=#39E0FF>DÉJÀ VU</color> ile 2 saniye Rehber'in gözünden bak. Turda 1 kez!"
    };
    static readonly string[] RehberIpuclari =
    {
        "Haritayı <color=#39E0FF>3 saniye İLERİDEN</color> görüyorsun. Kızaran kare = 3 sn sonra tehlike.",
        "Haritaya <b>tıkla</b>: koşucunun karanlık ekranında <color=#39E0FF>ışık sütunu</color> çıkar.",
        "Fareyi <b>basılı tutup sürükle</b>: koşucunun yerinde parlayan <color=#39E0FF>OKLARLA YOL</color> çizilir.",
        "<b>{S1}</b> <color=#FF4D47>DUR</color>,  <b>{S2}</b> <color=#59FF80>KOŞ</color>,  <b>{S3}</b> <color=#FFB020>BEKLE</color>: koşucuya anında sinyal gönder.",
        "Koşucu tuzakları göremiyor. Konuşarak yönlendir: <i>\"sağa dön, iki kare ilerle, bekle...\"</i>",
        "Sarı nokta koşucunun ŞİMDİKİ yeri. Haritadaki her şey ondan 3 sn ileride!"
    };

    string[] ipuclari = new string[0];
    int ipucuTur = -1;
    const float IPUCU_SURE = 6f;

    void Ipucu(DROyun oyun, bool kosucu, float tz)
    {
        if (hudKoc == null) return;
        int tur = oyun.Tur.Value;
        if (tur != ipucuTur)
        {
            ipucuTur = tur;
            var liste = new System.Collections.Generic.List<string>();
            // İlk iki tur: temel ipuçları (her oyuncu kendi rolü için)
            if (tur <= 2) liste.AddRange(kosucu ? KosucuIpuclari : RehberIpuclari);
            // Yeni bir şey ilk kez çıktığında
            int z = oyun.Zorluk.Value;
            if (z == A.anahtarSeviyesi || z == A.anahtarSeviyesi + 1)
                liste.Add(kosucu ? "Çıkış <color=#FF4D47>KİLİTLİ</color>! Önce altın <color=#FFB020>ANAHTARI</color> bul."
                                 : "Çıkış kilitli: koşucuyu önce altın <color=#FFB020>ANAHTARA</color> götür.");
            if (z == A.kapiSeviyesi || z == A.kapiSeviyesi + 1)
                liste.Add(kosucu ? "Koridorlarda <b>açılıp kapanan kapılar</b> var. Gürültüsünü duyunca bekle."
                                 : "Kapıların karesi <color=#59FF80>yeşil</color> = açık, <color=#FF4D47>kırmızı</color> = kapalı (3 sn sonrası).");
            if (z == A.sahteCikisSeviyesi || z == A.sahteCikisSeviyesi + 1)
                liste.Add(kosucu ? "Dikkat: bir de <color=#FF4D47>SAHTE ÇIKIŞ</color> var! Hangisi gerçek, Rehber'e sor."
                                 : "<color=#FF4D47>Kırmızı çarpılı</color> çıkış SAHTE. Koşucuyu oradan uzak tut!");
            if (z == A.golgeSeviyesi || z == A.golgeSeviyesi + 1)
                liste.Add(kosucu ? "Bir <color=#FF4D47>GÖLGE</color> seni kovalıyor! Nefesini duyarsan <color=#A066FF>mor perdeli köşeye</color> saklan ve kıpırdama."
                                 : "<color=#FF4D47>Kırmızı halkalı</color> gölge koşucuyu kovalıyor. Onu <color=#A066FF>mor</color> saklanma köşesine yönlendir!");
            if (z == A.ekoSeviyesi || z == A.ekoSeviyesi + 1)
                liste.Add(kosucu ? $"<color=#73D9FF>YANKI KAPISI</color>: plakaya bas, bekle. {A.ekoGecikme:0} sn sonra <color=#73D9FF>yankın</color> da basınca kapı açılır!"
                                 : $"<color=#73D9FF>Mavi plaka</color> kapıyı açar ama sadece koşucunun <b>yankısı</b> ({A.ekoGecikme:0} sn gerisi) basınca.");
            if (z == A.korNoktaSeviyesi || z == A.korNoktaSeviyesi + 1)
                liste.Add(kosucu ? "Rehber'in göremediği bir <color=#A066FF>KÖR NOKTA</color> var. Orada sen anlat: hangi tuzak sesini duyuyorsun?"
                                 : "<color=#A066FF>Mor sisli bölge</color> = KÖR NOKTA. İçini göremezsin, koşucunun duyduklarına güven!");
            if (z == A.karanlikSeviyesi || z == A.karanlikSeviyesi + 1)
                liste.Add(kosucu ? "<color=#A066FF>KARANLIK BÖLGE</color>de fenerin söner. <b>{KRISTAL}</b> ile ışık kristali bırak, Rehber'in oklarına güven."
                                 : "<color=#A066FF>Kesik mor çerçeve</color> = KARANLIK BÖLGE. Koşucu orada hiçbir şey görmez, adım adım yönlendir.");
            if (z == A.kirilmaSeviyesi || z == A.kirilmaSeviyesi + 1)
                liste.Add(kosucu ? "Rehber'in gördüğü gelecek arada bir <color=#B380FF>KIRILIYOR</color>. O anlarda Rehber'e kör güvenme!"
                                 : "Ekran titreyip morarırsa <color=#B380FF>ZAMAN KIRILMASI</color>: bazı tuzaklar yalan söylüyor, bekle!");
            if (z == A.kayanDuvarSeviyesi || z == A.kayanDuvarSeviyesi + 1)
                liste.Add(kosucu ? "<color=#B380FF>Mor çizgili duvarlar</color> inip kalkar. Açılınca kısa yol olur, kapanırken içinde kalma!"
                                 : "<color=#B380FF>Mor çizgili duvarlar</color> inip kalkar, sen 3 sn önceden görürsün. Kısa yolu zamanla!");
            if (tur <= 2)
                liste.Add(kosucu ? "<b>{CAPA}</b>: ZAMAN ÇAPASI bırak, ölürsen orada dirilirsin (zaman ileri atlar).  <b>{KRISTAL}</b>: ışık kristali."
                                 : "Her yardım <color=#39E0FF>ENERJİ</color> harcar. <b>SAĞ TIK</b> bir tuzağı gördüğün andan itibaren DONDURUR.");
            if (oyun.Mod == OyunModu.Hain && tur <= 2)
                liste.Add(kosucu ? "Rehber'den şüphelenirsen <b>{SUCLA}</b> ile SUÇLA. Haklıysan +2, haksızsan −1!"
                                 : "Hainsen <b>{SAHTE}</b> ile bir kez SAHTE işaret koyabilirsin. Dikkat: biraz farklı titrer.");
            if (oyun.Onsezi < A.Onsezi(z - 1) && z > 1)
                liste.Add(kosucu ? "Rehber'in önsezisi kısaldı, artık daha az ileriyi görüyor. Daha dikkatli koş!"
                                 : $"Önsezin kısaldı: artık <color=#39E0FF>+{oyun.Onsezi:0} SN</color> ileriyi görüyorsun.");
            ipuclari = liste.ToArray();
        }

        float t = Mathf.Max(0f, tz);
        int i = Mathf.FloorToInt(t / IPUCU_SURE);
        bool goster = DRTercihler.Ipuclari && oyun.SuAnkiAsama == Asama.Oyun && tz >= 0f && i < ipuclari.Length && !Duraklatildi
                      && oyun.Mod != OyunModu.Egitim && !oyun.BenIzleyiciyim;
        float yerel = t - i * IPUCU_SURE;
        float hedefAlfa = goster ? Mathf.Clamp01(Mathf.Min(yerel / 0.3f, (IPUCU_SURE - yerel) / 0.4f)) : 0f;
        hudKoc.alpha = Mathf.MoveTowards(hudKoc.alpha, hedefAlfa, Time.unscaledDeltaTime * 6f);
        if (goster)
        {
            Yaz(hudKocYazi, DRTuslar.Yaz(ipuclari[i]));
            Yaz(hudKocSayac, $"İPUCU {i + 1}/{ipuclari.Length}");
        }
    }

    // Tuş resmi adı; resim yoksa etikete tuşun adı yazılır
    static string Ik(DRAksiyon a) => DRTusIkon.Eylem(a) != null ? DRTuslar.IkonAdi(a) : "";
    static string Etiket(DRAksiyon a, string ad) => DRTusIkon.Eylem(a) != null ? ad : $"[{DRTuslar.Ad(a)}]  {ad}";

    // Pil, anahtar, déjà vu, hain görevi
    void DurumGoster(DROyun oyun, bool kosucu)
    {
        var yerel = DRYerel.Ornek;
        var dunya = DRDunya.Ornek;
        float pil = kosucu && yerel != null ? yerel.Pil : oyun.KosucuPil.Value;
        string pilRenk = pil < 0.2f ? "#FF4D47" : pil < 0.45f ? "#FFB020" : "#59FF80";
        string s = $"FENER PİLİ <color={pilRenk}><b>%{Mathf.RoundToInt(pil * 100f)}</b></color>";
        if (dunya != null && dunya.AnahtarVar)
            s += oyun.AnahtarAlindi.Value ? "     ANAHTAR <color=#FFB020><b>ALINDI</b></color>" : "     ANAHTAR <color=#7C8696>YOK</color>";
        Yaz(hudDurum, s);

        // Yetenekler: tuş resimleriyle çubuk (sol alt) + durum uyarıları (sağ alt)
        string y = "";
        var cb = hudYetenekCubugu;
        if (cb != null) cb.Basla();
        bool izleyici = oyun.BenIzleyiciyim;
        if (yerel != null && oyun.SuAnkiAsama == Asama.Oyun && !izleyici)
        {
            Color kehribar = Kehribar, camgobegi = Camgobegi, kirmizi = new Color(1f, 0.3f, 0.28f), buz = new Color(0.55f, 0.85f, 1f);
            bool hain = oyun.Mod == OyunModu.Hain;
            if (kosucu)
            {
                if (cb != null)
                {
                    cb.Ekle(Ik(DRAksiyon.Dejavu), "mouse_right", Etiket(DRAksiyon.Dejavu, "DÉJÀ VU"),
                            yerel.DejavuHakki > 0 ? $"{yerel.DejavuHakki} HAK" : "KULLANILDI", yerel.DejavuHakki > 0 && !yerel.DejavuAktif, camgobegi);
                    bool capaHazir = yerel.CapaHakki > 0 && !oyun.CapaVar.Value;
                    cb.Ekle(Ik(DRAksiyon.Capa), "", Etiket(DRAksiyon.Capa, "ZAMAN ÇAPASI"),
                            oyun.CapaVar.Value ? "BIRAKILDI" : capaHazir ? "HAZIR" : "KULLANILDI", capaHazir, new Color(1f, 0.76f, 0.3f));
                    cb.Ekle(Ik(DRAksiyon.Kristal), "", Etiket(DRAksiyon.Kristal, "IŞIK KRİSTALİ"),
                            $"{yerel.KristalHakki} KALDI", yerel.KristalHakki > 0, new Color(0.6f, 0.92f, 1f));
                    if (hain)
                        cb.Ekle(Ik(DRAksiyon.Sucla), "", Etiket(DRAksiyon.Sucla, "SUÇLA  (×2)"),
                                oyun.SuclamaDurum.Value == 0 ? "+" + A.suclamaOdul + " / −" + A.suclamaCeza : oyun.SuclamaDurum.Value == 1 ? "HAKLIYDIN" : "HAKSIZDIN",
                                oyun.SuclamaDurum.Value == 0, kirmizi);
                }
                if (yerel.KaranliktaYim) y = "<color=#A066FF><b>KARANLIK BÖLGE</b>  ·  fener çalışmıyor</color>";
            }
            else
            {
                if (cb != null)
                {
                    float en = yerel.Enerji;
                    cb.Ekle("mouse_left", Ik(DRAksiyon.Isaret), "İŞARET", $"{A.isaretMaliyet:0} ENERJİ", en >= A.isaretMaliyet, camgobegi);
                    cb.Ekle("mouse_move", "", "YOL ÇİZ  (sürükle)", $"{A.yolMaliyet:0} ENERJİ", en >= A.yolMaliyet, camgobegi);
                    cb.Ekle(Ik(DRAksiyon.SinyalDur), Ik(DRAksiyon.SinyalKos), "DUR / KOŞ / BEKLE", $"{A.sinyalMaliyet:0} ENERJİ", en >= A.sinyalMaliyet, kehribar);
                    float dk = yerel.DondurKalan;
                    cb.Ekle("mouse_right", "", "TUZAK DONDUR", dk > 0f ? $"{dk:0} SN" : $"{A.dondurMaliyet:0} ENERJİ",
                            dk <= 0f && en >= A.dondurMaliyet, buz, 1f - dk / Mathf.Max(0.1f, A.dondurBekleme));
                    if (hain && DROyun.BenimGorevimHain && DROyun.GorevTuru == oyun.Tur.Value)
                        cb.Ekle(Ik(DRAksiyon.SahteIsaret), "", Etiket(DRAksiyon.SahteIsaret, "SAHTE İŞARET"),
                                yerel.SahteHakki > 0 ? "1 HAK" : "KULLANILDI", yerel.SahteHakki > 0, kirmizi);
                }
                if (yerel.KirilmaVar) y = "<color=#B380FF><b>ZAMAN KIRILMASI!</b>  ·  bazı tuzaklar yalan söylüyor</color>";
            }
        }
        if (cb != null) cb.Bitir();
        Yaz(hudYetenek, y);

        // Rehber enerjisi
        bool enerji = !kosucu && !izleyici && yerel != null;
        Ac(hudEnerjiKok, enerji);
        if (enerji)
        {
            float o = yerel.Enerji / Mathf.Max(1f, A.enerjiEnFazla);
            Yaz(hudEnerjiYazi, $"ENERJİ  <b>{Mathf.FloorToInt(yerel.Enerji)}</b>  <size=70%><color=#7C8696>işaret {A.isaretMaliyet:0} · yol {A.yolMaliyet:0} · sinyal {A.sinyalMaliyet:0} · dondur {A.dondurMaliyet:0}</color></size>");
            if (hudEnerjiDolgu != null) hudEnerjiDolgu.anchorMax = new Vector2(Mathf.Clamp01(o), 1f);
        }

        // Déjà vu anı
        bool dv = kosucu && yerel != null && yerel.DejavuAktif;
        if (hudDejavu != null && hudDejavu.gameObject.activeSelf != dv) hudDejavu.gameObject.SetActive(dv);

        // Hain modu
        string gorev = "";
        if (oyun.Mod == OyunModu.Hain)
        {
            if (kosucu) gorev = "<color=#7C8696>Rehberin bu tur hain olabilir. Güvenecek misin?</color>";
            else if (DROyun.GorevTuru == oyun.Tur.Value)
                gorev = DROyun.BenimGorevimHain
                    ? "<color=#FF4D47><b>GİZLİ GÖREV: HAİNSİN!</b></color>  Koşucuyu fark ettirmeden bir tuzağa düşür."
                    : "<color=#59FF80><b>GÖREV: DÜRÜSTSÜN.</b></color>  Koşucuyu çıkışa ulaştır, sen de +1 al.";
        }
        if (oyun.Mod == OyunModu.Hain && oyun.SuclamaDurum.Value != 0)
            gorev += oyun.SuclamaDurum.Value == 1 ? "     <color=#59FF80><b>SUÇLAMA: HAKLI</b></color>" : "     <color=#FF4D47><b>SUÇLAMA: HAKSIZ</b></color>";
        Yaz(hudGorev, gorev);
    }

    void SinyalGoster(bool kosucu)
    {
        if (hudSinyal == null) return;
        float t = Time.unscaledTime - sinyalZamani;
        bool goster = sonSinyal >= 0 && t < 1.8f;
        if (hudSinyal.gameObject.activeSelf != goster) hudSinyal.gameObject.SetActive(goster);
        if (!goster) return;
        hudSinyal.text = DRDil.Cevir(SinyalYazilari[sonSinyal]);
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
            hudIsaretMesafe.text = DRDil.Cevir($"İŞARET  {m:0} m");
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
        Yaz(anaRekorText, DRTercihler.RekorYazisi());
        ProfilKartiYenile();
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

    // Tek kişilik modlar: ana menüden tek tıkla (LAN host kurar, lobide kendiliğinden başlar)
    int bekleyenMod = -1;
    public void EgitimBaslat() => TekBaslat(OyunModu.Egitim);
    public void GunlukBaslat() => TekBaslat(OyunModu.Gunluk);

    void TekBaslat(OyunModu m)
    {
        if (mesgul || Mesgulmu()) return;
        bekleyenMod = (int)m;
        HostKur();
    }

    public void LanHost()
    {
        if (mesgul || Mesgulmu()) return;
        bekleyenMod = -1;
        HostKur();
    }

    void HostKur()
    {
        hostIp = DRBaglanti.YerelIp();
        if (!DRBaglanti.LanHost())
        {
            bekleyenMod = -1;
            Bilgi("Oyun kurulamadı. 7777 portunu başka bir program kullanıyor olabilir.");
        }
    }

    public void LanKatil()
    {
        if (mesgul || Mesgulmu()) return;
        string ip = ipInput != null ? ipInput.text : "";
        PlayerPrefs.SetString(IP_ANAHTAR, ip);
        if (DRBaglanti.LanKatil(ip)) Bilgi($"{ip} adresine bağlanılıyor...");
        else Bilgi("Bağlantı başlatılamadı.");
    }

    public void NasilAc() { nasilAcik = true; ayarlarAcik = ekipAcik = false; }
    public void NasilKapat() => nasilAcik = false;
    public void AyarlarAc() { ayarlarAcik = true; nasilAcik = ekipAcik = false; }
    public void AyarlarKapat()
    {
        ayarlarAcik = false;
        Yaz(anaRekorText, DRTercihler.RekorYazisi());
    }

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
    public void ModHain() => DROyun.Ornek?.SunucuModSec(OyunModu.Hain);
    public void ModSunum() => DROyun.Ornek?.SunucuModSec(OyunModu.Sunum);

    public void KarakterDegistir()
    {
        var o = DROyun.Ornek;
        if (o == null || !o.IsSpawned) return;
        int n = Mathf.Max(1, DRYerel.KarakterSayisi), k = o.BenimKarakter;
        do k = (k + 1) % n; while (k != 0 && !DRProfil.KarakterAcik(k));
        o.KarakterSecRpc(k);
    }
    public void IlkKosucuDegistir() => DROyun.Ornek?.SunucuIlkKosucuDegistir();
    public void Baslat() => DROyun.Ornek?.SunucuOyunuBaslat();
    public void HazirDegistir()
    {
        var o = DROyun.Ornek;
        if (o != null && o.IsSpawned && !o.IsServer) o.HazirRpc(!o.MisafirHazir.Value);
    }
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
        Ac(profilPanel, !aktif && profilAcik);
        if (!aktif) Yaz(menuSekilText, DRYerel.MenuSekilAdi == "" ? "" : $"ARKADAKİ HARİTA:  <color=#B380FF><b>{DRYerel.MenuSekilAdi}</b></color>");
        Ac(ekipPanel, !aktif && ekipAcik);
        if (!(hazir && a == Asama.Lobi)) karakterAcik = false;
        Ac(karakterPanel, karakterAcik);
        // Bağlanınca adımızı karşıya bildir
        if (!hazir) adGonderildi = false;
        else if (!adGonderildi || gonderilenLevel != DRProfil.Level || gonderilenKozmetik != DRKozmetik.Paket)
        {
            adGonderildi = true;
            gonderilenLevel = DRProfil.Level;
            gonderilenKozmetik = DRKozmetik.Paket;
            oyun.AdRpc(new Unity.Collections.FixedString32Bytes(DRProfil.Ad), gonderilenLevel, gonderilenKozmetik);
        }
        // Profil fotoğrafı: iki oyuncu olunca bir kez yolla; arkadaşınki gelince bir kez de cevap ver
        if (!hazir || oyun.OyuncuSayisi.Value < 2)
        {
            fotoGonderildi = fotoCevaplandi = false;
            DRFoto.ArkadasTemizle();
        }
        else
        {
            if (!fotoGonderildi) { fotoGonderildi = true; oyun.FotoRpc(DRFoto.AgVerisi); }
            if (DRFoto.CevapBekliyor)
            {
                DRFoto.CevapBekliyor = false;
                if (!fotoCevaplandi) { fotoCevaplandi = true; oyun.FotoRpc(DRFoto.AgVerisi); }
            }
        }
        bool menude = !aktif && !ayriliyor;
        if (menude && !menudeydi) ProfilKartiYenile();
        menudeydi = menude;
        // Oyun içi duraklatma menüsü (ESC). Oyun ağda devam eder, sadece bu ekran durur.
        // ESC: duraklatmayı başlatır (3 sn geri sayım, sonra iki oyuncuda da durur).
        // Duraklatılmışken ESC / DEVAM = "hazırım". İkisi de hazır olunca 3 sn sonra devam.
        var durak = hazir ? oyun.DurakHali : DROyun.Durak.Yok;
        if (hazir && a == Asama.Oyun && DRInput.Basildi(DRTus.Esc))
        {
            if (ayarlarAcik) ayarlarAcik = false;
            else if (durak == DROyun.Durak.Yok) oyun.DuraklatRpc();
            else if (durak == DROyun.Durak.Duraklatildi) oyun.DevamRpc();
        }
        if (aktif && durak == DROyun.Durak.Yok && hazir) ayarlarAcik = false;
        Ac(duraklatPanel, durak == DROyun.Durak.Duraklatildi && !ayarlarAcik);
        Ac(ayarlarPanel, ayarlarAcik && (!aktif || durak == DROyun.Durak.Duraklatildi));
        if (durak == DROyun.Durak.Duraklatildi) DurakPaneli(oyun);
        Ac(baglaniyorPanel, (aktif && !hazir) || ayriliyor || (mesgul && !aktif));
        // Eğitim / günlük: lobiye düşer düşmez başlat
        if (hazir && a == Asama.Lobi && oyun.IsServer && bekleyenMod >= 0)
        {
            oyun.SunucuModSec((OyunModu)bekleyenMod);
            bekleyenMod = -1;
            oyun.SunucuOyunuBaslat();
        }
        if (!aktif) Yaz(gunlukText, DRGunluk.Ozet());
        Ac(lobiPanel, hazir && a == Asama.Lobi);
        Ac(hudPanel, hazir && a == Asama.Oyun); // tur sonunda ekran tekrara kalsın
        Ac(sonucPanel, hazir && (a == Asama.TurSonu || a == Asama.OyunBitti));

        if (baglaniyorText != null)
            baglaniyorText.text = DRDil.Cevir(ayriliyor ? "Menüye dönülüyor..." : "Bağlanılıyor...");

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

        bool misafirHazir = oyun.MisafirHazir.Value;
        string hazirEk(bool misafir) => misafir ? (misafirHazir ? " <size=70%><color=#59FF80>HAZIR</color></size>" : " <size=70%><color=#7C8696>bekliyor</color></size>") : "";
        string adlar = n >= 2
            ? $"   <color=#FFB020>{oyun.BenimAdim}</color> <size=70%><color=#7C8696>LV{DRProfil.Level}</color></size>{hazirEk(!host)}  <color=#7C8696>&</color>  " +
              $"<color=#39E0FF>{oyun.ArkadasAdi}</color> <size=70%><color=#7C8696>LV{oyun.ArkadasLeveli}</color></size>{hazirEk(host)}"
            : "";
        Ac(lobiArkadasAvatar, n >= 2);
        Yaz(lobiOyuncuText, $"OYUNCULAR  {n}/2" + (n < 2 ? "   <color=#7C8696>arkadaşın bekleniyor...</color>" : adlar));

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
        Secili(sunumButon, mod == OyunModu.Sunum);
        if (sunumButon != null) sunumButon.interactable = host;
        if (isBirligiButon != null) isBirligiButon.interactable = host;
        if (hainButon != null) hainButon.interactable = host;

        Yaz(lobiAciklamaText, mod == OyunModu.Egitim ? "<color=#FFB020>EĞİTİM</color>: tek kişilik, adım adım oyunu öğreten bölüm."
            : mod == OyunModu.Gunluk ? $"<color=#FFB020>GÜNLÜK MEYDAN OKUMA</color>: bugün herkese aynı harita. {DRGunluk.Ozet()}"
            : mod == OyunModu.Sunum
            ? $"<color=#FFB020>SUNUM MODU</color>: hocaya göstermek için. <b>Tek kişiyle</b> başlar, süre ve can yok, {DRSunum.Sayi} bölüm. Katılan ikinci kişi (hoca) <b>serbest kamerayla</b> izler.\n" +
              "<b>F1</b> panel  <b>F2</b> ölümsüz  <b>F3</b> ikili görüntü  <b>F4/F6</b> bölüm  <b>F5</b> baştan  <b>F7</b> rol değiştir"
            : mod == OyunModu.IsBirligi
            ? "İkiniz bir takımsınız. Rehber haritayı 3 saniye İLERİDEN görür, koşucu karanlıkta koşar.\n" +
              $"Çıkışa ulaşınca seviye atlarsınız ve roller değişir. {A.baslangicCan} canınız var."
            : $"{A.hainTurSayisi} tur, puanla. Bazı turlarda Rehber'e gizlice <color=#FF4D47>HAİN</color> görevi verilir: koşucuyu tuzağa düşürmek!\n" +
              "Koşucu çıkarsa +2, dürüst Rehber +1. Hain Rehber koşucuyu öldürürse +2. Koşucu: rehberine güvenecek misin?");

        int kSayi = DRYerel.KarakterSayisi;
        if (karakterButon != null) karakterButon.gameObject.SetActive(kSayi > 1);
        int arkadasK = host ? oyun.KarakterMisafir.Value : oyun.KarakterHost.Value;
        Yaz(karakterText, $"KARAKTER:  {DRYerel.KarakterAdi(oyun.BenimKarakter)}" +
            (n >= 2 ? $"   <size=70%><color=#7C8696>ARKADAŞ: {DRYerel.KarakterAdi(arkadasK)}</color></size>" : ""));

        bool benIlk = host ? oyun.IlkKosucuHost.Value : !oyun.IlkKosucuHost.Value;
        Yaz(lobiIlkKosucuText, "İLK KOŞUCU:  " + (benIlk ? "SEN" : "ARKADAŞIN"));
        if (ilkKosucuButon != null) ilkKosucuButon.interactable = host;

        if (baslatButon != null)
        {
            baslatButon.gameObject.SetActive(host);
            baslatButon.interactable = mod == OyunModu.Sunum || mod == OyunModu.Egitim || mod == OyunModu.Gunluk || (n >= 2 && misafirHazir);
        }
        if (hazirButon != null)
        {
            hazirButon.gameObject.SetActive(!host);
            Secili(hazirButon, misafirHazir);
        }
        Yaz(hazirButonYazi, misafirHazir ? "HAZIRSIN  (iptal)" : "HAZIRIM");
        Yaz(lobiBekleText, mod == OyunModu.Egitim || mod == OyunModu.Gunluk
            ? (host ? "Tek kişiyle başlar. BAŞLAT'a bas." : "Host başlatacak...")
            : mod == OyunModu.Sunum
            ? (host ? "Sunum modu tek kişiyle de başlar. BAŞLAT'a bas." : "Sen İZLEYİCİSİN: serbest kamerayla gezeceksin. Host başlatacak...")
            : host
            ? (n < 2 ? "Başlatmak için 2 oyuncu gerekli." : misafirHazir ? "<color=#59FF80>Arkadaşın hazır!</color> BAŞLAT'a basabilirsin." : "Arkadaşının HAZIRIM'a basması bekleniyor...")
            : misafirHazir ? "Hazırsın! Host'un başlatması bekleniyor..." : "Hazır olunca HAZIRIM'a bas.");
        Yaz(lobiMesajText, oyun.Mesaj.Value.ToString());
    }

    void Hud(DROyun oyun)
    {
        bool kosucu = oyun.BenKosucuyum;
        float tz = oyun.TurZamani;

        bool izleyici = oyun.BenIzleyiciyim;
        Yaz(hudRol, izleyici ? "İZLEYİCİ" : kosucu ? "KOŞUCU" : "REHBER");
        if (hudRol != null) hudRol.color = izleyici ? Color.white : kosucu ? Kehribar : Camgobegi;
        Yaz(hudAciklama, izleyici
            ? "Serbest kamerayla labirentte dolaş. Sağdaki haritada tuzaklar ŞİMDİKİ hâliyle görünür."
            : kosucu
            ? "Sadece fenerinin aydınlattığını görüyorsun. Tuzaklar sana görünmez!"
            : DRYerel.RehberGoz
            ? $"Koşucunun GÖZÜNDEN bakıyorsun. Sağdaki harita {oyun.Onsezi:0} sn İLERİDEN, tuzakları ona haber ver!"
            : $"Haritayı {oyun.Onsezi:0} saniye İLERİDEN görüyorsun. Karakter koşucunun ŞİMDİKİ yeri.");
        Yaz(hudZaman, izleyici || kosucu ? "ŞİMDİ" : $"+{oyun.Onsezi:0} SANİYE SONRASI");
        if (hudZaman != null) hudZaman.color = izleyici || kosucu ? Kehribar : Camgobegi;

        float kalan = Mathf.Max(0f, oyun.TurSuresi.Value - Mathf.Max(0f, tz));
        Yaz(hudSure, $"{Mathf.CeilToInt(kalan)} sn");
        if (hudSure != null) hudSure.color = kalan < 10f ? new Color(1f, 0.35f, 0.3f) : Color.white;

        Yaz(hudSkor, oyun.Mod == OyunModu.Egitim ? "<color=#FFB020>EĞİTİM</color>"
            : oyun.Mod == OyunModu.Gunluk
            ? $"<color=#FFB020>GÜNLÜK</color>\n{DRGunluk.BugunYazi}" + (DRGunluk.Rekor > 0f ? $"\n<size=70%>rekor {DRGunluk.Rekor:0.0} sn</size>" : "")
            : oyun.Mod == OyunModu.Sunum
            ? $"<color=#FFB020>SUNUM</color>\nBölüm {oyun.SunumBolum.Value}/{DRSunum.Sayi}"
            : oyun.Mod == OyunModu.Hain
            ? $"Tur {oyun.Tur.Value}/{A.hainTurSayisi}\nPuan: <color=#FFB020>{oyun.BenimPuan}</color> - {oyun.RakipPuan}"
            : $"Seviye {oyun.Zorluk.Value}\nCan: {oyun.Can.Value}");
        DurumGoster(oyun, kosucu);

        string orta = "";
        if (oyun.SuAnkiAsama == Asama.Oyun)
        {
            if (tz < 0f)
            {
                orta = Mathf.CeilToInt(-tz).ToString();
                var dh0 = DRDunya.Ornek;
                if (dh0 != null && dh0.Sekil != DRDunya.HaritaSekli.Kare)
                    orta += $"\n<size=38%><color=#B380FF>HARİTA:  {DRDunya.SekilAdi(dh0.Sekil)}</color></size>";
                // Önsezi bu seviyede kısaldıysa uyar
                int z = oyun.Zorluk.Value;
                if (z > 1 && A.Onsezi(z) < A.Onsezi(z - 1))
                    orta += $"\n<size=40%><color=#39E0FF>ÖNSEZİ KISALDI:  +{oyun.Onsezi:0} SN</color></size>";
            }
            else if (tz < 0.8f) orta = "BAŞLA!";
        }
        // Koşucuya kısa uyarılar (KİLİTLİ!, ANAHTAR ALINDI!, PİL DOLDU)
        // Duraklatma geri sayımları (iki ekranda da)
        var dh = oyun.DurakHali;
        if (dh == DROyun.Durak.Durduruluyor)
            orta = $"{Mathf.CeilToInt(oyun.DurakGeriSayim)}\n<size=30%><color=#FFB020>{oyun.Mesaj.Value} DURDURUYOR</color></size>";
        else if (dh == DROyun.Durak.Basliyor)
            orta = $"{Mathf.CeilToInt(oyun.DurakGeriSayim)}\n<size=30%><color=#59FF80>DEVAM EDİLİYOR</color></size>";

        var yerel = DRYerel.Ornek;
        if (orta == "" && yerel != null && Time.time - yerel.UyariZamani < 1.8f)
            orta = $"<size=32%><color=#FFB020>{yerel.UyariMetni}</color></size>";
        Yaz(hudOrta, orta);

        Yaz(hudIpucu, izleyici
            ? "WASD: git   •   SAĞ TIK basılı: bak   •   SPACE / CTRL: yukarı / aşağı   •   SHIFT: hızlı   •   L: ışıklar   •   G: koşucuya git   •   TAB: haritayı büyüt"
            : DRTuslar.Yaz(kosucu
            ? (A.kosucuFPS ? "{HAREKET}: Hareket   •   Fare: Bak (tıkla, ESC bırakır)   •   Tuzakları göremezsin ama DUYARSIN!"
                           : "{HAREKET} / Ok tuşları: Hareket   •   Tuzakları göremezsin ama DUYARSIN!")
            : $"Haritada tıkla: İŞARET   •   Sürükle: YOL   •   SAĞ TIK: DONDUR   •   <color=#FF4D47>{{S1}}</color> DUR   <color=#59FF80>{{S2}}</color> KOŞ   <color=#FFB020>{{S3}}</color> BEKLE   •   <b>V</b>: görünüm   •   <b>TAB</b>: haritayı büyüt"));

        SinyalGoster(kosucu);
        IsaretOku(kosucu);
        Ipucu(oyun, kosucu, tz);
    }

    void Sonuc(DROyun oyun, Asama a)
    {
        bool bitti = a == Asama.OyunBitti;
        Yaz(sonucBaslik, bitti ? "OYUN BİTTİ" : "TUR BİTTİ");
        Yaz(sonucTekrarText, DRYerel.TekrarYazisi);
        // Tur özeti kartı
        var yerel = DRYerel.Ornek;
        bool ozet = yerel != null && yerel.SonOzetTur == oyun.Tur.Value;
        Ac(ozetKart, ozet);
        if (ozet)
        {
            var o = yerel.SonOzet;
            string sonuc = o.sonuc == 0 ? "<color=#59FF80>KAÇTI</color>" : o.sonuc == 1 ? "<color=#FF4D47>ÖLDÜ</color>" : "<color=#FFB020>SÜRE DOLDU</color>";
            Yaz(ozetDegerler,
                $"{sonuc}\n{o.sure:0.0} sn\n{o.tuzakGecis}\n{o.pil}\n{o.isaret}  /  {o.yol}\n{o.sinyal}\n{o.saklanma}\n" +
                (o.kosucu ? (o.dejavuKullandi ? "kullanıldı" : "kullanılmadı") : "—"));
            XpOzeti(oyun);
        }

        string m = oyun.Mesaj.Value.ToString();
        if (oyun.Mod == OyunModu.Gunluk)
            m += DRGunluk.YeniRekor ? "\n<color=#FFB020><b>YENİ GÜNLÜK REKOR!</b></color>  " + DRGunluk.Ozet() : "\n" + DRGunluk.Ozet();
        if (DRTercihler.YeniRekor && DRTercihler.YeniRekorTur == oyun.Tur.Value)
            m += "\n<color=#FFB020><b>YENİ REKOR!</b></color>  " + DRTercihler.RekorYazisi().Replace("REKOR  ·  ", "");
        Yaz(sonucMesaj, m);
        Ac(sonucButonlar, bitti);
        if (lobiyeDonButon != null)
        {
            lobiyeDonButon.interactable = oyun.IsServer;
            var t = lobiyeDonButon.GetComponentInChildren<TMP_Text>();
            if (t != null) t.text = DRDil.Cevir(oyun.IsServer ? "LOBİYE DÖN" : "HOST BEKLENİYOR");
        }
    }

    // XP kazancı: çubuk eski XP'den yeniye dolar, level atlanırsa parlar
    void XpOzeti(DROyun oyun)
    {
        var k = DRProfil.SonKazanc;
        if (!k.gecerli) return;
        if (ozetGorulenTur != oyun.Tur.Value)
        {
            ozetGorulenTur = oyun.Tur.Value;
            ozetBas = Time.unscaledTime;
            ozetSonLv = k.eskiLv;
        }
        float t = Mathf.Clamp01((Time.unscaledTime - ozetBas - 0.6f) / 1.6f);
        float e = 1f - Mathf.Pow(1f - t, 3f);
        int xp = k.eskiXP + Mathf.RoundToInt(k.toplam * e);
        int lv = DRProfil.LevelHesapla(xp, out int ilerleme, out int gereken);
        if (lv > ozetSonLv) { ozetSonLv = lv; DRSes.Cal(DRSesTuru.Topla, 1f, 1.4f); }
        Doldur(ozetXpDolgu, DRProfil.Oran(xp));
        Yaz(ozetXpText, $"+{Mathf.RoundToInt(k.toplam * e)} XP");
        bool atladi = lv > k.eskiLv;
        Yaz(ozetLevelText, (atladi ? "<color=#59FF80><b>LEVEL ATLADIN!</b></color>   " : "") +
            $"LV {lv}  <color=#7C8696>·</color>  <color=#39E0FF>{DRProfil.Rutbe(lv)}</color>" +
            (gereken > 0 ? $"   <size=80%><color=#7C8696>{ilerleme}/{gereken}</color></size>" : ""));
        Yaz(ozetXpSatirlar, k.satirlar);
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
        if (t == null) return;
        s = DRDil.Cevir(s);
        if (t.text != s) t.text = s;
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
