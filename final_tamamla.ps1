# 15. hafta final betiği: derler, testleri kapsam ölçümüyle çalıştırır, sonucu docs/test-raporu.md'ye yazar,
# testler geçerse Git'e işler (commit), v1.0.0 etiketini atar ve GitHub'a gönderir (push).
# Bütün çıktı "final_sonucu.txt" dosyasına da yazılır.
$kok = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $kok
$web = 'Kazanım Bazlı Soru Bankası ve Otomotik Sınav'
$utf8 = New-Object System.Text.UTF8Encoding($false)
Start-Transcript -Path (Join-Path $kok 'final_sonucu.txt') -Force | Out-Null

# ---------- Git'i bul (Git for Windows yoksa Visual Studio'nun kendi Git'i) ----------
$git = (Get-Command git -ErrorAction SilentlyContinue).Source
if (-not $git) {
    $aday = Get-ChildItem 'C:\Program Files\Microsoft Visual Studio' -Recurse -Filter git.exe -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -like '*\cmd\git.exe' } | Select-Object -First 1
    if ($aday) { $git = $aday.FullName }
}
Write-Host "Git: $git"

Write-Host "`n===== 1/4 Derleme ====="
dotnet build "$web.slnx" -nologo -v q
$derlemeTamam = ($LASTEXITCODE -eq 0)
if ($derlemeTamam) { Write-Host "DERLEME BAŞARILI" } else { Write-Host "DERLEME HATASI (kod $LASTEXITCODE)" }

Write-Host "`n===== 2/4 Testler + kapsam ====="
$sonucKlasoru = Join-Path $kok 'TestResults\final'
if (Test-Path $sonucKlasoru) { Remove-Item $sonucKlasoru -Recurse -Force }
dotnet test "$web.slnx" -nologo --no-build -v q --logger "trx;LogFileName=final.trx" --results-directory $sonucKlasoru --collect:"XPlat Code Coverage"
$testlerTamam = ($LASTEXITCODE -eq 0)

$entegrasyonSiniflari = @('SinavAkisiTestleri', 'AnalizEntegrasyonTestleri', 'PdfTestleri')
$bT = 0; $bG = 0; $eT = 0; $eG = 0
$trx = Get-ChildItem $sonucKlasoru -Recurse -Filter *.trx -ErrorAction SilentlyContinue | Select-Object -First 1
if ($trx) {
    [xml]$x = Get-Content $trx.FullName -Raw -Encoding UTF8
    foreach ($r in $x.TestRun.Results.UnitTestResult) {
        $entegrasyon = $false
        foreach ($s in $entegrasyonSiniflari) { if ($r.testName -like "*.$s.*") { $entegrasyon = $true } }
        if ($entegrasyon) { $eT++; if ($r.outcome -eq 'Passed') { $eG++ } }
        else { $bT++; if ($r.outcome -eq 'Passed') { $bG++ } }
    }
}
Write-Host "Birim: $bG / $bT geçti   Entegrasyon: $eG / $eT geçti"

$genelKapsam = '?'; $businessKapsam = '?'
$cob = Get-ChildItem $sonucKlasoru -Recurse -Filter coverage.cobertura.xml -ErrorAction SilentlyContinue | Select-Object -First 1
if ($cob) {
    [xml]$c = Get-Content $cob.FullName -Raw -Encoding UTF8
    $genelKapsam = [math]::Round([double]::Parse($c.coverage.'line-rate', [Globalization.CultureInfo]::InvariantCulture) * 100, 1)
    $p = $c.coverage.packages.package | Where-Object { $_.name -eq 'SoruBankasi.Business' } | Select-Object -First 1
    if ($p) { $businessKapsam = [math]::Round([double]::Parse($p.'line-rate', [Globalization.CultureInfo]::InvariantCulture) * 100, 1) }
}
Write-Host "Satır kapsamı: genel %$genelKapsam, SoruBankasi.Business %$businessKapsam"
if ($testlerTamam -and $bT -gt 0) { Write-Host "TESTLER GEÇTİ" } else { Write-Host "TESTLERDE HATA VAR" }

Write-Host "`n===== 3/4 Test raporu güncelleniyor ====="
$rapor = Join-Path $kok 'docs\test-raporu.md'
$metin = [IO.File]::ReadAllText($rapor)
$tarih = Get-Date -Format 'dd.MM.yyyy'
$satir = "| $tarih | Windows, .NET 10, ``dotnet test`` | **$bG / $bT geçti** | **$eG / $eT geçti** | Satır kapsamı: genel %$genelKapsam, Business katmanı %$businessKapsam (coverlet) |"
$satirlar = $metin -split "`r?`n"
$yeni = foreach ($s in $satirlar) {
    if ($s -like '*(kendin doldur)*') { $satir }
    elseif ($s -like '> Teslimden önce*') { '> Testleri yeniden çalıştırmak için: Visual Studio → Test Gezgini → Tümünü Çalıştır, ya da çözüm klasöründe `dotnet test`.' }
    else { $s }
}
[IO.File]::WriteAllText($rapor, ($yeni -join "`r`n"), $utf8)
Write-Host "docs/test-raporu.md güncellendi."

Write-Host "`n===== 4/4 Git: commit, v1.0.0 etiketi, push ====="
if (-not $git) { Write-Host "GIT BULUNAMADI, bu adım atlandı." }
elseif (-not ($derlemeTamam -and $testlerTamam -and $bT -gt 0)) { Write-Host "Derleme/testler başarısız olduğu için commit ve etiket ATLANDI." }
else {
    & $git add -A
    & $git status --short
    & $git commit -m "Hafta 6-15: soru bankası, sınav, PDF, AI değerlendirme, zorluk tahmini, kazanım raporları, testler, dokümantasyon (v1.0.0)"
    if ($LASTEXITCODE -eq 0) { Write-Host "COMMIT TAMAM" } else { Write-Host "COMMIT HATASI (kod $LASTEXITCODE)" }
    & $git rev-parse -q --verify "refs/tags/v1.0.0" | Out-Null
    if ($LASTEXITCODE -ne 0) {
        & $git tag -a v1.0.0 -m "Final sürüm v1.0.0 (15. hafta)"
        if ($LASTEXITCODE -eq 0) { Write-Host "ETIKET v1.0.0 ATILDI" }
    } else { Write-Host "v1.0.0 etiketi zaten var." }
    & $git push origin HEAD
    if ($LASTEXITCODE -eq 0) { Write-Host "PUSH TAMAM" } else { Write-Host "PUSH HATASI (kod $LASTEXITCODE)" }
    & $git push origin v1.0.0
    if ($LASTEXITCODE -eq 0) { Write-Host "ETIKET PUSH TAMAM" } else { Write-Host "ETIKET PUSH HATASI (kod $LASTEXITCODE)" }
    & $git log --oneline -3
}

Write-Host "`n===== BİTTİ ====="
Stop-Transcript | Out-Null
