// ============================================================================
// DÉJÀ RUN · DRGunluk.cs
// Mekanik: Günlük meydan okuma: her gün herkese tarihten üretilen aynı harita; rekor ve seri
//          tutulur.
// Neden:   Oyuncuların aynı haritada yarışabilmesi ve her gün geri dönmesi için.
// ============================================================================

using System;
using UnityEngine;

// DÉJÀ RUN - Günlük meydan okuma: her gün herkese aynı harita (tarihten seed). Rekor bu bilgisayarda.
public static class DRGunluk
{
    public const int ZORLUK = 4;

    public static string Bugun => DateTime.Now.ToString("yyyyMMdd");
    public static string BugunYazi => DateTime.Now.ToString("dd.MM.yyyy");

    // Aynı gün herkes aynı sayıyı üretir
    public static int Seed
    {
        get
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in "DEJARUN-" + Bugun) h = (h ^ c) * 16777619;
                return (int)(h & 0x7fffffff) | 1;
            }
        }
    }

    static string K => "dr_gunluk_" + Bugun;
    public static float Rekor => PlayerPrefs.GetFloat(K + "_rekor", 0f);
    public static int Deneme => PlayerPrefs.GetInt(K + "_deneme", 0);
    public static int Seri => PlayerPrefs.GetInt("dr_gunluk_seri", 0);

    public static bool YeniRekor { get; private set; }

    public static void DenemeEkle()
    {
        PlayerPrefs.SetInt(K + "_deneme", Deneme + 1);
        PlayerPrefs.Save();
    }

    public static void Bitti(float sure)
    {
        DenemeEkle();
        YeniRekor = Rekor <= 0f || sure < Rekor;
        if (YeniRekor) PlayerPrefs.SetFloat(K + "_rekor", sure);
        // Üst üste günler serisi
        string dun = DateTime.Now.AddDays(-1).ToString("yyyyMMdd");
        string son = PlayerPrefs.GetString("dr_gunluk_son", "");
        if (son != Bugun)
        {
            PlayerPrefs.SetInt("dr_gunluk_seri", son == dun ? Seri + 1 : 1);
            PlayerPrefs.SetString("dr_gunluk_son", Bugun);
        }
        PlayerPrefs.Save();
    }

    public static string Ozet()
    {
        string r = Rekor > 0f ? $"rekorun <color=#FFB020><b>{Rekor:0.0} sn</b></color>" : "<color=#7C8696>henüz bitirmedin</color>";
        string seri = Seri > 1 ? $"   ·   <color=#59FF80>{Seri} gün seri</color>" : "";
        return $"{BugunYazi}   ·   {r}   ·   {Deneme} deneme{seri}";
    }
}
