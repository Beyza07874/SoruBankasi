# Proje kökündeki eski / yanlış yere kopyalanmış dosyaları "_eski_dosyalar" klasörüne TAŞIR (silmez).
# Bir sorun olursa dosyaları oradan geri alabilirsiniz. Her şey çalışınca _eski_dosyalar klasörünü silebilirsiniz.
# Bu klasör .gitignore'da olduğu için Git deposuna girmez.

$ErrorActionPreference = 'Stop'
$kok = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $kok

$hedef = Join-Path $kok '_eski_dosyalar'
New-Item -ItemType Directory -Force -Path $hedef | Out-Null

# Taşınacaklar (kök klasöre göre)
$liste = @(
    # 9-10. hafta zip'i yanlışlıkla docs içine açılmıştı: proje kopyası
    'docs\Kazanım Bazlı Soru Bankası ve Otomotik Sınav',
    'docs\SoruBankasi.Business',
    'docs\SoruBankasi.Data',
    'docs\SoruBankasi.Entities',
    'docs\docs',
    'docs\.gitattributes',
    'docs\.gitignore',
    'docs\Kazanım Bazlı Soru Bankası ve Otomotik Sınav.slnx',
    'docs\README.md',
    'docs\HAFTA9-10_KURULUM.md',
    # Entegre edilmemiş ikinci deneme
    'WebProjesi',
    'SoruBankasi.Entities\SinavOturum.cs',
    'SoruBankasi.Entities\OgrenciCevap.cs',
    'SoruBankasi.Entities\AiDegerlendirme.cs',
    'SoruBankasi.Entities\RubrikMaddesi.cs',
    'SoruBankasi.Entities\AiKullanimGunlugu.cs',
    'SoruBankasi.Data\DbContext_EKLENECEK.txt',
    'AI_KULLANIM_GUNLUGU.md',
    'KURULUM.md',
    'SOZLU_HAZIRLIK.md'
)

$tasinan = 0
foreach ($yol in $liste) {
    $kaynak = Join-Path $kok $yol
    if (Test-Path -LiteralPath $kaynak) {
        $varis = Join-Path $hedef ($yol -replace '[\\/]', '__')
        if (Test-Path -LiteralPath $varis) { $varis = $varis + '_' + (Get-Date -Format 'yyyyMMddHHmmss') }
        Move-Item -LiteralPath $kaynak -Destination $varis
        Write-Host "Taşındı: $yol"
        $tasinan++
    }
}

Write-Host ""
if ($tasinan -eq 0) { Write-Host "Taşınacak eski dosya bulunamadı, proje zaten temiz." }
else { Write-Host "$tasinan öğe _eski_dosyalar klasörüne taşındı." }
