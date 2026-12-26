param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackStacked.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackStacked.ps1') $Run 'Boar' '3eb6ad60c8b9fe34fafa32e1f429ff5b' 'medium-humanoid-boar-v1'
