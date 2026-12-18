# Projeyi tek seferde hazırlar: eski dosyaları taşır, veritabanı migration'ını ekler, derler ve testleri çalıştırır.
# Bütün çıktı "kurulum_sonucu.txt" dosyasına da yazılır.
$kok = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $kok
$web = 'Kazanım Bazlı Soru Bankası ve Otomotik Sınav'
Start-Transcript -Path (Join-Path $kok 'kurulum_sonucu.txt') -Force | Out-Null

Write-Host "===== 1/4 Eski dosyalar taşınıyor ====="
try { & (Join-Path $kok 'temizle.ps1') } catch { Write-Host "Temizleme hatası: $_" }

Write-Host "`n===== 2/4 EF Core aracı (dotnet-ef) ====="
$env:PATH += ";$env:USERPROFILE\.dotnet\tools"
if (-not (Get-Command dotnet-ef -ErrorAction SilentlyContinue)) {
    dotnet tool install --global dotnet-ef
    $env:PATH += ";$env:USERPROFILE\.dotnet\tools"
} else { Write-Host "dotnet-ef zaten kurulu." }

Write-Host "`n===== 3/4 Veritabanı migration'ı ====="
$var = Get-ChildItem -Path (Join-Path $kok 'SoruBankasi.Data\Migrations') -Filter '*_Hafta9_12.cs' -ErrorAction SilentlyContinue
if ($var) { Write-Host "Hafta9_12 migration'ı zaten var: $($var[0].Name)" }
else {
    dotnet ef migrations add Hafta9_12 --project SoruBankasi.Data --startup-project $web
    if ($LASTEXITCODE -eq 0) { Write-Host "MIGRATION EKLENDİ" } else { Write-Host "MIGRATION HATASI (kod $LASTEXITCODE)" }
}

Write-Host "`n===== 4/4 Derleme ve testler ====="
dotnet build "$web.slnx" -nologo -v q
if ($LASTEXITCODE -eq 0) { Write-Host "DERLEME BAŞARILI" } else { Write-Host "DERLEME HATASI (kod $LASTEXITCODE)" }
dotnet test "$web.slnx" -nologo --no-build -v q
if ($LASTEXITCODE -eq 0) { Write-Host "TESTLER GEÇTİ" } else { Write-Host "TESTLERDE HATA VAR (kod $LASTEXITCODE)" }

Write-Host "`n===== BİTTİ ====="
Stop-Transcript | Out-Null
