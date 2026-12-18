using SoruBankasi.Entities;

namespace SoruBankasi.Business;

// OTOMATİK SINAV İÇİN SORU SEÇME ALGORİTMASI (7. hafta)
//
// Amaç: "Rastgele ama dengeli" seçim.
//   - Rastgele: Tohum (seed) ile karıştırılır. Aynı tohum + aynı havuz = aynı sınav (tekrar üretilebilir).
//   - Kazanım dengesi: Kazanımlar SIRAYLA (round-robin) dolaşılır, her turda her kazanımdan en fazla 1 soru alınır.
//   - Zorluk dengesi: İstenen kolay/orta/zor adetleri (kota) aşılmaz; kotası en çok kalan zorluk önce seçilir.
//   - Tekrar yok: Seçilen soru Id'leri bir kümede (HashSet) tutulur. Birden fazla kazanımı olan soru
//     iki kazanımın listesinde de bulunur ama sadece bir kez seçilebilir.
//
// Bu sınıf veritabanını tanımaz: sadece verilen listeyle çalışır. Bu yüzden test etmesi kolaydır.
public static class SoruSecici
{
    public static (List<Soru> Secilenler, string? Hata) Sec(
        List<Soru> havuz, List<int> kazanimIdler, int kolay, int orta, int zor, int tohum)
    {
        var rastgele = new Random(tohum);

        // Zorluğa göre kalan kota: kota[1] = kolay, kota[2] = orta, kota[3] = zor
        int[] kota = { 0, kolay, orta, zor };
        int toplam = kolay + orta + zor;
        string[] zorlukAdi = { "", "kolay", "orta", "zor" };

        // Geçersiz zorluktaki sorular hesaba katılmaz
        havuz = havuz.Where(s => s.Zorluk >= 1 && s.Zorluk <= 3).ToList();

        // 1) ÖN KONTROL: Her zorlukta yeterli soru var mı?
        for (int z = 1; z <= 3; z++)
        {
            int mevcut = havuz.Count(s => s.Zorluk == z);
            if (mevcut < kota[z])
                return (new List<Soru>(), $"Seçilen kazanımlarda yeterli {zorlukAdi[z]} soru yok: istenen {kota[z]}, bankada {mevcut}.");
        }

        // 2) Kazanım sırası ve her kazanımın aday soruları tohuma göre karıştırılır
        //    (önce Id'ye göre sıralanır ki aynı tohum her zaman aynı sonucu versin)
        var kazanimSirasi = kazanimIdler.Distinct().OrderBy(id => id).ToList();
        Karistir(kazanimSirasi, rastgele);

        var adaylar = new Dictionary<int, List<Soru>>();
        foreach (int kazanimId in kazanimSirasi)
        {
            var liste = havuz
                .Where(s => s.SoruKazanimlar.Any(sk => sk.KazanimId == kazanimId))
                .OrderBy(s => s.Id)
                .ToList();
            Karistir(liste, rastgele);
            adaylar[kazanimId] = liste;
        }

        // 3) ROUND-ROBIN SEÇİM
        var secilenler = new List<Soru>();
        var secilenIdler = new HashSet<int>();   // Tekrarı önler
        bool ilerlemeVar = true;

        while (secilenler.Count < toplam && ilerlemeVar)
        {
            ilerlemeVar = false;

            foreach (int kazanimId in kazanimSirasi)
            {
                if (secilenler.Count == toplam) break;

                // Bu kazanımın, henüz seçilmemiş ve zorluk kotası dolmamış sorularından
                // kotası EN ÇOK kalan zorluktakini al (eşitlikte karıştırılmış sıra korunur)
                var aday = adaylar[kazanimId]
                    .Where(s => !secilenIdler.Contains(s.Id) && kota[s.Zorluk] > 0)
                    .OrderByDescending(s => kota[s.Zorluk])
                    .FirstOrDefault();

                if (aday == null) continue;   // Bu kazanımda uygun soru kalmadı, sıradakine geç

                secilenler.Add(aday);
                secilenIdler.Add(aday.Id);
                kota[aday.Zorluk]--;
                ilerlemeVar = true;
            }
        }

        if (secilenler.Count < toplam)
            return (new List<Soru>(), "İstenen dağılımda soru seçilemedi. Soru sayısını azaltın veya kazanım ekleyin.");

        // 4) Sınav kâğıdında kolaydan zora sıralanır (aynı zorlukta seçim sırası korunur)
        return (secilenler.OrderBy(s => s.Zorluk).ToList(), null);
    }

    // Puanı sorulara eşit dağıtır, toplam her zaman 100 olur.
    // Örnek: 7 soru → 100 / 7 = 14, kalan 2 → ilk 2 soru 15, diğerleri 14 puan (15+15+14×5 = 100)
    public static List<int> PuanlariDagit(int soruSayisi, int toplamPuan = 100)
    {
        int taban = toplamPuan / soruSayisi;
        int kalan = toplamPuan % soruSayisi;
        return Enumerable.Range(0, soruSayisi).Select(i => i < kalan ? taban + 1 : taban).ToList();
    }

    // Fisher–Yates karıştırma: her sıralama eşit olasılıkla çıkar
    private static void Karistir<T>(List<T> liste, Random rastgele)
    {
        for (int i = liste.Count - 1; i > 0; i--)
        {
            int j = rastgele.Next(i + 1);
            (liste[i], liste[j]) = (liste[j], liste[i]);
        }
    }
}
