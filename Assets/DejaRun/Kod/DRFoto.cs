// ============================================================================
// DÉJÀ RUN · DRFoto.cs
// Mekanik: Profil fotoğrafı: bilgisayardan resim seçilir, kare kesilip kaydedilir, lobide arkadaşa
//          küçük JPG olarak gönderilir.
// Neden:   Online lobide karşıdakini tanıyabilmek için.
// ============================================================================

using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

// DÉJÀ RUN - Profil fotoğrafı.
// Bilgisayardan bir resim seçilir (Windows dosya penceresi), kare kesilip 256 px olarak kaydedilir.
// Lobide arkadaşa 64 px küçük bir JPG olarak gönderilir.
public static class DRFoto
{
    const int BOYUT = 256, AG_BOYUT = 64, AG_SINIR = 4500;

    static string Yol => Path.Combine(Application.persistentDataPath, "profil_foto.png");

    static Texture2D benim;
    static bool yuklendi;
    static byte[] agVerisi;

    public static Texture2D Arkadas { get; private set; }
    public static int Surum { get; private set; }          // foto değişince artar (UI yenilensin)
    public static bool CevapBekliyor;                     // arkadaşın fotosu geldi, bizimkini de yollayalım

    public static Texture2D Benim
    {
        get
        {
            if (!yuklendi)
            {
                yuklendi = true;
                try
                {
                    if (File.Exists(Yol))
                    {
                        var t = new Texture2D(2, 2, TextureFormat.RGB24, false);
                        if (t.LoadImage(File.ReadAllBytes(Yol))) { t.wrapMode = TextureWrapMode.Clamp; benim = t; }
                    }
                }
                catch (Exception e) { Debug.LogWarning("[DÉJÀ RUN] Profil fotoğrafı okunamadı: " + e.Message); }
            }
            return benim;
        }
    }

    // Ağdan gönderilecek küçük JPG (foto yoksa boş dizi)
    public static byte[] AgVerisi
    {
        get
        {
            if (agVerisi != null) return agVerisi;
            var b = Benim;
            if (b == null) return agVerisi = new byte[0];
            var k = Olcekle(b, AG_BOYUT);
            int q = 75;
            byte[] v = k.EncodeToJPG(q);
            while (v.Length > AG_SINIR && q > 20) { q -= 15; v = k.EncodeToJPG(q); }
            UnityEngine.Object.Destroy(k);
            return agVerisi = v.Length > AG_SINIR ? new byte[0] : v;
        }
    }

    // Dosya penceresini açar, seçilen resmi profil fotoğrafı yapar. Mesaj döner ("" = başarılı).
    public static string Sec()
    {
        string dosya = DosyaSec();
        if (string.IsNullOrEmpty(dosya)) return null; // vazgeçti
        try
        {
            var bilgi = new FileInfo(dosya);
            if (bilgi.Length > 25 * 1024 * 1024) return "Resim çok büyük (en fazla 25 MB).";
            var ham = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ham.LoadImage(File.ReadAllBytes(dosya))) { UnityEngine.Object.Destroy(ham); return "Bu resim açılamadı. PNG veya JPG seç."; }
            var kare = KareKes(ham, BOYUT);
            UnityEngine.Object.Destroy(ham);
            File.WriteAllBytes(Yol, kare.EncodeToPNG());
            if (benim != null) UnityEngine.Object.Destroy(benim);
            benim = kare;
            yuklendi = true;
            agVerisi = null;
            Surum++;
            return "";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[DÉJÀ RUN] Profil fotoğrafı yüklenemedi: " + e.Message);
            return "Resim yüklenemedi.";
        }
    }

    public static void Kaldir()
    {
        try { if (File.Exists(Yol)) File.Delete(Yol); } catch { }
        if (benim != null) UnityEngine.Object.Destroy(benim);
        benim = null;
        yuklendi = true;
        agVerisi = null;
        Surum++;
    }

    // ---------------------------------------------------------------- arkadaşın fotoğrafı
    public static void ArkadasAyarla(byte[] veri)
    {
        bool ilk = !arkadasGeldi;
        arkadasGeldi = true;
        if (Arkadas != null) UnityEngine.Object.Destroy(Arkadas);
        Arkadas = null;
        if (veri != null && veri.Length > 0 && veri.Length <= AG_SINIR * 2)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (t.LoadImage(veri) && t.width <= 256 && t.height <= 256) { t.wrapMode = TextureWrapMode.Clamp; Arkadas = t; }
            else UnityEngine.Object.Destroy(t);
        }
        if (ilk) CevapBekliyor = true;
        Surum++;
    }

    static bool arkadasGeldi;

    public static void ArkadasTemizle()
    {
        if (!arkadasGeldi && Arkadas == null) return;
        arkadasGeldi = false;
        CevapBekliyor = false;
        if (Arkadas != null) UnityEngine.Object.Destroy(Arkadas);
        Arkadas = null;
        Surum++;
    }

    // ---------------------------------------------------------------- resim işleme
    static Texture2D KareKes(Texture2D src, int boyut)
    {
        int k = Mathf.Min(src.width, src.height);
        var olcek = new Vector2((float)k / src.width, (float)k / src.height);
        var kayma = new Vector2((1f - olcek.x) * 0.5f, (1f - olcek.y) * 0.5f);
        // Büyük resimleri adım adım küçült (tırtıklı olmasın)
        int ara = k;
        Texture kaynak = src;
        RenderTexture onceki = null;
        bool ilk = true;
        while (ara / 2 >= boyut * 2)
        {
            ara /= 2;
            var rt = RenderTexture.GetTemporary(ara, ara, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Bilinear;
            if (ilk) Graphics.Blit(kaynak, rt, olcek, kayma); else Graphics.Blit(kaynak, rt);
            ilk = false;
            if (onceki != null) RenderTexture.ReleaseTemporary(onceki);
            onceki = rt;
            kaynak = rt;
        }
        var son = RenderTexture.GetTemporary(boyut, boyut, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        if (ilk) Graphics.Blit(kaynak, son, olcek, kayma); else Graphics.Blit(kaynak, son);
        if (onceki != null) RenderTexture.ReleaseTemporary(onceki);
        var t = Oku(son, boyut);
        RenderTexture.ReleaseTemporary(son);
        return t;
    }

    static Texture2D Olcekle(Texture2D src, int boyut)
    {
        var rt = RenderTexture.GetTemporary(boyut, boyut, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(src, rt);
        var t = Oku(rt, boyut);
        RenderTexture.ReleaseTemporary(rt);
        return t;
    }

    static Texture2D Oku(RenderTexture rt, int boyut)
    {
        var onceki = RenderTexture.active;
        RenderTexture.active = rt;
        var t = new Texture2D(boyut, boyut, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, boyut, boyut), 0, 0);
        t.Apply();
        t.wrapMode = TextureWrapMode.Clamp;
        RenderTexture.active = onceki;
        return t;
    }

    // ---------------------------------------------------------------- Windows dosya penceresi
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    class OpenFileName
    {
        public int lStructSize = Marshal.SizeOf(typeof(OpenFileName));
        public IntPtr hwndOwner = IntPtr.Zero;
        public IntPtr hInstance = IntPtr.Zero;
        public string lpstrFilter = null;
        public string lpstrCustomFilter = null;
        public int nMaxCustFilter = 0;
        public int nFilterIndex = 1;
        public string lpstrFile = null;
        public int nMaxFile = 0;
        public string lpstrFileTitle = null;
        public int nMaxFileTitle = 0;
        public string lpstrInitialDir = null;
        public string lpstrTitle = null;
        public int Flags = 0;
        public short nFileOffset = 0;
        public short nFileExtension = 0;
        public string lpstrDefExt = null;
        public IntPtr lCustData = IntPtr.Zero;
        public IntPtr lpfnHook = IntPtr.Zero;
        public string lpTemplateName = null;
        public IntPtr pvReserved = IntPtr.Zero;
        public int dwReserved = 0;
        public int FlagsEx = 0;
    }

    [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool GetOpenFileNameW([In, Out] OpenFileName ofn);

    [DllImport("user32.dll")]
    static extern IntPtr GetActiveWindow();

    static string DosyaSec()
    {
        var o = new OpenFileName
        {
            hwndOwner = GetActiveWindow(),
            lpstrFilter = "Resimler (*.png, *.jpg)\0*.png;*.jpg;*.jpeg\0\0",
            lpstrFile = new string('\0', 1024),
            nMaxFile = 1024,
            lpstrFileTitle = new string('\0', 256),
            nMaxFileTitle = 256,
            lpstrInitialDir = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            lpstrTitle = "Profil fotoğrafı seç",
            // OFN_EXPLORER | OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR
            Flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008,
        };
        try
        {
            if (!GetOpenFileNameW(o)) return null;
            int son = o.lpstrFile.IndexOf('\0');
            return son >= 0 ? o.lpstrFile.Substring(0, son) : o.lpstrFile;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[DÉJÀ RUN] Dosya penceresi açılamadı: " + e.Message);
            return null;
        }
    }
#else
    static string DosyaSec()
    {
        Debug.LogWarning("[DÉJÀ RUN] Fotoğraf seçme şimdilik sadece Windows'ta var.");
        return null;
    }
#endif
}
