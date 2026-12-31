param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSave.ps1), of a rider and a Bear both one size larger.
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1' -Enlarged
