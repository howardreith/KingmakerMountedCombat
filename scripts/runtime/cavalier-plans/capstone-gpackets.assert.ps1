param($Run)
Case 'Q05 an unconfirmed Sword Gendarme threat triples weapon and Mounted Mastery with fire and precision once' {
    [void](Get-KmcPlanSwordCharge $Run 'charge-unconfirmed' 3 -Confirmation 1)
}
Case 'Q05 a confirmed Sword Gendarme critical counts the weapon four times and adds one extra die without a save or stun' {
    [void](Get-KmcPlanSwordCharge $Run 'charge-confirmed' 4 -Confirmation 20)
}
