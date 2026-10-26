# Lance les scénarios du banc d'essai (Assets/Ranch/Scripts/Test, voir Docs/Tests.md) SANS toucher à l'éditeur ouvert de Benjamin :
# les fichiers du jeu sont copiés dans un MIROIR (C:\Users\benja\DontTouchMyRanch_Banc, avec son propre dossier Library), et Unity tourne là-bas en batch.
#   .\Tools\Test\lancer-tests.ps1                      tous les scénarios
#   .\Tools\Test\lancer-tests.ps1 -Scenarios ChevalAllures,BancSmoke
#   .\Tools\Test\lancer-tests.ps1 -Dossier             (sans copier) lance directement dans le projet d'origine : seulement si l'éditeur est FERMÉ
#   .\Tools\Test\lancer-tests.ps1 -Scenarios X -Avant Ranch.Editeur.ConstructeurScene.Methode   joue d'abord une migration (dans le miroir)
# Sens unique : original -> miroir. Le miroir ne renvoie jamais rien vers l'original ; le rapport est recopié dans Logs\Tests\derniere\ de l'original.
param(
    [string[]]$Scenarios = @(),
    [string[]]$Avant = @(),
    [switch]$Dossier,
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.0.84f1\Editor\Unity.exe",
    [string]$Original = "C:\Users\benja\DontTouchMyRanch",
    [string]$Miroir = "C:\Users\benja\DontTouchMyRanch_Banc",
    [int]$DelaiMax = 420
)
$ErrorActionPreference = "Stop"
$projet = if ($Dossier) { $Original } else { $Miroir }

if (-not $Dossier) {
    if (-not (Test-Path "$Miroir\Library")) {
        Write-Host "Premier lancement : copie de Library (2 Go, une seule fois)..."
        New-Item -ItemType Directory -Force "$Miroir" | Out-Null
        robocopy "$Original\Library" "$Miroir\Library" /E /MT:16 /NFL /NDL /NJH /NJS /NP | Out-Null
    }
    # Les fichiers du jeu : /MIR ne touche QUE le miroir (destination), jamais l'original.
    foreach ($d in "Assets", "Packages", "ProjectSettings") {
        robocopy "$Original\$d" "$Miroir\$d" /MIR /MT:16 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "robocopy $d : erreur $LASTEXITCODE" }
    }
}

$journal = Join-Path $projet "Logs\banc_unity.log"
# Jamais un vieux rapport pris pour le nouveau.
foreach ($d in (Join-Path $projet "Logs\Tests\derniere"), (Join-Path $Original "Logs\Tests\derniere")) {
    if (Test-Path $d) { try { Remove-Item -Recurse -Force $d } catch { Write-Host "Ancien rapport non supprimé : $d" } }
}
New-Item -ItemType Directory -Force (Split-Path $journal) | Out-Null
$liste = if ($Scenarios.Count -gt 0) { @("-scenarios", ($Scenarios -join ",")) } else { @() }
if ($Avant.Count -gt 0) { $liste += @("-avant", ($Avant -join ",")) }
$arguments = @("-batchmode", "-projectPath", $projet, "-executeMethod", "Ranch.Editeur.LanceurTests.Executer", "-logFile", $journal) + $liste
Write-Host "Unity ($projet) ..."
$debut = Get-Date
$processus = Start-Process -FilePath $Unity -ArgumentList $arguments -PassThru
# Garde-fou : au-delà de $DelaiMax secondes, ce Unity-là (et lui seul : celui de ce projet) est arrêté.
if (-not $processus.WaitForExit($DelaiMax * 1000)) {
    Write-Host "Délai dépassé ($DelaiMax s) : arrêt de Unity ($projet)."
    Stop-Process -Id $processus.Id -Force
    $processus.WaitForExit()
}
Write-Host ("Terminé en {0:F0} s, code {1}" -f ((Get-Date) - $debut).TotalSeconds, $processus.ExitCode)

# Le rapport revient dans le projet d'origine.
$rapportMiroir = Join-Path $projet "Logs\Tests\derniere"
if (Test-Path $rapportMiroir) {
    if ($projet -ne $Original) {
        $cible = Join-Path $Original "Logs\Tests\derniere"
        if (Test-Path $cible) { Remove-Item -Recurse -Force $cible }
        New-Item -ItemType Directory -Force (Split-Path $cible) | Out-Null
        Copy-Item -Recurse $rapportMiroir $cible
    }
    Get-Content (Join-Path $Original "Logs\Tests\derniere\rapport.txt")
} else {
    Write-Host "Pas de rapport : voir $journal (erreurs de compilation ?)"
    Select-String -Path $journal -Pattern "error CS|Exception|rror:" | Select-Object -First 15 | ForEach-Object { $_.Line }
}
exit $processus.ExitCode
