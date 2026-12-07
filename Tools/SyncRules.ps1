# Recopie le moteur de règles (source unique : Prototype/Rules) dans le projet Unity.
# Usage, depuis le dossier du dépôt :  powershell -File Tools/SyncRules.ps1
# Équivalent dans Unity : menu Deck > Resynchroniser le moteur de règles depuis Prototype.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'Prototype\Rules'
$dst = Join-Path $root 'Unity\Assets\_Project\Scripts\Rules'
foreach ($folder in 'Definitions', 'Runtime', 'Content', 'Bots') {
    $from = Join-Path $src $folder; $to = Join-Path $dst $folder
    New-Item -ItemType Directory -Force $to | Out-Null
    $wanted = @(Get-ChildItem $from -Filter *.cs -Recurse -ErrorAction SilentlyContinue)
    foreach ($f in $wanted) {
        $rel = $f.FullName.Substring($from.Length + 1); $target = Join-Path $to $rel
        New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
        Copy-Item $f.FullName $target -Force
    }
    $keep = $wanted | ForEach-Object { $_.FullName.Substring($from.Length + 1) }
    Get-ChildItem $to -Filter *.cs -Recurse | Where-Object { $keep -notcontains $_.FullName.Substring($to.Length + 1) } | ForEach-Object {
        Remove-Item $_.FullName; Remove-Item ($_.FullName + '.meta') -ErrorAction SilentlyContinue
        Write-Host "Supprimé : $($_.Name)"
    }
}
Copy-Item (Join-Path $src 'Deck.Rules.asmdef') (Join-Path $dst 'Deck.Rules.asmdef') -Force
Write-Host "Moteur de règles resynchronisé dans $dst"
