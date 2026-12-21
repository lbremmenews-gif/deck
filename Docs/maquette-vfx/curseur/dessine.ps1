# Redessine le curseur du jeu (la main d'ange à l'œil) et l'icône (le soleil du Livre et son œil), sans rien installer :
# PowerShell compile Plume.cs (le kit d'encre), Curseur.cs et Icone.cs avec System.Drawing.
#   powershell -ExecutionPolicy Bypass -File Docs\maquette-vfx\curseur\dessine.ps1
# Écrit Unity/Assets/_Project/Resources/Ui/curseur_main.png (planche de 8 × 5 cellules de 128 px, ordre dans GameCursor.cs)
# et Unity/Assets/_Project/Art/Icone/icone_<taille>.png (1024 à 16 px ; l'exe les prend au build, NetSceneBuilder.SetGameIcon).
# Les .meta existent déjà : seules les images changent. Une planche d'essai (essai_grand.png, icone_planche.png) part dans %TEMP%\curseur.
param([int]$Seed = 7)
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = Resolve-Path (Join-Path $dir "..\..\..")
Add-Type -Path (Join-Path $dir "Plume.cs"), (Join-Path $dir "Curseur.cs"), (Join-Path $dir "Icone.cs") -ReferencedAssemblies System.Drawing
$tmp = Join-Path $env:TEMP "curseur"; New-Item -ItemType Directory -Force $tmp | Out-Null
[Curseur]::Atlas((Join-Path $repo "Unity\Assets\_Project\Resources\Ui\curseur_main.png"), $Seed)
$icons = Join-Path $repo "Unity\Assets\_Project\Art\Icone"
[Icone]::All($icons)
[Icone]::Sheet($icons, (Join-Path $tmp "icone_planche.png"))
"curseur et icône redessinés ; planches d'essai dans $tmp"
