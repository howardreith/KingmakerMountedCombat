# The Riding Dog's saddle as drawn (RuntimeAutomationHost.PlanDrawnDogSaddle), one rule for every reader. Measured in the dog's own back frame, divided by its scale: the
# Horse's saddle at 0.50 of its size, its seat 0.05 of that, 0.025 m, over the place it was made for, for the dog's riders keep their older seat close over the coat.
function Assert-DogSaddle($Drawn, [string]$Step) {
    foreach ($field in 'length','seatHeight','askewDegrees','coat','blanket','mountScale') { if ($null -eq $Drawn -or $null -eq $Drawn.PSObject.Properties[$field] -or $null -eq $Drawn.$field) { throw "$Step dog's saddle was not measured ($field)." } }
    if ($null -ne $Drawn.PSObject.Properties['fault'] -and $Drawn.fault) { throw "$Step dog's saddle was not measured: $($Drawn.fault)" }
    $k = [double]$Drawn.mountScale; if (-not ($k -gt 0)) { throw "$Step dog's saddle was not measured (scale $k)." }
    $length = [double]$Drawn.length / $k; $seat = [double]$Drawn.seatHeight / $k; $over = $seat - [double]$Drawn.coat / $k; $blanket = [double]$Drawn.blanket / $k
    # Asked as what must hold, so a value that is no number is refused.
    if (-not ([Math]::Abs($length - 0.403) -le 0.02 -and $seat -ge 0.015 -and $seat -le 0.04 -and [Math]::Abs([double]$Drawn.askewDegrees) -le 2)) { throw "$Step dog's saddle is $length m long, its seat $seat m up and $($Drawn.askewDegrees) degrees askew." }
    if (-not ([Math]::Abs($blanket + 0.04) -le 0.02)) { throw "$Step dog's saddle lies back to front (its blanket's middle $blanket m ahead of the seat)." }
    if (-not ($over -gt 0 -and $over -le 0.08)) { throw "$Step dog's saddle has its seat $over m over the live coat." }
}
