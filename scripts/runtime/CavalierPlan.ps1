# Cavalier native plans (scenario cavalier-plan; docs/missions/cavalier/NATIVE-PLAN-ENGINE.md): the reviewed manifest, the plan's closed
# vocabulary, admission, and the generic reader every plan's own assertions run on. The engine judges nothing; this file does.
. (Join-Path $PSScriptRoot 'OrdinaryAttackFoundation.ps1')
# Bear and Boar: the one step save of a plan named bearboar-<animal>-save..., and the cold run that loads what it wrote.
. (Join-Path $PSScriptRoot 'BearBoarCold.ps1')
$script:KmcPlanRoot = Join-Path $PSScriptRoot 'cavalier-plans'
$script:KmcPlanRunPattern = '^cav0[4-8]-plan-([a-z0-9]+(?:-[a-z0-9]+)*)-(?:0[1-4]|(?<=^cav08-plan-own-save-)(?:05|1[0-7])|(?<=^cav08-plan-lion-keep-)(?:0[5-9]|1[01])|(?<=^cav08-plan-(?:marks-l12|lion-share)-)0[5-7]|(?<=^cav08-plan-marks-l12-)(?:0[89]|1[0-4])|(?<=^cav08-plan-(?:charge-tb|shroud-l15)-)0[5-9]|(?<=^cav08-plan-(?:step-tb|flame-l5)-)0[5-8]|(?<=^cav08-plan-(?:orders-gendarme|cockatrice-l8|paw-l15|flame-pair|sword-l20|flame-kills|charge-joint)-)0[56]|(?<=^cav08-plan-charge-tb-)1[01])$'
$script:KmcPlanBlueprintPattern = '^([0-9a-f]{32}|[A-Z][A-Za-z0-9]*(\.[A-Za-z0-9]+)*)$'
$script:KmcPlanNamePattern = '^[A-Za-z][A-Za-z0-9-]{0,40}$'
# Each step's properties beside id, do and dice: required, then optional. The engine keeps the same list (PlanShapes); the gate compares them.
$script:KmcPlanShapes = [ordered]@{
    arena = @('actor'),@(); equip = @('actor','item'),@(); place = @('unit'),@('of','min','max','lane','beside','least','most','seen','behind','model'); rest = @('actor'),@()
    inject = @('unit'),@('stat','set','add','fact','remove','seconds','caster','condition','on','damage','left','kill','body','unseats','owners','level','with')
    spawn = @('target','as','actor'),@('lane','of','min','max','peace'); remove = @('unit'),@(); mount = @('actor'),@('loses','refuse','traced','fades','of','left','target','seatless'); dismount = @('actor'),@()
    toggle = @('actor','ability','on'),@('refuse'); cast = @('actor','ability'),@('target','refuse','lands'); attack = @('actor','target'),@('full','opportunity','also','hold','refuse','taker','unseats','fells'); stop = @('actor'),@()
    charge = @('actor','target'),@('refuse','follow','opening','during','lane','item','meanwhile'); move = @('actor'),@('lane','refuse','step'); mode = @('turnBased'),@(); end = @('actor'),@()
    wait = @('for'),@('unit','fact','caster','condition','present','count','event','within','since'); levelUp = @('actor','to'),@('class','choices','order','mount')
    bench = @('actor'),@()
    retrain = @('actor','class'),@('archetype','order','mount','race','choices'); observe = @('units'),@('actor','ability','seat','rules'); save = @(),@(); textures = @('limit'),@(); rename = @('unit','name'),@(); shortcut = @('actor'),@(); scene = @('actor'),@()
    use = @('actor','lane','item'),@('riding','then'); window = @('actor','order'),@(); condition = @('unit'),@(); barding = @('unit','act'),@('item','refuse','answer','marked','by'); travel = @(),@('preset','enter'); square = @(),@('irlene','at','chapter','won','trade','item','saddler','seller'); site = @('act'),@('find','unit','take','former'); measure = @('frames'),@('page','crowd')
}
# The third is for a charge that natively ends sometimes within the mount's reach and sometimes just out of it: the measured distance decides.
$script:KmcPlanOutOfReach = "the target is out of the mount's reach"; $script:KmcPlanByReach = 'as its reach allows'
# The last three only after a declared change in the middle of the charge ("meanwhile"): the mount's Pounce ends before its last blow; its one ordinary attack goes to
# another enemy; or, with nobody else in its reach, it makes none.
$script:KmcPlanCut = 'cut short'; $script:KmcPlanOther = 'another enemy'; $script:KmcPlanFallen = 'the target fell and the mount reaches no other enemy'
$script:KmcPlanFollows = @('attack',$script:KmcPlanOutOfReach,$script:KmcPlanByReach,$script:KmcPlanCut,$script:KmcPlanOther,$script:KmcPlanFallen)
$script:KmcPlanInjected = @('arena','equip','place','rest','inject','spawn','textures','rename','shortcut','use','scene','window','barding','travel','square','site','measure')
# Where a plan may travel: the game's own test starts of areas of the campaign, and the one way back into the fixture's own area.
$script:KmcPlanFinds = [ordered]@{ Stagrunner = '697421c1ee892f64d86a2245c6e5dfc0'; Cartguard = '2387e06a40633bc4aaf68f587c1f20a8'; LastOutrider = '635c70be04c70d94a9c78313eae88c03'; KingsCourier = '5ba06a84f0b0e524da24bde878af5fd0' }
$script:KmcPlanTravels = @('ac7254d362e6fbb40a636075015b8550','ad9de06862bcf3d4ba62b04fe9aea472') + @($script:KmcPlanFinds.Values); $script:KmcPlanHome = 'd27d1d11f23ba9b46b6cdf00584ad08c'
# What the plan arranged itself is always marked, and a native order never is (a charge records a moved hostile by itself).
function Assert-KmcPlanInjected([string]$Id, [string]$Do, $Result) {
    if ((@(Get-KmcPlanNames $Result) -ccontains 'injected') -ne ($Do -cin $script:KmcPlanInjected)) { throw "Step $Id does not record its injected setup." }
}
$script:KmcPlanOrders = @('mount','dismount','toggle','cast','attack','charge','move','use')
# The animals a new cavalier can choose, by exact name: the granting feature and the pet unit, written here apart from the product.
$script:KmcPlanMounts = [ordered]@{
    Horse = @('b9cfcda10883b8e6a33f85f7ba829127','4016c7db400ab721ff125aef9e65e202'); RidingDog = @('ddc68d9a8dd9645929f41037a8efdb9d','b7a14f25d3c94e0d8e6f1a2c5d90e431')
    Bear = @('9f772604f5d5fc5ac5bd052b28afaadb','a207eff7953731b44acf1a3fa4354c2d'); Boar = @('17e365de9078c473392d059f50a0baa2','3eb6ad60c8b9fe34fafa32e1f429ff5b')
    Mammoth = @('f9de2a269c46d5f29903dc6149ac7c2d','e7aa96d15a45238438ae4cfb476f6bb9'); Dog = @('b094085febe29674a35cfcbe383cda93','918939943bf32ba4a95470ea696c2ba5')
    Wolf = @('0c3c515e4886f2d570d2586595f5e702','eab864d9ca3415644a792792fd81bf87'); Elk = @('9e37cc7b3780d082d251f28f5aa6e6fe','8e43d402ca1a2ad44ac9d2c9fe99f32c')
    Smilodon = @('3fb4702cf3c22f2284c87c2a00cb171c','8a6986e17799d7d4b90f0c158b31c5b9'); Leopard = @('d79b344b21cc4ad545ec6ded6a3f290b','54cf380dee486ff42b803174d1b9da1b')
    MonitorLizard = @('ac3ac1ec160a7f74b9e647e541d2a345','57381165c3f4b4740a872e54f62c3a14')
}
$script:KmcPlanEventKinds = @('attack','roll','weapon','calc','deal','save','maneuver','cmb','cmd','init','skill','buff+','buff-','cond','life','prone','aoo','request','defense','turn','speed','command','die')

# ---- plans and their reviewed list

# The hashed form of a plan: UTF-8 without a byte order mark, LF line endings (a checkout may hold CRLF).
function Read-KmcPlanText([string]$Path) { return [IO.File]::ReadAllText($Path).Replace("`r", '') }
function Get-KmcPlanHash([string]$Text) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash((New-Object Text.UTF8Encoding($false)).GetBytes($Text)))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() }
}
function Test-KmcPlanInteger($Value) { return $Value -is [int] -or $Value -is [long] }
function Test-KmcPlanNumber($Value) { return (Test-KmcPlanInteger $Value) -or $Value -is [double] -or $Value -is [decimal] -or $Value -is [single] }
# A look at a square with "at" sends the main character there, and a click on the merchant sends that same one to talk to him: that one order, and nobody else's.
function Get-KmcPlanErrands($Steps) {
    # Whoever is sent to a container walks to it and opens it; from the saddle it is the mount that walks.
    $riding = @{}; $errands = @{}; foreach ($want in $Steps) { if ($want.do -cin 'mount','dismount') { $riding[[string]$want.actor] = $want.do -ceq 'mount' }; if ($want.do -ceq 'site' -and $want.act -cin 'open','clear') { $who = [string]$want.unit; $errands[[string]$want.id] = @("${who}:UnitInteractWithObject", $(if ($riding[$who]) { "${who}Mount:UnitMoveTo" } else { "${who}:UnitMoveTo" })) }; if ($want.do -ceq 'square') { if ($null -ne (Get-KmcPlanField $want 'at')) { $errands[[string]$want.id] = 'main:UnitMoveTo' } elseif ($null -ne (Get-KmcPlanField $want 'trade')) { $errands[[string]$want.id] = 'main:UnitInteractWithUnit' } } }
    return $errands
}
function Get-KmcPlanNames($Value) { if ($null -eq $Value) { return @() }; return @($Value.PSObject.Properties | ForEach-Object { $_.Name }) }
function Get-KmcPlanField($Value, [string]$Name) { if ($null -eq $Value) { return $null }; $p = $Value.PSObject.Properties[$Name]; if ($null -eq $p) { return $null }; return $p.Value }

function Get-KmcCavalierPlanManifest([string]$Root = $script:KmcPlanRoot) {
    $text = Read-KmcPlanText (Join-Path $Root 'manifest.json')
    $manifest = ConvertFrom-Json -InputObject $text
    if ((@(Get-KmcPlanNames $manifest) -join ',') -cne 'schema,plans' -or $manifest.schema -ne 1 -or $manifest.plans -isnot [array]) { throw 'The plan manifest is not schema 1.' }
    $names = @{}; $runs = @{}
    foreach ($row in $manifest.plans) {
        $save = Get-KmcPlanField $row 'save'
        if ((@(Get-KmcPlanNames $row) -join ',') -cne $(if ($null -eq $save) { 'name,sha256,runs' } else { 'name,sha256,runs,save' }) -or ($null -ne $save -and $save -cne $script:KmcOwnLeaf) -or [string]$row.name -cnotmatch '^[a-z0-9]+(-[a-z0-9]+)*$' -or [string]$row.sha256 -cnotmatch '^[0-9a-f]{64}$' -or
            $row.runs -isnot [array] -or $row.runs.Count -eq 0 -or $names.ContainsKey([string]$row.name)) { throw 'A plan manifest row is malformed or repeated.' }
        $names[[string]$row.name] = $true
        foreach ($run in $row.runs) {
            if ([string]$run -cnotmatch $script:KmcPlanRunPattern -or $Matches[1] -cne [string]$row.name -or $runs.ContainsKey([string]$run)) { throw "The plan manifest declares the run $run wrongly." }
            # The declared leaf belongs to the declared writers, and to nobody else.
            if ((Test-KmcOwnWriter ([string]$run)) -ne ($null -ne $save)) { throw "The plan manifest gives the run $run a save it does not have, or none." }
            $runs[[string]$run] = $row
        }
    }
    return [pscustomobject]@{ text = $text; sha256 = Get-KmcPlanHash $text; runs = $runs; plans = $manifest.plans }
}

function Get-KmcCavalierPlanRuns { return @((Get-KmcCavalierPlanManifest).runs.Keys | Sort-Object) }

# The request's plan section for one listed run: the tracked plan, validated, exactly at its reviewed hash.
function Get-KmcCavalierPlanSelection([string]$RunId, [string]$Root = $script:KmcPlanRoot) {
    $manifest = Get-KmcCavalierPlanManifest $Root
    if (-not $manifest.runs.ContainsKey($RunId)) { throw "No reviewed plan lists the run '$RunId'." }
    $row = $manifest.runs[$RunId]
    $text = Read-KmcPlanText (Join-Path $Root ([string]$row.name + '.json'))
    if ((Get-KmcPlanHash $text) -cne [string]$row.sha256) { throw "The plan $($row.name) differs from its reviewed hash." }
    if (-not (Test-Path -LiteralPath (Join-Path $Root ([string]$row.name + '.assert.ps1')) -PathType Leaf)) { throw "The plan $($row.name) has no assertions." }
    $plan = ConvertFrom-Json -InputObject $text
    if ([string]$plan.name -cne [string]$row.name) { throw 'The plan names another plan.' }
    Assert-KmcCavalierPlanDocument $plan
    if (@($plan.steps | Where-Object { $_.do -ceq 'save' }).Count -ne [int]($null -ne (Get-KmcPlanField $row 'save') -or [string]$row.name -cmatch $script:KmcBearBoarSavePlanPattern)) { throw "The plan $($row.name) and its declared save do not belong together." }
    return [ordered]@{ name = [string]$row.name; sha256 = [string]$row.sha256; manifestSha256 = $manifest.sha256; text = $text; manifest = $manifest.text }
}

# A delivered request carries exactly the tracked, reviewed plan of its run.
function Assert-KmcCavalierPlanRequest($Request) {
    $delivered = $Request.cavalierPlan
    if ((@(Get-KmcPlanNames $delivered) -join ',') -cne 'name,sha256,manifestSha256,text,manifest') { throw 'The plan section of the request is not exact.' }
    $tracked = Get-KmcCavalierPlanSelection ([string]$Request.runId)
    foreach ($field in $tracked.Keys) { if ($delivered.$field -isnot [string] -or [string]$delivered.$field -cne [string]$tracked[$field]) { throw "The delivered plan's $field is not the reviewed one." } }
}

# The closed vocabulary: exact properties, known units at each step, at most two hostiles at a time, dice that exist.
function Assert-KmcCavalierPlanDocument($Plan) {
    function Fail([string]$Text) { throw "Plan $($Plan.name): $Text" }
    function Names($Value, [string[]]$Required, [string[]]$Optional, [string]$What) {
        $have = @(Get-KmcPlanNames $Value)
        foreach ($name in $Required) { if ($have -cnotcontains $name) { Fail "$What lacks $name." } }
        foreach ($name in $have) { if ($Required -cnotcontains $name -and $Optional -cnotcontains $name) { Fail "$What has the unknown property $name." } }
    }
    function Blueprint($Value, [string]$What) { if ($Value -isnot [string] -or $Value -cnotmatch $script:KmcPlanBlueprintPattern) { Fail "$What is not a KMC key or a native GUID." } }
    function Choices($Value, [string]$What) {
        foreach ($level in @(Get-KmcPlanNames $Value)) {
            if ($level -cnotmatch '^([1-9]|1[0-9]|20)$') { Fail "$What names the level $level." }
            foreach ($choice in $Value.$level.PSObject.Properties) { Blueprint $choice.Name "$What selection"; Blueprint $choice.Value "$What option" }
        }
    }
    function Build($Value, [string]$What, $Race = (Get-KmcPlanField $Value 'race')) {
        if ([string]$Value.order -cnotin @('Sword','Lion','Cockatrice','Shroud','Paw','Flame') -or $Value.mount -isnot [string] -or @($script:KmcPlanMounts.Keys) -cnotcontains $Value.mount) { Fail "$What has no known order or mount." }
        if ($null -ne $race -and [string]$race -cnotin @('human','halfling')) { Fail "$What race." }
        if ([string]$Value.order -ceq 'Paw' -and [string]$race -cne 'halfling') { Fail "$What is a Paw without its halfling." }
        if ($null -ne (Get-KmcPlanField $Value 'archetype')) { Blueprint $Value.archetype "$What archetype" }
        Choices (Get-KmcPlanField $Value 'choices') "$What choices"
        # Orders and animals taken and taken back on the first level's own page before the declared ones are committed.
        if ($null -ne $Value.PSObject.Properties['tries']) {
            $tries = $Value.tries   # read directly: a list of none or one stays a list
            if ($tries -isnot [array] -or $tries.Count -lt 1 -or $tries.Count -gt 4) { Fail "$What tries nothing, or too much." }
            foreach ($try in $tries) { Names $try @('order','mount') @() "$What try"; Build $try "$What try" $race }
        }
    }
    Names $Plan @('schema','name','purpose','cases','actors','targets','steps') @() 'the plan'
    if ($Plan.schema -ne 1 -or [string]$Plan.name -cnotmatch '^[a-z0-9]+(-[a-z0-9]+)*$' -or [string]::IsNullOrWhiteSpace([string]$Plan.purpose)) { Fail 'schema, name or purpose.' }
    if ($Plan.cases -isnot [array] -or $Plan.cases.Count -eq 0 -or @($Plan.cases | Select-Object -Unique).Count -ne $Plan.cases.Count -or
        @($Plan.cases | Where-Object { $_ -isnot [string] -or [string]::IsNullOrWhiteSpace($_) }).Count) { Fail 'it needs at least one named case.' }
    $known = New-Object 'System.Collections.Generic.List[string]'
    foreach ($name in 'owner','ownerMount','main') { $known.Add($name) }
    $riders = @(Get-KmcPlanNames $Plan.actors)
    if ($riders -cnotcontains 'rider' -or @($riders | Where-Object { $_ -cnotin @('rider','second') }).Count) { Fail 'its actors are rider and optionally second.' }
    $ranger = $Plan.name -ceq 'cotw-charge'
    if ($ranger -and $riders -cnotcontains 'second') { Fail 'the comparison needs the Ranger.' }
    $level = @{}; $owned = @{}
    foreach ($name in $riders) {
        $actor = $Plan.actors.$name
        if ($ranger -and $name -ceq 'second') {
            Names $actor @('level','class','mount') @() 'Ranger'
            if (!(Test-KmcPlanInteger $actor.level) -or $actor.level -ne 4 -or $actor.class -cne 'Ranger' -or $actor.mount -cne 'Horse') { Fail 'the comparison requires the fixed Ranger and Horse.' }
            $level[$name] = 4; $known.Add($name); $known.Add($name + 'Mount')
            continue
        }
        Names $actor @('level','order','mount') @('archetype','race','choices','tries') "actor $name"
        if (-not (Test-KmcPlanInteger $actor.level) -or $actor.level -lt 1 -or $actor.level -gt 20) { Fail "actor $name level." }
        Build $actor "actor $name"
        $level[$name] = [int]$actor.level; $known.Add($name); $known.Add($name + 'Mount')
    }
    foreach ($name in @(Get-KmcPlanNames $Plan.targets)) {
        $target = $Plan.targets.$name
        Names $target @('blueprint') @('hp','stats','facts','fit') "target $name"
        $fit = Get-KmcPlanField $target 'fit'
        if ($null -ne $fit) { Names $fit @('AC') @('CMD','by') "target $name fit"; foreach ($part in @(Get-KmcPlanNames $fit)) { if ($part -ceq 'by') { if ($fit.by -cnotin @('rider','riderMount','second','secondMount')) { Fail "target $name fits no rider or mount." } } elseif (-not (Test-KmcPlanInteger $fit.$part)) { Fail "target $name fit $part." } } }
        Blueprint $target.blueprint "target $name"
        $hp = Get-KmcPlanField $target 'hp'
        if ($null -ne $hp -and (-not (Test-KmcPlanInteger $hp) -or $hp -lt 1)) { Fail "target $name hit points." }
        foreach ($stat in @(Get-KmcPlanNames (Get-KmcPlanField $target 'stats'))) { if (-not (Test-KmcPlanInteger $target.stats.$stat)) { Fail "target $name stat $stat." } }
        foreach ($fact in @(Get-KmcPlanField $target 'facts')) { if ($null -ne $fact) { Blueprint $fact "target $name fact" } }
    }
    $ids = @{}; $live = New-Object 'System.Collections.Generic.List[string]'; $turns = $null; $watched = $false; $arena = $false; $held = $null; $ridden = @{}; $kept = $null; $saved = 0; $far = $false; $offered = $false; $hidden = $null; $veiled = $false
    if ($Plan.steps -isnot [array] -or $Plan.steps.Count -eq 0) { Fail 'it has no steps.' }
    foreach ($step in $Plan.steps) {
        $do = [string]$step.do
        if ([string]$step.id -cnotmatch $script:KmcPlanNamePattern -or $ids.ContainsKey([string]$step.id)) { Fail "step id '$($step.id)' is malformed or repeated." }
        $ids[[string]$step.id] = $true
        $where = "step $($step.id) ($do)"
        if (-not $script:KmcPlanShapes.Contains($do)) { Fail "$where is outside the vocabulary." }
        $shape = $script:KmcPlanShapes[$do]
        Names $step (@('id','do') + $shape[0]) (@('dice') + $shape[1]) $where
        if ($ids.Count -eq 1 -and $do -cne 'mode') { Fail 'its first step sets the combat mode.' }
        if ($ranger -and $do -cin 'levelUp','retrain','equip') { Fail 'the comparison retains both builds and their original equipment.' }
        if ($kept -and $do -cin @('attack','charge') -and -not ($do -ceq 'attack' -and $Plan.name -cin $script:KmcClosingPlans)) { Fail "$where breaks the peace of $kept." }
        if ($saved -and [string]$Plan.name -cmatch $script:KmcBearBoarSavePlanPattern) { Fail "$where follows the save, which is a plan's last step." }
        foreach ($key in 'actor','unit','of','caster','also','beside','seen','taker') { $unit = Get-KmcPlanField $step $key; if ($null -ne $unit -and $known -cnotcontains [string]$unit) { Fail "$where names the unknown unit $unit." } }
        if ($do -cin @('arena','mount','dismount','move','charge','levelUp','retrain','spawn','use','window') -and $do -cne 'charge' -and $riders -cnotcontains [string]$step.actor) { Fail "$where needs one of the plan's riders." }
        if ($do -cne 'spawn' -and $null -ne (Get-KmcPlanField $step 'target') -and $known -cnotcontains [string]$step.target) { Fail "$where names the unknown target $($step.target)." }
        # Away from its own area a plan only looks around: its hires are out of the party in the capital. At the place of a find they are there, may ride and may open its container.
        if ($far -and $do -cnotin $(if ($far -cin @($script:KmcPlanFinds.Values)) { 'travel','site','inject','mount','dismount' } else { 'travel','square' })) { Fail "$where is done away from the plan's own area." }
        foreach ($key in 'item','ability','fact','remove','loses','preset','enter','fades') { $value = Get-KmcPlanField $step $key; if ($null -ne $value) { Blueprint $value "$where $key" } }
        foreach ($key in 'refuse','former','won','saddler','lands','on','irlene','full','opportunity','hold','present','kill','turnBased','peace','step','unseats','traced','model','seatless') { $value = Get-KmcPlanField $step $key; if ($null -ne $value -and $value -isnot [bool]) { Fail "$where $key is not true or false." } }
        if ($null -ne (Get-KmcPlanField $step 'lands') -and ($step.lands -ne $true -or (Get-KmcPlanField $step 'refuse') -or -not @(@(Get-KmcPlanField $step 'dice') | Where-Object { $_ -and $_.roll -ceq 'damage' }).Count)) { Fail "$where waits for nothing that lands." }
        foreach ($key in 'min','max','least','most','lane','behind','riding','set','add','damage','count','within','seconds','to','left') { $value = Get-KmcPlanField $step $key; if ($null -ne $value -and -not (Test-KmcPlanNumber $value)) { Fail "$where $key is not a number." } }
        if ($null -ne (Get-KmcPlanField $step 'within') -and ($step.within -le 0 -or $step.within -gt 150)) { Fail "$where waits longer than 150 s." }
        if ($do -ceq 'place' -and $null -ne (Get-KmcPlanField $step 'behind')) {
            # Straight behind a mounted rider's mount, by the reach of their weapon: a hand's breadth either way, of the attack's own edge only.
            if (@('min','max','lane','beside','least','most','seen' | Where-Object { $null -ne (Get-KmcPlanField $step $_) }).Count -or $null -eq (Get-KmcPlanField $step 'of') -or -not $ridden[[string]$step.of] -or
                [string]$step.unit -cnotlike 't-*' -or [Math]::Abs([double]$step.behind) -gt 0.5) { Fail "$where needs a mounted rider and at most half a metre beyond their reach." }
        }
        elseif ($do -cin @('place','spawn')) {
            $lane = $null -ne (Get-KmcPlanField $step 'lane'); $near = @('of','min','max' | Where-Object { $null -ne (Get-KmcPlanField $step $_) }).Count
            if ($lane -eq ($near -ne 0) -or $near -notin @(0,3)) { Fail "$where needs a lane distance or a band (of, min, max)." }
            if ($lane -and -not $arena) { Fail "$where uses a lane before any arena." }
            $second = @('beside','least','most' | Where-Object { $null -ne (Get-KmcPlanField $step $_) }).Count
            if ($null -ne (Get-KmcPlanField $step 'seen') -and ($lane -or [string]$step.seen -cin @([string]$step.unit, [string]$step.of))) { Fail "$where asks for another unit's sight of a point beside the first." }
            if ($second -notin @(0,3) -or ($second -and $lane)) { Fail "$where needs a whole second band (beside, least, most) with its first." }
            # The bounds the game holds a place to: the arena is checked over 11 m, a band is tried on a grid of nodes from its middle, and a
            # hostile is refused nearer than 3 m or farther than 20 m from the rider who meets it, who waits at the lane's start or 2.2 m behind it.
            if ($lane -and ($step.lane -lt $(if ($do -ceq 'spawn') { 3 } else { 0 }) -or $step.lane -gt 11)) { Fail "$where lies outside the arena." }
            if (-not $lane -and ($step.min -lt 0 -or $step.max - $step.min -lt 0.5 -or $step.max -gt 20)) { Fail "$where has no usable band." }
            if (-not $lane -and $do -ceq 'spawn' -and ([string]$step.of -cnotin @([string]$step.actor, ([string]$step.actor + 'Mount')) -or $step.min -lt 3)) { Fail "$where is not 3 m or more from the rider who meets the hostile." }
        }
        switch ($do) {
            'arena' { $arena = $true }
            'travel' {
                # By the game's own test start of that area, and home again before the plan ends; on foot, in peace, and never in a plan that saves.
                $preset = Get-KmcPlanField $step 'preset'; $enter = Get-KmcPlanField $step 'enter'
                if ($turns -ne $false -or $live.Count -or $held -or @($ridden.Values | Where-Object { $_ }).Count -or @($Plan.steps | Where-Object { $_.do -ceq 'save' }).Count) { Fail "$where needs a party on foot in peace and a plan without a save." }
                if (($null -ne $preset) -eq ($null -ne $enter) -or ($null -ne $preset -and [string]$preset -cnotin $script:KmcPlanTravels) -or ($null -ne $enter -and ([string]$enter -cne $script:KmcPlanHome -or -not $far))) { Fail "$where goes to no area a plan may travel to." }
                $far = $(if ($null -ne $preset) { [string]$preset } else { $false }); $arena = $false
            }
            'site' {
                # The offer begins at home or anywhere, once; everything else is about the one container of the place the party is at, and a member of the party opens it.
                $act = [string]$step.act; $given = @('find','unit','take','former' | Where-Object { $null -ne (Get-KmcPlanField $step $_) }) -join ','
                if ($act -ceq 'offer') { if ($given -or $offered) { Fail "$where begins the offer more than once." }; $offered = $true }
                # What the game kept of a place is thrown away from another place.
                elseif ($act -ceq 'retire') { if ($given -cne 'find' -or $far -cnotin @($script:KmcPlanFinds.Values) -or -not $script:KmcPlanFinds.Contains([string]$step.find) -or $script:KmcPlanFinds[[string]$step.find] -ceq $far) { Fail "$where throws away no place that was left." } }
                else {
                    if ($turns -ne $false -or $live.Count -or $held -or -not $far -or -not $script:KmcPlanFinds.Contains([string](Get-KmcPlanField $step 'find')) -or $script:KmcPlanFinds[[string]$step.find] -cne $far) { Fail "$where is not at the place of that find." }
                    if (-not (($act -cin @('look','quiet') -and $given -ceq 'find') -or ($act -ceq 'look' -and $given -ceq 'find,former' -and $step.former -eq $true -and [string]$step.find -ceq 'Stagrunner') -or ($act -ceq 'clear' -and $given -ceq 'find,unit' -and [string]$step.find -ceq 'Stagrunner' -and $riders -ccontains [string]$step.unit) -or ($act -ceq 'open' -and $given -ceq 'find,unit,take' -and $riders -ccontains [string]$step.unit -and [string]$step.take -cin @('suit','all','nothing')))) { Fail "$where does no single thing there." }
                }
            }
            'square' {
                $at = Get-KmcPlanField $step 'at'
                if (-not $far -or $far -cin @($script:KmcPlanFinds.Values) -or ($null -ne $at -and ([string]$at -cnotin @('spot','smith') -or $null -ne (Get-KmcPlanField $step 'irlene')))) { Fail "$where looks at no square." }
                # One thing at a time: a look, a walk, a chapter that begins, the war won after it began, or a trade at the smith's.
                $trade = Get-KmcPlanField $step 'trade'; $chapter = Get-KmcPlanField $step 'chapter'; $item = Get-KmcPlanField $step 'item'
                $won = Get-KmcPlanField $step 'won'; $war = @($Plan.steps | Select-Object -First ([Array]::IndexOf(@($Plan.steps), $step)) | Where-Object { $_.do -ceq 'square' -and (Get-KmcPlanField $_ 'chapter') -eq 5 }).Count
                # The saddler comes to a square once, after the look that finds her spot there; only then is anything bought of her. No ordinary game has her.
                $saddler = Get-KmcPlanField $step 'saddler'; $seller = Get-KmcPlanField $step 'seller'; $here = @(); foreach ($done in $Plan.steps) { if ($done -eq $step) { break }; if ($done.do -ceq 'travel') { $here = @() } elseif ($done.do -ceq 'square') { $here += $(if ($null -ne (Get-KmcPlanField $done 'saddler')) { 'saddler' } elseif (-not @('at','chapter','won','trade' | Where-Object { $null -ne (Get-KmcPlanField $done $_) }).Count) { 'look' }) } }
                if (($null -ne $saddler -and ($saddler -ne $true -or $here -cnotcontains 'look' -or $here -ccontains 'saddler')) -or ($null -ne $seller -and ([string]$seller -cne 'saddler' -or $null -eq $trade -or $here -cnotcontains 'saddler'))) { Fail "$where has no saddler there." }
                if (@('irlene','at','chapter','won','trade','saddler' | Where-Object { $null -ne (Get-KmcPlanField $step $_) }).Count -gt 1 -or ($null -ne $won -and ($won -ne $true -or -not $war)) -or ($null -ne $chapter -and $chapter -cnotin @(3, 4, 5)) -or ($null -ne $trade -and [string]$trade -cnotin @('shelf','buy','sell')) -or
                    ($null -ne $item) -ne ([string]$trade -cin @('buy','sell'))) { Fail "$where does no single thing at the square." }
            }
            'window' {
                # The level-up window of an owner on foot who is no Cavalier yet; the page of a human's orders and animals.
                $was = @($Plan.steps | Select-Object -First ([Array]::IndexOf(@($Plan.steps), $step)) | Where-Object { $_.do -ceq 'retrain' -and $_.actor -ceq $step.actor }) | Select-Object -Last 1
                if ($live.Count -or $ridden[[string]$step.actor] -or [string]$step.order -cnotin @('Sword','Lion','Cockatrice','Shroud','Flame') -or $null -eq $was -or [string]$was.class -cne 'Fighter') { Fail "$where needs a Fighter on foot, no hostile and a known order." }
            }
            'barding' {
                # A suit in the game's own windows, out of combat; the merchant stands on the lane.
                if ([string]$step.act -cnotin @('stock','purse','shelf','buy','sell','wear','off','look','pages','ordinary','mark','away','shape','grow','raise','cancel','woken','sleep','stash','fetch','hide','show','draw') -or $turns -or $live.Count) { Fail "$where needs a known act, real time and no hostile." }
                if (([string]$step.act -cin @('stock','buy','sell','wear','pages','mark','ordinary','stash','fetch')) -and $null -eq (Get-KmcPlanField $step 'item')) { Fail "$where names no suit." }
                if ($null -ne (Get-KmcPlanField $step 'marked') -and ($step.marked -isnot [bool] -or [string]$step.act -cnotin @('wear','draw'))) { Fail "$where picks no suit." }
                if ([string]$step.act -cin @('hide','show')) { if (($null -ne $hidden) -eq ([string]$step.act -ceq 'hide') -or ([string]$step.act -ceq 'show' -and $hidden -cne [string]$step.unit)) { Fail "$where hides twice, or ends no hiding." }; $hidden = $(if ([string]$step.act -ceq 'hide') { [string]$step.unit }) }
                if ([string]$step.act -cin @('away','shape','grow','raise','cancel','woken','sleep','hide','show') -and ([string]$step.unit -cnotlike '*Mount' -or $ridden[([string]$step.unit) -creplace 'Mount$', ''])) { Fail "$where needs a companion on foot." }
                if ([string]$step.act -cin @('shelf','buy','sell') -and -not $arena) { Fail "$where needs an arena for its merchant." }
                if ($null -ne (Get-KmcPlanField $step 'refuse') -and [string]$step.act -cnotin @('wear','off')) { Fail "$where refuses what is never refused." }
                # How armor is drawn is changed for this run alone, and set back before the plan ends.
                if ([string]$step.act -ceq 'draw' -and $null -ne (Get-KmcPlanField $step 'by')) { $way = [string]$step.by; if ($way -cnotin @('hidden','unreadable','misfit','stopped','shown','apart','figure','watch','count')) { Fail "$where draws in an unknown way." }
                    # The animal alone and the figure of it are looked at on foot, with armor drawn; what is watched is a ride. To count changes nothing, ends no watch and takes no pictures.
                    # Or the very next step is the mounting of it, so that the first frames of a ride are seen.
                    $soon = @(@($Plan.steps) | Select-Object -Skip ([Array]::IndexOf(@($Plan.steps), $step) + 1) -First 1); $soon = $(if ($soon.Count) { $soon[0] }); $soon = $way -ceq 'watch' -and $null -ne $soon -and [string]$soon.do -ceq 'mount' -and "$($soon.actor)Mount" -ceq [string]$step.unit -and $null -eq (Get-KmcPlanField $soon 'refuse')
                    if ($way -ceq 'count') { if ($watched -or (Get-KmcPlanField $step 'marked')) { Fail "$where only counts, and is asked for more." } } elseif ($way -cin 'apart','figure','watch') { if ($veiled -or ($way -cne 'apart' -and [bool]$ridden[([string]$step.unit) -creplace 'Mount$', ''] -ne ($way -ceq 'watch') -and -not $soon)) { Fail "$where looks at nothing." } } else { $veiled = $way -cne 'shown'; if ($watched) { Fail "$where changes what is watched." } }; if ($way -ceq 'watch') { $watched = $true } } elseif ([string]$step.act -ceq 'draw') { $watched = $false }
                elseif ($null -ne (Get-KmcPlanField $step 'by') -and ([string]$step.by -cnotin @('slot','list','drag') -or [string]$step.act -cnotin @('wear','off') -or ([string]$step.by -ceq 'drag' -and [string]$step.act -cne 'wear'))) { Fail "$where goes an unknown way." }
                if ($null -ne (Get-KmcPlanField $step 'answer') -and ([string]$step.answer -cnotin @('no','late','locked','closing') -or ([string]$step.answer -ceq 'locked' -and [string](Get-KmcPlanField $step 'by') -cne 'list') -or [string]$step.act -cne 'wear' -or -not (Get-KmcPlanField $step 'refuse'))) { Fail "$where answers a question nobody asks." }
            }
            'use' {
                # A bag on the lane, out of combat; the pair needs the way to it and back.
                if (-not $arena -or $turns -or $live.Count -or $step.lane -lt 1 -or $step.lane -gt 11) { Fail "$where needs an arena, real time and no hostile." }
                $then = Get-KmcPlanField $step 'then'; if ($null -ne $then -and ($then -isnot [string] -or $then -cnotin @('walk','hold','stop'))) { Fail "$where ends in an unknown way." }
                $riding = Get-KmcPlanField $step 'riding'; if ($null -ne $riding -and ($riding -lt 0 -or $riding -gt 11 -or $null -ne $then)) { Fail "$where has no usable ride before the click." }
            }
            'mount' {
                $traced = Get-KmcPlanField $step 'traced'; $changes = @('loses','fades' | Where-Object { $null -ne (Get-KmcPlanField $step $_) }).Count; $of = Get-KmcPlanField $step 'of'; $left = Get-KmcPlanField $step 'left'
                if ($null -ne (Get-KmcPlanField $step 'seatless') -and $null -ne $traced) { Fail "$where is seatless only as a refusal of the own companion." }
                if ($null -ne (Get-KmcPlanField $step 'target') -and $null -ne $traced) { Fail "$where traces the way to the own companion, not to another animal." }
                if ($null -eq $traced) {
                    if (@('fades','of','left' | Where-Object { $null -ne (Get-KmcPlanField $step $_) }).Count) { Fail "$where is not traced." }
                    if ($null -ne (Get-KmcPlanField $step 'target') -and (-not (Get-KmcPlanField $step 'refuse') -or [string]$step.target -cnotlike '*Mount')) { Fail "$where clicks another animal only to be refused." }
                    if ($null -ne (Get-KmcPlanField $step 'seatless') -and (-not $step.seatless -or -not (Get-KmcPlanField $step 'refuse') -or $null -ne (Get-KmcPlanField $step 'target') -or $changes)) { Fail "$where is seatless only as a refusal of the own companion." }
                    # A companion too small to carry its owner: the click is refused, and nobody rides afterwards.
                    if ((Get-KmcPlanField $step 'refuse') -and ($ridden[[string]$step.actor] -or $changes)) { Fail "$where is refused to a rider on foot, and for nothing else." }
                }
                # One size effect of the rider or of the mount ends on the way, by itself (fades) or by the plan (loses).
                elseif (-not $traced -or $ridden[[string]$step.actor] -or $changes -gt 1 -or ($changes -eq 1) -ne ($null -ne $of) -or ($null -ne $of -and [string]$of -cnotin @([string]$step.actor, ([string]$step.actor + 'Mount'))) -or
                    ($null -ne $left -and ($null -eq (Get-KmcPlanField $step 'fades') -or $left -le 0 -or $left -gt 5))) { Fail "$where traces no one order of a rider on foot." }
                if (Test-KmcPlanMounts $step) { $ridden[[string]$step.actor] = $true } elseif ($ridden[[string]$step.actor]) { Fail "$where loses the size of a companion that is ridden." }
            }
            'dismount' { $ridden[[string]$step.actor] = $false; if ($held) { Fail "$where leaves the held order of $held." } }
            'charge' {
                $opening = Get-KmcPlanField $step 'opening'
                if ($null -ne $opening -and ($opening -cnotin @('running','paused') -or $turns -or (Get-KmcPlanField $step 'refuse') -or $live.Count -ne 1)) { Fail "$where cannot open a fight in real time." }
                # What the mount does after a delivered mounted charge: its attack, or the product's own reason for none.
                $follow = Get-KmcPlanField $step 'follow'; $owes = $ridden[[string]$step.actor] -and -not (Get-KmcPlanField $step 'refuse')
                if ($owes -ne ($null -ne $follow)) { Fail "$where must say what the mount does after a mounted charge, and only then." }
                # The player's Stop and then one ground order while the mount carries the charge. The mount's blow falls beside the rider's: after the charge the order that waited comes first.
                $during = Get-KmcPlanField $step 'during'
                if ($null -ne $during -and ($during -isnot [string] -or $during -cnotin @('stop-then-move','use') -or -not $owes -or $follow -cne 'attack' -or $turns -or $null -ne $opening)) { Fail "$where gives no order during a mounted charge in real time." }
                # "use": a bag on the way of the charge, which the player clicks during the ride. The pair has to come back to it from the hostile.
                $lane = Get-KmcPlanField $step 'lane'; $thing = Get-KmcPlanField $step 'item'
                if (($during -ceq 'use') -ne ($null -ne $lane -and $null -ne $thing) -or ($during -cne 'use' -and ($null -ne $lane -or $null -ne $thing)) -or ($null -ne $lane -and (-not $arena -or $live.Count -ne 1 -or $lane -lt 1 -or $lane -gt 4))) { Fail "$where needs a bag on its way for a use during the ride, and only then." }
                if ($owes -and ($follow -isnot [string] -or $script:KmcPlanFollows -cnotcontains $follow)) { Fail "$where names an unknown end of the mount's part." }
                # One change in the middle of the charge, after a named swing, and the only ends of the mount's part it may have.
                $change = Get-KmcPlanField $step 'meanwhile'
                if ($null -ne $change) {
                    if (-not $owes -or $turns -or $null -ne $during) { Fail "$where changes something in the middle of no mounted charge in real time." }
                    Names $change @('after','swings','do') @('unit') "$where change"
                    $mount = [string]$step.actor + 'Mount'; $unit = [string](Get-KmcPlanField $change 'unit'); $byMount = [string]$change.after -ceq $mount
                    $ends = switch -CaseSensitive ([string]$change.do) {
                        'kill' { if ($unit -ceq [string]$step.target) { if ($byMount) { $script:KmcPlanCut } else { $script:KmcPlanOther, $script:KmcPlanFallen } } }
                        'stop' { if (-not $unit -and $byMount) { $script:KmcPlanCut } }
                        { $_ -cin 'give','take' } { if ($unit -ceq $mount -and -not $byMount) { 'attack' } }
                        'opportunity' { if ($live -ccontains $unit -and $unit -cne [string]$step.target -and $byMount) { 'attack' } }
                    }
                    if ([string]$change.after -cnotin @([string]$step.actor, $mount) -or -not (Test-KmcPlanInteger $change.swings) -or $change.swings -lt 1 -or $change.swings -gt 4 -or @($ends) -cnotcontains $follow) { Fail "$where declares a change in the middle of its charge that does not belong to its end." }
                } elseif ($follow -cin @($script:KmcPlanCut, $script:KmcPlanOther, $script:KmcPlanFallen)) { Fail "$where ends the mount's part early for no declared reason." }
                if ($owes -and $follow -cne 'attack' -and @((Get-KmcPlanField $step 'dice') | Where-Object { $_ -and $_.unit -ceq [string]$step.actor + 'Mount' }).Count) { Fail "$where declares a die for an attack of the mount that may not come." }
            }
            'move' {
                if (-not $arena) { Fail "$where needs an arena." }
                if ($null -ne (Get-KmcPlanField $step 'step') -and (-not $turns -or -not $ridden[[string]$step.actor] -or $live.Count -ne 1)) { Fail "$where leaves no hostile on a mounted pair's turn." }
                if ($null -ne (Get-KmcPlanField $step 'step') -and $null -ne (Get-KmcPlanField $step 'refuse')) { Fail "$where cannot both leave a hostile and be refused." }
            }
            'mode' { if ($step.turnBased -eq $turns -or $live.Count) { Fail "$where does not change the mode out of combat." }; $turns = [bool]$step.turnBased }
            'rename' { if ($step.name -isnot [string] -or $step.name.Trim() -cne $step.name -or $step.name.Length -lt 1 -or $step.name.Length -gt 24) { Fail "$where gives no plain name." } }
            'textures' { if (-not (Test-KmcPlanInteger $step.limit) -or $step.limit -lt 0 -or $step.limit -gt 2) { Fail "$where knows no such quality." } }
            'measure' {
                if (-not (Test-KmcPlanInteger $step.frames) -or $step.frames -lt 200 -or $step.frames -gt 3000 -or $turns -ne $false) { Fail "$where watches 200 to 3000 frames in real time." }
                # A crowd of the game's own bandits joins a fight that is there, for this window alone.
                $crowd = Get-KmcPlanField $step 'crowd'; if ($null -ne $crowd -and (-not (Test-KmcPlanInteger $crowd) -or $crowd -lt 4 -or $crowd -gt 12 -or -not $live.Count -or -not $held -or $null -ne (Get-KmcPlanField $step 'page'))) { Fail "$where brings its crowd to no fight." }
                $page = Get-KmcPlanField $step 'page'; if ($null -ne $page -and ($known -cnotcontains [string]$page -or $live.Count -or $held -or @($ridden.Values | Where-Object { $_ }).Count)) { Fail "$where opens the page of no unit of a party on foot in peace." }
            }
            'spawn' {
                if (@(Get-KmcPlanNames $Plan.targets) -cnotcontains [string]$step.target) { Fail "$where names an undeclared target." }
                if ([string]$step.as -cnotmatch $script:KmcPlanNamePattern -or $known -ccontains [string]$step.as) { Fail "$where reuses the name $($step.as)." }
                if ($live.Count -ge 2) { Fail "$where would be a third hostile." }
                # The hostile that goes into a save appears alone, under the guard that keeps the peace, and nobody fights beside it.
                if ($Plan.name -cin (@('mark-save','peace-mark') + $script:KmcClosingPlans)) {
                    $quiet = $Plan.name -ceq 'peace-mark'; $inTurns = $Plan.name -ceq 'bearboar-bear-saveturns'; $peace = Get-KmcPlanField $step 'peace'
                    if ($turns -ne $inTurns -or $live.Count -or $(if ($quiet) { $peace -isnot [bool] -or !$peace } else { $null -ne $step.PSObject.Properties['peace'] }) -or $step.as -cne 't-kept' -or $step.target -cne 'kept' -or
                        (@(Get-KmcPlanNames $Plan.targets.kept) -join ',') -cne 'blueprint' -or $Plan.targets.kept.blueprint -cne 'e7aa96d15a45238438ae4cfb476f6bb9') { Fail "$where needs the one persistent encounter." }
                    $kept = [string]$step.as
                } elseif (Get-KmcPlanField $step 'peace') { if ($turns -or $live.Count) { Fail "$where needs real time and no other hostile." }; $kept = [string]$step.as } elseif ($kept) { Fail "$where breaks the peace of $kept." }
                $known.Add([string]$step.as); $live.Add([string]$step.as)
            }
            'attack' {
                $also = Get-KmcPlanField $step 'also'
                if ($null -ne $also -and ($also -ceq $step.actor -or $ridden[[string]$step.actor] -or $ridden[[string]$also] -or $also -clike '*Mount' -or (Get-KmcPlanField $step 'opportunity'))) { Fail "$where gives two units on foot the same order, or none." }
                # Whom the one attack strikes instead of its target: a cavalier who takes it on himself.
                $taker = Get-KmcPlanField $step 'taker'
                if ($null -ne $taker -and ($riders -cnotcontains [string]$taker -or $taker -ceq $step.actor -or $taker -ceq $step.target -or @('full','also','hold','refuse' | Where-Object { Get-KmcPlanField $step $_ }).Count)) { Fail "$where is no one attack that a cavalier takes from another." }
                if (Get-KmcPlanField $step 'hold') { if (-not $ridden[[string]$step.actor] -or $held) { Fail "$where holds no mounted pair's one order." }; $held = [string]$step.actor }
                elseif ($held -and $held -ceq $step.actor) { Fail "$where orders the pair whose order is held." }
                # A hostile's single hit declared to bring a companion on foot down, for a while or for good.
                $fells = Get-KmcPlanField $step 'fells'
                if ($null -ne $fells -and ([string]$fells -cnotin @('Unconscious','Dead') -or $turns -ne $false -or [string]$step.target -cnotlike '*Mount' -or $ridden[([string]$step.target) -creplace 'Mount$', ''] -or $live -cnotcontains [string]$step.actor -or @('full','opportunity','also','hold','refuse','taker','unseats' | Where-Object { Get-KmcPlanField $step $_ }).Count)) { Fail "$where brings no companion on foot down." }
                # An enemy's attack declared to throw the ridden animal down: its rider is on foot afterwards, and no order dismounted him.
                if (Get-KmcPlanField $step 'unseats') {
                    $of = ([string]$step.target) -creplace 'Mount$', ''
                    if ([string]$step.target -cnotlike '*Mount' -or $riders -ccontains [string]$step.actor -or [string]$step.actor -clike '*Mount' -or -not $ridden[$of] -or $held -or (Get-KmcPlanField $step 'refuse')) { Fail "$where throws no ridden animal down." }
                    $ridden[$of] = $false
                }
            }
            'scene' { if ($Plan.name -cne 'restart-tb' -or -not $turns -or $live.Count -ne 1 -or $held -or -not $ridden[[string]$step.actor]) { Fail "$where interrupts no fight of a mounted pair in turns." } }
            'stop' { if ($held -cne $step.actor) { Fail "$where stops no held order." }; $held = $null }
            'remove' { if (-not $live.Remove([string]$step.unit)) { Fail "$where removes no living hostile." }; if ($kept -ceq $step.unit) { $kept = $null } }
            # Bear and Boar: the one guarded write of a plan named bearboar-<animal>-save..., in real time, with the rider's companion
            # kept (the pair may be mounted) and with no hostile ever made, so that nothing with a runtime faction is saved.
            'save' {
                $saved++
                # Every other plan with a save step (the Cavalier's own state) keeps its one hostile over it.
                if ([string]$Plan.name -cnotmatch $script:KmcBearBoarSavePlanPattern) { if ($turns -or -not $kept -or $saved -gt 1) { Fail "$where needs real time, the kept hostile and no save before it." } }
                # The save of a fight while the size runs out: the kept hostile, the ridden companion, no held order; the paused one in real time, for the game knows no pause in turns.
                elseif ($Plan.name -cin $script:KmcClosingPlans) { if ($turns -ne ($Plan.name -ceq 'bearboar-bear-saveturns') -or -not $kept -or $live.Count -ne 1 -or $held -or -not $ridden['rider']) { Fail "$where needs its own kind of fight and its mounted pair." } }
                elseif ($turns -ne $false -or $held -or @($Plan.steps | Where-Object { $_.do -ceq 'spawn' }).Count -or $known -cnotcontains 'riderMount') { Fail "$where needs real time, no held order, no hostile in the whole plan and the rider's companion." }
            }
            'inject' {
                $kinds = @('stat','fact','remove','condition','damage','left','kill','body','owners' | Where-Object { $null -ne (Get-KmcPlanField $step $_) })
                if ($kinds.Count -ne 1) { Fail "$where injects exactly one thing." }
                if ($kinds[0] -ceq 'left' -and ($step.left -lt 1 -or [string]$step.unit -cnotlike '*Mount' -or $ridden[([string]$step.unit) -creplace 'Mount$', ''])) { Fail "$where leaves no living companion on foot." }
                # A second size effect in the same frame, on the other of one ridden pair: each a fact given or taken, nothing else said.
                $with = Get-KmcPlanField $step 'with'
                if ($null -ne $with) {
                    $of = ([string]$step.unit) -creplace 'Mount$', ''; $more = @(Get-KmcPlanNames $with | Where-Object { $_ -cne 'unit' })
                    if ($with -isnot [pscustomobject] -or $more.Count -ne 1 -or $more[0] -cnotin @('fact','remove') -or $kinds[0] -cnotin @('fact','remove') -or @(Get-KmcPlanNames $step).Count -ne 5 -or -not $ridden[$of] -or $held -or $turns -or
                        [string]$with.unit -cne $(if ([string]$step.unit -clike '*Mount') { $of } else { $of + 'Mount' })) { Fail "$where changes no two sizes of one ridden pair at once." }
                    Blueprint ([string]$with.($more[0])) "$where with $($more[0])"
                }
                # A disposable hire's body (Bear and Boar seats): race, sex, an optional preset index, an optional left hand.
                if ($kinds[0] -ceq 'body' -and ([string]$step.body -cnotmatch '^(human|dwarf|halfling|gnome|elf|halfelf|halforc|aasimar|tiefling):(Male|Female)(:[0-2])?(:left)?$' -or $riders -cnotcontains [string]$step.unit)) { Fail "$where changes no rider's body to a known one." }
                # Whose animal it is, for a moment: "nobody" withdraws its owner's word for it, a name gives it to another. Not while it is ridden.
                if ($kinds[0] -ceq 'owners') {
                    $given = @($step.owners | ForEach-Object { [string]$_ }); $rides = $ridden[([string]$step.unit) -creplace 'Mount$', ''] -or @($given | Where-Object { $ridden[$_] }).Count
                    if ($step.owners -isnot [array] -or -not $given.Count -or $rides -or @($given | Where-Object { $_ -cne 'nobody' -and ($known -cnotcontains $_ -or $_ -ceq [string]$step.unit) }).Count -or ([string]$step.unit -cnotlike '*Mount' -and $given -ccontains 'nobody')) { Fail "$where names no owners of an animal on foot." }
                }
                if ($kinds[0] -ceq 'stat' -and @('set','add' | Where-Object { $null -ne (Get-KmcPlanField $step $_) }).Count -ne 1) { Fail "$where sets or adds one value." }
                $spell = $step.PSObject.Properties['level']; if ($null -ne $spell -and ($kinds[0] -cne 'fact' -or !(Test-KmcPlanInteger $spell.Value) -or $spell.Value -lt 1 -or $spell.Value -gt 20)) { Fail "$where gives a spell at no level from 1 to 20." }
                if ($kinds[0] -ceq 'condition' -and $null -eq (Get-KmcPlanField $step 'on')) { Fail "$where needs on." }
                # A change declared to end a mounted pair by its own invariants (a size lost while seated, or the ridden companion
                # brought down: its own collapse or death, never the rider's): the pair must be ridden,
                # is on foot afterwards, and was never dismounted by an order.
                if (Get-KmcPlanField $step 'unseats') {
                    $of = ([string]$step.unit) -creplace 'Mount$', ''
                    if (($kinds[0] -cnotin @('fact','remove') -and -not ($kinds[0] -cin @('damage','kill') -and [string]$step.unit -clike '*Mount')) -or -not $ridden[$of] -or $held) { Fail "$where unseats no ridden pair at rest." }
                    $ridden[$of] = $false
                }
                # A companion feature given to a rider who has no companion (after a Fighter retraining): the game's own AddPet makes
                # the pet and the engine names it. A fact that brings none leaves the name unknown to the engine, which then refuses it.
                if ($kinds[0] -ceq 'fact' -and $riders -ccontains [string]$step.unit -and $known -cnotcontains ([string]$step.unit + 'Mount')) { $known.Add([string]$step.unit + 'Mount') }
            }
            'wait' {
                $needs = switch -CaseSensitive ([string]$step.for) { 'ready' { 'unit' } 'turn' { 'unit' } 'seconds' { 'count' } 'round' { 'count' } 'idle' { 'unit','count' } 'pause' { 'count' } 'fact' { 'unit','fact' } 'condition' { 'unit','condition' } 'combat' { @() } 'event' { 'event' } default { Fail "$where waits for nothing known." } }
                foreach ($key in @($needs)) { if ($null -eq (Get-KmcPlanField $step $key)) { Fail "$where needs $key." } }
                $since = Get-KmcPlanField $step 'since'
                if ($null -ne $since -and ([string]$step.for -cne 'event' -or $since -ceq $step.id -or -not $ids.ContainsKey([string]$since))) { Fail "$where counts from no earlier step." }
                if ([string]$step.for -ceq 'event' -and [string]$step.event -cnotin $script:KmcPlanEventKinds) { Fail "$where waits for an unknown event." }
            }
            'levelUp' {
                # A Druid or Ranger of the plan takes his first level of Cavalier and continues the companion of his own class.
                $continues = $null -ne $step.PSObject.Properties['class'] -and $step.class -is [string] -and $step.class -ceq 'Cavalier'
                if ($continues) {
                    if (-not $owned[[string]$step.actor] -or $Plan.name -cnotmatch '^(chosen-.*|barding-classes)$' -or $step.to -ne $level[[string]$step.actor] + 1 -or $null -ne (Get-KmcPlanField $step 'choices') -or
                        [string](Get-KmcPlanField $step 'order') -cnotin @('Sword','Lion','Cockatrice','Shroud','Flame') -or [string](Get-KmcPlanField $step 'mount') -cne 'Continue') { Fail "$where continues no companion of another class." }
                    $owned[[string]$step.actor] = $false
                }
                elseif ($null -ne (Get-KmcPlanField $step 'order') -or $null -ne (Get-KmcPlanField $step 'mount')) { Fail "$where chooses an order or an animal at a later level." }
                if (-not $continues -and ($Plan.name -ceq 'bond-after' -or $null -ne $step.PSObject.Properties['class']) -and
                    ($Plan.name -cnotin 'bond-after','barding-classes' -or $step.id -cne 'divine' -or $step.actor -cne 'rider' -or
                     $null -eq $step.PSObject.Properties['class'] -or $step.class -isnot [string] -or $step.class -cne 'Paladin' -or
                     $level.rider -ne 1 -or !(Test-KmcPlanInteger $step.to) -or $step.to -ne 8)) {
                    Fail "$where cannot take another class."
                }
                if ($step.to -le $level[[string]$step.actor] -or $step.to -gt 20) { Fail "$where does not raise the level." }
                $level[[string]$step.actor] = [int]$step.to; Choices (Get-KmcPlanField $step 'choices') "$where choices"
            }
            'bench' {
                if ($Plan.name -cne 'bond-after' -or $step.id -cne 'roster' -or $step.actor -cne 'rider' -or
                    $level.rider -ne 8 -or $ridden['rider'] -or $turns -or $live.Count) { Fail "$where cannot bench this actor." }
            }
            'retrain' {
                if ([string]$step.class -cnotin @('Fighter','Cavalier','Druid','Ranger')) { Fail "$where class." }
                $owned[[string]$step.actor] = [string]$step.class -cin 'Druid','Ranger'
                if ([string]$step.class -ceq 'Cavalier') { Build $step $where (Get-KmcPlanField $Plan.actors.([string]$step.actor) 'race'); if ($null -ne (Get-KmcPlanField $step 'race')) { Fail "$where cannot change the race." }; if ($known -cnotcontains ([string]$step.actor + 'Mount')) { $known.Add([string]$step.actor + 'Mount') } }
                elseif ([string]$step.class -ceq 'Fighter') {
                    foreach ($key in 'archetype','order','mount','race') { if ($null -ne $step.PSObject.Properties[$key]) { Fail "$where has no use for $key." } }
                    [void]$known.Remove([string]$step.actor + 'Mount')
                }
                else {
                    # A Druid (level 1) or Ranger (level 4) takes one companion by the class's own bond and list, and nothing else decides about it.
                    $choices = Get-KmcPlanField $step 'choices'; Choices $choices "$where choices"
                    foreach ($key in 'archetype','order','mount','race') { if ($null -ne (Get-KmcPlanField $step $key)) { Fail "$where has no use for $key." } }
                    $bond, $list, $at = $(if ([string]$step.class -ceq 'Druid') { '3830f3630a33eba49b60f511b4c8f2a8','571f8434d98560c43935e132df65fe76','1' } else { 'b705c5184a96a84428eeb35ae2517a14','ee63330662126374e8785cc901941ac7','4' })
                    $taken = Get-KmcPlanField $choices $at
                    if ([string](Get-KmcPlanField $taken $bond) -cne $list -or $null -eq (Get-KmcPlanField $taken $list) -or [int]$at -gt $level[[string]$step.actor]) { Fail "$where takes no companion at level $at." }
                }
            }
            'observe' { if ($null -ne (Get-KmcPlanField $step 'rules') -and ($null -ne (Get-KmcPlanField $step 'seat') -or @($step.units).Count -ne 1 -or -not $ridden[[string]@($step.units)[0]] -or $known -cnotcontains [string]$step.rules)) { Fail "$where measures the point of one mounted rider against the body of one known unit." }
                if ($null -ne (Get-KmcPlanField $step 'seat') -and [string]$step.seat -cnotmatch '^[a-z0-9]+(-[a-z0-9]+){0,5}$') { Fail "$where names its seat renders wrongly." }; if ($step.units -isnot [array] -or @($step.units | Where-Object { $known -cnotcontains [string]$_ }).Count) { Fail "$where observes an unknown unit." }; if (($null -eq (Get-KmcPlanField $step 'actor')) -ne ($null -eq (Get-KmcPlanField $step 'ability'))) { Fail "$where asks an ability without its actor." } }
        }
        foreach ($dice in @(Get-KmcPlanField $step 'dice')) {
            if ($null -eq $dice) { continue }
            Names $dice @('unit','roll','die','values') @() "$where dice"
            if ([string]$dice.unit -cne '*' -and $known -cnotcontains [string]$dice.unit) { Fail "$where rolls for the unknown unit $($dice.unit)." }
            if ([string]$dice.roll -cnotmatch '^(\*|attack|confirm|parry|chance|save|maneuver|initiative|damage|skill|dice|none|Rule[A-Za-z0-9]+)$' -or [string]$dice.die -cnotmatch '^([1-9]\d?)d(2|3|4|6|8|10|12|20|100)$' -or
                $dice.values -isnot [array] -or $dice.values.Count -eq 0 -or @($dice.values | Where-Object { -not (Test-KmcPlanInteger $_) -or $_ -lt [int]$Matches[1] -or $_ -gt [int]$Matches[1] * [int]$Matches[2] }).Count) { Fail "$where declares impossible dice." }
        }
    }
    if ($held) { Fail "it never stops the held order of $held." }
    if ($far) { Fail 'its last travel does not lead home.' }
    if ($veiled) { Fail 'it never draws armor again.' }; if ($watched) { Fail 'it never tells what it watched.' }
    if (([string]$Plan.name -cmatch $script:KmcBearBoarSavePlanPattern) -and -not $saved) { Fail 'a plan named bearboar-<animal>-save... or dwarf-horse-save ends in the step save.' }
}

# ---- the generic reader

function Assert-KmcPlanEqual($Actual, $Expected, [string]$What) {
    $same = if ($Expected -is [bool]) { $Actual -is [bool] -and $Actual -eq $Expected }
        elseif (Test-KmcPlanNumber $Expected) { (Test-KmcPlanNumber $Actual) -and [Math]::Abs([double]$Actual - [double]$Expected) -lt 0.0005 }
        elseif ($null -eq $Expected) { $null -eq $Actual } else { $Actual -is [string] -and $Actual -ceq [string]$Expected }
    if (-not $same) { throw "$What is '$Actual', not '$Expected'." }
}
function Assert-KmcPlanTrue([bool]$Condition, [string]$What) { if (-not $Condition) { throw $What } }
# The value used: a plain die, or the first entry of a native reroll's list.
# A creature that looks for somebody who hides throws one die and keeps it until it notices (RuleCachedPerceptionCheck): the later checks show that die again. By the number of the event.
# Its own first throw must stand before the check: one die, thrown by the same creature, for this very rule, a plain number from 1 to 20, and for Perception.
function Get-KmcPlanRecalled($Events) {
    $kept = @{}; $recalled = @{}
    foreach ($e in @($Events | Where-Object { $_.k -ceq 'skill' -and [string](Get-KmcPlanField $_ 'source') -ceq 'RuleCachedPerceptionCheck' -and [string](Get-KmcPlanField $_ 'stat') -ceq 'SkillPerception' -and (Test-KmcPlanInteger $_.d20) } | Sort-Object { [int]$_.n })) {
        $own = @($Events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $e.id -and $_.die -eq 20 -and (Get-KmcPlanField $_ 'rolls') -eq 1 -and $_.roll -ceq 'skill' -and [int]$_.n -lt [int]$e.n -and [string]$_.by -ceq [string]$e.by -and (Test-KmcPlanInteger $_.value) -and $_.value -in 1..20 }); $who = [string]$e.by
        # Whatever was thrown for this check itself, two dice too, is no look with an earlier die.
        $any = @($Events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $e.id }).Count
        if ($own.Count -eq 1 -and $own[0].value -eq $e.d20) { $kept[$who] = $own[0].value } elseif ($any) { $kept.Remove($who) } elseif ($kept.ContainsKey($who) -and $kept[$who] -eq $e.d20) { $recalled[[int]$e.n] = $true }
        if ($e.passed) { $kept.Remove($who) }
    }
    return $recalled
}
function Get-KmcPlanDie($Roll) { if ($Roll -is [array]) { return [int]$Roll[0] }; return [int]$Roll }
# The native name part of a "name:guid" identity.
function Get-KmcPlanGuid([string]$Identity) { return $Identity.Substring($Identity.LastIndexOf(':') + 1) }

# A live AddPet and its ownership claim must both point to the same physical horse.
# Read tuple members directly. Joining untyped elements loses array and numeric boundaries.
function Test-KmcLionSource($Live,$Source,$Rider,$Horse,[switch]$Minimal) {
    if ($Live -is [array] -or $Live.unit -isnot [string] -or $Live.unit -cne $Rider -or
        $Live.pet -isnot [string] -or $Live.pet -cne $Horse -or !(Test-KmcPlanInteger $Source) -or $Source -lt 1 -or
        $Live.sources -isnot [array] -or $Live.sources.Count -ne 1 -or $Live.sources[0] -isnot [array] -or $Live.sources[0].Count -ne 4 -or
        $Live.claims -isnot [array]) { return $false }
    $grant = $Live.sources[0]
    $matchesSource = (Test-KmcPlanInteger $grant[0]) -and $grant[0] -eq $Source -and
        $grant[1] -is [string] -and $grant[1] -ceq 'b9cfcda10883b8e6a33f85f7ba829127' -and
        $grant[2] -is [string] -and $grant[2] -ceq '4016c7db400ab721ff125aef9e65e202' -and
        $grant[3] -is [string] -and $grant[3] -ceq $Horse
    if (!$matchesSource) { return $false }
    # Owner() records a row for every CavalierPetBenefit component, even without a claim: what the stock companion choice gives (one more beside Call of the Wild), then the light
    # armor every Cavalier's mount is trained in.
    $wanted = @($(if (!$Minimal) { 'cd7b831693c0f3947b019321c0510915' }), '6d3728d4e9c9898458fe5e9532951132' | Where-Object { $_ })
    if ($Live.claims.Count -ne $wanted.Count) { return $false }
    for ($i = 0; $i -lt $wanted.Count; $i++) {
        $claim = $Live.claims[$i]
        if ($claim -isnot [array] -or $claim.Count -ne 2 -or $claim[0] -isnot [string] -or $claim[0] -cne $wanted[$i] -or $claim[1] -isnot [string] -or $claim[1] -cne $Horse) { return $false }
    }
    return $true
}
function Test-KmcLionHorse($Animal,$Reference,$Rider,$Horse) {
    return $Animal -isnot [array] -and $Animal.id -is [string] -and $Animal.id -ceq $Horse -and
        (Test-KmcPlanInteger $Reference) -and $Reference -gt 0 -and (Test-KmcPlanInteger $Animal.ref) -and $Animal.ref -eq $Reference -and
        $Animal.type -is [string] -and $Animal.type -ceq '4016c7db400ab721ff125aef9e65e202' -and
        $Animal.master -is [string] -and $Animal.master -ceq $Rider -and $Animal.inState -is [bool] -and $Animal.inState -and
        $Animal.destroyed -is [bool] -and !$Animal.destroyed -and $Animal.pendingDestroy -is [bool] -and !$Animal.pendingDestroy
}

# The Bear's own Rend (RendFeature of AnimalCompanionUpgradeBear: 1d6 Physical and its strength): when the second claw of one full attack hits the target the first has hit, the game deals one more delivery under that second
# attack's rule, with no roll and no weapon of its own, after both hits. (Its bonus is not known here: the arithmetic check takes the recorded one.) Exactly that and nothing else is a delivery without an attack of its own.
function Test-KmcPlanRend($Run, $Deal) {
    if ($Deal.attack -ne 0 -or $Deal.roll -ne 0 -or [string]$Deal.source -cne 'RuleAttackWithWeapon') { return $false }
    $calc = @($Run.events | Where-Object { $_.k -ceq 'calc' -and $_.id -eq $Deal.calc -and $_.deal -eq $Deal.id -and $_.by -ceq $Deal.by -and $_.to -ceq $Deal.to })
    if ($calc.Count -ne 1 -or @($calc[0].chunks).Count -ne 1 -or $calc[0].chunks[0].weapon -ne $false -or $calc[0].chunks[0].precision -ne $false) { return $false }
    if ([string]$calc[0].chunks[0].dice -cne '1d6' -or [string]$calc[0].chunks[0].type -cne 'Physical' -or $calc[0].step -cne $Deal.step -or -not ([int]$calc[0].n -lt [int]$Deal.n)) { return $false }
    $unit = Get-KmcPlanField $Run.units ([string]$Deal.by); if ($null -eq $unit -or (Get-KmcPlanGuid ([string]$unit.blueprint)) -cne 'a207eff7953731b44acf1a3fa4354c2d') { return $false }
    $second = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $Deal.parent })
    if ($second.Count -ne 1) { return $false }
    $second = $second[0]
    # The claws of that one order which hit this target, up to and with the second one.
    $claws = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.order -eq $second.order -and $_.by -ceq $Deal.by -and $_.to -ceq $Deal.to -and $_.step -ceq $Deal.step -and $_.full -eq $true -and
        [string]$_.category -ceq 'Claw' -and $_.number -le $second.number } | Where-Object { $row = $_; @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $row.roll -and $_.attack -eq $row.id -and $_.by -ceq $row.by -and $_.to -ceq $row.to -and $_.step -ceq $Deal.step -and [int]$_.n -lt [int]$calc[0].n -and $_.hit -eq $true }).Count -eq 1 })
    if ($claws.Count -ne 2 -or $claws[1].id -ne $second.id -or $claws[0].id -eq $claws[1].id -or $claws[0].roll -eq $claws[1].roll) { return $false }
    return @($Run.events | Where-Object { $_.k -ceq 'deal' -and -not $_.fake -and $_.attack -eq 0 -and $_.parent -eq $second.id }).Count -eq 1
}
# Every delivered damage recomputed from its own dice, bonuses and multipliers (RuleCalculateDamage, RuleDealDamage 2.1.7b).
# A companion on foot that an enemy is ordered to bring down strikes back by the game's own judgement until it falls, in real time. It, at that enemy, before it is down, and nobody else.
function Test-KmcPlanFightsBack($Run, $Want, $Attack) {
    if (@($Run.events | Where-Object { $_.k -ceq 'life' -and $_.step -ceq $Attack.step -and [string]$_.unit -ceq [string]$Attack.by -and [string]$_.state -cne 'Conscious' -and [int]$_.n -lt [int]$Attack.n }).Count) { return $false }
    return $Want.do -ceq 'attack' -and $null -ne (Get-KmcPlanField $Want 'fells') -and [string]$Want.actor -clike 't-*' -and [string]$Attack.by -ceq [string]$Want.target -and [string]$Attack.to -ceq [string]$Want.actor
}
# With "crits on the party" set to weak, an enemy's critical on a member of the party multiplies the dice and not a bonus that adds (RuleCalculateDamage.CountDamageValue).
# The trace does not name the setting; it is one for the whole run, so every such blow has to be reckoned the same way: $Crits holds the first one's, and who the plan's hostiles are.
function Assert-KmcPlanDelivery($Run, $Deal, [hashtable]$Crits = @{ foes = @() }) {
    $calc = @($Run.events | Where-Object { $_.k -ceq 'calc' -and $_.id -eq $Deal.calc -and $_.deal -eq $Deal.id })
    if ($calc.Count -ne 1 -or $calc[0].chunks -isnot [array] -or $calc[0].chunks.Count -eq 0) { throw "delivery $($Deal.n) has no single calculation." }
    if ($calc[0].to -cne $Deal.to -or $calc[0].by -cne $Deal.by -or $calc[0].step -cne $Deal.step) { throw "delivery $($Deal.n) is not its own calculation's." }
    $dice = @($Run.events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $calc[0].id -and $_.roll -ceq 'damage' }); $next = 0; $total = 0; $without = 0
    foreach ($chunk in $calc[0].chunks) {
        $times = if ($null -eq $chunk.critical) { 1 } else { [int]$chunk.critical }
        $sum = 0
        if ([string]$chunk.dice -cmatch '^(\d+)d(\d+)$' -or [string]$chunk.dice -cmatch '^(1)$') {
            $rolls = [int]$Matches[1]; $sides = if ($Matches.Count -gt 2) { [int]$Matches[2] } else { 1 }
            if ($chunk.maximized) { $sum = $rolls * $sides * $times }
            elseif ($null -eq $chunk.preRolled) {
                for ($i = 0; $i -lt $times; $i++) {
                    if ($next -ge $dice.Count -or $dice[$next].rolls -ne $rolls -or $dice[$next].die -ne $sides) { throw "delivery $($Deal.n) did not roll $($chunk.dice) $times time(s)." }
                    $sum += [int]$dice[$next].value; $next++
                }
            }
        }
        $f = @($chunk.factors | ForEach-Object { [double]$_ })
        $adds = $times
        # The two numbers a chunk shows, if its bonuses (the one on the weapon and the one against this target) count so many times.
        $sums = { param([int]$Adds)
            $value = if ($null -ne $chunk.preRolled) { [double]$chunk.preRolled } else { ($sum + [int]$chunk.bonus * $Adds) * $f[0] }
            $whole = [Math]::Max(1.0, ($value + [int]$chunk.bonusTarget * $Adds * $f[0]) * $f[3]) * $f[1] * $f[2]
            return @([Math]::Truncate($value), [Math]::Max(1, [Math]::Floor($whole))) }
        if ($times -gt 1 -and $Crits.foes -ccontains [string]$Deal.by -and $Run.party -ccontains [string]$Deal.to -and [int]$chunk.bonus + [int]$chunk.bonusTarget -ge 0) {
            # Where both ways give the same numbers (nothing to add, or lost in the rounding) the chunk says nothing about the setting.
            $weak = & $sums 1; $full = & $sums $times
            if ($weak[0] -ne $full[0] -or $weak[1] -ne $full[1]) {
                $how = $(if ($chunk.rolled -eq $weak[0] -and $chunk.before -eq $weak[1]) { 'weak' } else { 'normal' }); if (-not $Crits.ContainsKey('how')) { $Crits.how = $how }
                if ($Crits.how -cne $how) { throw "delivery $($Deal.n) reckons a critical on the party in another way than the one before it." }
                if ($how -ceq 'weak') { $adds = 1 }
            }
        }
        $due = & $sums $adds
        Assert-KmcPlanEqual $chunk.rolled $due[0] "delivery $($Deal.n) rolled $($chunk.dice)"
        Assert-KmcPlanEqual $chunk.before $due[1] "delivery $($Deal.n) before reduction"
        Assert-KmcPlanEqual $chunk.after $(if ($chunk.immune) { 0 } else { [Math]::Max(0, [int]$chunk.before - [int]$chunk.reduction) }) "delivery $($Deal.n) after reduction"
        $total += [int]$chunk.after; $without += [int]$chunk.before
    }
    if ($next -ne $dice.Count) { throw "delivery $($Deal.n) rolled dice no chunk explains." }
    Assert-KmcPlanEqual $Deal.withoutReduction $without "delivery $($Deal.n) total before reduction"
    Assert-KmcPlanEqual $Deal.beforeDifficulty $total "delivery $($Deal.n) total"
    if ($Run.party -ccontains [string]$Deal.by) { Assert-KmcPlanEqual $Deal.damage $total "delivery $($Deal.n) delivered" }
}

# The fall of a rider whose mount went down (Integration/MountedRiderFallService.cs): one 1d6 of the unit to itself, after its own failed Mobility check
# against DC 15 in the same step, and one only for that check. No attack and no weapon. The mount went down in
# the very frame of the check: prone, unconscious or dead (the game reports the latter two just after it).
function Test-KmcPlanFall($Run, $Deal) {
    if ($Deal.attack -ne 0 -or $Deal.roll -ne 0 -or $Deal.fake -ne $false -or [string]::IsNullOrEmpty([string]$Deal.by) -or [string]$Deal.by -cne [string]$Deal.to) { return $false }
    $calc = @($Run.events | Where-Object { $_.k -ceq 'calc' -and $_.id -eq $Deal.calc -and $_.deal -eq $Deal.id -and $_.by -ceq $Deal.by -and $_.to -ceq $Deal.to -and $_.step -ceq $Deal.step })
    if ($calc.Count -ne 1 -or @($calc[0].chunks).Count -ne 1 -or $calc[0].chunks[0].weapon -ne $false -or $calc[0].chunks[0].precision -ne $false -or [string]$calc[0].chunks[0].dice -cne '1d6' -or [string]$calc[0].chunks[0].type -cne 'Physical') { return $false }
    $checks = @($Run.events | Where-Object { $_.k -ceq 'skill' -and $_.by -ceq $Deal.by -and $_.step -ceq $Deal.step -and [string]$_.stat -ceq 'SkillMobility' -and $_.dc -eq 15 })
    if ([string]$Deal.by -cne 'rider') { return $false }
    if ($checks.Count -eq 1 -and @($Run.events | Where-Object { $_.step -ceq $Deal.step -and (Get-KmcPlanField $_ 'unit') -ceq 'riderMount' -and $null -ne (Get-KmcPlanField $_ 'f') -and $_.f -eq (Get-KmcPlanField $checks[0] 'f') -and
        ($_.k -ceq 'prone' -or ($_.k -ceq 'life' -and [string](Get-KmcPlanField $_ 'state') -cin @('Unconscious','Dead'))) }).Count -eq 0) { return $false }
    if ($checks.Count -ne 1 -or $checks[0].passed -isnot [bool] -or $checks[0].passed -or -not ([int]$checks[0].n -lt [int]$calc[0].n) -or -not ([int]$calc[0].n -lt [int]$Deal.n)) { return $false }
    return @($Run.events | Where-Object { $_.k -ceq 'deal' -and $_.by -ceq $Deal.by -and $_.to -ceq $Deal.to -and $_.step -ceq $Deal.step }).Count -eq 1
}
# A spell that needs an attack roll and no weapon: its damage arrives with the projectile, up to some steps after the cast, and names that roll. The roll hit,
# is of the same two units, belongs to a cast the plan ordered with this very ability at this very target, and has no other delivery.
function Test-KmcPlanSpellHit($Run, $Deal) {
    if ($Deal.attack -ne 0 -or $Deal.roll -eq 0 -or $Deal.fake -ne $false) { return $false }
    $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $Deal.roll }); if ($roll.Count -ne 1) { return $false }; $roll = $roll[0]
    if ($roll.hit -ne $true -or $roll.attack -ne 0 -or $roll.by -cne $Deal.by -or $roll.to -cne $Deal.to -or -not ([int]$roll.n -lt [int]$Deal.n)) { return $false }
    if (@($Run.events | Where-Object { $_.k -ceq 'deal' -and $_.roll -eq $Deal.roll }).Count -ne 1) { return $false }
    $cast = @($Run.plan.steps | Where-Object { $_.id -ceq $roll.step -and $_.do -ceq 'cast' -and $_.actor -ceq $Deal.by -and $_.target -ceq $Deal.to -and [string]$Deal.source -clike "*:$($_.ability)" })
    $used = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.step -ceq $roll.step -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitUseAbility' -and $_.unit -ceq $Deal.by -and $_.to -ceq $Deal.to -and $_.ability -ceq $Deal.source })
    $calc = @($Run.events | Where-Object { $_.k -ceq 'calc' -and $_.id -eq $Deal.calc -and $_.deal -eq $Deal.id -and $_.by -ceq $Deal.by -and $_.to -ceq $Deal.to })
    return $cast.Count -eq 1 -and $used.Count -eq 1 -and $calc.Count -eq 1 -and @($calc[0].chunks | Where-Object { $_.weapon -ne $false }).Count -eq 0
}
# Who shot in the crowd a measured window adds (crowd): none of the plan's own people, in such a window alone. The trace knows each by the identity the game gave him.
function Get-KmcPlanCrowd($Run) {
    $windows = @($Run.plan.steps | Where-Object { $_.do -ceq 'measure' -and $null -ne (Get-KmcPlanField $_ 'crowd') }); if (-not $windows.Count) { return }
    foreach ($window in $windows) {
        $who = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $window.id -and [string]$_.by -cmatch '^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$' } | ForEach-Object { [string]$_.by } | Sort-Object -Unique -CaseSensitive)
        if ($who.Count -gt [int]$window.crowd) { throw "In $($window.id) $($who.Count) strangers struck, and its crowd is of $($window.crowd)." }
        $who
    }
}
# An arrow of that crowd: its shot is in the trace before it lands, and so cannot name its damage. The damage names the shot and its roll, which hit, in the same window, and no other damage does.
function Test-KmcPlanCrowdArrow($Run, $Deal, [string[]]$Crowd) {
    if ($Crowd -cnotcontains [string]$Deal.by -or $Deal.fake -ne $false -or $Deal.attack -eq 0 -or $Deal.roll -eq 0) { return $false }
    $shot = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $Deal.attack }); $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $Deal.roll }); if ($shot.Count -ne 1 -or $roll.Count -ne 1) { return $false }
    $shot = $shot[0]; $roll = $roll[0]
    if ($shot.by -cne $Deal.by -or $shot.to -cne $Deal.to -or $shot.roll -ne $Deal.roll -or $roll.by -cne $Deal.by -or $roll.to -cne $Deal.to -or $roll.attack -ne $Deal.attack -or $roll.hit -ne $true) { return $false }
    if ((Get-KmcPlanField $shot 'deal') -or [string]$shot.category -cnotin @('Longbow','Shortbow') -or -not ([int]$roll.n -lt [int]$shot.n) -or -not ([int]$shot.n -lt [int]$Deal.n)) { return $false }
    if (@($Run.plan.steps | Where-Object { $_.id -ceq $shot.step -and $_.do -ceq 'measure' -and $null -ne (Get-KmcPlanField $_ 'crowd') }).Count -ne 1) { return $false }
    return @($Run.events | Where-Object { $_.k -ceq 'deal' -and ($_.attack -eq $Deal.attack -or $_.roll -eq $Deal.roll) }).Count -eq 1
}
# Every attack roll, save and maneuver recomputed from its own die, bonus and defense.
function Assert-KmcPlanRoll($Run, $Event) {
    $what = "$($Event.k) $($Event.n)"; $die = Get-KmcPlanDie $Event.d20
    switch -CaseSensitive ([string]$Event.k) {
        'roll' {
            if ($null -ne $Event.auto -or [string]$Event.result -cin @('MirrorImage','Parried','Concealment')) { return }
            $hit = $die -eq 20 -or ($die -gt 1 -and $die + [int]$Event.bonus -ge [int]$Event.ac)
            Assert-KmcPlanEqual $Event.hit $hit "$what hit"
            if ($Run.party -ccontains [string]$Event.to) { return }
            Assert-KmcPlanEqual $Event.threat ($hit -and -not $Event.immuneCritical -and $die -ge [int]$Event.edge) "$what threat"
            # A native automatic confirmation shows a 20 that nobody rolled.
            if ((Get-KmcPlanField $Event 'autoConfirm')) { if ($Event.threat) { Assert-KmcPlanEqual (Get-KmcPlanDie $Event.confirmRoll) 20 "$what automatic confirmation" } }
            $confirmed = $Event.threat -and ((Get-KmcPlanField $Event 'autoConfirm') -or (Get-KmcPlanDie $Event.confirmRoll) + [int]$Event.bonus + [int]$Event.confirmBonus -ge [int]$Event.confirmAC)
            # Call of the Wild rewrites the native decision by the tabletop rule: a rolled natural 1 never confirms and a natural 20 always does.
            # The engine records which methods rewrite the native roll; without that record the native sum alone decides.
            $natural = @(Get-KmcPlanField $Event 'rewriters') -ccontains 'CallOfTheWild.RuleAttackRoll_OnTrigger::Transpiler'
            if ($natural -and $Event.threat -and !(Get-KmcPlanField $Event 'autoConfirm') -and (Get-KmcPlanDie $Event.confirmRoll) -in 1,20) { $confirmed = (Get-KmcPlanDie $Event.confirmRoll) -eq 20 }
            if ([int]$Event.fortification[0] -eq 0) { Assert-KmcPlanEqual $Event.confirmed ([bool]$confirmed) "$what confirmation" }
        }
        'save' {
            if ($Event.auto -or $die -eq 0) { return }
            $total = $die + [int]$Event.stat
            if ($total -lt [int]$Event.dc -and $die -ne 1 -and $total + [int]$Event.bonus -ge [int]$Event.dc) { $total += [int]$Event.bonus }
            Assert-KmcPlanEqual $Event.total $total "$what total"; Assert-KmcPlanEqual $Event.passed ($die -eq 20 -or ($die -gt 1 -and $total -ge [int]$Event.dc)) "$what outcome"
        }
        'maneuver' { if ($die -ne 0) { Assert-KmcPlanEqual $Event.success ($die + [int]$Event.cmb -ge [int]$Event.cmd) "$what outcome" } }
    }
}

# ---- what a plan's own assertions use

function Get-KmcPlanRow($Run, [string]$Step) {
    $row = @($Run.steps | Where-Object { $_.id -ceq $Step })
    if ($row.Count -ne 1) { throw "No single step $Step." }
    return $row[0]
}
function Get-KmcPlanEvents($Run, [string]$Step, [string]$Kind, [hashtable]$With = @{}) {
    [void](Get-KmcPlanRow $Run $Step)
    return @($Run.events | Where-Object { $e = $_; $e.step -ceq $Step -and $e.k -ceq $Kind -and @($With.Keys | Where-Object { $v = Get-KmcPlanField $e $_; $null -eq $v -or $v -cne $With[$_] }).Count -eq 0 })
}
function Get-KmcPlanState($Run, [string]$Step, [string]$Unit, [switch]$Before) {
    $row = Get-KmcPlanRow $Run $Step
    $all = if ($Before) { $row.before } else { @($row.after) + @(Get-KmcPlanField $row.result 'units') }
    $state = @($all | Where-Object { $null -ne $_ -and $_.unit -ceq $Unit })
    if ($state.Count -eq 0) { throw "Step $Step holds no state of $Unit." }
    return $state[$state.Count - 1]
}

# Whether a mount step is meant to end with its rider mounted: not one whose companion loses its size, unless its reader is told so by the trace.
# The unit a named animal was at that step: the hire's own one, unless a later retraining took it away.
function Get-KmcPlanClicked($Plan, $Run, $P, [string]$Named, [int]$At) {
    $rider = $Named -creplace 'Mount$', ''
    for ($k = $At + 1; $k -lt $Plan.steps.Count; $k++) { if ($Plan.steps[$k].do -ceq 'retrain' -and $Plan.steps[$k].actor -ceq $rider) { return [string]@($Run.steps[$k].result.mount)[0] } }
    return [string]$P.units.$Named.id
}
# The plan's own assertions: every declared case exactly once and in the plan's order, and nothing undeclared.
function Assert-KmcPlanCases([string[]]$Ran, [string[]]$Declared) {
    if ($Ran.Count -eq 0 -or ($Ran -join '|') -cne ($Declared -join '|')) { throw "the assertions ran $($Ran.Count) case(s), not exactly the $($Declared.Count) the plan declares in order." }
}
# Refused at the click: one refusal counted and nothing else, no order, nobody mounted, and neither has less of his actions than before.
function Assert-KmcPlanRefusedMount($Row, $Want, [string]$Clicked) {
    $r = $Row.result; $t = Get-KmcPlanField $r 'target'; $seatless = [bool](Get-KmcPlanField $Want 'seatless')
    # Only a step the plan declares seatless: the owner of an animal the mod has no seat for has no Mount control at all. There is nothing to click, so nothing is refused either.
    # Everybody else has the control, and the click reaches the game's own refusal. Records of before the target was written down say nothing of either.
    if ($seatless -and ($null -eq $t -or $t.offered -ne $false -or $t.ownReady -ne $false -or $null -ne $t.supported)) { throw "$($Row.id) is declared without a seat, and the companion has one or Mount was offered." }
    if (-not $seatless -and $null -ne $t -and $t.offered -ne $true) { throw "$($Row.id) had no Mount control to click." }
    if ($null -ne (Get-KmcPlanField $Want 'target') -and [string](Get-KmcPlanField $t 'id') -cne $Clicked) { throw "$($Row.id) clicked another animal than the plan names." }
    foreach ($field in 'clicked','ordered','mounted') { if ((Get-KmcPlanField $r $field) -isnot [bool] -or $r.$field) { throw "$($Row.id) was not refused at the click ($field)." } }
    foreach ($field in 'shells','bindings','requests','accepted','rejected','refused') { Assert-KmcPlanEqual $r.counted.$field ([int]($field -ceq 'refused' -and -not $seatless)) "$($Row.id) native count of $field" }
    foreach ($unit in 'rider','mount') {
        $had = @($r.had.$unit); $has = @($r.has.$unit); if ($had.Count -ne 3 -or $has.Count -ne 3) { throw "$($Row.id) does not say what its $unit had left." }
        for ($k = 0; $k -lt 3; $k++) { if (-not (Test-KmcPlanNumber $has[$k]) -or -not (Test-KmcPlanNumber $had[$k]) -or [double]$has[$k] -gt [double]$had[$k]) { throw "$($Row.id) took an action from the $unit." } }
    }
}
function Test-KmcPlanMounts($Step) { if (Get-KmcPlanField $Step 'refuse') { return $false }; return [bool](Get-KmcPlanField $Step 'traced') -or $null -eq (Get-KmcPlanField $Step 'loses') }
# Whether the actor of a step rides by the plan's own mount and dismount steps before it: what the record says about it is judged by this.
function Test-KmcPlanRidden($Plan, [string]$Step) {
    $ridden = @{}
    foreach ($s in $Plan.steps) {
        if ($s.id -ceq $Step) { return [bool]$ridden[[string]$s.actor] }
        if ($s.do -ceq 'mount') { if (Test-KmcPlanMounts $s) { $ridden[[string]$s.actor] = $true } } elseif ($s.do -ceq 'dismount') { $ridden[[string]$s.actor] = $false }
        elseif (Get-KmcPlanField $s 'unseats') { $ridden[([string]$(if ($s.do -ceq 'inject') { $s.unit } else { $s.target })) -creplace 'Mount$', ''] = $false }
    }
    throw "The plan has no step $Step."
}

# What the mount owed after one mounted charge: 'attack', the reason for none, or nothing for any other step.
function Get-KmcPlanFollow($Row, $Want) {
    $follow = Get-KmcPlanField $Want 'follow'; if ($null -eq $follow -or $follow -cne $script:KmcPlanByReach) { return $follow }
    $within = Get-KmcPlanField (Get-KmcPlanField $Row.result 'follow') 'within'; if ($within -isnot [bool]) { throw "$($Row.id) does not show how its mount's part ended." }
    if ($within) { return 'attack' }; return $script:KmcPlanOutOfReach
}
# The writers of the recorded runs in which a mount did not charge with its rider (until the owner's decision of 25 December 2026): their
# mount's strike is an ordinary one. Every other writer owes the mount its part.
$script:KmcPlanPlainMounts = @('611c7746d75fc6a620e3d59932ebf7dbc3936c52','f018ef07db97f583c8cb6d3f36d04a9091345089','f1b4e67b80bbe248a6b3d396d5be040e14df4e37','91996e7821cfce276790da6ca2614764b60176c2',
    '7698a9644fa2c842cb10a84a7afa75c7c809734d','610dd53d005d06d0537e303c52e553ead5db474e','5ec60e61bfa5646d11465e63f89c36d94f0d1791','39ecb7301c0a52ab19f75b6e3216b4a39842fcae',
    '54c9807b1437ce0b758bf336a9e9cb874741b906','fdcf311f7d496d9a60ce5472ca9a19d8e4beb555','1452ee68819eb88bbd00c4dd9e05560dd0bcb683','d293e27e957964ece0d6223b39f5bd9c0ead4568')
# The writers of the recorded runs whose charges do not show the mount's own attack plan (all before the mount's Pounce, 30 December 2026). Every other writer owes it.
$script:KmcPlanUnplannedMounts = $script:KmcPlanPlainMounts + @('1f26a68609d2994d1225f074f7b2a90c4ebb7547','77801c77c18b350536fd84cbbf246716ba1c84d7','c32bcc6ab63ccc869c11b031c3d7921c2205ca6d','da66481773a5d2b87c722a88c422f7124ea99856') + @(
    # Barding's own, 29 to 31 December 2026: made before Pounce was merged in.
    '11aac662ebf13a491110de93a28381ed166e0e89','18568ad1dd485ec73ef8c519eda8ed97ff04a1e6','1df116680193c27a73de477c811637d60fb69d37','20c080f0cd005765e9a84d3b5b31464f844a225f',
    '3ee0efae776ed9b59aa841abe9e2f51c43278154','54a480d3c074e0e3d5725b14eb307d87d91ea1a2','64ab4e50cd339fb54cfc8e7e9e2ff2a4aa6bd001','97c7236d0193c989272bf89cff0edf79c9011784',
    'ba4b408c7efb7fd5f0dd00e4a04e21a3b9337a88','c161678e002e24cee1915b890ac12f02dd8a2492','c39dfe8e84ef71fc694b758ebe742b1c440a8377','c8d9ea01b2e2cbe81333f3583b786d1fcdafb647',
    'ecb69b1a19f67cf633d257f04ea20d341d19eb6e','ef2715dfe5af42f0d383047e936efb539dc831db')
$script:KmcPlanPounce = '1a8149c09e0bdfc48a305ee6ac3729a8'
$script:KmcPlanChargeBuff = 'ChargeBuff:f36da144a379d534cad8e21667079066'
function Get-KmcPlanChargeRows($Rows) { return @($Rows | Where-Object { $null -ne $_ -and $_.s -ceq $script:KmcPlanChargeBuff }) }
# The mount's part in every roll of a run: +2, once and named by its rider's charge effect, on each charged strike and on no other roll of anybody;
# -2 to Armor Class, once and named by the same effect, on every roll against it while that effect lasts, and on no other roll. The game's own effect,
# which gives the rider the same two numbers as modifiers of his own, is never on a mount, except when the plan orders a companion on foot to charge by itself.
function Assert-KmcPlanMountCharges($Run) {
    $lives = @(foreach ($on in @($Run.events | Where-Object { $_.k -ceq 'buff+' -and $_.buff -ceq $script:KmcPlanChargeBuff })) {
        $want = @($Run.plan.steps | Where-Object { $_.id -ceq $on.step })
        if ([string]$on.unit -clike '*Mount') {
            if ($want.Count -ne 1 -or $want[0].do -cne 'charge' -or $want[0].actor -cne $on.unit) { throw "$($on.unit) holds the game's own charge effect in $($on.step)." }
            continue
        }
        if ($want.Count -ne 1 -or $want[0].do -cne 'charge' -or $want[0].actor -cne $on.unit -or !(Test-KmcPlanRidden $Run.plan $on.step)) { continue }
        $off = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $on.instance -and $_.n -gt $on.n })
        [pscustomobject]@{ mount = [string]$on.unit + 'Mount'; from = $on.n; to = $(if ($off.Count) { $off[0].n } else { [long]::MaxValue }) } })
    if (@($Run.events | Where-Object { $_.k -ceq 'maneuver' -and [string]$_.by -clike '*Mount' -and [string](Get-KmcPlanField $_ 'source') -clike 'CavalierMightyChargeFeature:*' }).Count) { throw 'A mount made the maneuver of its rider''s Mighty Charge.' }
    # A companion's own charge on foot is the game's alone: from its effect to the end of that effect nothing of the mount's part is owed.
    $alone = @(foreach ($on in @($Run.events | Where-Object { $_.k -ceq 'buff+' -and $_.buff -ceq $script:KmcPlanChargeBuff -and [string]$_.unit -clike '*Mount' })) {
        $off = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $on.instance -and $_.n -gt $on.n })
        [pscustomobject]@{ mount = [string]$on.unit; from = $on.n; to = $(if ($off.Count) { $off[0].n } else { [long]::MaxValue }) } })
    foreach ($roll in @($Run.events | Where-Object { $_.k -ceq 'roll' })) {
        $free = @($alone | Where-Object { $_.from -lt $roll.n -and $_.to -gt $roll.n } | ForEach-Object { $_.mount })
        $what = "The roll $($roll.n) of $($roll.by) against $($roll.to) in $($roll.step)"
        $bonus = @(Get-KmcPlanChargeRows $roll.sources); $owed = $roll.charge -and [string]$roll.by -clike '*Mount' -and $free -cnotcontains [string]$roll.by
        if ($bonus.Count -ne [int]$owed) { throw "$what holds the mount's charge bonus $($bonus.Count) times, not $([int]$owed)." }
        if ($owed) {
            if ($bonus[0].v -ne 2) { throw "$what holds $($bonus[0].v) for the mount's charge, not 2." }
            if (@(Get-KmcPlanChargeRows $roll.modifiers).Count -or @($roll.sources | Where-Object { [string]$_.s -clike 'CavalierChargeFeature:*' }).Count) { throw "$what holds a bonus of the rider's." }
        }
        if ($null -eq (Get-KmcPlanField $roll 'ac')) { continue }
        $cost = @(Get-KmcPlanChargeRows $roll.acSources); $due = [int](@($lives | Where-Object { $_.mount -ceq $roll.to -and $_.from -lt $roll.n -and $_.to -gt $roll.n }).Count -gt 0)
        if ($cost.Count -ne $due -or ($due -and $cost[0].v -ne -2)) { throw "$what holds the mount's charge penalty as '$(@($cost | ForEach-Object { $_.v }) -join ',')', not $(if ($due) { 'once -2' } else { 'none' })." }
        if ([string]$roll.to -clike '*Mount' -and $free -cnotcontains [string]$roll.to -and @(Get-KmcPlanChargeRows $roll.acModifiers).Count) { throw "$what holds the penalty of the game's own charge effect." }
    }
}
# Since the repair after 0.3.2 the recorded reach holds the 5 cm that rider and mount both have in a charge, and the record says so. An older one does not.
function Test-KmcPlanAllowance($Seen, [string]$Step, [string]$Measured = 'mount strike') {
    $allowance = Get-KmcPlanField $Seen 'allowance'; if ($null -eq $allowance) { return $false }
    if ([Math]::Abs([double]$allowance - 0.05) -gt 0.0001) { throw "$Step records an allowance of $allowance m, not 0.05." }
    # These records hold the game's own numbers unrounded; only the last digits of a sum may differ.
    $gap = [double]$Seen.distance; $edge = [double]$Seen.reach - [double]$allowance; $used = Get-KmcPlanField $Seen 'allowanceUsed'
    if ($used -isnot [bool] -or ([Math]::Abs($gap - $edge) -gt 0.000001 -and [Math]::Abs($gap - [double]$Seen.reach) -gt 0.000001 -and ($used -ne ($gap -gt $edge -and $gap -le [double]$Seen.reach) -or $Seen.within -ne ($gap -le [double]$Seen.reach)))) { throw "$Step ended at $gap m of $($Seen.reach) m and says of its allowance: $used." }
    if ([string]$Seen.strike -cne 'skipped' -and [string](Get-KmcPlanField $Seen 'measured') -cne $Measured) { throw "$Step does not measure the mount's own strike." }
    return $true
}
# The declared change in the middle of a charge happened once, in the frame that saw the named swing, and before the mount could begin what it was to decide.
function Assert-KmcPlanMeanwhile($Run, $Row, $Want) {
    $step = [string]$Row.id; $change = Get-KmcPlanField $Want 'meanwhile'; $did = Get-KmcPlanField $Row.result 'meanwhile'
    if ($null -eq $change) { if ($null -ne $did) { throw "$step changed something nobody declared." }; return $null }
    if ($did -isnot [pscustomobject] -or (Get-KmcPlanField $did 'done') -ne $true -or !(Test-KmcPlanInteger (Get-KmcPlanField $did 'event')) -or !(Test-KmcPlanInteger (Get-KmcPlanField $did 'seen')) -or $did.seen -ne $change.swings) { throw "The change in the middle of $step did not happen as declared: $(ConvertTo-Json $did -Compress)." }
    $swings = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $step -and $_.by -ceq $change.after -and -not $_.opportunity } | Sort-Object n)
    if ($swings.Count -lt $change.swings -or $swings[$change.swings - 1].n -gt $did.event -or ($swings.Count -gt $change.swings -and $swings[$change.swings].n -le $did.event)) { throw "The change in the middle of $step does not follow swing $($change.swings) of $($change.after)." }
    if ($change.after -cne [string]$Want.actor + 'Mount' -and @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.step -ceq $step -and $_.unit -ceq ([string]$Want.actor + 'Mount') -and $_.phase -ceq 'start' -and $_.type -ceq 'MountedPairAttackCommand' -and $_.n -le $did.event }).Count) { throw "The mount had begun its strike in $step before the change." }
    return $did
}
# The feature the game's own replan read when the mount's strike began, and the plan it made of it. Recordings of before this repair do not hold it.
function Get-KmcPlanStrikePlan($Acts, [string]$Step, [string]$Target) {
    $plans = @($Acts | ForEach-Object { Get-KmcPlanField $_ 'plan' } | Where-Object { $null -ne $_ }); if ($plans.Count -eq 0) { return $null }
    if ($plans.Count -ne @($Acts).Count) { throw "The mount's strike in $Step does not show its plan at each blow." }
    foreach ($p in $plans) {
        foreach ($field in 'pounce','feature','staggered','slot','full','single') { if ((Get-KmcPlanField $p $field) -isnot [bool]) { throw "The mount's strike in $Step does not show its $field." } }
        if (!(Test-KmcPlanInteger $p.count) -or $p.count -lt 1 -or $p.charged -cne $Target) { throw "The mount's strike in $Step was planned for $($p.count) blows against $($p.charged)." }
        if (-not $p.slot) { throw "The mount's strike in $Step did not hold its Standard slot when it began." }
        if ($p.pounce -ne ($p.feature -and -not $p.staggered)) { throw "The mount's strike in $Step decided on Pounce $($p.pounce) with the feature $($p.feature), staggered $($p.staggered)." }
        if ($p.full -ne $p.pounce -or $p.single -eq $p.pounce -or (-not $p.pounce -and $p.count -ne 1)) { throw "The mount's strike in $Step was planned as $($p.count) blows, full $($p.full), single $($p.single), with Pounce $($p.pounce)." }
        # The one weapon it was admitted with, and what the game's replan made of it, in the order of its blows.
        $weapons = @(Get-KmcPlanField $p 'weapons'); $admitted = @(Get-KmcPlanField $p 'admitted')
        if ($weapons.Count -ne $p.count -or $admitted.Count -ne 1 -or @(@($weapons) + @($admitted) | Where-Object { $_ -isnot [string] -or -not $_ }).Count -or $weapons -cnotcontains $admitted[0]) { throw "The mount's strike in $Step was admitted with $($admitted -join ', ') and planned with $($weapons -join ', ')." }
        if ((ConvertTo-Json $p -Compress) -cne (ConvertTo-Json $plans[0] -Compress)) { throw "The plan of the mount's strike in $Step changed between its blows." }
    }
    return $plans[0]
}
# One charge order of the mount. The rider's ability pays for the rider alone. Pounce adds swings to the mount's paid command.
function Assert-KmcPlanFollowThrough($Run, $Row, $Want) {
    $step = [string]$Row.id; $mount = [string]$Want.actor + 'Mount'; $follow = [string](Get-KmcPlanFollow $Row $Want); $seen = Get-KmcPlanField $Row.result 'follow'
    if ($seen -isnot [pscustomobject] -or (Get-KmcPlanField $seen 'strike') -isnot [string]) { throw "$step does not show how its mount's part ended." }
    # From where the charge ended: the bodies and the mount's own weapon, and the same answer from the numbers (rounding aside).
    $gap = Get-KmcPlanField $seen 'distance'; $reach = Get-KmcPlanField $seen 'reach'; $within = Get-KmcPlanField $seen 'within'
    if ($within -isnot [bool] -or @($gap,$reach | Where-Object { $_ -isnot [double] -and $_ -isnot [decimal] -and !(Test-KmcPlanInteger $_) }).Count -or $null -eq $gap -or $null -eq $reach -or $gap -le 0 -or $reach -le 0 -or
        ([Math]::Abs([double]$gap - [double]$reach) -gt 0.001 -and $within -ne ([double]$gap -le [double]$reach))) { throw "$step does not measure the mount's reach." }
    # The charge's own reach is measured by the mount's strike at the charged enemy. An attack carried to another one has its own numbers.
    [void](Test-KmcPlanAllowance $seen $step $(if ($follow -ceq $script:KmcPlanOther) { 'charge end' } else { 'mount strike' }))
    $change = Assert-KmcPlanMeanwhile $Run $Row $Want
    $early = $follow -cin @($script:KmcPlanCut, $script:KmcPlanOther, $script:KmcPlanFallen)
    if (-not $early -and $within -ne ($follow -ceq 'attack')) { throw "After $step the mount stood $gap m from the target and reaches $reach m, but the plan says: $follow." }
    $own = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $step -and $_.by -ceq $mount -and -not $_.opportunity })
    if ($follow -ceq $script:KmcPlanOther) { Assert-KmcPlanOtherStrike $Run $Row $Want $mount $own $change; return }
    if ($follow -ceq $script:KmcPlanFallen) {
        Assert-KmcPlanSkippedDebt $Run $step $mount $change
    }
    if ($follow -cnotin @('attack', $script:KmcPlanCut)) {
        if ($own.Count) { throw "$mount attacked after $step although the plan says: $follow." }
        if ($seen.strike -cne 'skipped' -or $seen.reason -cne $follow) { throw "The mount's part of $step ended as '$($seen.strike)', '$($seen.reason)'." }
        return
    }
    $pounce = Get-KmcPlanField $Row.result 'mountPounce'
    if ($null -ne $pounce -and $pounce -isnot [bool]) { throw "$step has an invalid Pounce observation." }
    $order = Get-KmcPlanField $Row.result 'alsoOrder'
    # What the mount had when its strike began decides, not what it had at the order: either may change on the way.
    $planned = Get-KmcPlanStrikePlan @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $order -and $_.phase -ceq 'act' }) $step ([string]$Want.target)
    if ($null -ne $planned) {
        $turned = [string](Get-KmcPlanField (Get-KmcPlanField $Want 'meanwhile') 'do'); $due = if ($turned -ceq 'give') { $true } elseif ($turned -ceq 'take') { $false } else { $pounce }
        if ($planned.feature -ne $due) { throw "The mount's strike in $step began with Pounce $($planned.feature), not $due." }
        if ($own.Count -and $planned.count -ne $own[0].count) { throw "The mount's strike in $step was planned for $($planned.count) blows, but its blows say $($own[0].count)." }
        $pounce = $planned.pounce
    } elseif ($null -ne $change -or (Get-KmcPlanField $Run 'strikePlans') -ne $false) { throw "$step does not show the mount's Pounce when its strike began." }
    if ($follow -ceq $script:KmcPlanCut) {
        # Some blows of the one plan and then none: at the charged enemy, in their order, by weapons it bears.
        if (-not $pounce -or $own.Count -ne $change.seen -or $own.Count -ge $planned.count) { throw "The mount made $($own.Count) of $($planned.count) blows in $step, which was to be cut short after $($change.seen)." }
        for ($i = 0; $i -lt $own.Count; $i++) { if ($own[$i].full -isnot [bool] -or !$own[$i].full -or $own[$i].number -ne $i -or [string]$own[$i].weapon -cne $planned.weapons[$i]) { throw "The blow $i in $step is not the next one of the mount's full attack." } }
    } elseif ($pounce) {
        # The game's own plan says which weapons and how often (an effect may add an attack), blow by blow. Without that record, each weapon it bears once.
        $swung = @($own | ForEach-Object { [string]$_.weapon }); $weapons = @(if ($null -ne $planned) { $planned.weapons } else { Get-KmcPlanField $Row.result 'weapons' | Where-Object { $_ } | Sort-Object })
        if (!$weapons.Count -or (@(if ($null -ne $planned) { $swung } else { $swung | Sort-Object }) -join '|') -cne ($weapons -join '|')) { throw "Pounce in $step used $($swung -join ', ') instead of $($weapons -join ', ')." }
        for ($i = 0; $i -lt $own.Count; $i++) {
            if ($own[$i].full -isnot [bool] -or !$own[$i].full -or $own[$i].count -ne $own.Count -or $own[$i].number -ne $i) { throw "Pounce in $step lacks full attack swing $i." }
        }
    } else {
        # Includes older recordings which did not observe Pounce. Never accept the start of a full attack in place of a single attack.
        if ($own.Count -ne 1) { throw "$mount made $($own.Count) attacks after $step ('$($seen.strike)', '$($seen.reason)')." }
        if ($own[0].full -isnot [bool] -or $own[0].full -or $own[0].count -ne 1 -or $own[0].number -ne 0) { throw "The mount's attack after $step is swing $($own[0].number) of $($own[0].count) (full $($own[0].full)), not one single attack." }
        if ($null -ne $planned -and [string]$own[0].weapon -cne $planned.weapons[0]) { throw "The mount's attack after $step used $($own[0].weapon), not the planned $($planned.weapons[0])." }
    }
    $charges = [bool](Get-KmcPlanField $Run 'mountCharges')
    $commands = @($Run.events | Where-Object { $_.k -ceq 'command' }); $ended = @($commands | Where-Object { $_.command -eq $Row.result.order -and $_.phase -ceq 'end' })
    $phases = @{}
    foreach ($phase in 'start','act','end') {
        $phases[$phase] = @($commands | Where-Object { $_.command -eq $order -and $_.phase -ceq $phase })
        $expected = if ($phase -ceq 'act') { $own.Count } else { 1 }
        if ($phases[$phase].Count -ne $expected) { throw "The mount's attack after $step does not have $expected $phase event(s)." }
    }
    # Beside the rider: after the rider's strike began and before it ended. Otherwise only after the charge.
    if ((Get-KmcPlanField $seen 'together') -eq $true) {
        $began = @($commands | Where-Object { $_.command -eq $Row.result.order -and $_.phase -ceq 'start' })
        if ($ended.Count -ne 1 -or $began.Count -ne 1 -or $phases.start[0].n -le $began[0].n -or $phases.start[0].n -ge $ended[0].n) { throw "The mount did not strike beside the rider in $step." }
    } elseif ($ended.Count -ne 1 -or $phases.start[0].n -le $ended[0].n) { throw "The mount's attack began before the charge of $step had ended." }
    if ($follow -ceq $script:KmcPlanCut) {
        # By what was done to it: the game finds no living enemy, or the pair's orders were stopped.
        $end = $phases.end[0]; $why = [string](Get-KmcPlanField $end 'cause'); $stopped = [string]$Want.meanwhile.do -ceq 'stop'
        # The pair names a lost target. The game ends such an attack without a reason, sometimes first: then nothing else may have been there to end it.
        $lost = (Get-KmcPlanField $end 'lost') -eq $true -and [string](Get-KmcPlanField $end 'life') -ceq 'Dead'
        $named = if ($stopped) { $why -ceq 'Cancelled' -and (Get-KmcPlanField $end 'lost') -eq $false } else { $lost -and ($why -ceq 'TargetInvalid' -or ($why -ceq 'Unrecorded' -and (Get-KmcPlanField $end 'able') -eq $true -and (Get-KmcPlanField $end 'asked') -eq $false)) }
        if ($end.result -cne 'Interrupt' -or $end.n -le $change.event -or -not $named) { throw "The mount's attack in $step ended as $($end.result) ($why, target lost $(Get-KmcPlanField $end 'lost'), $(Get-KmcPlanField $end 'life')), which was to be cut short by its declared change." }
        if (-not $stopped -and (Get-KmcPlanState $Run $step ([string]$Want.target)).life -cne 'Dead') { throw "The charged enemy of $step did not die." }
        # Nothing begins in its place before the step is over.
        if (@($Run.events | Where-Object { $_.k -ceq 'command' -and $_.step -ceq $step -and $_.phase -ceq 'start' -and $_.unit -ceq $mount -and $_.type -cin 'MountedPairAttackCommand','UnitAttack' -and $_.command -ne $order }).Count) { throw "Another attack of the mount began in $step." }
    } elseif ($phases.end[0].result -cne 'Success') { throw "The mount's attack after $step ended as $($phases.end[0].result)." }
    $paid = Get-KmcPlanField $phases.act[0] 'paid'; if ($null -eq $paid -or [double]@($paid)[0] -le 0) { throw "The mount's attack after $step cost no standard action." }
    # Paid by this very strike: a standard action of six seconds less the strike's own age; in turn-based combat all six, for the game's clock stands.
    if ($null -ne $phases.act[0].PSObject.Properties['free'] -and $phases.act[0].free -ne $false) { throw "The mount's attack after $step was free of charge." }
    if ($null -ne $phases.act[0].PSObject.Properties['attackAge']) {
        if (($null -ne (Get-KmcPlanField $phases.act[0] 'turn')) -ne ($null -ne (Get-KmcPlanField $phases.start[0] 'turn'))) { throw "The mount's attack after $step began and struck in different modes of combat." }
        $whole = [double]@($paid)[0] + $(if ($null -ne (Get-KmcPlanField $phases.act[0] 'turn')) { 0.0 } else { [double]$phases.act[0].attackAge })
        if ([Math]::Abs($whole - 6) -gt 0.1) { throw "The mount's attack after $step left $(@($paid)[0]) s to wait $($phases.act[0].attackAge) s into it: that debt is not its own." }
    } elseif ($charges) { throw "The mount's attack after $step does not show its age." }
    if ($null -ne $planned) {
        if ((Get-KmcPlanField $seen 'command') -ne $order) { throw "The product's charge ended with the command $(Get-KmcPlanField $seen 'command'), not $order." }
        Assert-KmcPlanStrikeDebt $Run $step $mount $phases.start[0] $phases.act
    }
    foreach ($a in $own) {
        if ($a.charge -ne $charges -or $a.qualifies -or $a.to -cne $Want.target -or $a.order -ne $order -or $order -eq $Row.result.order) { throw "The mount's attack after $step is not its own $(if ($charges) { 'charged' } else { 'ordinary' }) one." }
        $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll })
        if ($roll.Count -ne 1) { throw "The mount's attack after $step lacks its roll." }
        if ($charges) { Assert-KmcPlanMountRoll $Run $Want $step $mount $a $roll }
    }
    # The product reports the last roll of the command, including when its first and last swings differ.
    # Stop names itself when the rider's part was already over.
    $allowed = $null -eq $seen.reason -or ($follow -ceq $script:KmcPlanCut -and [string]$Want.meanwhile.do -ceq 'stop' -and [string]$seen.reason -ceq 'ended by stop or hold')
    if ($seen.strike -cne $(if ($roll[0].hit) { 'hit' } else { 'miss' }) -or -not $allowed) { throw "The product's summary of $step ('$($seen.strike)', '$($seen.reason)') is not what its mount did." }
}
# One standard action, owed from the first blow on: free when the attack started, then going down with the game's time, no faster (nothing is given back) and
# no slower (nothing is paid twice), until the step ends. On a turn the game's time stands and all of it stays. A unit that still waits for its initiative
# counts only that down, and its action stands still (UnitCombatCooldownsController): each record says who waits, so the time it stood lies between the last
# record in which the mount waited and the first in which it did not.
function Assert-KmcPlanStrikeDebt($Run, [string]$Step, [string]$Mount, $Start, $Acts) {
    $owed = Get-KmcPlanField $Start 'owed'; if (!(Test-KmcPlanNumber $owed) -or [double]$owed -gt 0.001) { throw "$Mount began its attack in $Step while it still owed '$owed' s." }
    $first = $Acts[0]; $state = Get-KmcPlanState $Run $Step $Mount
    $later = @(@($Acts | Select-Object -Skip 1 | ForEach-Object { [pscustomobject]@{ t = $_.t; left = @($_.paid)[0]; what = 'a later blow' } }) + @([pscustomobject]@{ t = $state.t; left = @($state.actions)[0]; what = 'the end of the step' }))
    $told = @(@($Run.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq 'attack' -and $null -ne $_.PSObject.Properties['waiting'] } | ForEach-Object { [pscustomobject]@{ t = [double]$_.t; waits = @($_.waiting) -ccontains $Mount } }) + @([pscustomobject]@{ t = [double]$state.t; waits = (Get-KmcPlanField $state 'waits') -eq $true }) | Where-Object { $_.t -ge [double]$first.t })
    $waited = @($told | Where-Object { $_.waits } | ForEach-Object { $_.t } | Sort-Object); $free = @($told | Where-Object { -not $_.waits } | ForEach-Object { $_.t } | Sort-Object)
    if ($waited.Count -and $free.Count -and $waited[-1] -gt $free[0]) { throw "$Mount waits for its initiative again in $Step." }
    foreach ($x in $later) {
        $gone = [double]$x.t - [double]$first.t; $least = 0.0; $most = 0.0
        if ($waited.Count) { $least = [Math]::Max(0.0, [Math]::Min([double]$x.t, $waited[-1]) - [double]$first.t); $most = if ($free.Count) { [Math]::Max(0.0, [Math]::Min([double]$x.t, $free[0]) - [double]$first.t) } else { $gone } }
        $low = [Math]::Max(0.0, [double]@($first.paid)[0] - $gone + $least); $high = [Math]::Max(0.0, [double]@($first.paid)[0] - $gone + $most)
        if (!(Test-KmcPlanNumber $x.left) -or [double]$x.left -lt $low - 0.3 -or [double]$x.left -gt $high + 0.3) { throw "At $($x.what) in $Step $Mount owed $($x.left) s, not $([Math]::Round($low, 2))$(if ($high -ne $low) { " to $([Math]::Round($high, 2))" })." }
    }
}
# A mount that makes no attack: what it owed goes down with the game's time and stands still while it waits for its initiative, which it does at most once and
# first. Told by the step's start, the moment its mount moved, every blow and the step's end; an older record tells of no waiting, and then nothing stands still.
# When the wait ended between two of these is not known: the debt has a range there, and one value from the first moment that shows it over.
function Assert-KmcPlanSkippedDebt($Run, [string]$Step, [string]$Mount, $Change) {
    $had = Get-KmcPlanState $Run $Step $Mount -Before; $has = Get-KmcPlanState $Run $Step $Mount
    $points = @([pscustomobject]@{ t = [double]$had.t; left = @($had.actions)[0] }) + @(if ($null -ne $Change -and $null -ne (Get-KmcPlanField $Change 'mountStandard')) { [pscustomobject]@{ t = [double]$Change.t; left = $Change.mountStandard } }) + @([pscustomobject]@{ t = [double]$has.t; left = @($has.actions)[0] })
    $told = @(@([pscustomobject]@{ t = [double]$had.t; waits = (Get-KmcPlanField $had 'waits') -eq $true }) +
        @($Run.events | Where-Object { $_.step -ceq $Step -and $_.k -ceq 'attack' -and $null -ne $_.PSObject.Properties['waiting'] } | ForEach-Object { [pscustomobject]@{ t = [double]$_.t; waits = @($_.waiting) -ccontains $Mount } }) +
        @($Run.steps | Where-Object { $_.id -ceq $Step } | ForEach-Object { Get-KmcPlanField $_.result 'start' } | Where-Object { $null -ne $_ -and (Get-KmcPlanField $_ 'initiative') -is [bool] -and $null -ne (Get-KmcPlanField $_ 'move') } | ForEach-Object { [pscustomobject]@{ t = [double]@($_.move)[2]; waits = -not $_.initiative } }) +
        @([pscustomobject]@{ t = [double]$has.t; waits = (Get-KmcPlanField $has 'waits') -eq $true }))
    $waited = @($told | Where-Object { $_.waits } | ForEach-Object { $_.t } | Sort-Object); $free = @($told | Where-Object { -not $_.waits } | ForEach-Object { $_.t } | Sort-Object)
    if ($waited.Count -and $free.Count -and $waited[-1] -gt $free[0]) { throw "$Mount waits for its initiative again in $Step." }
    for ($i = 1; $i -lt $points.Count; $i++) {
        $from = $points[$i - 1]; $to = $points[$i]; $gone = $to.t - $from.t; if ($gone -lt 0 -or !(Test-KmcPlanNumber $from.left) -or !(Test-KmcPlanNumber $to.left)) { throw "$Step does not show what $Mount owed." }
        $inside = { param($T) [Math]::Max(0.0, [Math]::Min([double]$T, $to.t) - $from.t) }
        $least = if ($waited.Count) { & $inside $waited[-1] } else { 0.0 }; $most = if (-not $waited.Count) { 0.0 } elseif ($free.Count) { & $inside $free[0] } else { $gone }
        $low = [Math]::Max(0.0, [double]$from.left - $gone + $least); $high = [Math]::Max(0.0, [double]$from.left - $gone + $most)
        if ([double]$to.left -lt $low - 0.3 -or [double]$to.left -gt $high + 0.3) { throw "$Mount owes $($to.left) s in $Step for an attack it did not make, not $([Math]::Round($low, 2))$(if ($high -ne $low) { " to $([Math]::Round($high, 2))" })." }
    }
}
# No later swing of a command pays again. An action stands still while its actor waits for initiative (UnitCombatCooldownsController): at most until the first swing
# that finds it not waiting.
function Assert-KmcPlanPaidOnce([string]$Name, $Swings, $Acts) {
    $swings = @($Swings); $acts = @($Acts); $first = $acts[0]; $stood = 0.0
    for ($i = 1; $i -lt $acts.Count; $i++) {
        $gone = [double]$acts[$i].t - [double]$first.t; if (@(Get-KmcPlanField $swings[$i - 1] 'waiting') -ccontains $first.unit) { $stood = $gone }
        if ([double]@($acts[$i].paid)[0] -gt [Math]::Max(0.0, [double]@($first.paid)[0] - $gone + $stood) + 0.3) { throw "Command $Name paid again at swing $i." }
    }
}
# What the mount reached when the record was made: one row for each hostile (name, conscious, distance, reach).
function Test-KmcPlanReached($Rows, [string]$Foe) {
    $row = @($Rows | Where-Object { @($_)[0] -ceq $Foe }); if ($row.Count -ne 1 -or @($row[0]).Count -ne 4 -or !(Test-KmcPlanNumber @($row[0])[2]) -or !(Test-KmcPlanNumber @($row[0])[3])) { throw "The record does not say whether the mount reached $Foe." }
    return (@($row[0])[1] -eq $true -and [double]@($row[0])[2] -le [double]@($row[0])[3])
}
# The charged enemy fell before the mount's first blow: the attack it still had goes once, as an ordinary one, to an enemy it already reaches.
function Assert-KmcPlanOtherStrike($Run, $Row, $Want, [string]$Mount, $Own, $Change) {
    $step = [string]$Row.id; $seen = $Row.result.follow
    if ($Own.Count -ne 1) { throw "$Mount made $($Own.Count) attacks in $step after its enemy had fallen, not one." }
    $a = $Own[0]; $foes = @($Run.plan.steps | Where-Object { $_.do -ceq 'spawn' } | ForEach-Object { [string]$_.as })
    if ($a.to -ceq $Want.target -or $foes -cnotcontains [string]$a.to -or $a.n -le $Change.event) { throw "The mount's late attack in $step went to $($a.to)." }
    if ($a.charge -ne $false -or $a.full -ne $false -or $a.count -ne 1 -or $a.number -ne 0 -or $a.qualifies -or $null -ne (Get-KmcPlanField $Row.result 'alsoOrder')) { throw "The mount's late attack in $step is swing $($a.number) of $($a.count), full $($a.full), charge $($a.charge), not one ordinary attack." }
    $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll }); if ($roll.Count -ne 1 -or $roll[0].charge -ne $false -or $roll[0].to -cne $a.to -or @(Get-KmcPlanChargeRows $roll[0].sources).Count) { throw "The mount's late attack in $step has something of the charge." }
    if ($roll[0].by -cne $Mount -or $roll[0].step -cne $step -or $roll[0].attack -ne $a.id -or $roll[0].parent -ne $a.id) { throw "The roll of the mount's late attack in $step belongs to another attack." }
    # The charge's own carried order made it, from the place where the charge had ended, at an enemy in reach when the first one fell.
    $carried = Get-KmcPlanField $seen 'carried'; $command = Get-KmcPlanField $seen 'command'
    if ($null -eq $command -or $command -ne $a.order -or $carried -isnot [pscustomobject] -or $carried.command -ne $a.order -or $carried.to -cne $a.to) { throw "The mount's late attack in $step is not the one its charge carried on." }
    if (!(Test-KmcPlanNumber $carried.distance) -or !(Test-KmcPlanNumber $carried.reach) -or [double]$carried.distance -le 0 -or !(Test-KmcPlanNumber (Get-KmcPlanField $carried 'admitted')) -or [double]$carried.distance -gt [Math]::Min([double]$carried.reach, [double]$carried.admitted) + 0.001 -or -not (Test-KmcPlanReached (Get-KmcPlanField $Change 'others') $a.to)) { throw "The mount's late attack in $step went to $($a.to), which it did not reach." }
    $stood = @(Get-KmcPlanField $seen 'stood'); $at = @($carried.at); if ($stood.Count -ne 2 -or $at.Count -ne 2 -or [Math]::Sqrt([Math]::Pow([double]$at[0] - [double]$stood[0], 2) + [Math]::Pow([double]$at[1] - [double]$stood[1], 2)) -gt 0.05) { throw "The mount moved for its late attack in $step." }
    $commands = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $a.order }); $ended = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.command -eq $Row.result.order -and $_.phase -ceq 'end' })
    if ((@($commands | ForEach-Object { $_.phase }) -join ',') -cne 'start,act,end' -or $commands[0].type -cne 'MountedPairAttackCommand' -or $commands[2].result -cne 'Success' -or $ended.Count -ne 1 -or $commands[0].n -le $ended[0].n -or $null -ne (Get-KmcPlanField $commands[1] 'plan')) { throw "The mount's late attack in $step is not one whole command after the charge." }
    if ($commands[1].free -ne $false -or [Math]::Abs([double]@($commands[1].paid)[0] + [double]$commands[1].attackAge - 6) -gt 0.1) { throw "The mount's late attack in $step paid $(@($commands[1].paid) -join '/') at $($commands[1].attackAge) s." }
    Assert-KmcPlanStrikeDebt $Run $step $Mount $commands[0] @($commands[1])
    if ($seen.strike -cne $(if ($roll[0].hit) { 'hit' } else { 'miss' }) -or $null -ne $seen.reason) { throw "The product's summary of $step ('$($seen.strike)', '$($seen.reason)') is not what its mount did." }
}
function Assert-KmcPlanMountRoll($Run, $Want, [string]$Step, [string]$Mount, $a, $roll) {
    # The roll is this strike's own, and as a charge it holds the +2 once: no plan forces a mount's die, so nothing else compares the two. Recordings of
    # mounts that did not charge keep their own rule, above.
    if (@($roll[0].id,$roll[0].attack,$roll[0].parent,$a.id,$a.roll | Where-Object { !(Test-KmcPlanInteger $_) }).Count -or @($roll[0].step,$roll[0].by,$roll[0].to | Where-Object { $_ -isnot [string] }).Count -or
        $roll[0].step -cne $a.step -or $roll[0].by -cne $a.by -or $roll[0].to -cne $a.to -or $roll[0].attack -ne $a.id -or $roll[0].parent -ne $a.id) { throw "The roll $($roll[0].id) of the mount's attack after $step belongs to another attack." }
    $plus = @(Get-KmcPlanChargeRows $roll[0].sources)
    if ($roll[0].charge -isnot [bool] -or !$roll[0].charge -or $plus.Count -ne 1 -or !(Test-KmcPlanInteger $plus[0].v) -or $plus[0].v -ne 2) { throw "The mount's charged attack after $step rolls without its one +2 (charge $($roll[0].charge), $(@($plus | ForEach-Object { $_.v }) -join ','))." }
    # An ally's Banner helps the mount's charge as it helps the rider's own.
    $first = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.step -ceq $step -and $_.by -ceq $Want.actor -and $_.charge })
    $banner = { param($Roll) @($Roll.modifiers | Where-Object { [string]$_.s -clike 'CavalierBanner*' } | ForEach-Object { "$($_.v) $($_.d)" }) -join ',' }
    if ($first.Count -eq 0 -or (& $banner $roll[0]) -cne (& $banner $first[0])) { throw "The mount's Banner bonus in $step is '$(& $banner $roll[0])', not the rider's." }
    # Whatever multiplies the rider's damage in a charge leaves the mount's as its own weapon makes it.
    foreach ($calc in @($Run.events | Where-Object { $_.k -ceq 'calc' -and $_.step -ceq $step -and $_.by -ceq $mount })) {
        $deal = @($Run.events | Where-Object { $_.k -ceq 'deal' -and $_.id -eq $calc.deal }); if ($deal.Count -ne 1 -or $deal[0].attack -ne $a.id) { continue }
        foreach ($chunk in @($calc.chunks | Where-Object { $_.weapon })) {
            $own = if ($roll[0].confirmed) { $roll[0].multiplier } else { 1 }; $have = if ($null -eq $chunk.critical) { 1 } else { $chunk.critical }
            if ($have -ne $own) { throw "The mount's damage after $step is multiplied by $have, not $own." }
        }
    }
}
# What the charge costs the mount in defense when the step ends, by the game's own calculation: -2 to Armor Class and to the maneuver defense while the
# rider's effect lasts, nothing afterwards, and never the game's own effect on the mount. It charged whether or not it reached the foe to strike.
function Assert-KmcPlanChargeDefense($Run, $Row) {
    $step = [string]$Row.id; $d = Get-KmcPlanField (Get-KmcPlanField $Row.result 'follow') 'defense'
    if ($d -isnot [pscustomobject] -or (Get-KmcPlanField $d 'lasts') -isnot [bool] -or !(Test-KmcPlanInteger (Get-KmcPlanField $d 'own')) -or $null -eq $d.PSObject.Properties['armor'] -or $null -eq $d.PSObject.Properties['maneuver']) { throw "$step does not show the mount's defense." }
    if ($d.own -ne 0) { throw "The mount holds the game's own charge effect after $step." }
    foreach ($part in 'armor','maneuver') {
        $have = @(Get-KmcPlanChargeRows $d.$part | ForEach-Object { $_.v }) -join ','; $due = if ($d.lasts) { '-2' } else { '' }
        if ($have -cne $due) { throw "The mount's $part after $step holds '$have' of the charge, not '$due'." }
    }
}

# Stop and then one ground order during the ride ("during": "stop-then-move"): the charge goes on to its one strike, which is paid once, and the order waits,
# is given only after the strikes, is done once and brings the pair back to where the ride began (owner, 25 December 2026: as the ordinary Charge).
function Assert-KmcPlanDuring($Run, $Row, $Want) {
    $step = [string]$Row.id; $d = Get-KmcPlanField $Row.result 'during'; $mount = [string]$Want.actor + 'Mount'; $pet = $Run.units.$mount.id
    function Flag($Value, [string]$Name, [bool]$Expected, [string]$What) { $have = Get-KmcPlanField $Value $Name; if ($have -isnot [bool] -or $have -ne $Expected) { throw "$What in $step." } }
    function Whole($Value, [string]$What) { if (!(Test-KmcPlanInteger $Value)) { throw "$What is no whole number in $step." }; return [long]$Value }
    function Length($Value, [string]$What) { if (!(Test-KmcPlanNumber $Value) -or [double]$Value -lt 0) { throw "$What is no distance in $step." }; return [double]$Value }
    function Point($Value, [string]$What) { if ($Value -isnot [array] -or $Value.Count -ne 3 -or @($Value | Where-Object { !(Test-KmcPlanNumber $_) }).Count) { throw "$What is no point in $step." }; return , $Value }
    function Flat($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A[0] - [double]$B[0], 2) + [Math]::Pow([double]$A[2] - [double]$B[2], 2)) }
    $parts = foreach ($name in 'from','stop','ride','click','waited','early','given','settled') { if ($null -eq (Get-KmcPlanField $d $name)) { $name } }
    if ($parts) { throw "$step does not show the orders during its ride ($($parts -join ', '))." }
    $order = $Row.result.order; $from = Point $d.from 'The start of the ride'; $stop = $d.stop; $click = $d.click; $given = $d.given; $settled = $d.settled
    # Stop, after at least one metre of the ride, leaves the charge under way in that frame and in each one until the click.
    foreach ($name in 'charging','moving') { Flag $stop $name $true 'Stop was not pressed during the ride' }
    Flag $stop 'underWay' $true 'Stop ended the charge'
    $at = Whole $stop.frame 'The frame of Stop'; $ridden = Length $stop.ridden 'The ride before Stop'
    if ($at -lt $Row.f -or $ridden -lt 1 -or $stop.order -ne $order) { throw "Stop was not pressed during the ride in $step." }
    if ($d.ride -isnot [array] -or $d.ride.Count -lt 2) { throw "The ride does not go on after Stop in $step." }
    foreach ($seen in $d.ride) {
        if ($seen -isnot [array] -or $seen.Count -ne 3 -or $seen[2] -isnot [bool] -or (Whole $seen[0] 'A frame of the ride') -le $at -or (Length $seen[1] 'The ride after Stop') -lt $ridden) { throw "The ride does not go on after Stop in $step." }
        $at = [long]$seen[0]; $ridden = [double]$seen[1]
    }
    if (-not $d.ride[-1][2] -or $ridden -le [double]$stop.ridden) { throw "The ride does not go on after Stop in $step." }
    # The ground order, still during the ride: it waits, and nobody walks for it yet.
    if ((Whole $click.frame 'The frame of the ground order') -ne $at -or $click.order -ne $order -or (Flat (Point $click.goal 'The goal of the ground order') $from) -gt 0.01) { throw "The ground order was not given during the ride in $step." }
    Flag $click 'struck' $false 'The ground order came after the strike'; Flag $click 'underWay' $true 'The ground order ended the charge'; Flag $click 'waits' $true 'The ground order did not wait'
    if ($click.feedback -cne 'The pair does this after the charge.' -or (Whole $d.waited 'The wait') -lt 1 -or (Whole $click.moves 'The walks at the click') -ne 0 -or (Whole $d.early 'The walks before the order was given') -ne 0) { throw "The ground order did not wait in $step." }
    $moves = @($d.settled.moves); $walk = if ($moves.Count -eq 1) { Get-KmcPlanField $moves[0] 'command' }
    if ($d.settled.moves -isnot [array] -or !(Test-KmcPlanInteger $walk) -or $walk -le 0) { throw "The order that waited was not done once in $step." }
    # One payment, one strike of the rider and one of his mount, all between the click and the giving, then the walk's own act, and nothing else of theirs.
    Assert-KmcPlanEqual $Row.result.admissions 1 "$step admissions"
    $acts = @(Get-KmcPlanEvents $Run $step 'command' @{ phase = 'act' } | Where-Object { $_.unit -cin @([string]$Want.actor, $mount) -and $_.type -cne 'UnitAttackOfOpportunity' })
    if ((@($acts | ForEach-Object { [long]$_.command } | Sort-Object) -join ',') -cne (@($Row.result.command, $order, $Row.result.alsoOrder, $walk | ForEach-Object { [long]$_ } | Sort-Object) -join ',')) { throw "$step holds other acts than the one charge, its strike, the mount's and the one walk." }
    $until = Whole $given.frame 'The frame in which the order was given'; $struck = 0L
    foreach ($command in $order, $Row.result.alsoOrder) {
        $act = @($acts | Where-Object { $_.command -eq $command })[0]; $end = @(Get-KmcPlanEvents $Run $step 'command' @{ phase = 'end'; command = $command })
        if ($act.f -le $at -or $end.Count -ne 1 -or $end[0].f -gt $until) { throw "The ground order did not wait for the strikes in $step." }
        $struck = [Math]::Max([long]$struck, [long]$end[0].n)
    }
    # The game reports a walk when it arrives: its start, its act and its end, in success, one after the other.
    $ran = @(Get-KmcPlanEvents $Run $step 'command' @{ command = $walk } | Sort-Object n)
    if ((@($ran | ForEach-Object { "$($_.phase) $($_.result)" }) -join ',') -cne 'start None,act Success,end Success' -or @($ran | Where-Object { $_.type -cne 'UnitMoveTo' -or $_.unit -cne $mount }).Count) { throw "The walk did not run once in $step." }
    if ($ran[0].n -le $struck -or $ran[2].f -lt $until) { throw "The walk began before both strikes had ended in $step." }
    Flag $given 'underWay' $false 'The order was given during the charge'; Flag $given 'finished' $true 'The order was given during the charge'
    Flag $given 'struck' $true 'The order was given before the strike'; Flag $given 'mountStriking' $false 'The order was given before the mount had struck'
    # One walk of the mount, to that point, and there the pair is, by the step's own last state too.
    $done = Whole $settled.frame 'The end of the order'
    if ($done -le $until -or $done -lt $ran[2].f -or $done -gt $Row.done.f) { throw "The order that waited has no end in $step." }
    Flag $settled 'owned' $false 'The charge still owned the pair at the end'; Flag $settled 'waits' $false 'An order still waited at the end'
    if ($moves[0].unit -cne $pet -or $moves[0].result -cne 'Success' -or (Length $moves[0].off 'The goal of the walk') -gt 1) { throw "The order that waited was not done once in $step." }
    $left = Length $settled.gap 'The end of the walk'; $last = Flat (Get-KmcPlanState $Run $step $mount).at $from
    if ($left -gt 1.5 -or [Math]::Abs($last - $left) -gt 0.1 -or (Length $given.gap 'The start of the walk') - $left -lt 1) { throw "The pair did not go back to where its ride began in $step." }
}

# The mount's standard action at the rider's first swing of a charge (standing [x, z, standard, ...] in that attack's event). Rider and mount strike together,
# so either may land first: before the mount's own act it is untouched, after it exactly that act's payment is left, less the time since (in turn-based combat
# nothing runs off). No other payment of the mount is known here, so any other value is refused.
function Assert-KmcPlanMountPaid($Run, [string]$Step, $Swing) {
    $order = Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'alsoOrder'; if ($null -eq $order) { throw "$Step names no order of the mount." }
    $acts = @(Get-KmcPlanEvents $Run $Step 'command' | Where-Object { $_.command -eq $order -and $_.phase -ceq 'act' })
    if ($acts.Count -ne 1 -or $acts[0].unit -cne ([string]$Swing.by + 'Mount')) { throw "$Step has no single act of its mount's own order." }
    $left = [double]@($Swing.standing.([string]$Swing.by + 'Mount'))[2]
    # One standard action is 6 seconds; in real time the act event stands up to half a second after the attack began.
    $paid = [double]@($acts[0].paid)[0]; if ($paid -lt 5 -or $paid -gt 6.01) { throw "$Step mount's own attack paid '$paid', not one standard action." }
    # Nothing else is paid with it: no Move action in real time (in turn-based combat its walk may stand there, too), no Swift action it did not owe before.
    $turns = $null -ne (Get-KmcPlanField $acts[0] 'turn'); $all = @($acts[0].paid); $before = @((Get-KmcPlanState $Run $Step ([string]$Swing.by + 'Mount') -Before).actions)
    if (-not (Test-KmcPlanPaid $all) -or (-not $turns -and [double]$all[1] -ne 0) -or [double]$all[2] -gt [double]$before[2]) { throw "$Step mount's own attack left $($all -join '/')." }
    if ($acts[0].n -gt $Swing.n) { Assert-KmcPlanEqual $left 0 "$Step standard action of the mount before its own attack"; return }
    $gone = [double]$Swing.t - [double]$acts[0].t
    $want = if ($turns) { 6.0 } else { [Math]::Max(0.0, $paid - $gone) }
    if ($gone -lt 0 -or [Math]::Abs($left - $want) -gt 0.15) { throw "$Step standard action of the mount is '$left' $gone s after its own attack paid '$paid'." }
}
# The three action counters of an act, each a number that is not negative.
function Test-KmcPlanPaid($Paid) { return @($Paid).Count -eq 3 -and @($Paid | Where-Object { -not (Test-KmcPlanNumber $_) -or $_ -lt 0 }).Count -eq 0 }
# Who paid: the mounted charge's own ability starts, acts and ends once and is charged the whole full-round action (native writes its move action in
# turn-based combat only); the order it gave is marked as paid for, starts after it, acts once for each swing, ends once in success, and no act of it
# leaves more of the ability's cooldown than time has.
function Assert-KmcPlanChargePaid($Run, [string]$Step) {
    $r = (Get-KmcPlanRow $Run $Step).result; $before = @((Get-KmcPlanState $Run $Step 'rider' -Before).actions)
    function Ran([string]$Step, $Command) { return @(Get-KmcPlanEvents $Run $Step 'command' | Where-Object { $_.command -eq $Command } | Sort-Object n) }
    $shell = @(Ran $Step $r.command); $order = @(Ran $Step $r.order); $swings = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'rider' } | Where-Object { -not $_.opportunity })
    Assert-KmcPlanEqual (@($shell | ForEach-Object { $_.phase }) -join ',') 'start,act,end' "$Step phases of the ability"; Assert-KmcPlanEqual (@($order | ForEach-Object { $_.phase }) -join ',') ((@('start') + @($swings | ForEach-Object { 'act' }) + @('end')) -join ',') "$Step phases of the order"
    if ([string]$shell[1].ability -cnotlike 'KMC_MountedChargeAbility:*' -or $shell[1].type -cne 'UnitUseAbility' -or $order[0].type -cne 'MountedPairAttackCommand' -or @(@($shell) + @($order) | Where-Object { $_.unit -cne 'rider' -or $_.to -cne $swings[0].to }).Count) { throw "$Step is not the mounted charge's own ability and order." }
    Assert-KmcPlanEqual "$($shell[1].result) $($shell[2].result) $($order[-1].result)" 'Success Success Success' "$Step ends"; Assert-KmcPlanEqual "$($shell[1].free) $(@($order | ForEach-Object { $_.free } | Select-Object -Unique) -join ',')" 'False True' "$Step which command native charges"
    $turns = $null -ne (Get-KmcPlanField $shell[1] 'turn'); $paid = @($shell[1].paid); foreach ($i in 0,1) { Assert-KmcPlanEqual ([double]$before[$i]) 0 "$Step action $i before" }
    if ([Math]::Abs([double]$paid[0] - 6) -gt 0.15 -or [double]$paid[1] -ne $(if ($turns) { 3 } else { 0 }) -or [double]$paid[2] -gt [double]$before[2] -or -not (Test-KmcPlanPaid $paid)) { throw "The ability of $Step paid $($paid -join '/')." }
    $since = [double]$shell[0].t; foreach ($e in $shell) { if ([double]$e.t -lt $since) { throw "The ability of $Step runs back in the game's time." }; $since = [double]$e.t }
    for ($i = 0; $i -lt $swings.Count; $i++) {
        # The game's time never runs back from the ability over each swing to its act: what is left of the action is judged by it.
        foreach ($e in $swings[$i], $order[$i + 1]) { if ([double]$e.t -lt $since) { throw "Act $i of $Step stands before what came before it in the game's time." }; $since = [double]$e.t }
        $act = $order[$i + 1]; if ($swings[$i].order -ne $r.order -or $swings[$i].n -gt $act.n -or ($i -and $swings[$i].n -lt $order[$i].n) -or $act.n -lt $shell[2].n -or $act.result -cne $(if ($i -eq $swings.Count - 1) { 'Success' } else { 'None' })) { throw "Act $i of $Step is not its own swing's." }
        $gone = [double]$act.t - [double]$shell[1].t; $now = @($act.paid); if ([Math]::Abs([double]$now[0] - $(if ($turns) { 6 } else { [Math]::Max(0.0, [double]$paid[0] - $gone) })) -gt 0.15 -or [double]$now[1] -ne [double]$paid[1] -or [double]$now[2] -gt [double]$paid[2] -or -not (Test-KmcPlanPaid $now)) { throw "Act $i of $Step left $($now -join '/') $gone s after $($paid -join '/')." }
    }
    return $swings
}

# The end of an attack order that never began: finished by the game without a start event. Native does that in turn-based combat when the standard action is
# used up or the unit cannot act, or when the approach stands still (UnitActionController.TickCommandTurnBased).
function Get-KmcPlanUnstarted($Events, [string]$Step, [string]$By) {
    foreach ($end in @($Events | Where-Object { $_.step -ceq $Step -and $_.k -ceq 'command' -and $_.phase -ceq 'end' -and -not $_.ability -and (-not $By -or $_.unit -ceq $By) })) {
        if (@($Events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'start' -and $_.command -eq $end.command }).Count -eq 0) { return $end }
    }
    return $null
}
# One more sentence for a plan that the game itself failed on such an order: what its stopped step shows, and whether the walk used up the turn. It never
# judges; a record it cannot read gives nothing.
function Get-KmcPlanStopNote($Game) {
    try {
        $plan = $Game.cavalierIsolatedCold.combatFixture.plan; $row = @($plan.steps)[-1]; $stopped = Get-KmcPlanField $row 'stopped'; if ($null -eq $stopped) { return '' }
        $end = Get-KmcPlanUnstarted @($plan.events) ([string]$row.id) ''; if ($null -eq $end -or @($plan.events | Where-Object { $_.step -ceq $row.id -and $_.k -ceq 'attack' -and $_.by -ceq $end.unit }).Count) { return '' }
        $unit = @($stopped.units | Where-Object { $_.unit -ceq $end.unit })[0]; $moved = [double]$unit.actions[1]
        $why = if ($stopped.turnBased -ne $true) { 'not in turn-based combat' } elseif ($moved -gt 3) { 'above one move action of three seconds, so no standard action was left' } else { 'within one move action, so the walk is not the reason' }
        return (" [step $($row.id): the game finished the order of $($end.unit) without a start and without a blow; move action used $($moved.ToString('0.##', [Globalization.CultureInfo]::InvariantCulture)) s, $why]")
    } catch { return '' }
}
# Identify the actual order after readiness, independently of incidental attacks recorded during the same step.
# For a held order the companion's later attack belongs to the target of the original click.
function Assert-KmcPlanAttackOwnership($Run, $Row, $Want, [string]$HeldTarget, [string]$Strike) {
    $step = [string]$Row.id
    $issued = Get-KmcPlanField $Row.result 'issued'
    if (!(Test-KmcPlanInteger $issued) -or $issued -lt $Row.events -or $issued -ge $Row.done.events) { throw "$step lacks its action boundary." }
    $events = @($Run.events[$Row.events..($Row.done.events - 1)])
    $ordered = @{}; $charge = $Want.do -ceq 'charge'; $reaction = [bool](Get-KmcPlanField $Want 'opportunity')
    if ($Want.do -ceq 'wait') { $actor = $Want.unit; $target = $HeldTarget }
    else { $actor = $Want.actor; $target = $Want.target }
    # A cavalier who takes the attack on himself is struck in the target's place; the command keeps its target.
    $struck = Get-KmcPlanField $Want 'taker'; if (!$struck) { $struck = $target }
    $ordered[$actor] = Get-KmcPlanField $Row.result 'order'
    $also = Get-KmcPlanField $Want 'also'
    if ($also) { $ordered[$also] = Get-KmcPlanField $Row.result 'alsoOrder' }
    $follower = if ($charge -and (Get-KmcPlanFollow $Row $Want) -cin @('attack', $script:KmcPlanCut)) { $actor + 'Mount' }
    if ($follower) { $ordered[$follower] = Get-KmcPlanField $Row.result 'alsoOrder' }
    $attacks = @($events.Where({ $_.k -ceq 'attack' }))
    $commands = @($events.Where({ $_.k -ceq 'command' }))
    $ridden = $Want.do -ceq 'wait' -or (Test-KmcPlanRidden $Run.plan $step)
    if ($charge) {
        $chargeGuid = if ($ridden) { 'd79eaec224a7a832e738eb81baef9d49' } else { 'c78506dd0e14f7c45a599990e4e65038' }
        $shell = Get-KmcPlanField $Row.result 'command'
        $cast = @($commands.Where({ $_.phase -ceq 'act' -and $_.command -eq $shell }))
        if (!(Test-KmcPlanInteger $shell) -or $shell -le 0 -or $shell -eq $ordered[$actor] -or $cast.Count -ne 1 -or
            $cast[0].type -cne 'UnitUseAbility' -or $cast[0].unit -cne $actor -or $cast[0].to -cne $target -or $cast[0].n -le $issued -or
            !$cast[0].PSObject.Properties['ability'] -or $cast[0].ability -isnot [string] -or $cast[0].ability -cnotlike "*:$chargeGuid") { throw "$step lacks its charge shell." }
        # The ability is what the charge costs: a whole standard action, at its own act.
        $cost = Get-KmcPlanField $cast[0] 'paid'
        if ($null -eq $cost) { if (Get-KmcPlanField $Run 'mountCharges') { throw "$step does not show what its charge cost." } }
        elseif ([double]@($cost)[0] -lt 5.5 -or [double]@($cost)[0] -gt 6.1 -or (Get-KmcPlanField $cast[0] 'free') -eq $true) { throw "$step left $(@($cost)[0]) s to wait after its charge ability, not a whole standard action." }
    }
    $rules = @{}
    foreach ($e in $events) {
        if ($e.k -cnotin @('attack','roll','deal','calc')) { continue }
        if (!(Test-KmcPlanInteger $e.id) -or $e.id -le 0 -or $rules.ContainsKey([string]$e.id)) { throw "$step lacks unique attack rules." }
        $rules[[string]$e.id] = $e
    }
    foreach ($unit in $ordered.Keys) {
        $order = $ordered[$unit]
        if (!(Test-KmcPlanInteger $order) -or $order -le 0) { throw "$step lacks an order for $unit." }
        $own = @($attacks.Where({ $_.order -eq $order }))
        if (!$own.Count) { throw "$step has no attacks of $unit on order $order." }
        if ($unit -ceq $actor -and $Want.do -cne 'wait' -and (!(Test-KmcPlanInteger $Row.result.attacks) -or $Row.result.attacks -ne $own.Count)) { throw "$step has the wrong number of attacks of $unit." }
        $acts = @($commands.Where({ $_.phase -ceq 'act' -and $_.command -eq $order }))
        if ($acts.Count -ne $own.Count) { throw "$step has no matching act for each attack of $unit." }
        # Several swings in a rider's charge are Pounce's, which only the plan itself can have given him; his animal's own Pounce lends him nothing.
        if ($charge -and $ridden -and $unit -ceq $actor -and ($own.Count -gt 1 -or $own[0].count -ne 1 -or $own[0].full)) {
            $given = $false; foreach ($s in $Run.plan.steps) { if ($s.id -ceq $step) { break }; if ($s.do -cne 'inject' -or $s.unit -cne $actor) { continue }; if ((Get-KmcPlanField $s 'fact') -ceq $script:KmcPlanPounce) { $given = $true } elseif ((Get-KmcPlanField $s 'remove') -ceq $script:KmcPlanPounce) { $given = $false } }
            if (-not $given) { throw "$step holds swing $($own[0].number) of $($own[0].count) by $unit, who has no Pounce." }
        }
        # The ability has paid for the rider's part of a mounted charge: his strike is free, leaves no more to wait than the ability did, and is his only one.
        if ($charge -and $ridden -and $unit -ceq $actor) {
            # Only the game's own command for it, the actor's own and on the same target, makes an attack a reaction.
            $reactions = @($commands.Where({ $_.type -ceq 'UnitAttackOfOpportunity' -and $_.phase -ceq 'act' -and $_.unit -ceq $actor }) | ForEach-Object { "$($_.command)>$($_.to)" })
            $aside = @($attacks.Where({ $_.by -ceq $actor -and $_.order -ne $order }))
            if (@($aside | ForEach-Object { $_.order } | Select-Object -Unique).Count -ne $aside.Count) { throw "$step holds two attacks of $actor on one reaction beside his charge's own order." }
            if ($attacks.Where({ $_.by -ceq $actor -and $_.order -ne $order -and -not ($_.opportunity -and $reactions -ccontains "$($_.order)>$($_.to)") }).Count) { throw "$step holds an attack of $actor beside his charge's own order." }
            foreach ($act in $acts) {
                # Recordings of before 19 December say of no command whether it was free; what each left to wait they do say.
                $told = $null -ne $cast[0].PSObject.Properties['free'] -or $null -ne $act.PSObject.Properties['free']
                $gone = if ($null -ne (Get-KmcPlanField $act 'turn')) { 0.0 } else { [double]$act.t - [double]$cast[0].t }
                if (($told -and (Get-KmcPlanField $act 'free') -ne $true) -or [double]@($act.paid)[0] -gt [Math]::Max(0.0, [double]@($cost)[0] - $gone) + 0.15) { throw "$step charged $actor a second time: his strike left $(@($act.paid)[0]) s to wait, his ability $(@($cost)[0]) s, $gone s before." }
            }
        }
        $expected = if ($reaction) { 'UnitAttackOfOpportunity' } elseif ($ridden -and ($unit -ceq $actor -or $unit -ceq $follower)) { 'MountedPairAttackCommand' } else { 'UnitAttack' }
        if (!$charge -and $unit -ceq $actor -and (($expected -ceq 'UnitAttack') -or $null -ne (Get-KmcPlanField $Row.result 'command')) -and
            (Get-KmcPlanField $Row.result 'command') -ne $order) { throw "$step attacked on a different command." }
        $charged = $charge -and ($unit -cne $follower -or [bool](Get-KmcPlanField $Run 'mountCharges'))
        for ($i = 0; $i -lt $own.Count; $i++) {
            $a = $own[$i]; $act = $acts[$i]
            if ($a.n -le $issued -or !(Test-KmcPlanInteger $a.order) -or $a.by -cne $unit -or $a.to -cne $struck -or $a.opportunity -isnot [bool] -or $a.opportunity -ne $reaction -or
                $a.charge -isnot [bool] -or $a.charge -ne $charged -or !(Test-KmcPlanInteger $a.number) -or $a.number -ne $i -or
                $act.unit -cne $unit -or $act.to -cne $target -or $act.n -le $a.n -or $act.type -cne $expected) {
                throw "$step lacks the declared attack of $unit on order $order."
            }
            if ($reaction -and ((Get-KmcPlanField $a 'cause') -ne 0 -or $act.cause -ne 0 -or $null -ne (Get-KmcPlanField $act 'request'))) {
                throw "$step substituted a follow-up for its requested opportunity."
            }
            if ($charged -and ($cast[0].n -ge $a.n -or (!$ridden -and (!(Test-KmcPlanInteger (Get-KmcPlanField $act 'shell')) -or $act.shell -ne $shell)))) {
                throw "$step lacks the attack issued by its charge shell."
            }
        }
    }

    # Each attack declaration advances exactly one swing. A confirmation follows its swing, and every
    # repeated damage die belongs to that first swing's single calculation. Equal values convey no identity.
    $bound = @{}; $answers = @{}; $prior = @{}
    foreach ($e in $events) {
        if ($e.k -cne 'die' -or !$e.PSObject.Properties['forced']) { continue }
        if ($e.n -le $issued) { throw "$step forced a die before the order was issued." }
        if ($e.roll -cnotin @('attack','confirm','damage')) { continue }
        $label = "$step owner of the declared $($e.roll) die"
        $by = [string]$e.by
        if (!(Test-KmcPlanInteger $e.forced) -or $e.forced -le 0 -or $e.forced -gt $Run.forced.Count) { throw "$label has no declaration." }
        $declared = $Run.forced[$e.forced - 1]
        if ($declared.step -cne $step -or $declared.unit -cne $by -or $declared.roll -cne $e.roll -or
            !(Test-KmcPlanInteger $e.rule) -or $e.rule -le 0) { throw "$label does not match its declaration." }
        $index = [int]$prior[$e.forced]
        if ($declared.used[$index] -ne $e.n) { throw "$label is out of declaration order." }
        $prior[$e.forced] = $index + 1
        if ($e.roll -ceq 'damage') { $index = 0 }
        $key = "$by/$index"
        if ($e.roll -ceq 'attack') {
            $r = $rules[[string]$e.rule]
            if (!$r -or $r.k -cne 'roll' -or $r.by -cne $by -or $r.to -cne $struck -or $r.n -le $e.n) { throw "$label is not a roll of $by against $struck." }
            $a = $rules[[string]$r.attack]
            if (!$a -or $a.k -cne 'attack' -or $a.by -cne $by -or $a.to -cne $struck -or $a.roll -ne $r.id -or $r.parent -ne $a.id -or $a.n -le $r.n -or $a.charge -ne $r.charge -or $bound.ContainsKey($key)) { throw "$label is not its originating attack." }
            if ($ordered.ContainsKey($by) -and ($index -eq 0 -or $charge -or (Get-KmcPlanField $Want 'full'))) {
                if ($a.order -ne $ordered[$by] -or $a.number -ne $index) { throw "$label is not swing $index of the ordered attack." }
            } else {
                # A declared follow-up can only be a different reaction command answering a bound roll.
                $act = @($commands.Where({ $_.command -eq $a.order -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' -and $_.unit -ceq $by -and $_.to -ceq $target -and $_.n -gt $a.n }))
                if ($act.Count -ne 1 -or !$a.opportunity -or $a.charge -or $a.number -ne 0 -or $answers.ContainsKey($a.order)) { throw "$label is not a separate opportunity attack." }
                # The generic orders check covers every request. A single strike's reader leaves
                # other actors' requests to their own feat assertions so both failures are reported.
                if (!$Strike -or $Strike -ceq $by) {
                    $cause = $act[0].cause
                    $causes = @($bound.Values | ForEach-Object { $_.roll })
                    $request = Get-KmcPlanField $act[0] 'request'
                    if (!(Test-KmcPlanInteger $cause) -or (Get-KmcPlanField $a 'cause') -ne $cause) { throw "$label changed the cause of its opportunity." }
                    if ($cause -ne 0) {
                        if ($null -ne $request -or $causes -notcontains $cause) { throw "$label answers a different roll." }
                    } else {
                        $asks = @($events.Where({ $_.k -ceq 'request' -and $_.n -eq $request }))
                        if (!(Test-KmcPlanInteger $request) -or $request -le $issued -or $request -ge $e.n -or $asks.Count -ne 1) { throw "$label lacks a native request." }
                        $ask = $asks[0]
                        if ($ask.unit -cne $by -or $ask.to -cne $target -or !(Test-KmcPlanInteger $ask.roll) -or $causes -notcontains $ask.roll -or
                            $ask.by -cne $rules[[string]$ask.roll].by -or (Get-KmcPlanField $ask 'accepted') -isnot [bool] -or !$ask.accepted -or
                            !(Test-KmcPlanInteger (Get-KmcPlanField $ask 'command')) -or $ask.command -ne $a.order -or
                            !(Test-KmcPlanInteger (Get-KmcPlanField $ask 'answer')) -or $ask.answer -ne $r.id) {
                            throw "$label lacks the command and roll of its accepted native request."
                        }
                    }
                }
                $answers[$a.order] = $true
            }
            $weapon = @($events.Where({ $_.k -ceq 'weapon' -and $_.attack -eq $a.id -and $_.by -ceq $by }))
            if ($weapon.Count -ne 1 -or $weapon[0].n -le $issued -or $weapon[0].n -ge $e.n) { throw "$label is outside its weapon rule." }
            $bound[$key] = $a
        } else {
            $a = $bound[$key]
            if (!$a) { throw "$label has no declared swing." }
            $r = $rules[[string]$a.roll]
            if ($e.roll -ceq 'confirm') {
                if ($e.rule -ne $r.id -or $e.n -ge $r.n) { throw "$label is not the attack roll." }
            } else {
                $d = $rules[[string]$a.deal]; $c = $rules[[string]$e.rule]
                if (!$d -or !$c -or $d.k -cne 'deal' -or $c.k -cne 'calc' -or $d.fake -or $d.roll -ne $r.id -or $d.attack -ne $a.id -or
                    $d.by -cne $by -or $d.to -cne $struck -or $c.by -cne $by -or $c.to -cne $struck -or $d.calc -ne $c.id -or $c.deal -ne $d.id -or
                    $c.parent -ne $d.id -or $r.n -ge $e.n -or $e.n -ge $c.n -or $c.n -ge $d.n -or $d.n -ge $a.n) { throw "$label is not the attack's damage calculation." }
            }
        }
    }
    foreach ($force in $Run.forced.Where({ $_.step -ceq $step -and $_.roll -cin @('attack','confirm','damage') -and (!$Strike -or $_.unit -ceq $Strike) })) {
        if ($prior[$force.number] -ne $force.values.Count) { throw "$step lacks the declared $($force.roll) die of $($force.unit)." }
    }
}

# The strike of a step (by default the rider's charge; with Charge false the actor's first ordinary attack): its order, weapon statistics,
# roll, calculation and delivery bound into one native chain in that step, the hit points it took, and what followed it. Of a charge with Pounce
# (Several) the swing At.
function Get-KmcPlanStrike($Run, [string]$Step, [string]$By = 'rider', [string]$To, [bool]$Charge = $true, [switch]$Opportunity, [switch]$Several, [int]$At = 0) {
    $row = Get-KmcPlanRow $Run $Step
    if (-not $To) { $To = [string](@($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].target) }
    $attacks = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = $By } | Where-Object { $_.opportunity -eq [bool]$Opportunity -and
        (!$Opportunity -or $_.n -gt $row.result.issued) })
    if ($attacks.Count -eq 0 -and $null -ne (Get-KmcPlanUnstarted $Run.events $Step $By)) { throw "The game finished the order of $By in step $Step without a start and without a blow." }
    if ($attacks.Count -le $At -or (($Charge -or $Opportunity) -and $attacks.Count -ne 1 -and -not $Several) -or $attacks[$At].to -cne $To) { throw "Step $Step holds not exactly one attack of $By against $To." }
    $attack = $attacks[$At]
    if ($attack.charge -ne $Charge) { throw "The attack of step $Step is $(if ($Charge) { 'no' } else { 'a' }) charge." }
    if (-not $Opportunity -and ($attack.first -ne ($At -eq 0) -or $attack.number -ne $At -or $attack.order -eq 0) -or ($Charge -and $attack.order -ne $row.result.order)) { throw "The attack of step $Step is not $(if ($At) { "number $At" } else { 'the first' }) of its own order." }
    # The product marks the one strike its charge effects act on: a mounted charge's first. Whether it is one, the plan says, and the record agrees.
    $ridden = $Charge -and (Test-KmcPlanRidden $Run.plan $Step); if ($Charge) { Assert-KmcPlanEqual (Get-KmcPlanField $row.result 'mounted') $ridden "$Step mounted charge" }
    # A Ranger delivers a mounted charge without the Cavalier's qualifying bonus.
    $ranger = $Run.plan.name -ceq 'cotw-charge' -and $By -ceq 'second'
    Assert-KmcPlanEqual $attack.qualifies ($ridden -and ($At -eq 0) -and !$ranger) "$Step qualifying strike"
    $one = { param($Kind, [scriptblock]$Match) $all = @($Run.events | Where-Object { $_.k -ceq $Kind } | Where-Object $Match)
        if ($all.Count -ne 1 -or $all[0].step -cne $Step -or $all[0].by -cne $By) { throw "Step $Step does not bind one $Kind to its attack." }; $all[0] }
    $roll = & $one 'roll' { $_.id -eq $attack.roll -and $_.attack -eq $attack.id }
    $weapon = & $one 'weapon' { $_.attack -eq $attack.id }
    if ($roll.to -cne $To -or $roll.charge -ne $Charge -or $weapon.weapon -cne $attack.weapon -or $weapon.n -ge $roll.n -or $roll.n -ge $attack.n) { throw "Step $Step does not bind its roll and weapon statistics." }
    $deals = @($Run.events | Where-Object { $_.k -ceq 'deal' -and $_.attack -eq $attack.id -and -not $_.fake }); $deal = $null; $calc = $null
    if ($deals.Count -ne [int][bool]$roll.hit) { throw "Step $Step holds $($deals.Count) deliveries of its attack." }
    if ($deals.Count) {
        $deal = $deals[0]
        if ($deal.id -ne $attack.deal -or $deal.roll -ne $roll.id -or $deal.step -cne $Step -or $deal.by -cne $By -or $deal.to -cne $To) { throw "The delivery of step $Step is not its attack's own on $To." }
        $calc = & $one 'calc' { $_.id -eq $deal.calc -and $_.deal -eq $deal.id }
        if ($calc.to -cne $To -or $roll.n -ge $calc.n -or $calc.n -ge $deal.n -or $deal.n -ge $attack.n) { throw "Step $Step does not bind its calculation and delivery." }
    }
    # Every delivery of the step, by anyone to anyone, is one attack's own: one for each attack that hit, none beside them.
    $hits = @(Get-KmcPlanEvents $Run $Step 'attack' | Where-Object { $a = $_; @($Run.events | Where-Object { $_.k -ceq 'roll' -and $_.id -eq $a.roll -and $_.hit }).Count })
    $real = @(Get-KmcPlanEvents $Run $Step 'deal' | Where-Object { -not $_.fake })
    foreach ($e in $real) { if (@($hits | Where-Object { $_.deal -eq $e.id -and $_.id -eq $e.attack -and $_.by -ceq $e.by }).Count -ne 1) { throw "Step $Step holds a delivery of $($e.damage) by $($e.by) that no attack made." } }
    if ($real.Count -ne $hits.Count) { throw "Step $Step holds $($real.Count) deliveries for $($hits.Count) hits." }
    # The target lost exactly what was delivered to it in this step.
    $hp = [int](Get-KmcPlanState $Run $Step $To -Before).hp
    foreach ($e in @(Get-KmcPlanEvents $Run $Step 'deal' @{ to = $To } | Where-Object { -not $_.fake })) { $hp -= [int]$e.damage; Assert-KmcPlanEqual $e.hp $hp "$Step hit points after delivery $($e.n)" }
    Assert-KmcPlanEqual (Get-KmcPlanState $Run $Step $To).hp $hp "$Step hit points"
    $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]
    Assert-KmcPlanAttackOwnership $Run $row $want -Strike $By
    $order = if ($By -ceq $want.actor) { $row.result.order } else { $row.result.alsoOrder }
    if ($attack.order -ne $order) { throw "$Step strike is not its submitted order." }
    return [pscustomobject]@{ step = $row; attack = $attack; roll = $roll; weapon = $weapon; deal = $deal; calc = $calc
        chunks = @(if ($calc) { $calc.chunks }); maneuvers = @(Get-KmcPlanEvents $Run $Step 'maneuver' @{ by = $By }); saves = @(Get-KmcPlanEvents $Run $Step 'save' @{ by = $To })
        buffs = @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = $To }) }
}

# The modifiers one feature or buff (its native name) gave to one rule: exactly one of this value and type, or with 0 none at all.
function Assert-KmcPlanModifier($Rows, [string]$Source, [int]$Value, [string]$Type, [string]$What) {
    $own = @($Rows | Where-Object { [string]$_.s -clike "${Source}:*" })
    if ($Value -eq 0) { if ($own.Count) { throw "$What holds $($own[0].v) $($own[0].d) of $Source." }; return }
    if ($own.Count -ne 1 -or $own[0].v -ne $Value -or $own[0].d -cne $Type) { throw "$What lacks $Value $Type of $Source." }
    # Equal types do not add up: a higher one from elsewhere would leave this one listed and without effect.
    if ($Type -cnotin @('UntypedStackable','Dodge','Circumstance') -and @($Rows | Where-Object { $_.d -ceq $Type -and $_.v -gt $Value }).Count) { throw "$What hides $Source under a higher $Type bonus." }
}
# Every foe beside the target at a strike, for an owner within Feet of it: whether it is fit (conscious, in the fight, in sight, targetable) and
# whether it is near, from the bodies and places recorded there; With is the mount he rides, whose body counts too.
function Get-KmcPlanFoes($Run, $Strike, [string]$Owner, [double]$Feet, [string]$With) {
    return @($Strike.attack.foes | ForEach-Object { $name = [string]$_[0]; $foe = $Strike.attack.standing.$name
        $edges = @(@($Owner, $With) | Where-Object { $_ } | ForEach-Object { $own = $Strike.attack.standing.$_; [Math]::Sqrt([Math]::Pow([double]$own[0] - [double]$foe[0], 2) + [Math]::Pow([double]$own[1] - [double]$foe[1], 2)) - [double]$Run.units.$_.body - [double]$Run.units.$name.body })
        [pscustomobject]@{ name = $name; fit = $_[1] -and $_[2] -and $_[3] -and $_[4]; near = ($edges | Measure-Object -Minimum).Minimum -le $Feet * 0.3048 + 0.001; edge = ($edges | Measure-Object -Minimum).Minimum } })
}
# The foe's own sight of the attacker at a strike: not blind, the attacker not hidden from it, and its native line of sight.
function Assert-KmcPlanSeen($Strike, [string]$Foe, [string]$What) { $own = @($Strike.attack.sight | Where-Object { [string]$_[0] -ceq $Foe }); if ($own.Count -ne 1 -or $own[0][1] -ne $false -or $own[0][2] -ne $false -or $own[0][3] -ne $true) { throw "$Foe did not see $($Strike.attack.by) at $What." } }
# The units an observed ability of the step's actor could take at that moment, by the native question.
function Get-KmcPlanTakes($Run, [string]$Step) { return @((Get-KmcPlanRow $Run $Step).result.targets | Where-Object { $_[1] -eq $true -and $_[2] -eq $true } | ForEach-Object { [string]$_[0] }) }
# What one order's act was charged: the action at Index (0 standard, 1 move, 2 swift), six seconds less the time since its start, and no other.
function Assert-KmcPlanCost($Run, [string]$Step, [string]$Unit, [int]$Index) {
    $command = (Get-KmcPlanRow $Run $Step).result.command; $act = @(Get-KmcPlanEvents $Run $Step 'command' @{ unit = $Unit; phase = 'act' } | Where-Object { $_.command -eq $command }); $begun = @(Get-KmcPlanEvents $Run $Step 'command' @{ unit = $Unit; phase = 'start' } | Where-Object { $_.command -eq $command })
    if ($act.Count -ne 1 -or $begun.Count -ne 1) { throw "$Step holds no single act and start of its order." }; $paid = @($act[0].paid); $had = @((Get-KmcPlanState $Run $Step $Unit -Before).actions); $due = 6 - ([double]$act[0].t - [double]$begun[0].t)
    if ($paid.Count -ne 3 -or [Math]::Abs([double]$paid[$Index] - $due) -gt 0.3) { throw "$Step paid $($paid -join '/'), not $due s at $Index." }
    foreach ($i in 0..2) { if ($i -ne $Index -and [double]$paid[$i] -gt [double]$had[$i]) { throw "$Step paid another action too: $($paid -join '/')." } }
}
# What is left of an action after some seconds: the clock takes it in real time and stands still inside a turn.
function Get-KmcPlanLeft($Had, [double]$Seconds, [bool]$Turn) { if ($Turn) { return [double]$Had }; return [Math]::Max(0.0, [double]$Had - $Seconds) }
# The whole payment of one ability in a fight (D1): one act of its actor, of the declared kind, for six seconds of its own action less the time
# since its start (Action is 0 standard, 2 swift, 3 none); every other action, and all of a ridden mount's, are what the time leaves of them.
function Assert-KmcPlanSpends($Run, [string]$Step, [int]$Action) {
    $row = Get-KmcPlanRow $Run $Step; $actor = [string]@($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].actor; $kind = @{ 0 = 'Standard'; 2 = 'Swift'; 3 = 'Free' }[$Action]; $names = 'standard','move','swift'
    $acts = @(Get-KmcPlanEvents $Run $Step 'command' @{ phase = 'act' } | Where-Object { [string]$_.unit -cin @($actor, "${actor}Mount") })
    if ($acts.Count -ne 1 -or $acts[0].unit -cne $actor -or $acts[0].command -ne $row.result.command -or $acts[0].action -cne $kind -or $row.result.action -cne $kind) { throw "$Step is not one $kind action of $actor." }
    $act = $acts[0]; $turn = $null -ne (Get-KmcPlanField $act 'turn'); $near = if ($turn) { 0.005 } else { 0.3 }; $paid = @($act.paid); if ($paid.Count -ne 3) { throw "$Step does not show its payment." }
    foreach ($unit in @($actor) + @(if (Test-KmcPlanRidden $Run.plan $Step) { "${actor}Mount" })) {
        $before = Get-KmcPlanState $Run $Step $unit -Before; $after = Get-KmcPlanState $Run $Step $unit; if ($before.combat -ne $true -or $after.combat -ne $true) { throw "$Step was not used in a fight of $unit." }
        foreach ($i in 0..2) {
            if ($unit -ceq $actor -and $i -eq $Action) { continue }
            $seen = @(, @([double]$after.t, [double]$after.actions[$i])); if ($unit -ceq $actor) { $seen += , @([double]$act.t, [double]$paid[$i]) }
            foreach ($at in $seen) { $due = Get-KmcPlanLeft $before.actions[$i] ($at[0] - [double]$before.t) $turn; if ([Math]::Abs($at[1] - $due) -gt $near) { throw "$Step changed another action, the $($names[$i]) one of $unit`: $($at[1]) s, not $([Math]::Round($due, 2))." } }
        }
        if ($unit -cne $actor -or $Action -eq 3) { continue }
        Assert-KmcPlanEqual $before.actions[$Action] 0 "$Step $($names[$Action]) action before"; Assert-KmcPlanPaid $Run $act $Action $Step
        $due = Get-KmcPlanLeft $paid[$Action] ([double]$after.t - [double]$act.t) $turn; if ([Math]::Abs([double]$after.actions[$Action] - $due) -gt $near) { throw "$Step left $($after.actions[$Action]) s of its action, not $([Math]::Round($due, 2))." }
    }
}
# In real time the action that an ability took runs down with the clock in every state of its actor until the named step, seen on its way and at
# its end. The plan gives him no other order for that action in between.
function Assert-KmcPlanRunsDown($Run, [string]$Step, [int]$Action, [string]$Until) {
    $actor = [string]@($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].actor; $act = @(Get-KmcPlanEvents $Run $Step 'command' @{ unit = $actor; phase = 'act' })[0]; $end = [double]$act.t + [double]$act.paid[$Action]; $way = 0; $back = $false
    $ids = [string[]]@($Run.steps | ForEach-Object { [string]$_.id }); $from = [Array]::IndexOf($ids, $Step); $to = [Array]::IndexOf($ids, $Until)
    foreach ($i in $from..$to) {
        $row = $Run.steps[$i]; $states = @($(if ($i -ne $from) { $row.before }) ; $row.after; Get-KmcPlanField $row.result 'units') | Where-Object { $null -ne $_ -and $_.unit -ceq $actor }
        foreach ($state in $states) {
            $due = [Math]::Max(0.0, $end - [double]$state.t); $left = [double]$state.actions[$Action]
            if ($state.combat -ne $true -or [Math]::Abs($left - $due) -gt 0.3) { throw "The action of $Step did not run with the clock: $left s left at $($row.id), not $([Math]::Round($due, 2))." }
            if ([double]$state.t -ge [double]$act.t + 0.9 -and $left -gt 0) { $way++ }; $back = $due -eq 0 -and $left -eq 0
        }
    }
    if ($way -eq 0 -or -not $back) { throw "The action of $Step was not seen running down to its end by $Until." }
}
# A toggle in a fight that really changes and costs nothing: no order, and no action of its owner or the mount he rides, all of them free before.
function Assert-KmcPlanToggleFree($Run, [string]$Step) {
    $row = Get-KmcPlanRow $Run $Step; $want = @($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0]; $actor = [string]$want.actor
    if ($row.result.held -ne $true -or $row.result.was -isnot [bool] -or $row.result.was -eq $want.on) { throw "$Step did not change its toggle." }
    foreach ($unit in @($actor) + @(if (Test-KmcPlanRidden $Run.plan $Step) { "${actor}Mount" })) {
        if (@(Get-KmcPlanEvents $Run $Step 'command' @{ unit = $unit }).Count) { throw "$Step gave $unit an order." }
        foreach ($state in (Get-KmcPlanState $Run $Step $unit -Before), (Get-KmcPlanState $Run $Step $unit)) { $has = (@($state.actions)[0..2] | ForEach-Object { [double]$_ }) -join '/'; if ($state.combat -ne $true -or $has -cne '0/0/0') { throw "$Step was not free for $unit in a fight: $has." } }
    }
}
# The turns of the fight as they started, without the ridden mount's own preparation inside its rider's turn.
function Get-KmcPlanTurns($Run) { return @($Run.events | Where-Object { $_.k -ceq 'turn' -and $_.phase -ceq 'start' -and [string]$_.unit -ceq [string]@($_.turn)[1] }) }
# An attack roll's bonus beside the native flanking bonus of the moment.
function Get-KmcPlanBonus($Roll) { return [int]$Roll.bonus - [int]$Roll.calculation.flanking }
function Get-KmcPlanAbilityBonus($State, [string]$Stat) { return [int][Math]::Floor(([int]$State.stats.$Stat - 10) / 2) }
function Get-KmcPlanPool($State, [string]$Resource) {
    $own = @($State.resources | Where-Object { [string]$_[0] -clike "${Resource}:*" })
    if ($own.Count -ne 1) { throw "$($State.unit) holds $($own.Count) pools $Resource." }
    return [int]$own[0][1]
}
# A state's buffs of one native name, by one caster if named.
function Get-KmcPlanBuffs($State, [string]$Buff, [string]$Caster) { return @($State.buffs | Where-Object { [string]$_.buff -clike "${Buff}:*" -and (-not $Caster -or $_.caster -ceq $Caster) }) }

# The whole duration from its native start: now in real time, the start of the current turn in turn-based combat, where the clock stands still.
# Compared in whole milliseconds, as recorded: a difference of doubles can pass a limit that it only reaches.
function Assert-KmcPlanGiven($Given, [double]$Seconds, [string]$What) {
    $turn = Get-KmcPlanField $Given 'turn'; $from = if ($null -ne $turn) { [double]@($turn)[2] } else { [double]$Given.t }
    $ms = { param($Value) [Math]::Round(1000 * [double]$Value) }
    if ($null -eq $Given.seconds -or $null -eq $Given.end -or [Math]::Abs((& $ms $Given.end) - (& $ms $from) - (& $ms $Seconds)) -gt 5 -or [Math]::Abs((& $ms $Given.t) + (& $ms $Given.seconds) - (& $ms $Given.end)) -gt 5) { throw "$What was not given for $Seconds s." }
}
# Where one unit stood when a step's effect went out from its caster: the space between them, the native sight, and the first place recorded for it
# from that step on (nobody moves between a cast and the observation after it).
function Get-KmcPlanSight($Run, [string]$Step, [string]$Name) {
    $row = Get-KmcPlanRow $Run $Step; $seen = @(@($row.result.field) | Where-Object { $_[0] -ceq $Name }); if ($seen.Count -ne 1) { return 'nothing is recorded of it' }
    $at = @($Run.steps | Select-Object -Skip ([Array]::IndexOf(@($Run.steps | ForEach-Object { [string]$_.id }), $Step)) | ForEach-Object { @($_.before) + @($_.after) } | Where-Object { $null -ne $_ -and $_.unit -ceq $Name })
    return "$([Math]::Round([double]$seen[0][1] - [double]$seen[0][2], 2)) m from $(@($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].actor), $(if ($seen[0][3]) { 'in' } else { 'out of' }) sight, at $(if ($at.Count) { @($at[0].at) -join ' ' } else { 'no recorded place' })"
}
# Everyone an effect around the caster reaches by the native test (GameHelper.IsUnitInRange: distance to the target's edge, and sight), from
# the places recorded with the cast: exactly these units, each once, and no enemy.
function Assert-KmcPlanReached($Run, [string]$Step, [string]$Buff, [double]$Feet, [double]$Seconds, [string[]]$Among) {
    $row = Get-KmcPlanRow $Run $Step; $caster = [string]@($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].actor; $all = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -clike "${Buff}:*" }); $field = @($row.result.field)
    $live = @(Get-KmcPlanNames $Run.units | Where-Object { $name = $_; @($Run.party) -ccontains $name }); if (@($live | Where-Object { $name = $_; @($field | Where-Object { $_[0] -ceq $name }).Count -ne 1 }).Count) { throw "$Step does not record where every ally stood." }
    $due = @($field | Where-Object { $_[0] -ceq $caster -or $_[4] -and $_[5] -and $_[3] -and [double]$_[1] -le $Feet * 0.3048 + [double]$_[2] } | ForEach-Object { [string]$_[0] } | Sort-Object)
    if ((@($all | ForEach-Object { [string]$_.unit } | Sort-Object) -join ',') -cne ($due -join ',')) { throw "$Step reached $(@($all | ForEach-Object { [string]$_.unit } | Sort-Object) -join ','), not $($due -join ',')." }
    foreach ($name in $Among) { if ($due -cnotcontains $name) { throw "$name was not in reach of $Step`: $(Get-KmcPlanSight $Run $Step $name)." } }
    foreach ($given in $all) { if ($given.caster -cne $caster -or $Run.party -cnotcontains [string]$given.unit) { throw "$Step gave $Buff of $($given.caster) to $($given.unit)." }; Assert-KmcPlanGiven $given $Seconds "$Buff of $Step on $($given.unit)" }
    return $all
}
# A refusal because the pool is empty and for no other reason: the ability is still held, its own conditions hold, nothing is ordered or given.
function Assert-KmcPlanSpent($Run, [string]$Step, [string]$Resource) {
    $row = Get-KmcPlanRow $Run $Step; $actor = [string]@($Run.plan.steps | Where-Object { $_.id -ceq $Step })[0].actor; $pool = @($row.result.pool)
    if ($row.result.held -ne $true -or $row.result.checks -ne $true -or $row.result.available -ne $false -or $row.result.acted -ne $false -or $null -ne (Get-KmcPlanField $row.result 'command')) { throw "$Step is not the refusal of a held ability." }
    if ($pool.Count -ne 3 -or [string]$pool[0] -cnotlike "${Resource}:*" -or $pool[1] -ne 0 -or $pool[2] -lt 1) { throw "$Step was not refused for its empty pool." }
    foreach ($state in (Get-KmcPlanState $Run $Step $actor -Before), (Get-KmcPlanState $Run $Step $actor)) { Assert-KmcPlanEqual (Get-KmcPlanPool $state $Resource) 0 "$Step uses" }
    if (@(Get-KmcPlanEvents $Run $Step 'buff+').Count -or @(Get-KmcPlanEvents $Run $Step 'command' @{ unit = $actor; phase = 'act' }).Count) { throw "$Step gave something." }
}
# The opportunity attacks of one unit that one feature gave for one attack roll, against that roll's target or the unit named: native's own
# command, its strike, and the one opportunity spent.
function Get-KmcPlanAnswers($Run, [string]$By, [string]$Source, $Cause, [string]$Against = [string]$Cause.to) {
    return @(foreach ($act in @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' -and $_.type -ceq 'UnitAttackOfOpportunity' -and $_.unit -ceq $By -and $_.cause -eq $Cause.id })) {
        $strike = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.opportunity -and $_.by -ceq $By -and $_.order -eq $act.command }); $asked = @($Run.events | Where-Object { $_.k -ceq 'aoo' -and $_.unit -ceq $By -and $_.n -lt $act.n -and $_.n -gt $Cause.n -and $_.to -ceq $act.to } | Select-Object -Last 1)
        if ([string]$act.source -cnotlike "${Source}:*" -or $act.result -cne 'Success' -or $strike.Count -ne 1 -or $strike[0].to -cne $Against -or $asked.Count -ne 1 -or $strike[0].n -le $Cause.n) { throw "An opportunity attack of $By is not the one answer of $Source to roll $($Cause.n)." }
        [pscustomobject]@{ strike = $strike[0]; left = [int]$asked[0].left; asked = $asked[0] } })
}
# A buff's own end, by its native clock: it is removed once, only when its time has run out, with nothing left of it and at most a tick late.
# In turn-based combat the rounds count from the start of the turn it was given in, and it goes when its caster's or its owner's turn starts.
function Assert-KmcPlanEnded($Run, $Given, [double]$Seconds, [string]$What) {
    $turns = $null -ne (Get-KmcPlanField $Given 'turn')
    Assert-KmcPlanGiven $Given $Seconds $What
    $gone = @($Run.events | Where-Object { $_.k -ceq 'buff-' -and $_.instance -eq $Given.instance }); $expiry = [double]$Given.t + [double]$Given.seconds
    if ($gone.Count -ne 1 -or $gone[0].unit -cne $Given.unit -or $null -eq $gone[0].seconds -or [double]$gone[0].seconds -gt 0.005 -or [double]$gone[0].t -lt $expiry - 0.005) { throw "$What did not last its rounds." }
    if ($turns) {
        $turn = @(Get-KmcPlanField $gone[0] 'turn'); if ($turn.Count -ne 3 -or [string]$turn[1] -cnotin @([string]$Given.caster, [string]$Given.unit)) { throw "$What did not end with a turn of its caster or its owner." }
        if ([double]$turn[2] -lt $expiry - 0.005 -or [double]$turn[2] -gt $expiry + 0.5) { throw "$What did not end at the first such turn after its rounds." }
    }
    elseif ([double]$gone[0].t -gt $expiry + 0.5) { throw "$What lasted longer than its rounds." }
}
# A state in which the buff is still running, with exactly the rest of the time it was given. No remaining time (null) is a permanent buff.
function Assert-KmcPlanRunning($State, $Given, [string]$What) {
    $own = @($State.buffs | Where-Object { $_.instance -eq $Given.instance })
    if ($own.Count -ne 1 -or $null -eq $own[0].seconds -or [Math]::Abs([double]$State.t + [double]$own[0].seconds - [double]$Given.t - [double]$Given.seconds) -gt 0.005) { throw "$What is not running out its own time." }
}

# What native charged for one command, read right after its act: the whole six seconds of its action, in real time less the time since its start.
function Assert-KmcPlanPaid($Run, $Act, [int]$Action, [string]$What) {
    $begun = @($Run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'start' -and $_.command -eq $Act.command }); $paid = Get-KmcPlanField $Act 'paid'; if ($begun.Count -ne 1 -or $null -eq $paid) { throw "$What does not show its start and its payment." }
    $due = if ($null -ne (Get-KmcPlanField $Act 'turn')) { 6 } else { 6 - ([double]$Act.t - [double]$begun[0].t) }; if ([Math]::Abs([double]$paid[$Action] - $due) -gt 0.3) { throw "$What paid $($paid[$Action]) s, not $([Math]::Round($due, 2))." }
}
# Danger Ward (Order of the Paw). One cast: a standard action (native charges it in combat only) and one use of its own pool, and its buff for a minute on everyone in reach.
function Assert-KmcPlanWardCast($Run, [string]$Step, [string]$Save, [string[]]$Among) {
    $before = Get-KmcPlanState $Run $Step 'rider' -Before; $after = Get-KmcPlanState $Run $Step 'rider'; $act = @(Get-KmcPlanEvents $Run $Step 'command' @{ unit = 'rider'; phase = 'act' })
    if ($act.Count -ne 1 -or $act[0].action -cne 'Standard') { throw "$Step is not one standard action." }
    if ($before.combat) { Assert-KmcPlanEqual $before.actions[0] 0 "$Step standard action before"; Assert-KmcPlanPaid $Run $act[0] 0 $Step } else { foreach ($standard in (Get-KmcPlanField $act[0] 'paid')[0], $after.actions[0]) { if ([double]$standard -gt [double]$before.actions[0]) { throw "$Step paid a standard action outside combat." } } }; for ($i = 1; $i -lt 3; $i++) { if ([double]$after.actions[$i] -gt [double]$before.actions[$i]) { throw "$Step did not cost a standard action alone." } }
    Assert-KmcPlanEqual (Get-KmcPlanPool $before "CavalierPawWard${Save}Resource") 1 "$Step uses before"; Assert-KmcPlanEqual (Get-KmcPlanPool $after "CavalierPawWard${Save}Resource") 0 "$Step uses after"
    return Assert-KmcPlanReached $Run $Step "CavalierPawWard${Save}Buff" 30 60 $Among
}
# One failed save of a recipient under a ward of that kind, against a hostile's spell. With two dice the ward answered: the second counts, at 4 more,
# that ward is gone and the immediate action is paid (six seconds in real time, a debt in turn-based combat). With one die the same ward stands with
# its first end and nothing was spent. The recipient could have reacted at that moment; Swift tells whether its swift action was free then (in turn-based combat a paid one
# stays listed until the next turn, and only a debt holds a reaction back).
function Get-KmcPlanWard($Run, [string]$Step, [string]$Unit, [string]$Type, [string]$Caster, [int]$Dice, [bool]$Swift = $true) {
    $all = @(Get-KmcPlanEvents $Run $Step 'save'); if ($all.Count -ne 1 -or $all[0].by -cne $Unit -or $all[0].type -cne $Type -or $all[0].caster -cne $Caster -or $all[0].auto) { throw "$Step is not one $Type save of $Unit against $Caster." }
    $save = $all[0]; $before = Get-KmcPlanState $Run $Step $Unit -Before; $after = Get-KmcPlanState $Run $Step $Unit; $own = [int]$before.stats."Save$Type"; $ward = "CavalierPawWard${Type}Buff"; $answered = $Dice -eq 2; $turns = $null -ne (Get-KmcPlanField $save 'turn')
    $able = @(Get-KmcPlanField $save 'able'); if ($able.Count -ne 3 -or $able[0] -ne $true -or $able[1] -ne $true) { throw "$Unit could not react at the save of $Step." }; if (-not $turns) { Assert-KmcPlanEqual $able[2] $Swift "$Step free swift action at the save" }
    $thrown = @($Run.events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $save.id } | Sort-Object n); if ($thrown.Count -ne $Dice -or @($thrown | Where-Object { $_.die -ne 20 -or $_.rolls -ne 1 }).Count) { throw "The save of $Step rolled $($thrown.Count) dice, not $Dice." }
    # The first die fails by the difficulty class, not as a natural 1.
    $first = [int]$thrown[0].value; if ($first -le 1 -or $first -eq 20 -or $first + $own -ge [int]$save.dc) { throw "The first die of $Step did not fail against the difficulty class." }
    $shown = if ($answered) { "$($thrown[1].value),$first,$($thrown[1].value)" } else { "$first" }; Assert-KmcPlanEqual (@($save.d20) -join ',') $shown "$Step dice"; Assert-KmcPlanEqual $save.reroll $(if ($answered) { "Danger Ward: $Type" } else { $null }) "$Step reroll"
    Assert-KmcPlanEqual $save.stat ($own + $(if ($answered) { 4 } else { 0 })) "$Step saving throw bonus"
    # The wards of that kind by their own identity: given by a cast of this ward, running to the end they were given, and gone or untouched afterwards.
    $held = @(Get-KmcPlanBuffs $before $ward); $left = @(Get-KmcPlanBuffs $after $ward); $casts = @($Run.plan.steps | Where-Object { $_.do -ceq 'cast' -and $_.ability -ceq "Order.Paw.Ward.$Type.Ability" } | ForEach-Object { $_.id })
    foreach ($one in $held) { $given = @($Run.events | Where-Object { $_.k -ceq 'buff+' -and $_.instance -eq $one.instance }); if ($given.Count -ne 1 -or $casts -cnotcontains [string]$given[0].step) { throw "The $Type ward of $Unit in $Step was not given by its cast." }; Assert-KmcPlanRunning $before $given[0] "The $Type ward of $Unit in $Step"; Assert-KmcPlanEqual $one.end $given[0].end "$Step end of the ward" }
    $spent = @($held | Where-Object { $id = $_.instance; @($left | Where-Object { $_.instance -eq $id }).Count -eq 0 }); if ($held.Count -eq 0) { throw "$Unit had no $Type ward in $Step." }; Assert-KmcPlanEqual $spent.Count ([int]$answered) "$Step wards spent"
    foreach ($one in $left) { $old = @($held | Where-Object { $_.instance -eq $one.instance }); if ($old.Count -ne 1) { throw "$Step gave $Unit a fresh ward." }; Assert-KmcPlanEqual $one.end $old[0].end "$Step end of the ward afterwards" }
    $paid = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { [string]$_.buff -cmatch '^MountedCombat(Owed|Window|Spent)Buff:' }); Assert-KmcPlanEqual $paid.Count ([int]$answered) "$Step reactions paid"
    if ($answered) {
        if ($paid[0].unit -cne $Unit -or [string]$paid[0].buff -cnotlike $(if ($turns) { 'MountedCombatOwedBuff:*' } else { 'MountedCombatWindowBuff:*' })) { throw "$Step was paid by $($paid[0].unit) with $($paid[0].buff)." }
        if ($turns) { if ($null -ne $paid[0].seconds) { throw "The debt of $Step ends by itself." } } else { Assert-KmcPlanGiven $paid[0] 6 "The reaction of $Step" }
    }
    $due = if ($answered -and -not $turns) { [Math]::Max(0.0, 6 - ([double]$after.t - [double]$save.t)) } elseif ($turns) { [double]$before.actions[2] } else { [Math]::Max(0.0, [double]$before.actions[2] - ([double]$after.t - [double]$before.t)) }
    if ([Math]::Abs([double]$after.actions[2] - $due) -gt 0.3) { throw "$Step left a swift action of $($after.actions[2]) s, not $([Math]::Round($due, 2))." }
    $taken = @(Get-KmcPlanEvents $Run $Step 'buff+' @{ unit = $Unit } | Where-Object { $_.caster -ceq $Caster }); Assert-KmcPlanEqual $taken.Count ([int](-not $save.passed)) "$Step effects of the spell"; if ($taken.Count -and $taken[0].n -lt $save.n) { throw "$Step took effect before its save." }
    return [pscustomobject]@{ save = $save; before = $before; after = $after; paid = $(if ($answered) { $paid[0] }); taken = $taken; ward = $(if ($answered) { $spent[0].instance } else { @($held | ForEach-Object { $_.instance })[0] }); agreed = @($before.toggles | Where-Object { [string]$_ -clike 'CavalierPawWardReactionToggle:*' }).Count -eq 1 }
}
# The maneuver bonus of one check is its own parts and its listed, named bonuses; Canine Ferocity is one of this value among them, or none.
function Assert-KmcPlanFerocity($Run, $Maneuver, [int]$Bonus) {
    $c = @($Run.events | Where-Object { $_.k -ceq 'cmb' -and $_.parent -eq $Maneuver.id }); if ($c.Count -ne 1) { throw 'A maneuver shows no bonus.' }; $own = @($c[0].sources | Where-Object { [string]$_.s -clike 'CavalierPawFerocityFeature:*' })
    if ($own.Count -ne [int]($Bonus -ne 0) -or ($own.Count -and $own[0].v -ne $Bonus)) { throw "The trip of $($Maneuver.by) has not $Bonus of Canine Ferocity." }; if (@($c[0].sources | Where-Object { -not $_.s }).Count) { throw "The trip of $($Maneuver.by) has a bonus without a source." }
    $parts = @($c[0].parts); if ($parts.Count -ne 5 -or @($parts | Where-Object { -not (Test-KmcPlanInteger $_) }).Count) { throw "The trip of $($Maneuver.by) does not show the five parts of its maneuver bonus." }; $base = 0; foreach ($part in $parts) { $base += [int]$part }
    # Native fills its parts (attack bonus, Strength, size and the rest). Proper Flanking 2 replaces that rule for a maneuver inside a weapon attack: no part is
    # filled, it rolls the same attack once more without a die, as a certain miss, and takes its bonus. Then the base is the bonus of the attack that hit, shown by both rolls.
    if (@($parts | Where-Object { $_ -ne 0 }).Count -eq 0) {
        $blow = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $Maneuver.parent }); $hit = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $blow.Count -eq 1 -and $_.id -eq $blow[0].roll })
        $again = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $blow.Count -eq 1 -and $_.n -gt $blow[0].n -and $_.n -lt $c[0].n -and $_.by -ceq $Maneuver.by -and $_.to -ceq $Maneuver.to -and $_.attack -eq 0 -and $_.auto -ceq 'miss' -and $_.hit -eq $false -and $_.result -ceq 'Miss' -and (Get-KmcPlanDie $_.d20) -eq 0 })
        if ($hit.Count -ne 1 -or $hit[0].hit -ne $true -or $hit[0].attack -ne $blow[0].id -or $blow[0].by -cne $Maneuver.by -or $blow[0].to -cne $Maneuver.to -or $hit[0].by -cne $Maneuver.by -or $hit[0].to -cne $Maneuver.to -or $again.Count -ne 1 -or $again[0].bonus -ne $hit[0].bonus) { throw "The trip of $($Maneuver.by) has neither its own maneuver bonus nor the attack bonus of the attack it follows." }
        $base = [int]$hit[0].bonus
    }
    foreach ($source in @($c[0].sources)) { $base += [int]$source.v }
    Assert-KmcPlanEqual $c[0].result $base 'the maneuver bonus'; Assert-KmcPlanEqual $Maneuver.cmb $c[0].result 'the maneuver bonus used'
}
# The ridden dog's own free trip: one check of the dog against that foe, following its one bite that hit it, with 4 of Canine Ferocity by name, which
# the die needed.
function Assert-KmcPlanDogTrip($Run, [string]$Step, [string]$Foe) {
    $m = @(Get-KmcPlanEvents $Run $Step 'maneuver'); if ($m.Count -ne 1 -or $m[0].by -cne 'riderMount' -or $m[0].to -cne $Foe -or $m[0].type -cne 'Trip') { throw "$Step is not one trip of the dog against $Foe." }
    $bite = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $m[0].parent }); $roll = @($Run.events | Where-Object { $_.k -ceq 'roll' -and $bite.Count -eq 1 -and $_.id -eq $bite[0].roll })
    if ($bite.Count -ne 1 -or $bite[0].by -cne 'riderMount' -or $bite[0].to -cne $Foe -or $bite[0].step -cne $Step -or $bite[0].category -cne 'Bite' -or $bite[0].opportunity -or $roll.Count -ne 1 -or $roll[0].hit -ne $true) { throw "The trip of $Step does not follow a bite of the dog that hit $Foe." }
    Assert-KmcPlanFerocity $Run $m[0] 4; Assert-KmcPlanEqual $m[0].success $true "$Step trip"; Assert-KmcPlanTrue ((Get-KmcPlanDie $m[0].d20) + [int]$m[0].cmb - 4 -lt [int]$m[0].cmd) 'The die would have succeeded without the bonus.'
    Assert-KmcPlanEqual @(Get-KmcPlanEvents $Run $Step 'prone' @{ unit = $Foe }).Count 1 "falls of $Foe"
}
# One armor class of the ridden dog against one attacker: who rides it, the rider's living mark and the dog's own threat on it as they were at that
# roll, and the dodge bonus they give.
function Get-KmcPlanDogArmor($Run, [string]$Step, [string]$By, [string]$Mark, [bool]$Threatens, [int]$Dodge) {
    $s = Get-KmcPlanStrike $Run $Step -By $By -To 'riderMount' -Charge $false; Assert-KmcPlanEqual $s.roll.flatFooted $false "$Step flat-footed"; $around = Get-KmcPlanField $s.roll 'around'
    if ($null -eq $around -or $around.rider -cne 'rider' -or $around.mount -cne $Run.units.riderMount.id) { throw "The dog was not ridden by him in $Step." }; Assert-KmcPlanEqual (@($around.marks) -join ',') $Mark "$Step living marks"
    Assert-KmcPlanEqual (@($around.mountThreatens) -ccontains $Mark) $Threatens "$Step threat of the dog on the mark"; Assert-KmcPlanModifier $s.roll.acModifiers 'CavalierPawChallengeFeature' $Dodge 'Dodge' "The dog's armor class of $Step"
    Assert-KmcPlanEqual ([int]$s.roll.ac - [int](Get-KmcPlanState $Run $Step 'riderMount' -Before).stats.AC) $Dodge "$Step armor class over the dog's own"; return $s
}
# The rider's one-handed longsword against one foe: the flat damage of both native channels together is his Strength, the Challenge on a mark and
# Giant Slayer once or not at all, and the whole of it is counted once, or twice on a critical hit.
function Get-KmcPlanSlay($Run, [string]$Step, [string]$Foe, [string]$Size, [bool]$Marked, [int]$Slayer, [bool]$Critical = $false) {
    $s = Get-KmcPlanStrike $Run $Step -To $Foe -Charge $false; $target = Get-KmcPlanState $Run $Step $Foe -Before; $rider = Get-KmcPlanState $Run $Step 'rider' -Before; $mark = if ($Marked) { 15 } else { 0 }; $strength = Get-KmcPlanAbilityBonus $rider 'Strength'
    Assert-KmcPlanEqual $rider.size 'Small' "$Step rider's size"; Assert-KmcPlanEqual $target.size $Size "$Step foe's size"; Assert-KmcPlanEqual @(Get-KmcPlanBuffs $target 'CavalierChallengeBuff' 'rider').Count ([int]$Marked) "$Step marks"; Assert-KmcPlanModifier $s.weapon.modifiers 'CavalierChallengeFeature' $mark 'UntypedStackable' "The damage of $Step"
    Assert-KmcPlanEqual ([int]$s.weapon.statBonus - $strength) $Slayer "$Step weapon damage over his Strength"; Assert-KmcPlanEqual $s.weapon.additional $mark "$Step additional damage"; Assert-KmcPlanEqual $s.roll.prepared[0][1] ($strength + $mark + $Slayer) "$Step flat damage"
    Assert-KmcPlanEqual $s.roll.hit $true "$Step hit"; Assert-KmcPlanEqual $s.roll.confirmed $Critical "$Step critical hit"; Assert-KmcPlanEqual $s.roll.multiplier 2 "$Step critical multiplier of the longsword"; Assert-KmcPlanFactor $s $(if ($Critical) { 2 } else { 1 }) $Step; return $s
}

# What Mounted Mastery (Order of the Sword, from level 8) adds to the weapon's own damage on a qualifying mounted charge: the Strength modifier of the mount
# as it stood before the step, before any multiplier. Every rider of that order and level must hold the feature; nobody else gets anything.
function Get-KmcPlanMastery($Run, [string]$Step, [string]$By = 'rider') {
    $want = $Run.plan.actors.$By; $level = [int]$want.level; $sheet = $Run.actors.$By.sheet
    foreach ($row in $Run.plan.steps) { if ($row.id -ceq $Step) { break }; if ($row.do -ceq 'levelUp' -and $row.actor -ceq $By) { $level = [int]$row.to; $sheet = (Get-KmcPlanRow $Run $row.id).result.sheet } }
    $due = $want.order -ceq 'Sword' -and $level -ge 8; $held = @($sheet.features | Where-Object { ([string]$_).Split(':')[1] -ceq '736c725e71be0b2aa099faf413b5fc9c' }).Count
    Assert-KmcPlanEqual $held ([int]$due) "Mounted Mastery of $By at $level"
    if (-not $due) { return 0 }; return Get-KmcPlanAbilityBonus (Get-KmcPlanState $Run $Step ($By + 'Mount') -Before) 'Strength'
}

# The weapon's own chunk is counted exactly Factor times in all (dice and flat bonus) and every other chunk once. The chunks are exactly the
# damage the weapon statistics prepared (Added on top of the weapon's own flat bonus), Sneak precision chunks and Extra further rolls of the weapon's dice without any bonus.
function Assert-KmcPlanFactor($Strike, [int]$Factor, [string]$What, [int]$Sneak = 0, [int]$Extra = 0, [int]$Reduction = 0, [int]$Added = 0) {
    $own = @($Strike.chunks | Where-Object { $_.weapon })
    if ($own.Count -ne 1) { throw "$What has no single weapon chunk." }
    Assert-KmcPlanEqual $(if ($null -eq $own[0].critical) { 1 } else { $own[0].critical }) $Factor "$What weapon multiplier"
    # The game announces a hit whose damage still carries a multiplier as a critical hit.
    Assert-KmcPlanEqual $own[0].kept $(if ($Strike.roll.confirmed) { $Factor } else { $null }) "$What multiplier left on the damage"
    if (@($Strike.chunks | Where-Object { -not $_.weapon -and $null -ne $_.critical }).Count) { throw "$What multiplies damage beside the weapon's own." }
    $prepared = @($Strike.roll.prepared); $text = { param($Rows) @($Rows | ForEach-Object { @($_) -join '/' }) -join ' ' }
    if ((& $text $Strike.weapon.damage) -cne (& $text $prepared)) { throw "$What changed the prepared damage after the weapon statistics." }
    Assert-KmcPlanEqual $prepared[0][1] ([int]$Strike.weapon.statBonus + [int]$Strike.weapon.additional) "$What prepared weapon bonus"
    $left = New-Object Collections.ArrayList; foreach ($chunk in $Strike.chunks) { [void]$left.Add($chunk) }
    $take = { param([string]$Dice, [int]$Bonus, [string]$Type, [bool]$Weapon, [bool]$Precision)
        $found = @($left | Where-Object { $_.dice -ceq $Dice -and $_.bonus -eq $Bonus -and $_.type -ceq $Type -and $_.weapon -eq $Weapon -and $_.precision -eq $Precision }) | Select-Object -First 1
        if ($null -eq $found) { throw "$What lacks the damage $Dice+$Bonus $Type." }; $left.Remove($found) }
    for ($i = 0; $i -lt $prepared.Count; $i++) { & $take $prepared[$i][0] ([int]$prepared[$i][1] + $(if ($i -eq 0) { $Added } else { 0 })) $prepared[$i][2] ($i -eq 0) $false }
    Assert-KmcPlanEqual $Strike.roll.sneak ($Sneak -gt 0) "$What sneak attack"
    for ($i = 0; $i -lt $Sneak; $i++) { & $take "$($Strike.roll.sneakDice)d6" 0 $own[0].type $false $true }
    for ($i = 0; $i -lt $Extra; $i++) { & $take $own[0].dice 0 $own[0].type $false $false }
    if ($left.Count) { throw "$What deals damage nothing prepared: $($left[0].dice)+$($left[0].bonus) $($left[0].type)." }
    $reduced = 0
    foreach ($chunk in $Strike.chunks) {
        if ($chunk.bonusTarget -ne 0 -or $null -ne $chunk.preRolled -or $chunk.maximized -or $chunk.immune -or @($chunk.factors | Where-Object { [double]$_ -ne 1.0 }).Count) { throw "$What alters the damage $($chunk.dice) $($chunk.type) beside its own dice and bonus." }
        $reduced += [int]$chunk.reduction
    }
    Assert-KmcPlanEqual $reduced $Reduction "$What reduction"
}

# Q05. Use the same rider's ordinary attack to exclude any charge bonus already in the prepared weapon.
# Neither a noncritical Supreme Charge nor any Transfixing Charge here should force a save or condition.
function Get-KmcPlanSwordCharge($Run, [string]$Step, [int]$Factor, [int]$Reduction = 0, [int]$Confirmation = 0) {
    $gendarme = $Confirmation -ne 0
    $sheet = $Run.actors.rider.sheet
    Assert-KmcPlanEqual $sheet.level 20 'level'
    Assert-KmcPlanEqual $sheet.cavalier 20 'class level'
    Assert-KmcPlanEqual ($sheet.orders -join ',') 'Sword' 'order'
    Assert-KmcPlanEqual (@($sheet.archetypes | ForEach-Object { Get-KmcPlanGuid $_ }) -join ',') $(if ($gendarme) { '25d03c8015ffc2c5485ec5a7251a176b' } else { '' }) 'archetype'
    $base = 'b335539a1d8c907e2f693e48f661438f'; $alternate = '0d0447d19513af2ca79f55ff10de47ad'
    $owned = @($sheet.features | Where-Object { $_.Split(':')[1] -cin $base,$alternate })
    Assert-KmcPlanEqual ($owned -join ',') $(if ($gendarme) { "CavalierTransfixingChargeFeature:${alternate}:1" } else { "CavalierSupremeChargeFeature:${base}:1" }) 'capstone'
    $mastery = Get-KmcPlanMastery $Run $Step
    Assert-KmcPlanTrue ($mastery -gt 0) 'Mounted Mastery has no visible bonus.'
    $charge = Get-KmcPlanStrike $Run $Step
    $ordinary = Get-KmcPlanStrike $Run 'strike-ordinary' -Charge $false
    foreach ($s in $charge,$ordinary) {
        $id = $s.step.id; $isCharge = $id -ceq $Step; $threat = $isCharge -and $gendarme
        Assert-KmcPlanEqual (Get-KmcPlanGuid $s.weapon.weapon) '308494efb0fdf5c4a9043abb4ea49893' "$id flaming longsword"
        Assert-KmcPlanEqual $s.attack.category 'Longsword' "$id category"
        Assert-KmcPlanEqual $s.roll.multiplier 2 "$id native multiplier"
        Assert-KmcPlanEqual $s.roll.hit $true "$id hit"
        Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.d20) $(if ($threat) { 20 } else { 16 }) "$id attack die"
        Assert-KmcPlanEqual $s.roll.threat $threat "$id threat"
        Assert-KmcPlanEqual $s.roll.confirmed ($threat -and $Confirmation -eq 20) "$id confirmation"
        if ($threat) { Assert-KmcPlanEqual (Get-KmcPlanDie $s.roll.confirmRoll) $Confirmation "$id confirmation die" }
        Assert-KmcPlanEqual ((@($s.roll.prepared) | ForEach-Object { "$($_[0]) $($_[2])" }) -join ', ') '1d8 Physical, 1d6 Fire' "$id weapon damage"
        Assert-KmcPlanEqual $s.roll.sneakDice 1 "$id precision dice"
        if ($isCharge) { Assert-KmcPlanFactor $s $Factor $id -Sneak 1 -Added $mastery -Extra ([int]$s.roll.confirmed) -Reduction $Reduction }
        else { Assert-KmcPlanFactor $s 1 $id -Sneak 1 }
        foreach ($chunk in $s.chunks) {
            Assert-KmcPlanEqual $chunk.reduction $(if ($isCharge -and $chunk.weapon) { $Reduction } else { 0 }) "$id reduction on $($chunk.type) weapon=$($chunk.weapon)"
            if ($chunk.weapon) { Assert-KmcPlanEqual $chunk.ignores $false "$id ignores DR" }
            else { Assert-KmcPlanEqual $chunk.kept $null "$id nonweapon multiplier" }
            if ($chunk.precision) { Assert-KmcPlanEqual $chunk.after 4 "$id precision" }
            if ($chunk.type -ceq 'Fire') { Assert-KmcPlanEqual $chunk.after 3 "$id fire" }
        }
        # The native Sickened of a confirmed Gendarme critical records a duration of no dice at all. Only thrown dice count.
        $thrown = @(Get-KmcPlanEvents $Run $id 'die' @{ roll = 'dice' } | Where-Object { -not (Test-KmcPlanInteger $_.rolls) -or $_.rolls -ne 0 -or $_.die -ne 0 -or $_.value -ne 0 })
        if (@(Get-KmcPlanEvents $Run $id 'save').Count -or $thrown.Count -or
            @(Get-KmcPlanEvents $Run $id 'buff+' | Where-Object { (Get-KmcPlanGuid $_.buff) -cin '09d39b38bb7c6014394b6daced9bacd3','df3950af5a783bd4d91ab73eb8fa0fd3' }).Count -or
            @(Get-KmcPlanEvents $Run $id 'cond' | Where-Object { $_.condition -cin 'Stunned','Staggered' }).Count -or
            @($s.step.after | Where-Object { @($_.conditions | Where-Object { $_ -cin 'Stunned','Staggered' }).Count }).Count) { throw "$id asked for a save or caused a condition." }
    }
    foreach ($field in 'weapon','statBonus','additional') { Assert-KmcPlanEqual $charge.weapon.$field $ordinary.weapon.$field "$Step $field compared with ordinary attack" }
    return $charge
}

# The mounted-control owners at the finish (Test-RuntimeGameResult): the foundation owner and every hire still of the class.
function Get-KmcPlanControlOwners($Request, $Holder) {
    if ($Request.scenario -cne 'cavalier-plan') { throw 'Not a native plan.' }
    $plan = ConvertFrom-Json -InputObject ([string]$Request.cavalierPlan.text); $units = $Holder.combatFixture.plan.units
    $ids = @([string]$Holder.owner.id)
    foreach ($name in @(Get-KmcPlanNames $plan.actors)) {
        $steps = @($plan.steps | Where-Object { (Get-KmcPlanField $_ 'actor') -ceq $name }); $last = @($steps | Where-Object { $_.do -ceq 'retrain' }) | Select-Object -Last 1
        # Retrained into another class, he owns a mount again only where a later first level of Cavalier continues the companion of that class.
        $continues = $null -ne $last -and $last.class -cin 'Druid','Ranger' -and @($steps | Select-Object -Skip ([Array]::IndexOf($steps, $last) + 1) | Where-Object { $_.do -ceq 'levelUp' -and (Get-KmcPlanField $_ 'class') -ceq 'Cavalier' -and (Get-KmcPlanField $_ 'mount') -ceq 'Continue' }).Count -eq 1
        # A Druid who took an animal at his first level (Nature Bond, the animal companion) owns that one, and no first level of Cavalier has to come.
        $took = $null -ne $last -and $last.class -ceq 'Druid' -and [string](Get-KmcPlanField (Get-KmcPlanField (Get-KmcPlanField $last 'choices') '1') '3830f3630a33eba49b60f511b4c8f2a8') -ceq '571f8434d98560c43935e132df65fe76'
        if ($null -eq $last -or $last.class -ceq 'Cavalier' -or $continues -or $took) { $ids += [string]$units.$name.id }
    }
    # The one exception, for a plan that ends in save: its rider keeps the companion, and with a supported pair its mounted controls.
    $kept = Get-KmcBearBoarKeptRider $plan $Holder
    if ($kept -and $ids -cnotcontains $kept) { $ids += $kept }
    if ($Holder.owner.id -cne $Holder.combatFixture.rider -or @($ids | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -or @($ids | Select-Object -Unique).Count -ne $ids.Count) {
        throw 'The plan''s control owners are not distinct native identities.' }
    $ids
}

# The process counters of the native mounted controls equal the plan's own orders, whatever the record says of a charge: every accepted mount is
# dismounted once, and every charge of a rider on his mount is one request.
function Assert-KmcPlanFinalControls($Game, $Request) {
    $plan = ConvertFrom-Json -InputObject ([string]$Request.cavalierPlan.text)
    $run = $Game.cavalierIsolatedCold.combatFixture.plan; $last = $run.finish.controls
    $mounts = @($plan.steps | Where-Object { $_.do -ceq 'mount' -and (Test-KmcPlanMounts $_) }).Count
    # A mount order whose companion lost the size on the way mounts nobody. It is one request; whether the game drops it before the mod is asked, or
    # the mod refuses it when it would begin, its own step says, and nothing else may be counted for it. The mod is
    # bound to an order only when that acts: one the game ended before has none, and nothing of it can be rejected.
    $late = @{ shells = 0; bindings = 0; requests = 0; accepted = 0; rejected = 0 }
    foreach ($step in @($plan.steps | Where-Object { $_.do -ceq 'mount' -and -not (Test-KmcPlanMounts $_) -and ($null -ne (Get-KmcPlanField $_ 'traced') -or -not (Get-KmcPlanField $_ 'refuse')) })) {
        $order = (Get-KmcPlanRow $run $step.id).result; $counted = $order.counted; $begun = $(if ($order.orderActed -eq $true) { 1 } else { 0 })
        if ($counted.requests -ne 1 -or $counted.accepted -ne 0 -or $counted.shells -cnotin @(0, 1) -or $counted.bindings -ne $begun -or $counted.bindings -gt $counted.shells -or $counted.rejected -cnotin @(0, 1) -or $counted.rejected -gt $counted.bindings) { throw "The late mount order $($step.id) was counted as $(ConvertTo-Json $counted -Compress)." }
        # A rejection is the mod's own answer to this order, and only the size excuses it. The one other excuse: the plan took the rider's size away on a traced walk, which leaves
        # the order too far away; the plan's own assertions then ask for exactly that.
        $short = $null -ne (Get-KmcPlanField $step 'traced') -and $null -ne (Get-KmcPlanField $step 'loses') -and [string](Get-KmcPlanField $step 'of') -ceq [string]$step.actor
        $said = Get-KmcPlanField $order 'refusal'; if ($null -ne $said -and $said -isnot [string]) { $said = [string](Get-KmcPlanField $said 'reason') }
        if ($counted.rejected -eq 1 -and [string]$said -cnotlike '*at least one size category larger*' -and -not ($short -and [string]$said -ceq 'Move next to your companion before mounting.')) { throw "The late mount order $($step.id) was rejected for another reason than the size: $said" }
        foreach ($name in @($late.Keys)) { $late[$name] += [int]$counted.$name }
    }
    # A pair unseated by a declared size loss ends without a Dismount order: one shell, binding and request fewer each. So does the pair whose size runs out as it is saved.
    $unseats = @($plan.steps | Where-Object { (Get-KmcPlanField $_ 'unseats') -or ($_.do -ceq 'save' -and $plan.name -cin $script:KmcClosingPlans) }).Count
    $charges = @($plan.steps | Where-Object { $_.do -ceq 'charge' -and -not (Get-KmcPlanField $_ 'refuse') } | Where-Object { Test-KmcPlanRidden $plan $_.id }).Count
    foreach ($pair in @(@('shells',(2 * $mounts - $unseats),'registeredRelationshipShellCount'), @('bindings',(2 * $mounts - $unseats),'relationshipProcessBindingCount'), @('requests',(2 * $mounts - $unseats + $charges),'nativeCastRequestCount'),
            @('accepted',(2 * $mounts - $unseats + $charges),'dispatchAcceptedCount'), @('rejected',0,'dispatchRejectedCount'))) {
        Assert-KmcPlanEqual $last.($pair[0]) ($pair[1] + $late[$pair[0]]) "native control count $($pair[0])"
        Assert-KmcPlanEqual $Game.($pair[2]) $last.($pair[0]) "final $($pair[2])"
    }
}

function Test-KmcPlanFirstSwing($Start, $Act, $Paid) {
    if (-not (Test-KmcPlanNumber $Paid) -or -not ([double]$Paid -gt 0)) { return $false }
    if ($null -ne (Get-KmcPlanField $Start 'turn')) { return $true }
    $elapsed = [double]$Act.t - [double]$Start.t
    if ($elapsed -lt 0 -or $Start.type -cne $Act.type) { return $false }
    # UnitActionController charges six seconds less TimeSinceStart. A paired attack resets
    # that clock when the actual attack starts. Its approach never discounts the action.
    $age = $elapsed
    if ($Act.type -ceq 'MountedPairAttackCommand') {
        $age = Get-KmcPlanField $Act 'attackAge'
        if (-not (Test-KmcPlanNumber $age) -or -not ([double]$age -ge 0 -and [double]$age -lt 6 -and [double]$age -le $elapsed + 0.3)) { return $false }
    }
    return [Math]::Abs([double]$Paid - 6 + [double]$age) -le 0.3
}
# Only the typed outcomes emitted by CavalierPlanTrace.Outcome can be revised.
# Read properties directly so a one-element JSON array never becomes a scalar.
function Set-KmcPlanFinalOutcome($Event) {
    $member = $Event.PSObject.Properties['final']
    if ($null -eq $member) { return }
    $final = $member.Value
    $bad = 'Invalid final outcome in the native trace.'
    if ($final -isnot [pscustomobject] -or $Event.k -isnot [string]) { throw $bad }
    $fields = switch -CaseSensitive ($Event.k) {
        'roll' { 'd20','result','hit','confirmed','threat','confirmRoll' }
        'save' { 'd20','total','passed' }
        'maneuver' { 'd20','success' }
        'skill' { 'd20','total','passed' }
        default { throw $bad }
    }
    $keys = @(Get-KmcPlanNames $final)
    if ($keys.Count -ne $fields.Count) { throw $bad }
    foreach ($name in $fields) {
        if ($name -cnotin $keys -or !$Event.PSObject.Properties[$name]) { throw $bad }
        $value = $final.$name
        if ($name -cin 'd20','confirmRoll') {
            if ($value -is [array] -and $value.Count -lt 3) { throw $bad }
            if ($null -eq $value) { throw $bad }
            foreach ($die in $value) { if (!(Test-KmcPlanInteger $die) -or $die -lt 0 -or $die -gt 20) { throw $bad } }
        } elseif ($name -ceq 'total') { if (!(Test-KmcPlanInteger $value)) { throw $bad } }
        elseif ($name -ceq 'result') { if ($value -isnot [string] -or !$value) { throw $bad } }
        elseif ($value -isnot [bool]) { throw $bad }
    }
    foreach ($name in $fields) { $Event.$name = $final.$name }
}

function Assert-KmcPlanMountRecord($Pair, $Rider, $Pet) {
    $key = [guid]::Empty
    if ($Pair -isnot [pscustomobject] -or $Pair.rider -isnot [string] -or $Pair.mount -isnot [string] -or
        $Rider -isnot [string] -or $Pet -isnot [string] -or $Pair.rider -cne $Rider -or $Pair.mount -cne $Pet -or
        $Pair.id -isnot [string] -or ![guid]::TryParseExact($Pair.id,'D',[ref]$key) -or $key -eq [guid]::Empty -or
        !(Test-KmcPlanInteger $Pair.generation) -or $Pair.generation -lt 1) { throw 'The mounted pair does not identify the declared rider and pet.' }
}

function Assert-KmcPlanPreference($Record, [bool]$Expected) {
    if ($Record -isnot [pscustomobject] -or $Record.modeRestored -isnot [bool] -or !$Record.modeRestored -or
        $Record.autoEndRestored -isnot [bool] -or !$Record.autoEndRestored -or
        $Record.turnBased -isnot [bool] -or $Record.turnBased -ne $Expected) { throw 'The turn-based preference was not returned exactly.' }
}

# With the whole game result its process counters are one more general check, made before the plan's own cases.
function Assert-KmcCavalierPlanEvidence($Request, $Cold, [switch]$PassThru, [string]$Root = $script:KmcPlanRoot, $Game = $null) {
    $failures = New-Object 'System.Collections.Generic.List[string]'; $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) { try { $null = & $Body; $passed.Add($Name) } catch { $failures.Add($Name + ': ' + $_.Exception.Message) } }
    $f = $Cold.combatFixture; $src = $Request.cavalierCold; $p = Get-KmcPlanField $f 'plan'
    if ($null -eq $p) { throw 'Native plan evidence is missing.' }
    $plan = ConvertFrom-Json -InputObject ([string]$Request.cavalierPlan.text)
    $riders = @(Get-KmcPlanNames $plan.actors); $party = @('owner','ownerMount','main') + $riders + @($riders | ForEach-Object { $_ + 'Mount' })
    $run = [pscustomobject]@{ id = [string]$Request.runId; plan = $plan; steps = @($p.steps); events = @($p.events); forced = @($p.forced); units = $p.units; actors = $p.actors; party = $party; finish = $p.PSObject.Properties['finish'].Value }

    # Choose the profile from the declared writer, never from observed claims.
    $run | Add-Member -NotePropertyName minimalLion -NotePropertyValue ($plan.name -ceq 'lion-keep' -and
        (Test-KmcLionWriter $Request.runId) -and (Test-KmcCleanWriter $Request.runId))
    $run | Add-Member -NotePropertyName mountCharges -NotePropertyValue ($script:KmcPlanPlainMounts -cnotcontains [string]$Request.commit)
    $run | Add-Member -NotePropertyName strikePlans -NotePropertyValue ($script:KmcPlanUnplannedMounts -cnotcontains [string]$Request.commit)
    foreach ($e in $run.events) { Set-KmcPlanFinalOutcome $e }

    Step 'identity' {
        if ($Request -isnot [pscustomobject] -or $f -isnot [pscustomobject] -or $src -isnot [pscustomobject] -or $src.manual -isnot [pscustomobject]) { throw 'Missing identity record.' }
        foreach ($value in $Request.scenario,$Request.runId,$Request.commit,$Request.dllSha256,$f.runId,$f.candidate,$f.dll,
            $f.sourceRun,$f.sourceSha256,$src.producerRunId,$src.manual.sha256,$f.rider,$f.horse,$f.control,$src.ownerId,$src.petId,$src.mainId) {
            if ($value -isnot [string] -or [string]::IsNullOrWhiteSpace($value)) { throw 'Missing scalar source, candidate or actor.' }
        }
        if ($Request.scenario -cne 'cavalier-plan' -or $f.runId -cne $Request.runId -or $f.candidate -cne $Request.commit -or $f.dll -cne $Request.dllSha256 -or
            $f.sourceRun -cne $src.producerRunId -or $f.sourceSha256 -cne $src.manual.sha256 -or
            !(Test-KmcPlanFoundation $Request.runId $f.sourceRun $f.sourceSha256) -or
            $f.rider -cne $src.ownerId -or $f.horse -cne $src.petId -or $f.control -cne $src.mainId) { throw 'Source, candidate or actor differs.' }
        Assert-KmcPlanEqual $f.stage 13 'stage'
        if (@($f.levels).Count -ne 0) { throw 'The foundation owner was levelled.' }
    }
    Step 'plan hash' {
        $tracked = Get-KmcCavalierPlanSelection ([string]$Request.runId) $Root
        foreach ($field in $tracked.Keys) { if ($Request.cavalierPlan.$field -isnot [string] -or ![string]::Equals($Request.cavalierPlan.$field,$tracked[$field],[StringComparison]::Ordinal)) { throw "The request's plan $field is not the reviewed one." } }
        foreach ($field in 'name','sha256','manifestSha256') { Assert-KmcPlanEqual $p.identity.$field $tracked[$field] "executed plan $field" }
        Assert-KmcPlanEqual $p.identity.version 1 'engine version'
        Assert-KmcPlanEqual $p.identity.steps $plan.steps.Count 'planned steps'
    }
    Step 'control identity' {
        foreach ($control in @($f.controlIdentityBefore,$f.controlIdentityAfter)) { if ($control -isnot [pscustomobject] -or $control.id -isnot [string] -or $control.hasPet -isnot [bool] -or !(Test-KmcPlanInteger $control.cavalierLevel) -or $control.id -cne $f.control -or $control.hasPet -ne $false -or $control.cavalierLevel -ne 0) { throw 'The ordinary control is incomplete.' } }
        if (-not (Test-KmcCavalierControlUnchanged $f.controlIdentityBefore $f.controlIdentityAfter)) { throw 'The ordinary control changed.' }
    }
    Step 'units' {
        $expected = $party + @($plan.steps | Where-Object { $_.do -ceq 'spawn' } | ForEach-Object { [string]$_.as })
        $names = @(Get-KmcPlanNames $p.units)
        if ((@($names | Sort-Object) -join ',') -cne (@($expected | Sort-Object) -join ',')) { throw 'The named units are not the plan''s.' }
        foreach ($name in $names) { if ($p.units.$name -isnot [pscustomobject] -or $p.units.$name.id -isnot [string]) { throw 'Missing native unit identity.' } }
        $ids = @($names | ForEach-Object { [string]$p.units.$_.id })
        if (@($ids | Select-Object -Unique).Count -ne $ids.Count -or @($ids | Where-Object { $_ -cnotmatch '^[0-9a-f-]{36}$' }).Count) { throw 'The units are not distinct native identities.' }
        if ($p.units.owner.id -cne $f.rider -or $p.units.ownerMount.id -cne $f.horse -or $p.units.main.id -cne $f.control) { throw 'The foundation''s units are misnamed.' }
    }
    Step 'hires' {
        foreach ($name in $riders) {
            $want = $plan.actors.$name; $sheet = $p.actors.$name.sheet
            if ($plan.name -ceq 'cotw-charge' -and $name -ceq 'second') {
                Assert-KmcPlanEqual $sheet.level 4 'Ranger level'
                Assert-KmcPlanEqual $sheet.cavalier 0 'Ranger Cavalier levels'
                if ($sheet.orders -isnot [array] -or $sheet.orders.Count -or $sheet.archetypes -isnot [array] -or $sheet.archetypes.Count) { throw 'Ranger has an order or archetype.' }
                continue
            }
            Assert-KmcPlanEqual $sheet.level $want.level "$name level"; Assert-KmcPlanEqual $sheet.cavalier $want.level "$name class level"
            if (@($p.actors.$name.levels).Count -lt $want.level -or (@($sheet.orders) -join ',') -cne [string]$want.order -or @($sheet.archetypes).Count -ne [int]($null -ne (Get-KmcPlanField $want 'archetype'))) {
                throw "$name is not the declared build." }
        }
        if ($p.publication -isnot [pscustomobject] -or $p.publication.withdrawnExact -isnot [bool] -or !$p.publication.withdrawnExact -or
            $p.publication.autoLevelRestored -isnot [bool] -or !$p.publication.autoLevelRestored) { throw 'The private publication was not withdrawn exactly.' }
    }
    Step 'steps' {
        if ($run.steps.Count -ne $plan.steps.Count) { throw "$($run.steps.Count) of $($plan.steps.Count) steps were executed." }
        $at = 0; $frame = 0
        for ($i = 0; $i -lt $run.steps.Count; $i++) {
            $row = $run.steps[$i]; $want = $plan.steps[$i]
            if ($row -isnot [pscustomobject] -or $row.id -isnot [string] -or $row.do -isnot [string] -or $row.id -cne $want.id -or $row.do -cne $want.do) { throw "Step $($i + 1) is $($row.id) ($($row.do)), not $($want.id) ($($want.do))." }
            # A level of the game's own Druid, Ranger or Fighter opens no choice of this mod's class: nothing is published for it, and nothing may be.
            $another = $null; for ($k = 0; $k -lt $i; $k++) { if ($plan.steps[$k].do -ceq 'retrain' -and $plan.steps[$k].actor -ceq (Get-KmcPlanField $want 'actor')) { $another = [string]$plan.steps[$k].class } }
            if ($want.do -ceq 'levelUp' -and $null -eq (Get-KmcPlanField $want 'class') -and $another -cin 'Druid','Ranger','Fighter') {
                if ($null -ne $row.result.PSObject.Properties['publication']) { throw "$($row.id) published something for a $another's own level." }
            }
            elseif ($want.do -cin 'levelUp','retrain') {
                $publication = $row.result.PSObject.Properties['publication']
                if (!$publication -or $publication.Value -isnot [pscustomobject]) { throw "$($row.id) lacks exact restoration of withdrawnExact." }
                foreach ($field in 'withdrawnExact','autoLevelRestored') {
                    $restored = $publication.Value.PSObject.Properties[$field]
                    if (!$restored -or $restored.Value -isnot [bool] -or !$restored.Value) { throw "$($row.id) lacks exact restoration of $field." }
                }
            }
            if ($null -eq (Get-KmcPlanField $row 'done') -or $row.done -isnot [pscustomobject] -or
                !(Test-KmcPlanInteger $row.events) -or !(Test-KmcPlanInteger $row.done.events) -or !(Test-KmcPlanInteger $row.f) -or
                !(Test-KmcPlanInteger $row.done.f) -or !(Test-KmcPlanNumber $row.t) -or !(Test-KmcPlanNumber $row.done.t) -or $row.events -ne $at -or $row.done.events -lt $at -or $row.f -lt $frame -or $row.done.f -lt $row.f -or $row.done.t -lt $row.t) { throw "Step $($row.id) is incomplete or out of order." }
            $at = $row.done.events; $frame = $row.done.f
            $refuse = [bool](Get-KmcPlanField $want 'refuse')
            if ($want.do -ceq 'mount' -and (Get-KmcPlanField $want 'refuse') -and -not (Get-KmcPlanField $want 'traced')) {
                Assert-KmcPlanRefusedMount $row $want $(if ($null -ne (Get-KmcPlanField $want 'target')) { Get-KmcPlanClicked $plan $run $p ([string]$want.target) $i })
            }
            elseif ($want.do -ceq 'mount' -and -not (Test-KmcPlanMounts $want)) {
                if ($row.result.mounted -isnot [bool] -or $row.result.mounted -or $null -ne (Get-KmcPlanField $row.result 'pair')) { throw "$($row.id) mounted somebody after the size was lost." }
            }
            elseif ($want.do -ceq 'mount') {
                # The named mount is the rider's last one. Before a later retraining he had the animal that this retraining took away.
                $rider = [string]$want.actor; $pet = $p.units.($rider + 'Mount').id
                for ($k = $i + 1; $k -lt $plan.steps.Count; $k++) { if ($plan.steps[$k].do -ceq 'retrain' -and $plan.steps[$k].actor -ceq $rider) { $pet = @($run.steps[$k].result.mount)[0]; break } }
                Assert-KmcPlanMountRecord $row.result.pair $p.units.$rider.id $pet
            }
            if ($want.do -cin @('cast','attack','charge','toggle') -and ($row.result.acted -isnot [bool] -or $row.result.acted -eq $refuse)) { throw "Step $($row.id) did not end as declared." }
            if ($want.do -ceq 'charge') { Assert-KmcPlanEqual (Get-KmcPlanField $row.result 'mounted') (Test-KmcPlanRidden $plan $row.id) "Step $($row.id) mounted charge" }
            Assert-KmcPlanInjected $row.id $want.do $row.result
        }
    }
    Step 'events' {
        if ($run.events.Count -eq 0 -or @($p.errors).Count -ne 0) { throw 'The trace is empty or faulted.' }
        $frame = 0; $index = 0
        for ($i = 0; $i -lt $run.events.Count; $i++) {
            $e = $run.events[$i]
            if ($e.n -ne $i + 1 -or $e.f -lt $frame -or $script:KmcPlanEventKinds -cnotcontains [string]$e.k) { throw "Event $($i + 1) is missing, reordered or unknown." }
            $frame = $e.f
            while ($index -lt $run.steps.Count -and $i -ge $run.steps[$index].done.events) { $index++ }
            $owner = if ($index -lt $run.steps.Count) { [string]$run.steps[$index].id } else { 'finish' }
            if ([string]$e.step -cne $owner) { throw "Event $($e.n) is attributed to $($e.step), not $owner." }
        }
    }
    Step 'dice' {
        $wanted = @($plan.steps | ForEach-Object { $s = $_; @(Get-KmcPlanField $s 'dice') | Where-Object { $null -ne $_ } | ForEach-Object { [pscustomobject]@{ step = $s.id; dice = $_ } } })
        if ($run.forced.Count -ne $wanted.Count) { throw 'The declared dice are not the plan''s.' }
        $used = @{}
        for ($i = 0; $i -lt $wanted.Count; $i++) {
            $row = $run.forced[$i]; $want = $wanted[$i]
            if ($row.number -ne $i + 1 -or $row.step -cne $want.step -or $row.unit -cne $want.dice.unit -or $row.roll -cne $want.dice.roll -or $row.die -cne $want.dice.die -or
                (@($row.values) -join ',') -cne (@($want.dice.values) -join ',')) { throw "Declaration $($i + 1) is not the plan's." }
            if (@($row.used).Count -ne @($row.values).Count) { throw "Step $($want.step) used $(@($row.used).Count) of $(@($row.values).Count) declared dice for $($want.dice.roll)." }
            for ($j = 0; $j -lt @($row.used).Count; $j++) {
                $e = $run.events[[int]$row.used[$j] - 1]
                if ($e.k -cne 'die' -or (Get-KmcPlanField $e 'forced') -ne $row.number -or $e.value -ne $row.values[$j] -or "$($e.rolls)d$($e.die)" -cne $row.die -or $e.step -cne $row.step -or
                    ($row.roll -cne '*' -and $e.roll -cne $row.roll) -or ($row.unit -cne '*' -and $e.by -cne $row.unit) -or $used.ContainsKey([int]$e.n)) { throw "Event $($row.used[$j]) is not the declared die." }
                $used[[int]$e.n] = $true
            }
        }
        $marked = @($run.events | Where-Object { $_.k -ceq 'die' -and $null -ne (Get-KmcPlanField $_ 'forced') })
        if ($marked.Count -ne $used.Count) { throw 'A forced die is not declared.' }
        Assert-KmcPlanEqual $run.finish.unusedDice 0 'unused dice'
        # A rule's recorded d20 is the die the trace holds for it.
        $recalled = Get-KmcPlanRecalled $run.events
        foreach ($e in @($run.events | Where-Object { $_.k -cin @('roll','save','maneuver','init','skill') })) {
            if ($recalled.ContainsKey([int]$e.n)) { continue }
            $value = Get-KmcPlanDie $e.d20; $name = switch -CaseSensitive ($e.k) { 'roll' { 'attack' } 'init' { 'initiative' } default { $e.k } }
            if ($value -eq 0) { continue }
            $thrown = @($run.events | Where-Object { $_.k -ceq 'die' -and $_.rule -eq $e.id -and $_.die -eq 20 }); $again = $null -ne (Get-KmcPlanField $e 'final')
            foreach ($each in @($e.d20)) { if (@($thrown | Where-Object { ($again -or $_.roll -ceq $name) -and $_.value -eq $each }).Count -eq 0) { throw "$($e.k) $($e.n) shows a d20 of $each that was never rolled." } }
            if ($e.k -ceq 'roll' -and $e.threat -and (Get-KmcPlanField $e 'autoConfirm')) { if (@($thrown | Where-Object { $_.roll -ceq 'confirm' }).Count) { throw "roll $($e.n) rolled for its automatic confirmation." } }
            elseif ($e.k -ceq 'roll' -and $e.threat -and @($thrown | Where-Object { ($again -or $_.roll -ceq 'confirm') -and $_.value -eq (Get-KmcPlanDie $e.confirmRoll) }).Count -eq 0) { throw "roll $($e.n) confirms with a die that was never rolled." }
        }
    }
    if ($run.mountCharges) { Step 'mount charges' { Assert-KmcPlanMountCharges $run } }
    Step 'orders' {
        $every = @($run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'act' }); $acts = @($every | Where-Object { $party -ccontains [string]$_.unit })
        foreach ($group in @($every | Group-Object command)) {
            if ($group.Count -eq 1) { continue }
            # Native raises one act for each swing of a full attack (a charge with Pounce makes one too), on the same command: without a result until the last.
            $swings = @($run.events | Where-Object { $_.k -ceq 'attack' -and $_.order -eq $group.Group[0].command } | Sort-Object n); $acts1 = @($group.Group | Sort-Object n); $last = $acts1.Count - 1
            if ([string]$acts1[0].type -cnotin @('UnitAttack','MountedPairAttackCommand') -or $swings.Count -ne $acts1.Count -or @($swings | Where-Object { -not $_.full -or $_.charge -ne $swings[0].charge -or $_.opportunity -or $_.by -cne $acts1[0].unit -or $_.count -ne $swings[0].count -or $_.count -lt $acts1.Count }).Count) { throw "Command $($group.Name) acted $($group.Count) times." }
            for ($i = 0; $i -le $last; $i++) {
                if ($swings[$i].number -ne $i -or $swings[$i].n -gt $acts1[$i].n -or ($i -gt 0 -and $swings[$i].n -lt $acts1[$i - 1].n) -or $acts1[$i].result -cne $(if ($i -eq $swings[0].count - 1) { 'Success' } else { 'None' })) { throw "Command $($group.Name) did not swing in its native order." }
            }
            # The action is paid once, right after the first swing. No later swing pays again.
            $paid = @($acts1 | ForEach-Object { , (Get-KmcPlanField $_ 'paid') }); $begun = @($run.events | Where-Object { $_.k -ceq 'command' -and $_.phase -ceq 'start' -and $_.command -eq $group.Group[0].command })
            if (@($paid | Where-Object { $null -eq $_ }).Count) { if ([string]$Request.runId -clike 'cav04-*') { continue }; throw "Command $($group.Name) does not show what it paid." }
            if ($begun.Count -ne 1) { throw "Command $($group.Name) has no single start." }
            # The ability pays for its caster. A pouncing mount instead pays at its own first swing.
            $paidByAbility = $swings[0].charge -and -not ($acts1[0].type -ceq 'MountedPairAttackCommand' -and $acts1[0].unit -clike '*Mount' -and
                (Get-KmcPlanField (Get-KmcPlanRow $run $acts1[0].step).result 'alsoOrder') -eq $acts1[0].command)
            if ($paidByAbility) { $begun = @($every | Where-Object { $_.type -ceq 'UnitUseAbility' -and $_.unit -ceq $begun[0].unit -and $_.step -ceq $begun[0].step -and $_.n -lt $begun[0].n }); if ($begun.Count -ne 1) { throw "Command $($group.Name) is a charge that no one ability paid." } }
            if (-not $paidByAbility) {
                if (-not (Test-KmcPlanFirstSwing $begun[0] $acts1[0] $paid[0][0])) { throw "Command $($group.Name) did not pay at its first swing." }
            }
            elseif ($null -ne (Get-KmcPlanField $begun[0] 'turn')) { if ([double]$paid[0][0] -le 0) { throw "Command $($group.Name) did not pay at its first swing." } }
            elseif ([Math]::Abs([double]$paid[0][0] - 6 + [double]$acts1[0].t - [double]$begun[0].t) -gt 0.3) { throw "Command $($group.Name) did not pay at its first swing." }
            Assert-KmcPlanPaidOnce $group.Name $swings $acts1
        }
        $kinds = @{}; foreach ($row in $run.steps) { $kinds[[string]$row.id] = [string]$row.do }
        # A held order belongs to its pair from its own step to the stop, whatever steps lie between.
        $holders = @{}; $held = $null
        $errands = Get-KmcPlanErrands $plan.steps
        foreach ($want in $plan.steps) { if ($want.do -ceq 'attack' -and (Get-KmcPlanField $want 'hold')) { $held = [string]$want.actor }; if ($held) { $holders[[string]$want.id] = $held }; if ($want.do -ceq 'stop') { $held = $null } }
        foreach ($e in $acts) { if ([string]$e.type -cne 'UnitAttackOfOpportunity' -and $script:KmcPlanOrders -cnotcontains $kinds[[string]$e.step] -and [string]$e.step -cne 'finish' -and @($errands[[string]$e.step]) -cnotcontains "$($e.unit):$($e.type)" -and ($null -eq $holders[[string]$e.step] -or [string]$e.unit -cnotin @($holders[[string]$e.step], ($holders[[string]$e.step] + 'Mount')))) { throw "$($e.unit) acted in the step $($e.step) without an order." } }
        foreach ($e in @($run.events | Where-Object { $_.k -ceq 'attack' -and $party -ccontains [string]$_.by -and -not $_.opportunity })) {
            $holder = $holders[[string]$e.step]; if ($holder -and [string]$e.by -cin @($holder, ($holder + 'Mount'))) { continue }
            if ($kinds[[string]$e.step] -cnotin @('attack','charge')) { throw "$($e.by) attacked in the step $($e.step)." }
            # A charge is its rider's strike, with his mount's own after it where the plan says so; an ordinary order of a mounted pair belongs to both.
            $want = @($plan.steps | Where-Object { $_.id -ceq $e.step })[0]; $actor = [string]$want.actor
            if (Test-KmcPlanFightsBack $run $want $e) { continue }
            if ($e.by -cne $actor -and $e.by -cne [string](Get-KmcPlanField $want 'also') -and -not ($kinds[[string]$e.step] -ceq 'attack' -and $e.by -ceq $actor + 'Mount') -and
                -not ((Get-KmcPlanFollow (Get-KmcPlanRow $run ([string]$e.step)) $want) -cin @('attack', $script:KmcPlanCut, $script:KmcPlanOther) -and $e.by -ceq $actor + 'Mount')) { throw "$($e.by) attacked in the step $($e.step) of $actor." } }
        $heldTarget = $null
        for ($i = 0; $i -lt $run.steps.Count; $i++) {
            $row = $run.steps[$i]; $want = $plan.steps[$i]
            if ($want.do -ceq 'attack' -and (Get-KmcPlanField $want 'hold')) { $heldTarget = $want.target }
            if ($want.do -ceq 'stop') { $heldTarget = $null }
            if ($want.do -ceq 'wait' -and @((Get-KmcPlanField $want 'dice') | Where-Object { $_ -and $_.roll -ceq 'attack' }).Count) {
                Assert-KmcPlanAttackOwnership $run $row $want $heldTarget
            }
            if ($want.do -cnotin @('cast','attack','charge') -or -not $row.result.acted) { continue }
            $command = Get-KmcPlanField $row.result 'command'
            if ($null -ne $command) {
                $own = @($every | Where-Object { $_.command -eq $command })
                # One order is one command. Native raises one act for each swing of a full attack on that command (proved a true full
                # attack, paid once, above). Several acts are admitted only for an attack step that orders a full attack, in a run whose
                # trace records the payment, when every swing of the command is this step's actor's, in this step, on this step's target
                # and marked full, and there are as many swings as acts. Every act must be this step's actor, in this step, on its target.
                $swings = @($run.events | Where-Object { $_.k -ceq 'attack' -and $_.order -eq $command })
                $swung = @($swings | Where-Object { $_.by -ceq $want.actor -and $_.step -ceq $row.id -and $_.to -ceq $want.target -and $_.full })
                if ($own.Count -eq 0 -or @($own | Where-Object { $_.unit -cne $want.actor -or $_.step -cne $row.id -or ($want.do -cne 'cast' -and $_.to -cne $want.target) }).Count -or
                    ($own.Count -gt 1 -and ($want.do -cne 'attack' -or (Get-KmcPlanField $want 'full') -ne $true -or [string]$Request.runId -clike 'cav04-*' -or
                        $swung.Count -ne $own.Count -or $swings.Count -ne $own.Count))) { throw "The order of step $($row.id) is not its actor's own." }
            }
            if ($want.do -cne 'cast') {
                $struck = Get-KmcPlanField $want 'taker'; if (!$struck) { $struck = $want.target }
                if (@($run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $row.id -and $_.by -ceq $want.actor -and $_.to -ceq $struck -and
                    $_.opportunity -eq [bool](Get-KmcPlanField $want 'opportunity') -and $_.charge -eq ($want.do -ceq 'charge') }).Count -eq 0) { throw "Step $($row.id) holds no $(if ($want.do -ceq 'charge') { 'charged ' })attack of its actor." }
                if ($want.do -ceq 'charge') {
                    $swung = @($run.events | Where-Object { $_.step -ceq $row.id -and $_.k -ceq 'attack' -and $_.charge -and $_.order -eq $row.result.order }).Count
                    if ($row.result.attacks -ne $swung) { throw "Step $($row.id) counts $($row.result.attacks) charged attacks and holds $swung." }
                }
                Assert-KmcPlanAttackOwnership $run $row $want
                if ($null -ne (Get-KmcPlanField $want 'follow')) { Assert-KmcPlanFollowThrough $run $row $want; if ($run.mountCharges) { Assert-KmcPlanChargeDefense $run $row } }
                if (($null -ne (Get-KmcPlanField $want 'during')) -ne ($null -ne (Get-KmcPlanField $row.result 'during'))) { throw "Step $($row.id) does not hold the orders its plan gives during the ride." }
                # The use during a ride is judged by its plan's own reader (cavalier-plans/charge-use.assert.ps1).
                if ((Get-KmcPlanField $want 'during') -ceq 'stop-then-move') { Assert-KmcPlanDuring $run $row $want }
            }
        }
    }
    Step 'arithmetic' {
        $crits = @{ foes = @($plan.steps | Where-Object { $_.do -ceq 'spawn' } | ForEach-Object { [string]$_.as }) + @(Get-KmcPlanCrowd $run) }
        foreach ($deal in @($run.events | Where-Object { $_.k -ceq 'deal' -and -not $_.fake })) {
            Assert-KmcPlanDelivery $run $deal $crits
        }
        foreach ($e in @($run.events | Where-Object { $_.k -cin @('roll','save','maneuver') })) { Assert-KmcPlanRoll $run $e }
    }
    Step 'deliveries' {
        $crowd = @(Get-KmcPlanCrowd $run)
        foreach ($deal in @($run.events | Where-Object { $_.k -ceq 'deal' -and -not $_.fake })) {
            # No plan orders damage without an attack: each delivery is the one of the attack that names it, a Rend, a rider's own fall, the hit of a spell the plan has cast, or an arrow of a window's crowd.
            if ((Test-KmcPlanRend $run $deal) -or (Test-KmcPlanFall $run $deal) -or (Test-KmcPlanSpellHit $run $deal) -or ($crowd.Count -and (Test-KmcPlanCrowdArrow $run $deal $crowd)) -or @($run.events | Where-Object { $_.k -ceq 'attack' -and $_.id -eq $deal.attack -and $_.deal -eq $deal.id -and $_.by -ceq $deal.by -and $_.to -ceq $deal.to }).Count -eq 1) { continue }
            throw "delivery $($deal.n) of $($deal.by) belongs to no attack."
        }
    }
    Step 'hostiles' {
        foreach ($want in @($plan.steps | Where-Object { $_.do -ceq 'spawn' })) {
            $t = (Get-KmcPlanRow $run $want.id).result.target
            $declared = $plan.targets.($want.target).blueprint
            $unit = $p.units.($want.as)
            if ($t -isnot [pscustomobject] -or $t.name -isnot [string] -or $t.name -cne $want.as -or
                $t.blueprint -isnot [string] -or (Get-KmcPlanGuid $t.blueprint) -cne $declared -or
                $unit.blueprint -isnot [string] -or (Get-KmcPlanGuid $unit.blueprint) -cne $declared -or
                $t.id -isnot [string] -or $t.id -cne $p.units.($want.as).id -or $t.hostile -isnot [bool] -or !$t.hostile -or
                $t.noLoot -isnot [bool] -or !$t.noLoot -or $t.noXp -isnot [bool] -or !$t.noXp) { throw "$($want.as) is not a disposable hostile." }
        }
        foreach ($want in @($plan.steps | Where-Object { $_.do -ceq 'remove' })) {
            $removed = (Get-KmcPlanRow $run $want.id).result.removed
            if ($removed -isnot [bool] -or !$removed) { throw "$($want.unit) was not removed exactly." }
        }
    }
    # Bear and Boar: a writer run and its one save step, the last, belong together; the step's two states and its Manual are exact.
    # The finish below still holds for such a plan: the engine dismounts the saved pair by the ordinary order before it ends.
    Step 'save' { if (Test-KmcBearBoarWriter ([string]$Request.runId)) { Assert-KmcBearBoarSaveStep $Request $f $run } else { Assert-KmcOwnSaveStep $Request $f $p $run } }
    Step 'restored' {
        if ($run.finish -isnot [pscustomobject] -or $run.finish.peace -isnot [bool] -or !$run.finish.peace -or
            $run.finish.selection -isnot [bool] -or !$run.finish.selection -or !(Test-KmcPlanInteger $run.finish.mounted) -or $run.finish.mounted -ne 0 -or
            !(Test-KmcPlanInteger $run.finish.marks) -or $run.finish.marks -ne 0) { throw 'The plan did not finish at peace, dismounted, unmarked and with its selection returned.' }
        if ([string]$Request.runId -cnotlike 'cav04-*' -and ($run.finish.drained -isnot [array] -or $run.finish.drained.Count -ne 4 -or
            @($run.finish.drained | Where-Object { !(Test-KmcPlanInteger $_) -or $_ -ne 0 }).Count)) { throw 'The plan ended with an order, a queue or a reaction still open.' }
        if ($null -ne $p.PSObject.Properties['leftBehind']) { throw "The plan could not clear away what it had made: $($p.leftBehind)" }
        if ($p.diceReleased -isnot [bool] -or !$p.diceReleased -or $null -ne $p.PSObject.Properties['abortedMode']) { throw 'The dice patch or the mode was not released in order.' }
        if (@($plan.steps | Where-Object { $_.do -ceq 'textures' }).Count -and (Get-KmcPlanField (Get-KmcPlanField $p 'textures') 'restored') -ne $true) { throw 'The texture quality was not returned.' }
        # Each mode step returns the one before it, and the finish the last: every one the plan set, in order.
        $modes = @($plan.steps | Where-Object { $_.do -ceq 'mode' })
        for ($i = 0; $i -lt $modes.Count; $i++) {
            $result = (Get-KmcPlanRow $run $modes[$i].id).result
            if ($i -eq 0) { if ($null -ne $result.PSObject.Properties['restored']) { throw 'Unexpected first turn-based preference return.' } }
            else { Assert-KmcPlanPreference $result.restored $modes[$i-1].turnBased }
        }
        if ($modes.Count) { Assert-KmcPlanPreference $run.finish.mode $modes[-1].turnBased }
        elseif ($null -ne $run.finish.PSObject.Properties['mode'] -and $null -ne $run.finish.mode) { throw 'Unexpected final turn-based preference return.' }
        $turns = $false
        foreach ($want in $plan.steps) { if ($want.do -ceq 'mode') { $turns = [bool]$want.turnBased }; if (-not $turns -and @($run.events | Where-Object { $_.step -ceq $want.id -and $null -ne (Get-KmcPlanField $_ 'turn') }).Count) { throw "Step $($want.id) ran in turn-based combat." } }
        $c = $f.cleanup; $fields = @('pairAiRestored','pauseRestored')
        if (@($plan.steps | Where-Object { $_.do -ceq 'spawn' }).Count) { $fields += @('targetRemoved','groupRemoved','factionRemoved','memoryRemoved','brainReleased','sleeplessReleased','aiRestored') }
        foreach ($field in $fields) { if ($c.$field -isnot [bool] -or -not $c.$field) { throw "Cleanup did not record $field." } }
        if (@($c.errors).Count -ne 0) { throw 'Cleanup faulted.' }
    }

    if ($null -ne $Game) { Step 'native controls' { Assert-KmcPlanFinalControls $Game $Request } }

    $cases = New-Object 'System.Collections.Generic.List[string]'
    function Case([string]$Name, [scriptblock]$Body) { $cases.Add($Name); Step ('case ' + $Name) $Body }
    try { . (Join-Path $Root ([string]$plan.name + '.assert.ps1')) $run } catch { $failures.Add('cases: ' + $_.Exception.Message) }
    try { Assert-KmcPlanCases $cases.ToArray() @($plan.cases) } catch { $failures.Add('cases: ' + $_.Exception.Message) }
    if ($failures.Count -ne 0) { throw ('Native plan evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    if ($PassThru) { return ,$passed.ToArray() }
}
