using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// DÉJÀ RUN - Klavye / fare okuma.
// Proje yeni Input System'i kullanıyor; eski Input Manager'a geçilirse de çalışır.
public enum DRTus { Q, Bir, Iki, Uc, Esc, E }

public static class DRInput
{
    public static Vector2 Hareket()
    {
        Vector2 v = Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k != null)
        {
            if (DRTuslar.Basili(DRAksiyon.Ileri) || k.upArrowKey.isPressed) v.y += 1;
            if (DRTuslar.Basili(DRAksiyon.Geri) || k.downArrowKey.isPressed) v.y -= 1;
            if (DRTuslar.Basili(DRAksiyon.Sag) || k.rightArrowKey.isPressed) v.x += 1;
            if (DRTuslar.Basili(DRAksiyon.Sol) || k.leftArrowKey.isPressed) v.x -= 1;
        }
        var g = Gamepad.current;
        if (g != null && v == Vector2.zero) v = g.leftStick.ReadValue();
#else
        v.x = Input.GetAxisRaw("Horizontal");
        v.y = Input.GetAxisRaw("Vertical");
#endif
        return Vector2.ClampMagnitude(v, 1f);
    }

    public static bool Basildi(DRTus t)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        switch (t)
        {
            // Q / E / 1-2-3 artık ayarlardan değiştirilebilir (DRTuslar)
            case DRTus.Q: return DRTuslar.Basildi(DRAksiyon.Isaret);
            case DRTus.Bir: return DRTuslar.Basildi(DRAksiyon.SinyalDur) || k.numpad1Key.wasPressedThisFrame;
            case DRTus.Iki: return DRTuslar.Basildi(DRAksiyon.SinyalKos) || k.numpad2Key.wasPressedThisFrame;
            case DRTus.Uc: return DRTuslar.Basildi(DRAksiyon.SinyalBekle) || k.numpad3Key.wasPressedThisFrame;
            case DRTus.Esc: return k.escapeKey.wasPressedThisFrame && !DRTuslar.Dinliyor;
            case DRTus.E: return DRTuslar.Basildi(DRAksiyon.Dejavu);
        }
        return false;
#else
        switch (t)
        {
            case DRTus.Q: return Input.GetKeyDown(KeyCode.Q);
            case DRTus.Bir: return Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
            case DRTus.Iki: return Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
            case DRTus.Uc: return Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);
            case DRTus.Esc: return Input.GetKeyDown(KeyCode.Escape);
            case DRTus.E: return Input.GetKeyDown(KeyCode.E);
        }
        return false;
#endif
    }

    public static bool SolTik()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    public static bool SolBasili()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.isPressed;
#else
        return Input.GetMouseButton(0);
#endif
    }

    public static bool SolBirakildi()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.leftButton.wasReleasedThisFrame;
#else
        return Input.GetMouseButtonUp(0);
#endif
    }

    public static bool SagTik()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null && m.rightButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(1);
#endif
    }

    // Fare bu karede ne kadar oynadı (piksel)
    public static Vector2 FareHareketi()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null ? m.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
#endif
    }

    public static Vector2 FarePozisyonu()
    {
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current;
        return m != null ? m.position.ReadValue() : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }
}

// ---------------------------------------------------------------- TUŞ ATAMA
// Ayarlar > TUŞLAR'dan değiştirilir, bu bilgisayarda saklanır. Ok tuşları ve numpad hep çalışır.
public enum DRAksiyon { Ileri, Geri, Sol, Sag, Dejavu, Isaret, SinyalDur, SinyalKos, SinyalBekle }

public static class DRTuslar
{
    public static readonly string[] Adlar =
        { "İLERİ", "GERİ", "SOL", "SAĞ", "DÉJÀ VU  (koşucu)", "İŞARET  (rehber)", "SİNYAL: DUR", "SİNYAL: KOŞ", "SİNYAL: BEKLE" };
    public static int Sayi => Adlar.Length;

    // Bir tuş bekleniyorken (ESC menüyü kapatmasın)
    public static bool Dinliyor;

#if ENABLE_INPUT_SYSTEM
    static readonly Key[] Varsayilan = { Key.W, Key.S, Key.A, Key.D, Key.E, Key.Q, Key.Digit1, Key.Digit2, Key.Digit3 };
    static Key[] tuslar;

    static Key[] Liste
    {
        get
        {
            if (tuslar != null) return tuslar;
            tuslar = new Key[Varsayilan.Length];
            for (int i = 0; i < tuslar.Length; i++)
            {
                int v = PlayerPrefs.GetInt("dr_tus_" + i, (int)Varsayilan[i]);
                tuslar[i] = System.Enum.IsDefined(typeof(Key), v) && v != (int)Key.None ? (Key)v : Varsayilan[i];
            }
            return tuslar;
        }
    }

    public static Key Al(DRAksiyon a) => Liste[(int)a];

    static UnityEngine.InputSystem.Controls.KeyControl Kontrol(DRAksiyon a)
    {
        var k = Keyboard.current;
        if (k == null) return null;
        try { return k[Al(a)]; } catch { return null; }
    }

    public static bool Basili(DRAksiyon a) { var c = Kontrol(a); return c != null && c.isPressed && !Dinliyor; }
    public static bool Basildi(DRAksiyon a) { var c = Kontrol(a); return c != null && c.wasPressedThisFrame && !Dinliyor; }

    // Tuşu ata; başka bir eylem aynı tuşu kullanıyorsa ikisi yer değiştirir
    public static void Ata(DRAksiyon a, Key yeni)
    {
        var l = Liste;
        Key eski = l[(int)a];
        for (int i = 0; i < l.Length; i++)
            if (i != (int)a && l[i] == yeni) { l[i] = eski; PlayerPrefs.SetInt("dr_tus_" + i, (int)eski); }
        l[(int)a] = yeni;
        PlayerPrefs.SetInt("dr_tus_" + (int)a, (int)yeni);
        PlayerPrefs.Save();
    }

    public static void Varsayilana()
    {
        for (int i = 0; i < Varsayilan.Length; i++) PlayerPrefs.DeleteKey("dr_tus_" + i);
        tuslar = null;
        PlayerPrefs.Save();
    }

    public static string Ad(DRAksiyon a)
    {
        var c = Kontrol(a);
        string ad = c != null && !string.IsNullOrEmpty(c.displayName) ? c.displayName : Al(a).ToString();
        return ad.ToUpperInvariant();
    }

    // Bu karede basılan tuş (ESC hariç); yoksa Key.None
    public static Key BasilanTus()
    {
        var k = Keyboard.current;
        if (k == null) return Key.None;
        foreach (var c in k.allKeys)
            if (c != null && c.wasPressedThisFrame && c.keyCode != Key.Escape) return c.keyCode;
        return Key.None;
    }
#else
    static readonly KeyCode[] Varsayilan = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.E, KeyCode.Q, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3 };
    public static bool Basili(DRAksiyon a) => Input.GetKey(Varsayilan[(int)a]);
    public static bool Basildi(DRAksiyon a) => Input.GetKeyDown(Varsayilan[(int)a]);
    public static void Varsayilana() { }
    public static string Ad(DRAksiyon a) => Varsayilan[(int)a].ToString().Replace("Alpha", "").ToUpperInvariant();
#endif

    // Yazılardaki {ILERI} {GERI} {SOL} {SAG} {DEJAVU} {ISARET} {S1} {S2} {S3} {HAREKET} yerlerine güncel tuşları koyar
    public static string Yaz(string s)
    {
        if (string.IsNullOrEmpty(s) || s.IndexOf('{') < 0) return s;
        return s.Replace("{HAREKET}", Ad(DRAksiyon.Ileri) + Ad(DRAksiyon.Sol) + Ad(DRAksiyon.Geri) + Ad(DRAksiyon.Sag))
                .Replace("{ILERI}", Ad(DRAksiyon.Ileri)).Replace("{GERI}", Ad(DRAksiyon.Geri))
                .Replace("{SOL}", Ad(DRAksiyon.Sol)).Replace("{SAG}", Ad(DRAksiyon.Sag))
                .Replace("{DEJAVU}", Ad(DRAksiyon.Dejavu)).Replace("{ISARET}", Ad(DRAksiyon.Isaret))
                .Replace("{S1}", Ad(DRAksiyon.SinyalDur)).Replace("{S2}", Ad(DRAksiyon.SinyalKos)).Replace("{S3}", Ad(DRAksiyon.SinyalBekle));
    }
}
