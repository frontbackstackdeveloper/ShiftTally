# ShiftTally

[TR · Türkçe](#türkçe) | [EN · English](#english)

## Türkçe

ShiftTally, haftalık vardiya taslağını komut satırından denetler. Ücretli çalışma süresini CSV’ye aktarmadan önce kısa dinlenme aralıklarını ve çakışmaları bulur. Tek bir JSON dosyasıyla çalıştığı için planın farklı sürümlerini veritabanı olmadan karşılaştırabilirsiniz.

### .NET 10 SDK ile deneme

```sh
dotnet test -c Release
dotnet run --project ShiftTally -- examples/week.json
dotnet run --project ShiftTally -- examples/week.json weekly.csv
```

CSV’yi ekrana yazdırmak için ikinci argümanı atlayın. Çıktı yolu verirseniz dosyanın henüz mevcut olmaması gerekir. Geçersiz planda araç çıktı dosyasını açmadan durur, hata ayrıntısını standart hata akışına yazar ve 1 koduyla çıkar. Argüman sayısı yanlışsa çıkış kodu 2’dir.

Örnekte W01 pazar günü 22:00’de vardiyaya başladığında 40 ücretli saati tamamlamıştır. 23:45–00:15 molası pazartesiye sarkar. Mola çıkarıldığında eski haftaya 105 dakika fazla mesai, yeni haftaya 345 dakika normal çalışma yazılır.

```csv
worker,week_start,regular_minutes,overtime_minutes,paid_minutes
W01,2026-02-02,2400,105,2505
W01,2026-02-09,345,0,345
W02,2026-02-02,300,0,300
```

### Planı değiştirme

[Örnek planı](examples/week.json) `trial.local.json` gibi bir dosyaya kopyalayın. Kurgusal çalışan kodları büyük harfle başlamalı, ardından yalnızca A–Z harfleri, rakamlar, alt çizgi veya kısa çizgi gelmelidir. Bu karakter kümesi ve 24 karakter sınırı CSV’nin ilk sütununa ayraç veya elektronik tablo formülü yazılmasını da önler.

- `weeklyHours` haftalık normal çalışma süresini 1–168 saat arasında belirler. Süre her pazartesi 00:00’da yeniden başlar.
- `maxShiftHours` molalar dâhil toplam vardiya süresini 1–24 saatle sınırlar. Vardiya başladıktan sonra başlayıp bitmeden önce sona eren tek bir ücretsiz mola tanımlanabilir. Ücretli süreler pazartesi 00:00’da bölünür ve tam dakika olarak toplanır.
- `minimumRestHours` (0–48) her çalışanın art arda gelen vardiyaları arasında, hafta değişse bile uygulanır. Sıfırsa bir vardiya bittiği anda diğeri başlayabilir. Çakışmaya hiçbir durumda izin verilmez.
- İlgili tüm vardiyaları aynı dosyaya ekleyin. Araç eksik saatleri veya dosyada bulunmayan komşu vardiyaları çıkaramaz. Saatler 2000–2099 aralığında, saat dilimi farkı belirtilmeden yerel saatle dakika hassasiyetinde verilir. Yaz saati düzeltmeleri ve bordro kuralları kapsam dışıdır. Ayarlar örnek planlama tercihleridir.

### Sürekli entegrasyon

`ci/test.yml` etkinleştirilmemiş bir GitHub Actions örneğidir. Actions’ın açık olduğu bir depoda iş akışını etkinleştirmek için bu dosyayı iş akışlarına yazma izni olan bir hesapla `.github/workflows/` dizinine taşıyın.

## English

A command-line validator for a proposed weekly roster. It catches short rest periods and overlaps before exporting paid time to CSV. The input is one JSON file, so a reviewer can compare roster revisions without a database.

### Try it with the .NET 10 SDK

```sh
dotnet test -c Release
dotnet run --project ShiftTally -- examples/week.json
dotnet run --project ShiftTally -- examples/week.json weekly.csv
```

Omit the second argument to print CSV. A named output must be a new file. An invalid schedule fails before opening the output, with a diagnostic on stderr and exit code 1. Incorrect argument count returns 2.

In the example, W01 already has 40 paid hours before starting a Sunday shift at 22:00. A break from 23:45 to 00:15 crosses into Monday. Of the remaining time, 105 minutes belong to the old week as overtime and 345 to the new week as regular time.

```csv
worker,week_start,regular_minutes,overtime_minutes,paid_minutes
W01,2026-02-02,2400,105,2505
W01,2026-02-09,345,0,345
W02,2026-02-02,300,0,300
```

### Change the schedule

Copy [the sample](examples/week.json) into a file such as `trial.local.json`. Use synthetic worker codes beginning with an uppercase letter followed by letters A–Z, digits, underscores or hyphens. The 24-character limit and restricted alphabet also keep the first CSV column free of delimiters and spreadsheet formulas.

- `weeklyHours` sets the regular time allowance from 1 to 168 hours. Each Monday at midnight starts a new allowance.
- `maxShiftHours` limits elapsed time including breaks (1–24). Each shift can contain one unpaid break strictly inside its bounds. Paid intervals are split at Monday midnight, then summed as integer minutes.
- `minimumRestHours` (0–48) applies between consecutive shifts per worker, even across weeks. At zero, touching shifts are allowed. Overlap always fails.
- Include every relevant shift in the same file. The validator cannot infer adjacent shifts or hours missing from the input. Times are local wall-clock minutes in 2000–2099 without offsets. Daylight saving adjustments and payroll rules are outside scope. The settings are illustrative planning choices.

### Continuous integration

`ci/test.yml` is an inactive GitHub Actions example. To enable it in a repository with Actions enabled, move it into `.github/workflows/` using an account with workflow write permission.
