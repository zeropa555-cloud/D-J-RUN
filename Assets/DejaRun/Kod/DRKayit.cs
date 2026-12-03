// ============================================================================
// DÉJÀ RUN · DRKayit.cs
// Mekanik: Turu GIF olarak kaydetme: son ~8 saniye hep tutulur, F9 ya da tur sonunda GIF yazılır;
//          kodlayıcı (palet + LZW) tamamen burada.
// Neden:   Oyuncuların anlarını paylaşabilmesi (oyunun tanıtımı) için; dış paket kullanmadan.
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using UnityEngine.Rendering;

// DÉJÀ RUN - "Turu kaydet": son ~8 saniyeyi hep küçük kareler halinde tutar,
// F9 ya da tur sonundaki GIF KAYDET ile Resimler/DÉJÀ RUN klasörüne GIF yazar.
// Kodlayıcı tamamen burada (median-cut palet + LZW), dış paket yok.
public class DRKayit : MonoBehaviour
{
    public const float SURE = 8f;
    public const int FPS = 10;
    const int GENISLIK = 480;
    const int KARE = (int)(SURE * FPS);

    public static DRKayit Ornek { get; private set; }
    public static string Durum { get; private set; } = "";
    public static float DurumZamani { get; private set; } = -100f;
    public static bool Kaydediyor { get; private set; }
    public static string SonDosya { get; private set; } = "";

    RenderTexture tam, kucuk;
    int w, h;
    byte[][] halka;
    int yaz, dolu;
    bool bekleyen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Kur()
    {
        if (Ornek != null) return;
        if (!SystemInfo.supportsAsyncGPUReadback) return;
        var go = new GameObject("DRKayit");
        DontDestroyOnLoad(go);
        go.AddComponent<DRKayit>();
    }

    void Awake() { Ornek = this; }

    void OnDestroy()
    {
        if (Ornek == this) Ornek = null;
        Birak();
    }

    void OnEnable() { StartCoroutine(Yakala()); }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null && k.f9Key.wasPressedThisFrame) Kaydet();
#else
        if (Input.GetKeyDown(KeyCode.F9)) Kaydet();
#endif
    }

    void Birak()
    {
        if (tam != null) { tam.Release(); Destroy(tam); tam = null; }
        if (kucuk != null) { kucuk.Release(); Destroy(kucuk); kucuk = null; }
    }

    void Hazirla()
    {
        int sw = Mathf.Max(2, Screen.width), sh = Mathf.Max(2, Screen.height);
        if (tam != null && tam.width == sw && tam.height == sh) return;
        Birak();
        tam = new RenderTexture(sw, sh, 0, RenderTextureFormat.ARGB32);
        w = Mathf.Min(GENISLIK, sw);
        h = Mathf.Max(2, Mathf.RoundToInt(w * sh / (float)sw) & ~1);
        kucuk = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
        halka = new byte[KARE][];
        yaz = 0; dolu = 0;
    }

    IEnumerator Yakala()
    {
        var son = new WaitForEndOfFrame();
        float sonraki = 0f;
        while (true)
        {
            yield return son;
            if (Time.unscaledTime < sonraki || bekleyen) continue;
            sonraki = Time.unscaledTime + 1f / FPS;
            Hazirla();
            ScreenCapture.CaptureScreenshotIntoRenderTexture(tam);
            // Bazı API'lerde ekran görüntüsü ters gelir; küçültürken düzelt.
            if (SystemInfo.graphicsUVStartsAtTop)
                Graphics.Blit(tam, kucuk, new Vector2(1f, -1f), new Vector2(0f, 1f));
            else
                Graphics.Blit(tam, kucuk);
            int kw = w, kh = h;
            var hedef = kucuk;
            bekleyen = true;
            AsyncGPUReadback.Request(kucuk, 0, TextureFormat.RGBA32, r =>
            {
                bekleyen = false;
                if (r.hasError || hedef != kucuk || halka == null) return;
                var veri = r.GetData<byte>();
                int n = kw * kh * 4;
                if (veri.Length < n) return;
                var b = halka[yaz];
                if (b == null || b.Length != n) b = halka[yaz] = new byte[n];
                Unity.Collections.NativeArray<byte>.Copy(veri, b, n);
                yaz = (yaz + 1) % KARE;
                dolu = Mathf.Min(dolu + 1, KARE);
            });
        }
    }

    static void DurumYaz(string m)
    {
        Durum = m;
        DurumZamani = Time.unscaledTime;
        if (DRYerel.Ornek != null) DRYerel.Ornek.Bildir(m);
    }

    public static void Kaydet()
    {
        if (Ornek == null) { DurumYaz("KAYIT DESTEKLENMİYOR"); return; }
        Ornek.Baslat();
    }

    void Baslat()
    {
        if (Kaydediyor) return;
        if (dolu < 3) { DurumYaz("KAYDEDİLECEK GÖRÜNTÜ YOK"); return; }
        // Halkanın kopyasını al (sıralı), kodlamayı arka planda yap
        var kareler = new List<byte[]>(dolu);
        int bas = (yaz - dolu + KARE) % KARE;
        for (int i = 0; i < dolu; i++)
        {
            var b = halka[(bas + i) % KARE];
            if (b != null) kareler.Add((byte[])b.Clone());
        }
        string klasor;
        try { klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "DÉJÀ RUN"); }
        catch { klasor = ""; }
        if (string.IsNullOrEmpty(klasor)) klasor = Path.Combine(Application.persistentDataPath, "Kayitlar");
        string yol = Path.Combine(klasor, "DejaRun_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".gif");
        string yedek = Path.Combine(Application.persistentDataPath, "Kayitlar", Path.GetFileName(yol));
        int kw = w, kh = h;
        Kaydediyor = true;
        DurumYaz("GIF KAYDEDİLİYOR…");
        var ctx = SynchronizationContext.Current;
        new Thread(() =>
        {
            string sonuc, hata = null;
            try
            {
                var gif = DRGif.Kodla(kareler, kw, kh, 100 / FPS);
                try { Directory.CreateDirectory(Path.GetDirectoryName(yol)); File.WriteAllBytes(yol, gif); sonuc = yol; }
                catch { Directory.CreateDirectory(Path.GetDirectoryName(yedek)); File.WriteAllBytes(yedek, gif); sonuc = yedek; }
            }
            catch (Exception e) { sonuc = null; hata = e.Message; }
            void Bitir()
            {
                Kaydediyor = false;
                if (sonuc != null) { SonDosya = sonuc; DurumYaz("GIF KAYDEDİLDİ: Resimler/DÉJÀ RUN"); Debug.Log("[DÉJÀ RUN] GIF: " + sonuc); }
                else { DurumYaz("GIF KAYDEDİLEMEDİ"); Debug.LogWarning("[DÉJÀ RUN] GIF hatası: " + hata); }
            }
            if (ctx != null) ctx.Post(_ => Bitir(), null); else Bitir();
        }) { IsBackground = true, Name = "DRGif" }.Start();
    }
}

// Basit GIF89a kodlayıcı: tüm kareler için ortak 256 renkli palet (median cut), LZW, sonsuz döngü.
public static class DRGif
{
    public static byte[] Kodla(List<byte[]> kareler, int w, int h, int gecikme)
    {
        var palet = Palet(kareler, w * h);
        var esle = new short[32768];
        for (int i = 0; i < esle.Length; i++) esle[i] = -1;

        var ms = new MemoryStream();
        var bw = new BinaryWriter(ms);
        bw.Write(new[] { (byte)'G', (byte)'I', (byte)'F', (byte)'8', (byte)'9', (byte)'a' });
        bw.Write((ushort)w); bw.Write((ushort)h);
        bw.Write((byte)0xF7); // global tablo, 8 bit, 256 renk
        bw.Write((byte)0); bw.Write((byte)0);
        for (int i = 0; i < 256; i++) { bw.Write(palet[i * 3]); bw.Write(palet[i * 3 + 1]); bw.Write(palet[i * 3 + 2]); }
        // NETSCAPE döngü
        bw.Write((byte)0x21); bw.Write((byte)0xFF); bw.Write((byte)11);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
        bw.Write((byte)3); bw.Write((byte)1); bw.Write((ushort)0); bw.Write((byte)0);

        var idx = new byte[w * h];
        foreach (var kare in kareler)
        {
            // Satırlar alttan üste geliyor; GIF üstten alta ister.
            for (int y = 0; y < h; y++)
            {
                int kaynak = (h - 1 - y) * w * 4, hedef = y * w;
                for (int x = 0; x < w; x++, kaynak += 4)
                {
                    int k = ((kare[kaynak] >> 3) << 10) | ((kare[kaynak + 1] >> 3) << 5) | (kare[kaynak + 2] >> 3);
                    int e = esle[k];
                    if (e < 0) e = esle[k] = (short)EnYakin(palet, kare[kaynak], kare[kaynak + 1], kare[kaynak + 2]);
                    idx[hedef + x] = (byte)e;
                }
            }
            bw.Write((byte)0x21); bw.Write((byte)0xF9); bw.Write((byte)4);
            bw.Write((byte)0); bw.Write((ushort)gecikme); bw.Write((byte)0); bw.Write((byte)0);
            bw.Write((byte)0x2C); bw.Write((ushort)0); bw.Write((ushort)0);
            bw.Write((ushort)w); bw.Write((ushort)h); bw.Write((byte)0);
            Lzw(bw, idx);
        }
        bw.Write((byte)0x3B);
        bw.Flush();
        return ms.ToArray();
    }

    static int EnYakin(byte[] p, int r, int g, int b)
    {
        int en = 0, enD = int.MaxValue;
        for (int i = 0; i < 256; i++)
        {
            int dr = p[i * 3] - r, dg = p[i * 3 + 1] - g, db = p[i * 3 + 2] - b;
            int d = dr * dr * 2 + dg * dg * 4 + db * db * 3;
            if (d < enD) { enD = d; en = i; }
        }
        return en;
    }

    struct Kutu { public int bas, son; }

    // 15 bit histogram üzerinde median cut
    static byte[] Palet(List<byte[]> kareler, int piksel)
    {
        var hist = new int[32768];
        int adim = Mathf.Max(1, kareler.Count / 20);
        for (int f = 0; f < kareler.Count; f += adim)
        {
            var k = kareler[f];
            for (int i = 0; i < piksel; i++)
            {
                int o = i * 4;
                hist[((k[o] >> 3) << 10) | ((k[o + 1] >> 3) << 5) | (k[o + 2] >> 3)]++;
            }
        }
        var renkler = new List<int>();
        for (int i = 0; i < hist.Length; i++) if (hist[i] > 0) renkler.Add(i);
        var palet = new byte[768];
        if (renkler.Count == 0) return palet;

        var kutular = new List<Kutu> { new Kutu { bas = 0, son = renkler.Count } };
        while (kutular.Count < 256)
        {
            int sec = -1, secAralik = 0, secKanal = 0;
            for (int i = 0; i < kutular.Count; i++)
            {
                var k = kutular[i];
                if (k.son - k.bas < 2) continue;
                for (int c = 0; c < 3; c++)
                {
                    int mn = 31, mx = 0;
                    for (int j = k.bas; j < k.son; j++) { int v = (renkler[j] >> (10 - c * 5)) & 31; if (v < mn) mn = v; if (v > mx) mx = v; }
                    if (mx - mn > secAralik) { secAralik = mx - mn; sec = i; secKanal = c; }
                }
            }
            if (sec < 0) break;
            var kk = kutular[sec];
            int kay = 10 - secKanal * 5;
            renkler.Sort(kk.bas, kk.son - kk.bas, Comparer<int>.Create((a, b) => ((a >> kay) & 31).CompareTo((b >> kay) & 31)));
            long top = 0; for (int j = kk.bas; j < kk.son; j++) top += hist[renkler[j]];
            long yarim = top / 2, say = 0; int orta = kk.bas + 1;
            for (int j = kk.bas; j < kk.son - 1; j++) { say += hist[renkler[j]]; if (say >= yarim) { orta = j + 1; break; } }
            kutular[sec] = new Kutu { bas = kk.bas, son = orta };
            kutular.Add(new Kutu { bas = orta, son = kk.son });
        }
        for (int i = 0; i < kutular.Count; i++)
        {
            long r = 0, g = 0, b = 0, n = 0;
            for (int j = kutular[i].bas; j < kutular[i].son; j++)
            {
                int c = renkler[j], a = hist[c];
                r += ((c >> 10) & 31) * a; g += ((c >> 5) & 31) * a; b += (c & 31) * a; n += a;
            }
            if (n == 0) n = 1;
            palet[i * 3] = (byte)Mathf.Min(255, (r * 255 / (31 * n)));
            palet[i * 3 + 1] = (byte)Mathf.Min(255, (g * 255 / (31 * n)));
            palet[i * 3 + 2] = (byte)Mathf.Min(255, (b * 255 / (31 * n)));
        }
        return palet;
    }

    // ---- LZW (GIF varyantı)
    class Bitler
    {
        readonly BinaryWriter bw;
        readonly byte[] blok = new byte[255];
        int blokN, birikim, bitN;
        public Bitler(BinaryWriter b) { bw = b; }
        public void Yaz(int kod, int uzunluk)
        {
            birikim |= kod << bitN;
            bitN += uzunluk;
            while (bitN >= 8) { Bayt((byte)(birikim & 0xFF)); birikim >>= 8; bitN -= 8; }
        }
        void Bayt(byte v)
        {
            blok[blokN++] = v;
            if (blokN == 255) { bw.Write((byte)255); bw.Write(blok, 0, 255); blokN = 0; }
        }
        public void Bitir()
        {
            if (bitN > 0) { Bayt((byte)(birikim & 0xFF)); birikim = 0; bitN = 0; }
            if (blokN > 0) { bw.Write((byte)blokN); bw.Write(blok, 0, blokN); blokN = 0; }
            bw.Write((byte)0);
        }
    }

    static void Lzw(BinaryWriter bw, byte[] px)
    {
        const int MIN = 8, TEMIZ = 256, SON = 257, MAKS = 4096;
        bw.Write((byte)MIN);
        var bit = new Bitler(bw);
        var sozluk = new Dictionary<int, int>(5003);
        int kodBoy = MIN + 1, sonraki = TEMIZ + 2;
        bool temizle = false;

        void Cikti(int kod)
        {
            bit.Yaz(kod, kodBoy);
            if (temizle) { kodBoy = MIN + 1; temizle = false; }
            else
            {
                int maks = kodBoy == 12 ? MAKS : (1 << kodBoy) - 1;
                if (sonraki > maks) kodBoy++;
            }
        }

        Cikti(TEMIZ);
        if (px.Length == 0) { Cikti(SON); bit.Bitir(); return; }
        int on = px[0];
        for (int i = 1; i < px.Length; i++)
        {
            int k = px[i];
            int anahtar = (on << 8) | k;
            if (sozluk.TryGetValue(anahtar, out int kod)) { on = kod; continue; }
            Cikti(on);
            if (sonraki < MAKS) sozluk[anahtar] = sonraki++;
            else
            {
                sozluk.Clear();
                sonraki = TEMIZ + 2;
                temizle = true;
                Cikti(TEMIZ);
            }
            on = k;
        }
        Cikti(on);
        Cikti(SON);
        bit.Bitir();
    }
}
