param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSave.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1' "$([char]0xC9)b$([char]0xE8)ne l'Ancien"
