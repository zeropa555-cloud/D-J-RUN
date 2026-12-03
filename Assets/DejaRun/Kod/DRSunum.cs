// ============================================================================
// DÉJÀ RUN · DRSunum.cs
// Mekanik: Sunum modu: tek kişiyle bile başlar, her bölüm bir mekaniği tek başına gösterir (F1-F7
//          geliştirici tuşları).
// Neden:   Hocaya ve jüriye iki oyuncu gerekmeden tüm mekanikleri sırayla gösterebilmek için.
// ============================================================================

using UnityEngine;

// DÉJÀ RUN - SUNUM MODU (geliştirici / hocaya gösterim)
// Tek kişiyle bile başlar. Her bölüm oyunun bir mekaniğini tek başına gösterir.
// F1 panel · F2 ölümsüz · F3 ikili görüntü · F4 sonraki · F5 baştan · F6 önceki · F7 rol değiştir
public static class DRSunum
{
    // Harita parçaları (DRDunya bu bitlere bakar)
    public const int SUNUM = 1 << 30, ANAHTAR = 1, KAPI = 2, SAHTE = 4, GOLGE = 8, EKO = 16,
                     KOR = 32, KARANLIK = 64, KAYAN = 128, KIRILMA = 256, HEPSI = 511;

    public struct Bolum
    {
        public string ad, aciklama;
        public int maske, zorluk;
        public Bolum(string ad, int maske, int zorluk, string aciklama)
        { this.ad = ad; this.maske = maske | SUNUM; this.zorluk = zorluk; this.aciklama = aciklama; }
    }

    public static readonly Bolum[] Bolumler =
    {
        new Bolum("TEMELLER", 0, 1,
            "Koşucu karanlıkta sadece fenerinin aydınlattığını görür, tuzakları <b>sesinden</b> tanır. " +
            "Rehber haritayı <color=#39E0FF>3 sn ileriden</color> görür. <b>F7</b> ile Rehber gözüne geç, <b>F3</b> ile ikisini birden gör."),
        new Bolum("ANAHTAR VE KAPILAR", ANAHTAR | KAPI, 2,
            "Çıkış kilitli: önce altın <color=#FFB020>anahtar</color>. Koridorlarda zamanlı kapılar açılıp kapanır, Rehber hangisinin ne zaman açılacağını önceden bilir."),
        new Bolum("SAHTE ÇIKIŞ VE GÖLGE", SAHTE | GOLGE, 3,
            "Gerçeğinin aynısı bir <color=#FF4D47>sahte çıkış</color> var, sadece Rehber ayırt eder. " +
            "10 sn sonra <color=#FF4D47>gölge</color> uyanır ve kovalar: mor perdeli köşede kıpırdamadan saklan."),
        new Bolum("YANKI KAPISI", EKO, 2,
            "Kapıyı sadece koşucunun <color=#73D9FF>yankısı</color> (4 sn önceki hâli) açar. Mavi plakada birkaç saniye dur, sonra kapıya yürü: yankın plakaya basınca kapı açılır."),
        new Bolum("KÖR NOKTA VE KARANLIK", KOR | KARANLIK, 3,
            "<color=#A066FF>Kör nokta</color>: Rehber'in göremediği sisli bölge (F7 ile bak). <color=#A066FF>Karanlık bölge</color>: fener söner. " +
            "<b>R</b> ile ışık kristali bırakıp yolu aydınlat."),
        new Bolum("KAYAN DUVARLAR", KAYAN, 4,
            "<color=#B380FF>Mor çizgili duvarlar</color> inip kalkar, açılınca kısa yol olur. Rehber 3 sn önceden görür; kapanırken içindeysen yana itilirsin."),
        new Bolum("ZAMAN KIRILMASI", KIRILMA, 3,
            "<b>F7</b> ile Rehber gözüne geç ve bekle: ekran morarıp titrediğinde <color=#B380FF>zaman kırılır</color>, bazı tuzaklar yalan söyler. " +
            "Rehber <b>sağ tıkla</b> tuzak dondurabilir, her yardım enerji harcar."),
        new Bolum("HEPSİ BİR ARADA", HEPSI, 5,
            "Bütün mekanikler aynı haritada. <b>F</b>: zaman çapası (ölünce orada dirilirsin, zaman 10 sn atlar), <b>R</b>: kristal. İyi şanslar!"),
    };

    public static int Sayi => Bolumler.Length;
    public static Bolum Al(int b) => Bolumler[Mathf.Clamp(b - 1, 0, Bolumler.Length - 1)];
    public static int Maske(int b) => Al(b).maske;
}
