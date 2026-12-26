param($Run)
# Bear and Boar seats: the shared assertions of this plan family (scripts/runtime/Assert-BarebackSmall.ps1).
. (Join-Path $PSScriptRoot '../Assert-BarebackSmall.ps1') $Run 'Boar' '3eb6ad60c8b9fe34fafa32e1f429ff5b' 'small'
