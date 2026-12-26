# The Riding Dog's saddle as drawn (RuntimeAutomationHost.PlanDrawnDogSaddle), one rule for every reader. Measured in the dog's own back frame, divided by its scale: the
# Horse's saddle at 0.50 of its size, its seat 0.05 of that, 0.025 m, over the place it was made for, for the dog's riders keep their older seat close over the coat.
function Assert-DogSaddle($Drawn, [string]$Step) {
    foreach ($field in 'length','seatHeight','askewDegrees','coat','blanket','mountScale') { if ($null -eq $Drawn -or $null -eq $Drawn.PSObject.Properties[$field] -or $null -eq $Drawn.$field) { throw "$Step dog's saddle was not measured ($field)." } }
    if ($null -ne $Drawn.PSObject.Properties['fault'] -and $Drawn.fault) { throw "$Step dog's saddle was not measured: $($Drawn.fault)" }
    $k = [double]$Drawn.mountScale; if (-not ($k -gt 0)) { throw "$Step dog's saddle was not measured (scale $k)." }
    $length = [double]$Drawn.length / $k; $seat = [double]$Drawn.seatHeight / $k; $over = $seat - [double]$Drawn.coat / $k; $blanket = [double]$Drawn.blanket / $k
    # Asked as what must hold, so a value that is no number is refused. Its size shows in the parts that are rigid on the back, seat height and blanket: every recorded row
    # has 0.0246 and -0.0400. The whole length includes the lower flaps, which follow the coat: 0.402 to 0.405 at rest and riding, 0.464 on a dog that twists and barks.
    if (-not ([Math]::Abs($seat - 0.025) -le 0.002 -and $length -ge 0.38 -and $length -le 0.50 -and [Math]::Abs([double]$Drawn.askewDegrees) -le 2)) { throw "$Step dog's saddle is $length m long, its seat $seat m up and $($Drawn.askewDegrees) degrees askew." }
    if (-not ([Math]::Abs($blanket + 0.04) -le 0.003)) { throw "$Step dog's saddle has a wrong size or lies back to front (its blanket's middle $blanket m ahead of the seat)." }
    if (-not ($over -gt 0 -and $over -le 0.08)) { throw "$Step dog's saddle has its seat $over m over the live coat." }
}
