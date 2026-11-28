// Programlama I Lab 2. Proje
// Calistirmak icin dotnet run -- harita.txt komutlar.txt --gorsel
using System;
using System.Collections.Generic;
using System.IO;


// Enerji maliyetleri ve sınırlar adı olan sabitler olarak tek yerde tutulur.
// Kodun başka hiçbir yerinde maliyet sayısı yazmaz.
public static class Sabitler
{
    // ---- Düz zemin ----
    public const int DuzZeminMaliyeti = 1;

    // ---- Toz fırtınası ----
    public const int TozFirtinasiNormalMaliyeti = 2;   // paletli, sıçrayan, kızaklı
    public const int TozFirtinasiUcanMaliyeti = 1;     // havalı (savrulur, yerinde kalır)

    // ---- Kraterli kaya ----
    public const int KraterliKayaNormalMaliyeti = 3;   // paletli, kızaklı
    public const int KraterliKayaAtlayanMaliyeti = 2;  // sıçrayan (kayanın ardına iner)
    public const int KraterliKayaUcanMaliyeti = 1;     // havalı

    // ---- Metan gölü ----
    public const int MetanGoluGecenMaliyeti = 1;       // havalı (ve gölü geçebilen gövdeler)

    // ---- Buz kabuğu ----
    public const int BuzKabuguNormalMaliyeti = 2;      // paletli, sıçrayan
    public const int BuzKabuguKayanMaliyeti = 1;       // kızaklı (kayma tek adım sayılır)
    public const int BuzKabuguUcanMaliyeti = 1;        // havalı

    // ---- Teslim rampası ----
    public const int TeslimRampasiMaliyeti = 1;

    // ---- Kendi zeminimiz: Lav ----
    public const int LavNormalMaliyeti = 5;            // uçamayan robotlar pahalıya geçer
    public const int LavUcanMaliyeti = 1;              // uçan robotlar

    // ---- Komut ve robot sınırları ----
    public const int EnAzIleriAdim = 1;
    public const int EnCokIleriAdim = 99;
    public const int EnKucukRobotNumarasi = 1;
    public const int EnBuyukRobotNumarasi = 9;

    // ---- Harita sınırı (aşırı büyük BOYUT değerlerine karşı koruma) ----
    public const int EnBuyukHaritaKenari = 1000;
}

// Robotun baktığı yön. Sıra SAAT YÖNÜNDE: Doğu -> Güney -> Batı -> Kuzey.
// Bu sıra sayesinde "sağa dön" = bir sonraki, "sola dön" = bir önceki yön olur.
public enum Yon
{
    Dogu = 0,    // E (sağ)
    Guney = 1,   // S (aşağı)
    Bati = 2,    // W (sol)
    Kuzey = 3    // N (yukarı)
}

public static class YonYardimcisi
{
    // Dizinin indeksi, yönün sayı değeridir: 0 = Doğu, 1 = Güney, 2 = Batı, 3 = Kuzey.
    // x sağa, y aşağı doğru artar.
    private static readonly int[] YatayDegisimler = { 1, 0, -1, 0 };
    private static readonly int[] DikeyDegisimler = { 0, 1, 0, -1 };
    private const string Harfler = "ESWN";

    public static Yon SagaDondur(Yon yon)
    {
        // +1 ve 4'e göre mod: Kuzey'den sonra tekrar Doğu'ya döner
        return (Yon)(((int)yon + 1) % 4);
    }

    public static Yon SolaDondur(Yon yon)
    {
        // -1 yerine +3 yazılır, çünkü negatif sayıda mod almak istemiyoruz
        return (Yon)(((int)yon + 3) % 4);
    }

    public static int YatayDegisim(Yon yon)
    {
        return YatayDegisimler[(int)yon];
    }

    public static int DikeyDegisim(Yon yon)
    {
        return DikeyDegisimler[(int)yon];
    }

    public static char Harf(Yon yon)
    {
        return Harfler[(int)yon];
    }
}

// GÖVDELER
// Her gövde türü kendi sınıfında. Gövde sadece "ne yapabilirim" sorusuna cevap verir
// (yetenekler). Zeminler gövdenin sınıf adına değil bu yeteneklere bakar.
// Yeni gövde eklemek = yeni sınıf yazmak. Hiçbir zemin sınıfı değişmez.
public abstract class Govde
{
    // Dosyada yazan ad ve çıktıda görünen ad (örnek: "KIZAKLI")
    public abstract string Ad { get; }

    // Yetenekler: varsayılan olarak hiçbiri yok, gövde kendine uyanları açar.
    public virtual bool UcabilirMi { get { return false; } }
    public virtual bool AtlayabilirMi { get { return false; } }
    public virtual bool KayabilirMi { get { return false; } }

    // Metan gölünü geçebilir mi? Varsayılan: uçabiliyorsa geçer.
    public virtual bool GolGecebilirMi { get { return UcabilirMi; } }
}

public class PaletliGovde : Govde
{
    public override string Ad { get { return "PALETLI"; } }
    // Hiçbir özel yeteneği yok
}

public class SicrayanGovde : Govde
{
    public override string Ad { get { return "SICRAYAN"; } }
    public override bool AtlayabilirMi { get { return true; } }
}

public class HavaliGovde : Govde
{
    public override string Ad { get { return "HAVALI"; } }
    public override bool UcabilirMi { get { return true; } }
}

public class KizakliGovde : Govde
{
    public override string Ad { get { return "KIZAKLI"; } }
    public override bool KayabilirMi { get { return true; } }
}

// Kendi gövdemiz: Yüzen
// Metan gölünün üstünde yüzerek geçebilir. Başka her yerde paletli gibi davranır.
public class YuzenGovde : Govde
{
    public override string Ad { get { return "YUZEN"; } }
    public override bool GolGecebilirMi { get { return true; } }
}

// ZEMİNLER
// Her zemin türünün kuralı kendi sınıfındadır. Zemin, robotun SINIF ADINA değil
// YETENEĞİNE (UcabilirMi, AtlayabilirMi, KayabilirMi, GolGecebilirMi) bakar.
// Yeni zemin eklemek = yeni sınıf yazmak. Hiçbir gövde sınıfı değişmez.
// Sayılar Sabitler sınıfından gelir.
public abstract class Zemin
{
    // Haritada bu zemini gösteren karakter
    public abstract char Sembol { get; }

    // Kızaklı robot bu zeminde kayar mı? (sadece buz kabuğu)
    public virtual bool KaygandirMi { get { return false; } }

    // Sıçrayan robot kayanın ardındaki bu hücreye inebilir mi?
    public virtual bool IniseUygunMu { get { return true; } }

    // Bu hücre teslim rampası mı?
    public virtual bool TeslimNoktasiMi { get { return false; } }

    // Robot bu zemine girmeye çalışır (hedef hücre robotun hemen önündeki hücredir).
    // true  : robot ilerledi, komutun kalan adımları sürebilir
    // false : kalan adımlar iptal olur
    public abstract bool Gir(Robot robot, Harita harita, int hedefX, int hedefY);


    // Enerjiyi öder. Yetmiyorsa robotu ENERJISIZ yapar ve false döner.
    protected static bool EnerjiOde(Robot robot, int maliyet)
    {
        if (!robot.EnerjiYeterliMi(maliyet))
        {
            robot.EnerjisizOl();
            return false;
        }
        robot.EnerjiHarca(maliyet);
        return true;
    }

    // Enerjiyi öder, sonra robotu hedef hücreye taşır.
    protected static bool MaliyetOdeVeTasi(Robot robot, int maliyet, int hedefX, int hedefY)
    {
        if (!EnerjiOde(robot, maliyet))
        {
            return false;
        }
        robot.Tasi(hedefX, hedefY);
        return true;
    }
}

public class DuzZemin : Zemin
{
    public override char Sembol { get { return '.'; } }

    public override bool Gir(Robot robot, Harita harita, int hedefX, int hedefY)
    {
        return MaliyetOdeVeTasi(robot, Sabitler.DuzZeminMaliyeti, hedefX, hedefY);
    }
}

public class TozFirtinasi : Zemin
{
    public override char Sembol { get { return 'T'; } }

    public override bool Gir(Robot robot, Harita harita, int hedefX, int hedefY)
    {
        if (robot.Govdesi.UcabilirMi)
        {
            // Uçan robot savrulur: enerjiyi öder ama yerinde kalır, kalan adımlar iptal
            EnerjiOde(robot, Sabitler.TozFirtinasiUcanMaliyeti);
            return false;
        }
        return MaliyetOdeVeTasi(robot, Sabitler.TozFirtinasiNormalMaliyeti, hedefX, hedefY);
    }
}

public class KraterliKaya : Zemin
{
    public override char Sembol { get { return 'K'; } }

    // Sıçrayan robot başka bir kayanın üstüne inemez
    public override bool IniseUygunMu { get { return false; } }

    public override bool Gir(Robot robot, Harita harita, int hedefX, int hedefY)
    {
        if (robot.Govdesi.UcabilirMi)
        {
            return MaliyetOdeVeTasi(robot, Sabitler.KraterliKayaUcanMaliyeti, hedefX, hedefY);
        }
        if (robot.Govdesi.AtlayabilirMi)
        {
            return Atla(robot, harita, hedefX, hedefY);
        }
        return MaliyetOdeVeTasi(robot, Sabitler.KraterliKayaNormalMaliyeti, hedefX, hedefY);
    }

    // Tek adımda kayanın ardındaki hücreye iner.
    private static bool Atla(Robot robot, Harita harita, int kayaX, int kayaY)
    {
        int inisX = kayaX + YonYardimcisi.YatayDegisim(robot.Yonu);
        int inisY = kayaY + YonYardimcisi.DikeyDegisim(robot.Yonu);

        // İniş hücresi harita dışında, dolu ya da uygunsuzsa robot kayanın önünde kalır
        if (!harita.SinirIcindeMi(inisX, inisY))
        {
            return false;
        }
        if (harita.RobotVarMi(inisX, inisY))
        {
            return false;
        }
        Zemin inisZemini = harita.ZeminAl(inisX, inisY);
        if (!inisZemini.IniseUygunMu)
        {
            return false;
        }

        // Atlama bedeli. İniş hücresi teslim rampasıysa rampa girişi de ödenir
        int toplamMaliyet = Sabitler.KraterliKayaAtlayanMaliyeti;
        if (inisZemini.TeslimNoktasiMi)
        {
            toplamMaliyet = toplamMaliyet + Sabitler.TeslimRampasiMaliyeti;
        }

        if (!EnerjiOde(robot, toplamMaliyet))
        {
            return false;
        }

        robot.Tasi(inisX, inisY);
        if (inisZemini.TeslimNoktasiMi)
        {
            robot.TeslimEt();
            return false;
        }
        return true;
    }
}

public class MetanGolu : Zemin
{
    public override char Sembol { get { return '~'; } }

    public override bool IniseUygunMu { get { return false; } }

    public override bool Gir(Robot robot, Harita harita, int hedefX, int hedefY)
    {
        if (!robot.Govdesi.GolGecebilirMi)
        {
            // Geçemeyen robot yerinde kalır (enerji harcamaz), kalan adımlar iptal
            return false;
        }
        return MaliyetOdeVeTasi(robot, Sabitler.MetanGoluGecenMaliyeti, hedefX, hedefY);
    }
}

public class BuzKabugu : Zemin
{
    public override char Sembol { get { return 'I'; } }

    public override bool KaygandirMi { get { return true; } }

    public override bool Gir(Robot robot, Harita harita, int hedefX, int hedefY)
    {
        if (robot.Govdesi.UcabilirMi)
        {
            return MaliyetOdeVeTasi(robot, Sabitler.BuzKabuguUcanMaliyeti, hedefX, hedefY);
        }
        if (robot.Govdesi.KayabilirMi)
        {
            return Kay(robot, harita, hedefX, hedefY);
        }
        return MaliyetOdeVeTasi(robot, Sabitler.BuzKabuguNormalMaliyeti, hedefX, hedefY);
    }

    // Buz bitene kadar (ya da önünde robot / harita kenarı çıkana kadar) kayar.
    // Kayma tek adım sayılır ve tek bir maliyet ödenir.
    private static bool Kay(Robot robot, Harita harita, int ilkBuzX, int ilkBuzY)
    {
        if (!MaliyetOdeVeTasi(robot, Sabitler.BuzKabuguKayanMaliyeti, ilkBuzX, ilkBuzY))
        {
            return false;
        }

        while (true)
        {
            int sonrakiX = robot.X + YonYardimcisi.YatayDegisim(robot.Yonu);
            int sonrakiY = robot.Y + YonYardimcisi.DikeyDegisim(robot.Yonu);

            if (!harita.SinirIcindeMi(sonrakiX, sonrakiY))
            {
                break;
            }
            if (harita.RobotVarMi(sonrakiX, sonrakiY))
            {
                break;
            }
            if (!harita.ZeminAl(sonrakiX, sonrakiY).KaygandirMi)
            {
                break;
            }
            robot.Tasi(sonrakiX, sonrakiY);
        }
        return true;
    }
}

public class Engel : Zemin
{
    public override char Sembol { get { return 'X'; } }

    public override bool IniseUygunMu { get { return false; } }

    public override bool Gir(Robot robot, Harita harita, int hedefX, int hedefY)
    {
        // Hiçbir robot geçemez
        return false;
    }
}

public class TeslimRampasi : Zemin
{
    public override char Sembol { get { return 'H'; } }

    public override bool TeslimNoktasiMi { get { return true; } }

    public override bool Gir(Robot robot, Harita harita, int hedefX, int hedefY)
    {
        if (!EnerjiOde(robot, Sabitler.TeslimRampasiMaliyeti))
        {
            return false;
        }
        robot.Tasi(hedefX, hedefY);
        robot.TeslimEt();   // robot paketini teslim eder ve haritadan kalkar
        return false;       // robot işini bitirdi, kalan adımlar yok
    }
}

// Kendi zeminimiz: Lav
// Uçan robot 1 enerjiyle üstünden geçer, diğer robotlar geçebilir ama 5 enerji öder.
// Sıçrayan robot lavın üstüne inemez.
public class LavZemin : Zemin
{
    public override char Sembol { get { return 'L'; } }

    public override bool IniseUygunMu { get { return false; } }

    public override bool Gir(Robot robot, Harita harita, int hedefX, int hedefY)
    {
        if (robot.Govdesi.UcabilirMi)
        {
            return MaliyetOdeVeTasi(robot, Sabitler.LavUcanMaliyeti, hedefX, hedefY);
        }
        return MaliyetOdeVeTasi(robot, Sabitler.LavNormalMaliyeti, hedefX, hedefY);
    }
}


public enum RobotDurumu
{
    Aktif,
    Teslim,
    Enerjisiz
}

// Robotun konumu, yönü, enerjisi ve durumu SADECE bu sınıfın metotlarıyla değişir (kapsülleme).
// Dışarıdan okunabilir (get) ama atanamaz: setter'lar private.
public class Robot
{
    public int Numara { get; }
    public Govde Govdesi { get; }
    public int X { get; private set; }
    public int Y { get; private set; }
    public Yon Yonu { get; private set; }
    public int Enerji { get; private set; }
    public RobotDurumu Durum { get; private set; }

    public Robot(int numara, Govde govde, int baslangicX, int baslangicY, int baslangicEnerjisi)
    {
        Numara = numara;
        Govdesi = govde;
        X = baslangicX;
        Y = baslangicY;
        Yonu = Yon.Dogu;            // robotlar doğuya bakarak başlar
        Enerji = baslangicEnerjisi;
        Durum = RobotDurumu.Aktif;
    }

    // ---- Durumu değiştiren metotlar ----

    public void SagaDon()
    {
        Yonu = YonYardimcisi.SagaDondur(Yonu);
    }

    public void SolaDon()
    {
        Yonu = YonYardimcisi.SolaDondur(Yonu);
    }

    public void Tasi(int yeniX, int yeniY)
    {
        X = yeniX;
        Y = yeniY;
    }

    public bool EnerjiYeterliMi(int miktar)
    {
        return Enerji >= miktar;
    }

    public void EnerjiHarca(int miktar)
    {
        if (miktar > Enerji)
        {
            throw new InvalidOperationException("Robot " + Numara + " yeterli enerjisi olmadan enerji harcayamaz.");
        }
        Enerji = Enerji - miktar;
    }

    public void EnerjisizOl()
    {
        Durum = RobotDurumu.Enerjisiz;
    }

    public void TeslimEt()
    {
        Durum = RobotDurumu.Teslim;
    }

    // ---- Tek adım ilerleme ----
    // true  dönerse: robot ilerledi, komutun kalan adımları sürebilir.
    // false dönerse: kalan adımlar iptal (engel, kenar, enerji bitti, teslim edildi, savruldu...).
    public bool BirAdimIlerle(Harita harita)
    {
        int hedefX = X + YonYardimcisi.YatayDegisim(Yonu);
        int hedefY = Y + YonYardimcisi.DikeyDegisim(Yonu);

        // Harita kenarı ilerlemeyi durdurur
        if (!harita.SinirIcindeMi(hedefX, hedefY))
        {
            return false;
        }

        // Başka bir robotun bulunduğu hücre ilerlemeyi durdurur
        if (harita.RobotVarMi(hedefX, hedefY))
        {
            return false;
        }

        // Geri kalanı hedef zeminin kuralıdır (çok biçimlilik: her zemin kendi kuralını bilir)
        Zemin hedefZemin = harita.ZeminAl(hedefX, hedefY);
        return hedefZemin.Gir(this, harita, hedefX, hedefY);
    }
}


// Harita: zemin ızgarası + robotlar.
public class Harita
{
    private readonly Zemin[,] zeminler;                         // zeminler[x, y]
    private readonly List<Robot> robotlar = new List<Robot>();  // numara sırasıyla eklenir

    public int Genislik { get; }
    public int Yukseklik { get; }

    public Harita(int genislik, int yukseklik)
    {
        Genislik = genislik;
        Yukseklik = yukseklik;
        zeminler = new Zemin[genislik, yukseklik];
    }

    public IReadOnlyList<Robot> Robotlar
    {
        get { return robotlar; }
    }

    public void ZeminKoy(int x, int y, Zemin zemin)
    {
        zeminler[x, y] = zemin;
    }

    public Zemin ZeminAl(int x, int y)
    {
        return zeminler[x, y];
    }

    public bool SinirIcindeMi(int x, int y)
    {
        return x >= 0 && x < Genislik && y >= 0 && y < Yukseklik;
    }

    public void RobotEkle(Robot robot)
    {
        robotlar.Add(robot);
    }

    // Bu hücrede haritada duran bir robot var mı?
    // Teslim edip haritadan kalkan robotlar sayılmaz.
    public bool RobotVarMi(int x, int y)
    {
        foreach (Robot robot in robotlar)
        {
            if (robot.Durum != RobotDurumu.Teslim && robot.X == x && robot.Y == y)
            {
                return true;
            }
        }
        return false;
    }
}

// KOMUTLAR
// Her komut bir nesnedir. Yeni komut eklemek = yeni sınıf + TurKayitlari'na bir satır.

public abstract class Komut
{
    public abstract void Uygula(Robot robot, Harita harita);
}

public class IleriKomutu : Komut
{
    private readonly int adimSayisi;

    public IleriKomutu(int adimSayisi)
    {
        this.adimSayisi = adimSayisi;
    }

    // Dosyadan okunan argümanlardan komutu üretir, geçersizse ArgumentException fırlatır.
    public static Komut Olustur(string[] argumanlar)
    {
        if (argumanlar.Length != 1)
        {
            throw new ArgumentException("ILERI komutu tam olarak bir sayı alır (örnek: ILERI 5)");
        }

        int adimSayisi;
        if (!GirisYardimcisi.NegatifOlmayanTamsayiMi(argumanlar[0], out adimSayisi))
        {
            throw new ArgumentException("ILERI için geçersiz sayı: '" + argumanlar[0] + "'");
        }

        if (adimSayisi < Sabitler.EnAzIleriAdim || adimSayisi > Sabitler.EnCokIleriAdim)
        {
            throw new ArgumentException("ILERI sayısı " + Sabitler.EnAzIleriAdim + " ile "
                + Sabitler.EnCokIleriAdim + " arasında olmalı, verilen: " + adimSayisi);
        }

        return new IleriKomutu(adimSayisi);
    }

    // En fazla adimSayisi kadar ilerler. Bir adım başarısız olursa kalan adımlar iptal olur.
    public override void Uygula(Robot robot, Harita harita)
    {
        for (int adim = 0; adim < adimSayisi; adim++)
        {
            bool devamEdebilir = robot.BirAdimIlerle(harita);
            if (!devamEdebilir)
            {
                break;
            }
        }
    }
}

public class SagKomutu : Komut
{
    public static Komut Olustur(string[] argumanlar)
    {
        if (argumanlar.Length != 0)
        {
            throw new ArgumentException("SAG komutu argüman almaz");
        }
        return new SagKomutu();
    }

    // Sadece döner: yer değiştirmez, enerji harcamaz
    public override void Uygula(Robot robot, Harita harita)
    {
        robot.SagaDon();
    }
}

public class SolKomutu : Komut
{
    public static Komut Olustur(string[] argumanlar)
    {
        if (argumanlar.Length != 0)
        {
            throw new ArgumentException("SOL komutu argüman almaz");
        }
        return new SolKomutu();
    }

    public override void Uygula(Robot robot, Harita harita)
    {
        robot.SolaDon();
    }
}

// TÜR KAYITLARI
// "Haritadaki karakter / dosyadaki ad hangi sınıfa karşılık gelir?" sorusunun cevabı
// SADECE burada. Okuyucular hiçbir somut sınıfı (KizakliGovde, BuzKabugu...) bilmez.
//
// YENİ GÖVDE   : sınıfı yaz + aşağıya bir GovdeKaydet(...) satırı ekle
// YENİ ZEMİN   : sınıfı yaz + aşağıya bir ZeminKaydet(...) satırı ekle
// YENİ KOMUT   : sınıfı yaz + aşağıya bir KomutKaydet(...) satırı ekle
public static class TurKayitlari
{
    private static readonly Dictionary<char, Func<Zemin>> zeminUreticileri = new Dictionary<char, Func<Zemin>>();
    private static readonly Dictionary<string, Func<Govde>> govdeUreticileri = new Dictionary<string, Func<Govde>>();
    private static readonly Dictionary<string, Func<string[], Komut>> komutUreticileri = new Dictionary<string, Func<string[], Komut>>();

    // Static yapıcı: sınıf ilk kullanıldığında bir kere çalışır, kayıtları doldurur.
    static TurKayitlari()
    {
        // Standart zeminler
        ZeminKaydet(() => new DuzZemin());
        ZeminKaydet(() => new TozFirtinasi());
        ZeminKaydet(() => new KraterliKaya());
        ZeminKaydet(() => new MetanGolu());
        ZeminKaydet(() => new BuzKabugu());
        ZeminKaydet(() => new Engel());
        ZeminKaydet(() => new TeslimRampasi());

        // Standart gövdeler
        GovdeKaydet(() => new PaletliGovde());
        GovdeKaydet(() => new SicrayanGovde());
        GovdeKaydet(() => new HavaliGovde());
        GovdeKaydet(() => new KizakliGovde());

        // Komutlar
        KomutKaydet("ILERI", IleriKomutu.Olustur);
        KomutKaydet("SAG", SagKomutu.Olustur);
        KomutKaydet("SOL", SolKomutu.Olustur);

        // Kendi türüm
        ZeminKaydet(() => new LavZemin());
        GovdeKaydet(() => new YuzenGovde());
    }

    // Sembol ve ad, sınıfın kendisinden okunur; bir yerde iki kez yazılmaz.

    public static void ZeminKaydet(Func<Zemin> uretici)
    {
        Zemin ornek = uretici();
        zeminUreticileri[ornek.Sembol] = uretici;
    }

    public static void GovdeKaydet(Func<Govde> uretici)
    {
        Govde ornek = uretici();
        govdeUreticileri[ornek.Ad] = uretici;
    }

    public static void KomutKaydet(string komutAdi, Func<string[], Komut> uretici)
    {
        komutUreticileri[komutAdi] = uretici;
    }

    // ---- Üretim metotları ----

    // Karakter tanınmıyorsa null döner.
    public static Zemin ZeminOlustur(char sembol)
    {
        Func<Zemin> uretici;
        if (zeminUreticileri.TryGetValue(sembol, out uretici))
        {
            return uretici();
        }
        return null;
    }

    public static bool GovdeVarMi(string govdeAdi)
    {
        return govdeUreticileri.ContainsKey(govdeAdi);
    }

    public static Govde GovdeOlustur(string govdeAdi)
    {
        return govdeUreticileri[govdeAdi]();
    }

    // Komut adı tanınmıyorsa ya da argümanlar geçersizse ArgumentException fırlatır.
    public static Komut KomutOlustur(string komutAdi, string[] argumanlar)
    {
        Func<string[], Komut> uretici;
        if (!komutUreticileri.TryGetValue(komutAdi, out uretici))
        {
            throw new ArgumentException("bilinmeyen komut: '" + komutAdi + "'");
        }
        return uretici(argumanlar);
    }
}

// GİRİŞ DOSYALARI
// Hatalı satır varsa GirisHatasiException fırlatılır: hangi dosya, hangi satır, neden.
// Program bu istisnayı yakalar, mesajı yazar ve simülasyonu BAŞLATMAZ.
public class GirisHatasiException : Exception
{
    public int SatirNo { get; }
    public string Neden { get; }

    public GirisHatasiException(string dosyaAdi, int satirNo, string neden)
        : base(dosyaAdi + ", satır " + satirNo + ": " + neden)
    {
        SatirNo = satirNo;
        Neden = neden;
    }
}

public static class GirisYardimcisi
{
    // Satırı boşluk/tab'a göre kelimelere böler
    public static string[] Bol(string satir)
    {
        return satir.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
    }

    // Sadece rakamlardan oluşan, taşmayan bir sayı mı? ("-5", "+5", "3.5", "abc" kabul edilmez)
    public static bool NegatifOlmayanTamsayiMi(string metin, out int deger)
    {
        deger = 0;
        if (metin.Length == 0)
        {
            return false;
        }
        foreach (char karakter in metin)
        {
            if (karakter < '0' || karakter > '9')
            {
                return false;
            }
        }
        return int.TryParse(metin, out deger);
    }
}

public static class HaritaOkuyucu
{
    public static Harita Oku(string dosyaYolu)
    {
        string dosyaAdi = Path.GetFileName(dosyaYolu);
        string[] satirlar = File.ReadAllLines(dosyaYolu);

        int genislik = 0;
        int yukseklik = 0;
        int baslangicEnerjisi = 0;
        bool boyutOkundu = false;
        bool enerjiOkundu = false;
        bool haritaBasladi = false;

        // robot numarası -> gövde adı, ve o ROBOT satırının numarası (hata mesajı için)
        Dictionary<int, string> govdeAdlari = new Dictionary<int, string>();
        Dictionary<int, int> robotSatirlari = new Dictionary<int, int>();

        // 1. kısım: BOYUT, ENERJI, ROBOT satırları, HARITA satırına kadar
        int indeks = 0;
        while (indeks < satirlar.Length && !haritaBasladi)
        {
            int satirNo = indeks + 1;
            string satir = satirlar[indeks].Trim();
            indeks++;

            if (SatirAtlanirMi(satir))
            {
                continue;
            }

            string[] parcalar = GirisYardimcisi.Bol(satir);
            string anahtar = parcalar[0];

            switch (anahtar)
            {
                case "BOYUT":
                {
                    if (boyutOkundu)
                    {
                        throw Hata(dosyaAdi, satirNo, "BOYUT satırı birden fazla kez yazılmış");
                    }
                    if (parcalar.Length != 3)
                    {
                        throw Hata(dosyaAdi, satirNo, "BOYUT satırı 'BOYUT genislik yukseklik' biçiminde olmalı");
                    }
                    bool gecerli = GirisYardimcisi.NegatifOlmayanTamsayiMi(parcalar[1], out genislik)
                                && GirisYardimcisi.NegatifOlmayanTamsayiMi(parcalar[2], out yukseklik)
                                && genislik >= 1 && genislik <= Sabitler.EnBuyukHaritaKenari
                                && yukseklik >= 1 && yukseklik <= Sabitler.EnBuyukHaritaKenari;
                    if (!gecerli)
                    {
                        throw Hata(dosyaAdi, satirNo, "BOYUT değerleri 1 ile " + Sabitler.EnBuyukHaritaKenari + " arasında birer tamsayı olmalı");
                    }
                    boyutOkundu = true;
                    break;
                }

                case "ENERJI":
                {
                    if (enerjiOkundu)
                    {
                        throw Hata(dosyaAdi, satirNo, "ENERJI satırı birden fazla kez yazılmış");
                    }
                    if (parcalar.Length != 2 || !GirisYardimcisi.NegatifOlmayanTamsayiMi(parcalar[1], out baslangicEnerjisi))
                    {
                        throw Hata(dosyaAdi, satirNo, "ENERJI satırı 'ENERJI sayi' biçiminde olmalı (sayı negatif olamaz)");
                    }
                    enerjiOkundu = true;
                    break;
                }

                case "ROBOT":
                {
                    if (parcalar.Length != 3)
                    {
                        throw Hata(dosyaAdi, satirNo, "ROBOT satırı 'ROBOT numara GOVDE' biçiminde olmalı");
                    }
                    int robotNumarasi;
                    if (!GirisYardimcisi.NegatifOlmayanTamsayiMi(parcalar[1], out robotNumarasi)
                        || robotNumarasi < Sabitler.EnKucukRobotNumarasi
                        || robotNumarasi > Sabitler.EnBuyukRobotNumarasi)
                    {
                        throw Hata(dosyaAdi, satirNo, "robot numarası " + Sabitler.EnKucukRobotNumarasi + " ile "
                            + Sabitler.EnBuyukRobotNumarasi + " arasında olmalı: '" + parcalar[1] + "'");
                    }
                    if (govdeAdlari.ContainsKey(robotNumarasi))
                    {
                        throw Hata(dosyaAdi, satirNo, "ROBOT " + robotNumarasi + " ikinci kez tanımlanmış");
                    }
                    if (!TurKayitlari.GovdeVarMi(parcalar[2]))
                    {
                        throw Hata(dosyaAdi, satirNo, "bilinmeyen gövde türü: '" + parcalar[2] + "'");
                    }
                    govdeAdlari[robotNumarasi] = parcalar[2];
                    robotSatirlari[robotNumarasi] = satirNo;
                    break;
                }

                case "HARITA":
                {
                    if (parcalar.Length != 1)
                    {
                        throw Hata(dosyaAdi, satirNo, "HARITA satırında başka bir şey yazmamalı");
                    }
                    if (!boyutOkundu)
                    {
                        throw Hata(dosyaAdi, satirNo, "HARITA satırından önce BOYUT satırı gerekli");
                    }
                    if (!enerjiOkundu)
                    {
                        throw Hata(dosyaAdi, satirNo, "HARITA satırından önce ENERJI satırı gerekli");
                    }
                    if (govdeAdlari.Count == 0)
                    {
                        throw Hata(dosyaAdi, satirNo, "HARITA satırından önce en az bir ROBOT satırı gerekli");
                    }
                    haritaBasladi = true;
                    break;
                }

                default:
                {
                    throw Hata(dosyaAdi, satirNo, "bilinmeyen satır: '" + satir + "'");
                }
            }
        }

        if (!haritaBasladi)
        {
            throw Hata(dosyaAdi, Math.Max(1, satirlar.Length), "HARITA satırı bulunamadı");
        }

        // ---------- 2. kısım: tam 'yukseklik' tane harita satırı ----------
        Harita harita = new Harita(genislik, yukseklik);
        Dictionary<int, int> baslangicXler = new Dictionary<int, int>();
        Dictionary<int, int> baslangicYler = new Dictionary<int, int>();
        int okunanHaritaSatiri = 0;

        while (indeks < satirlar.Length)
        {
            int satirNo = indeks + 1;
            string satir = satirlar[indeks].Trim();
            indeks++;

            if (SatirAtlanirMi(satir))
            {
                continue;
            }

            if (okunanHaritaSatiri >= yukseklik)
            {
                throw Hata(dosyaAdi, satirNo, "harita " + yukseklik + " satır olmalı, fazladan satır var");
            }
            if (satir.Length != genislik)
            {
                throw Hata(dosyaAdi, satirNo, "harita satırı " + genislik + " karakter olmalı, bu satırda " + satir.Length + " var");
            }

            int y = okunanHaritaSatiri;
            for (int x = 0; x < genislik; x++)
            {
                char karakter = satir[x];

                if (karakter >= '1' && karakter <= '9')
                {
                    // Robot başlangıç hücresi (zemini düzdür)
                    int robotNumarasi = karakter - '0';
                    if (!govdeAdlari.ContainsKey(robotNumarasi))
                    {
                        throw Hata(dosyaAdi, satirNo, "haritada " + karakter + " var ama ROBOT " + robotNumarasi + " tanımlanmamış (sütun " + (x + 1) + ")");
                    }
                    if (baslangicXler.ContainsKey(robotNumarasi))
                    {
                        throw Hata(dosyaAdi, satirNo, "ROBOT " + robotNumarasi + " için ikinci bir başlangıç hücresi (sütun " + (x + 1) + ")");
                    }
                    baslangicXler[robotNumarasi] = x;
                    baslangicYler[robotNumarasi] = y;
                    harita.ZeminKoy(x, y, TurKayitlari.ZeminOlustur('.'));
                }
                else
                {
                    Zemin zemin = TurKayitlari.ZeminOlustur(karakter);
                    if (zemin == null)
                    {
                        throw Hata(dosyaAdi, satirNo, "tanımsız harita karakteri '" + karakter + "' (sütun " + (x + 1) + ")");
                    }
                    harita.ZeminKoy(x, y, zemin);
                }
            }

            okunanHaritaSatiri++;
        }

        if (okunanHaritaSatiri < yukseklik)
        {
            throw Hata(dosyaAdi, Math.Max(1, satirlar.Length), "harita " + yukseklik + " satır olmalı, sadece " + okunanHaritaSatiri + " satır var");
        }

        // Tanımlanan her robotun haritada başlangıç hücresi olmalı
        foreach (KeyValuePair<int, string> tanim in govdeAdlari)
        {
            if (!baslangicXler.ContainsKey(tanim.Key))
            {
                throw Hata(dosyaAdi, robotSatirlari[tanim.Key], "ROBOT " + tanim.Key + " için haritada başlangıç hücresi yok");
            }
        }

        // Robotları numara sırasıyla oluştur
        for (int numara = Sabitler.EnKucukRobotNumarasi; numara <= Sabitler.EnBuyukRobotNumarasi; numara++)
        {
            if (!govdeAdlari.ContainsKey(numara))
            {
                continue;
            }
            Govde govde = TurKayitlari.GovdeOlustur(govdeAdlari[numara]);
            Robot robot = new Robot(numara, govde, baslangicXler[numara], baslangicYler[numara], baslangicEnerjisi);
            harita.RobotEkle(robot);
        }

        return harita;
    }

    // Boş satırlar ve # ile başlayan satırlar atlanır
    private static bool SatirAtlanirMi(string kirpilmisSatir)
    {
        return kirpilmisSatir.Length == 0 || kirpilmisSatir[0] == '#';
    }

    private static GirisHatasiException Hata(string dosyaAdi, int satirNo, string neden)
    {
        return new GirisHatasiException(dosyaAdi, satirNo, neden);
    }
}

public static class KomutOkuyucu
{
    public static List<Komut> Oku(string dosyaYolu)
    {
        string dosyaAdi = Path.GetFileName(dosyaYolu);
        string[] satirlar = File.ReadAllLines(dosyaYolu);
        List<Komut> komutlar = new List<Komut>();

        for (int indeks = 0; indeks < satirlar.Length; indeks++)
        {
            int satirNo = indeks + 1;
            string satir = satirlar[indeks];

            // # işaretinden sonrası açıklamadır
            int yorumKonumu = satir.IndexOf('#');
            if (yorumKonumu >= 0)
            {
                satir = satir.Substring(0, yorumKonumu);
            }
            satir = satir.Trim();

            if (satir.Length == 0)
            {
                continue;
            }

            string[] parcalar = GirisYardimcisi.Bol(satir);
            string komutAdi = parcalar[0];
            string[] argumanlar = new string[parcalar.Length - 1];
            Array.Copy(parcalar, 1, argumanlar, 0, argumanlar.Length);

            try
            {
                komutlar.Add(TurKayitlari.KomutOlustur(komutAdi, argumanlar));
            }
            catch (ArgumentException hata)
            {
                throw new GirisHatasiException(dosyaAdi, satirNo, hata.Message);
            }
        }

        return komutlar;
    }
}

// simulasyon 

public static class Simulasyon
{
    // Her komutu robotlar numara sırasıyla yürütür:
    // önce 1 numaralı robot komutun tamamını yapar, sonra 2 numaralı...
    // AKTIF olmayan robotlar (teslim etmiş ya da enerjisi bitmiş) komut yürütmez.
    public static void Calistir(Harita harita, List<Komut> komutlar)
    {
        foreach (Komut komut in komutlar)
        {
            foreach (Robot robot in harita.Robotlar)
            {
                if (robot.Durum == RobotDurumu.Aktif)
                {
                    komut.Uygula(robot, harita);
                }
            }
        }
    }

    public static void SonucuYazdir(Harita harita)
    {
        int teslimEdilenPaketSayisi = 0;
        int kalanEnerjiToplami = 0;

        foreach (Robot robot in harita.Robotlar)
        {
            Console.WriteLine("ROBOT " + robot.Numara + " " + robot.Govdesi.Ad
                + " KONUM " + robot.X + " " + robot.Y
                + " YON " + YonYardimcisi.Harf(robot.Yonu)
                + " ENERJI " + robot.Enerji
                + " DURUM " + DurumYazisi(robot.Durum));

            if (robot.Durum == RobotDurumu.Teslim)
            {
                teslimEdilenPaketSayisi++;
            }
            kalanEnerjiToplami = kalanEnerjiToplami + robot.Enerji;
        }

        Console.WriteLine("TESLIM " + teslimEdilenPaketSayisi);
        Console.WriteLine("KALAN_ENERJI " + kalanEnerjiToplami);
    }

    private static string DurumYazisi(RobotDurumu durum)
    {
        switch (durum)
        {
            case RobotDurumu.Aktif:
                return "AKTIF";
            case RobotDurumu.Teslim:
                return "TESLIM";
            default:
                return "ENERJISIZ";
        }
    }
}

public static class HaritaCizici
{
    public static void Ciz(Harita harita)
    {
        for (int y = 0; y < harita.Yukseklik; y++)
        {
            string satir = "";
            for (int x = 0; x < harita.Genislik; x++)
            {
                int robotNumarasi = HucredekiRobot(harita, x, y);
                if (robotNumarasi > 0)
                {
                    satir = satir + robotNumarasi;               // robot varsa numarasını göster
                }
                else
                {
                    satir = satir + harita.ZeminAl(x, y).Sembol;  // yoksa zemin sembolünü göster
                }
            }
            Console.WriteLine(satir);
        }
    }

    // Bu hücrede haritada duran (teslim olmamış) bir robot varsa numarasını, yoksa 0 döndürür.
    private static int HucredekiRobot(Harita harita, int x, int y)
    {
        foreach (Robot robot in harita.Robotlar)
        {
            if (robot.Durum != RobotDurumu.Teslim && robot.X == x && robot.Y == y)
            {
                return robot.Numara;
            }
        }
        return 0;
    }
}

// ============================ Program.cs ============================

public static class Program
{
    // Kullanım: dotnet run -- harita.txt komutlar.txt [--gorsel]
    public static int Main(string[] args)
    {
        // --gorsel bayrağını dosya yollarından ayır
        List<string> dosyalar = new List<string>();
        bool gorselMod = false;
        foreach (string arg in args)
        {
            if (arg == "--gorsel")
            {
                gorselMod = true;
            }
            else
            {
                dosyalar.Add(arg);
            }
        }

        if (dosyalar.Count != 2)
        {
            Console.WriteLine("Kullanım: dotnet run -- <harita.txt> <komutlar.txt> [--gorsel]");
            return 1;
        }

        try
        {
            // Önce İKİ dosya da okunup doğrulanır; hata varsa simülasyon hiç başlamaz
            Harita harita = HaritaOkuyucu.Oku(dosyalar[0]);
            List<Komut> komutlar = KomutOkuyucu.Oku(dosyalar[1]);

            // Görsel modda başlangıç haritasını çiz
            if (gorselMod)
            {
                Console.WriteLine("BASLANGIC:");
                HaritaCizici.Ciz(harita);
                Console.WriteLine();
            }

            Simulasyon.Calistir(harita, komutlar);

            // Görsel modda son haritayı çiz
            if (gorselMod)
            {
                Console.WriteLine("SON:");
                HaritaCizici.Ciz(harita);
                Console.WriteLine();
            }

            // Zorunlu çıktı
            Simulasyon.SonucuYazdir(harita);
            return 0;
        }
        catch (GirisHatasiException hata)
        {
            Console.WriteLine("HATA: " + hata.Message);
            return 1;
        }
        catch (IOException hata)
        {
            Console.WriteLine("HATA: dosya okunamadı: " + hata.Message);
            return 1;
        }
        catch (UnauthorizedAccessException hata)
        {
            Console.WriteLine("HATA: dosyaya erişim izni yok: " + hata.Message);
            return 1;
        }
    }
}
