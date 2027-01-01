[CmdletBinding()]
param([string]$RepositoryRoot,[string]$TemplatePath,[string]$OutputDirectory)
# MMR-01 production seat attachment check (reviews R1-F12, R5-F3, R5-F4). Splices the ACTUAL KingmakerMountedPairRuntime attach/restore/
# replacement members, the ACTUAL MountedRiderPoseAdapter rig resolution, baseline lease, saddle calibration, frame, seat and
# settle, notice and deconfiguration members, and the ACTUAL SupportedMountedProfile settled-seat expression into
# tests/Chunk7Diagnostics/HorseSeatAttachmentTemplate.cs (the Unity hierarchy facade of the chunk7 attachment slot harness
# with translation-only world positions), compiles them with the real Domain sources and runs the attach/frame/dismount/
# remount/view-replacement sequence. Offline evidence only (nativeProof=false): the rendered seat stays an owner observation.
$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
if(-not$RepositoryRoot){$RepositoryRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))}
if(-not$TemplatePath){$TemplatePath=Join-Path $RepositoryRoot 'tests/Chunk7Diagnostics/HorseSeatAttachmentTemplate.cs'}
if(-not$OutputDirectory){$lab=[IO.Path]::GetDirectoryName([IO.Path]::GetDirectoryName($RepositoryRoot));$OutputDirectory=Join-Path $lab ('analysis-cache/mounted-alpha2-seat-attachment/run-'+[Guid]::NewGuid().ToString('N'))}
[void][IO.Directory]::CreateDirectory($OutputDirectory)
function Extract([string]$Text,[string]$Signature){$start=$Text.IndexOf($Signature,[StringComparison]::Ordinal);if($start-lt0){throw ('Actual source member absent: '+$Signature)};if($Text.IndexOf($Signature,$start+1,[StringComparison]::Ordinal)-ge0){throw ('Actual source member is ambiguous: '+$Signature)};$brace=$Text.IndexOf('{',$start);$depth=0;for($i=$brace;$i-lt$Text.Length;$i++){if($Text[$i]-eq'{'){$depth++}elseif($Text[$i]-eq'}'){$depth--;if($depth-eq0){return $Text.Substring($start,$i-$start+1)}}};throw 'Unbalanced actual source member.'}
function ExtractExpression([string]$Text,[string]$Signature){$start=$Text.IndexOf($Signature,[StringComparison]::Ordinal);if($start-lt0){throw ('Actual source member absent: '+$Signature)};if($Text.IndexOf($Signature,$start+1,[StringComparison]::Ordinal)-ge0){throw ('Actual source member is ambiguous: '+$Signature)};$end=$Text.IndexOf(';',$start);if($end-lt0){throw 'Unterminated actual expression member.'};return $Text.Substring($start,$end-$start+1)}
function ExtractRegion([string]$Text,[string]$First,[string]$Next){$start=$Text.IndexOf($First,[StringComparison]::Ordinal);if($start-lt0){throw ('Actual source region absent: '+$First)};if($Text.IndexOf($First,$start+1,[StringComparison]::Ordinal)-ge0){throw ('Actual source region is ambiguous: '+$First)};$end=$Text.IndexOf($Next,$start,[StringComparison]::Ordinal);if($end-lt0){throw ('Actual source region end absent: '+$Next)};return $Text.Substring($start,$end-$start).TrimEnd()}
$runtimePath=Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Integration/KingmakerMountedPairRuntime.cs';$runtime=[IO.File]::ReadAllText($runtimePath)
$adapterPath=Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Integration/MountedRiderPoseAdapter.cs';$adapter=[IO.File]::ReadAllText($adapterPath)
# ApplyLeg is a stub in the scene below, so its choice of side on a grown back is read here: by the two hip joints, for the foot and for the knee. So is the Riding Dog's rider: feet from the seat, feet turned with the back, and knees and boots as far as the leg still turns with it.
foreach($needed in 'var told = seatedBack != null ? 0f : SideByHips(binding, hip);','hip, legLength, HipWidth() / mountScale, told)));','barebackRight, barebackUp, barebackForward, hip, legLength, told)));',
 'SaddleSeat.FootFromSeat(usual, hip, ToPose(saddleMountRoot.InverseTransformPoint(pelvis.position)), legsTurn)','var turned = SaddleSeat.LegTurn(outgrown, legsTurn);','hip + SaddleSeat.Turned(knee, turned)','evaluatedFootRotation = animatedFootRotation = Quaternion.AngleAxis(turned, saddleMountRoot.TransformDirection(Vector3.up)) * evaluatedFootRotation;','legsTurn = SaddleSeat.TurnOfBack(barebackForward);'){if($adapter.IndexOf($needed,[StringComparison]::Ordinal)-lt0){throw ('A leg on a grown back is not told its side: '+$needed)}}
$profilePath=Join-Path $RepositoryRoot 'src/KingmakerMountedCombat/Integration/SupportedMountedProfile.cs';$profile=[IO.File]::ReadAllText($profilePath)
$domain=@('ScopedTransformAttachmentLease.cs','ScopedPoseBaselineLease.cs','AnimatedSaddlePosition.cs','MountedCombatSpatialPolicy.cs','AnimatedSaddleCalibration.cs','MountedRiderPoseProfile.cs','PoseVector3.cs','MountedRiderProfileCatalog.cs','DeclaredSmallRiderBody.cs','StockCompanionMounts.cs')|ForEach-Object{Join-Path $RepositoryRoot ('src/KingmakerMountedCombat/Domain/'+$_)}
$members=[ordered]@{
 'HORSE_GUID'=(ExtractExpression $profile 'internal const string HorseBlueprintGuid =')
 'MAMMOTH_GUID'=(ExtractExpression $profile 'internal const string MammothBlueprintGuid =')
 'SHORT_LEG_SEAT'=(ExtractExpression $profile 'public BarebackSeatProfile ShortLegSeat =>')
 'OUTGROWN_SADDLE'=(ExtractExpression $profile 'public BarebackSeatProfile OutgrownSaddle =>')
 'RESTING_SEAT'=(ExtractExpression $profile 'public PoseVector3? RestingSeat =>')
 'GROWN_BACK'=(ExtractExpression $profile 'public BarebackSeatProfile GrownBack =>')
 'ORDINARY_SCALE'=(ExtractExpression $profile 'public float OrdinaryMountScale =>')
 'SETTLED_SEAT'=(ExtractExpression $profile 'public bool SettlesSeatFromIdlePose =>')
 'ADAPTER_STATE'=(ExtractRegion $adapter 'private ScopedPoseBaselineLease<Transform, Vector3, Quaternion, Vector3> baselineLease;' 'internal double? ObserveCurrentAnimatedSeatResidual()')
 'ADAPTER_RESTORE_STATE'=(ExtractRegion $adapter 'public bool BaselineRestoreVerified =>' 'public string BoneInventory =>')
 'ADAPTER_RESIDUE'=(ExtractExpression $adapter 'public bool HasPoseResidue =>')
 'ADAPTER_CONFIGURE'=(Extract $adapter 'public void Configure(UnitEntityView exactRiderView, MountedRiderPoseProfile exactProfile)')
 'ADAPTER_PRIME'=(Extract $adapter 'private void PrimeTimedPosePath()')
 'ADAPTER_SADDLE'=(Extract $adapter 'public void ConfigureAnimatedSaddle(')
 'ADAPTER_CALIBRATION'=(Extract $adapter 'private void AcquireSaddleCalibration(')
 'ADAPTER_MIRRORED'=(ExtractExpression $adapter 'private bool IsMirrored() =>')
 'ADAPTER_OWN_SIDE'=(ExtractExpression $adapter 'private PoseVector3 OwnSide(PoseVector3 value) =>')
 'ADAPTER_SETTLE'=(Extract $adapter 'private void ObserveSettlingSeat()')
 'ADAPTER_NORMALIZED'=(ExtractExpression $adapter 'private PoseVector3 NormalizedSeatSample() =>')
 'ADAPTER_ADVANCE'=(Extract $adapter 'private float SeatAnimationAdvanceSeconds()')
 'ADAPTER_REST'=(Extract $adapter 'private bool SeatRestEligible()')
 'ADAPTER_NOTIFY'=(Extract $adapter 'private void NotifySeatCalibration(')
 'ADAPTER_SCALE'=(Extract $adapter 'internal void CompensateMountScale(Transform exactAnchor)')
 'ADAPTER_FOLLOW_SIZE'=(Extract $adapter 'internal void FollowMountSize(')
 'ADAPTER_GROWN_ANCHOR'=(ExtractExpression $adapter 'internal static Vector3 GrownAnchor(')
 'ADAPTER_SEAT_ON_BONE'=(Extract $adapter 'private PoseVector3 SeatOnBone()')
 'ADAPTER_BAREBACK_CONFIGURE'=(Extract $adapter 'internal void ConfigureBarebackSeat(')
 'ADAPTER_MOUNT_SCALE'=(Extract $adapter 'private float MountScale()')
 'ADAPTER_THIGH_LENGTH'=(ExtractExpression $adapter 'private float ThighLength() =>')
 'ADAPTER_LEG_LENGTH'=(ExtractExpression $adapter 'private float LegLength() =>')
 'ADAPTER_HIP_WIDTH'=(ExtractExpression $adapter 'private float HipWidth() =>')
 'ADAPTER_ANCHOR_WORLD_SCALE'=(ExtractExpression $adapter 'private static PoseVector3 AnchorWorldScale(Transform exactAnchor, Transform exactMountRoot) =>')
 'ADAPTER_BAREBACK_ANCHOR'=(Extract $adapter 'private void PlaceBarebackAnchor(float mountScale)')
 'ADAPTER_BAREBACK_FIRST_ANCHOR'=(Extract $adapter 'internal static bool TryPlaceBarebackAnchor(')
 'ADAPTER_BAREBACK_SEAT'=(Extract $adapter 'private void ApplyBarebackSeat()')
 'ADAPTER_SHORT_LEG_CONFIGURE'=(Extract $adapter 'internal void ConfigureShortLegSeat(')
 'ADAPTER_OUTGROWN_CONFIGURE'=(Extract $adapter 'internal void LayLegsOverSaddle(')
 'ADAPTER_SHORT_LEGS'=(ExtractExpression $adapter 'private bool HasShortLegs() =>')
 'ADAPTER_OBSERVE_BACK'=(Extract $adapter 'private void ObserveBack(')
 'ADAPTER_SEAT_HIPS'=(Extract $adapter 'private void SeatHipsOn(')
 'ADAPTER_HIP_CENTRE'=(Extract $adapter 'private Vector3 HipCentreOn(')
 'ADAPTER_RESIDUAL'=(Extract $adapter 'internal double? ObserveCurrentAnimatedSeatResidual()')
 'ADAPTER_DECONFIGURE'=(Extract $adapter 'public void Deconfigure()')
 'ADAPTER_UPDATE'=(Extract $adapter 'private void Update()')
 'ADAPTER_LATE_UPDATE'=(Extract $adapter 'private void LateUpdate()')
 'ADAPTER_SEAT'=(Extract $adapter 'private void ApplyAnimatedSeat()')
 'ADAPTER_APPLY_POSE'=(Extract $adapter 'private void ApplyPose()')
 'ADAPTER_VALIDATE'=(Extract $adapter 'private void ValidateLiveRig()')
 'ADAPTER_LATCH'=(Extract $adapter 'private void LatchFailure(string message, Exception exception)')
 'ADAPTER_RESOLVE'=(Extract $adapter 'private static bool TryResolveSupportedRig(')
 'ADAPTER_RESOLVE_LEG'=(Extract $adapter 'private static LegBinding ResolveLeg(')
 'ADAPTER_FIND_UNIQUE'=(Extract $adapter 'private static Transform FindUniqueTransform(Transform root, string exactName)')
 'ADAPTER_FIND'=(Extract $adapter 'private static void FindTransforms(Transform current, string exactName, ref Transform found, ref int count)')
 'ADAPTER_TO_POSE'=(Extract $adapter 'private static PoseVector3 ToPose(Vector3 value)')
 'ADAPTER_TO_UNITY'=(Extract $adapter 'private static Vector3 ToUnity(PoseVector3 value)')
 'ADAPTER_TICKS'=(Extract $adapter 'private static double TicksToMicroseconds(long ticks)')
 'ADAPTER_CREATE_LEASE'=(Extract $adapter 'private static ScopedPoseBaselineLease<Transform, Vector3, Quaternion, Vector3> CreateBaselineLease()')
 'ADAPTER_LEG_BINDING'=(Extract $adapter 'private sealed class LegBinding')
 'ADAPTER_VECTOR_COMPARER'=(Extract $adapter 'private sealed class BoundedVector3Comparer : IEqualityComparer<Vector3>')
 'ADAPTER_QUATERNION_COMPARER'=(Extract $adapter 'private sealed class BoundedQuaternionComparer : IEqualityComparer<Quaternion>')
 'CONSTRUCTOR'=(Extract $runtime 'public KingmakerMountedPairRuntime(IModLogger logger, DiagnosticSettings settings)')
 'HAS_RESIDUE'=(ExtractExpression $runtime 'public bool HasPresentationAttachmentResidue =>')
 'NO_RESIDUE'=(ExtractExpression $runtime 'public bool NoPreparedPairResidue =>')
 'CUSTODY'=(ExtractExpression $runtime 'private bool AttachmentLeaseCustodyRetained =>')
 'ATTACH'=(Extract $runtime 'public void AttachPresentation(MountedPair pair)')
 'RESTORE'=(Extract $runtime 'public void RestorePresentation(MountedPair pair)')
 'OBSERVE'=(Extract $runtime 'private void ObserveAttachmentBoundary(string phase)')
 'RELEASE_REFERENCES'=(Extract $runtime 'private void TryReleasePreparedReferences()')
 'RELEASE_REPLACEMENT'=(Extract $runtime 'private void ReleaseReplacementRiderViewFromOwnedAnchor()')
 'REQUIRE_PAIR'=(Extract $runtime 'private void RequirePreparedPair(MountedPair pair)')
 'FIND_TRANSFORM'=(Extract $runtime 'private static Transform FindTransform(Transform current, string exactName)')
 'TO_UNITY'=(Extract $runtime 'private static Vector3 ToUnity(PoseVector3 value)')
 'NATIVE_ROOT'=(Extract $runtime 'private static void PlaceUnderNativeRoot(UnitEntityView view)')
 'SIBLING_CONTAINER'=(Extract $runtime 'private static object SiblingContainer(Transform transform)')
 'MOVE_TO_CONTAINER'=(Extract $runtime 'private static void MoveToSiblingContainer(Transform transform, object container)')
 'CREATE_RESERVATION'=(Extract $runtime 'private static Transform CreateSiblingReservation()')
 'RESERVATION_EXISTS'=(Extract $runtime 'private static bool SiblingReservationExists(Transform reservation)')
 'DESTROY_RESERVATION'=(Extract $runtime 'private static void DestroySiblingReservation(Transform reservation)')
 'VECTOR_COMPARER'=(Extract $runtime 'private sealed class BoundedVector3Comparer : IEqualityComparer<Vector3>')
 'QUATERNION_COMPARER'=(Extract $runtime 'private sealed class BoundedQuaternionComparer : IEqualityComparer<Quaternion>')
}
$text=[IO.File]::ReadAllText($TemplatePath);foreach($entry in $members.GetEnumerator()){$marker='/* '+$entry.Key+' */';if(-not$text.Contains($marker)){throw ('Template lacks '+$marker)};$text=$text.Replace($marker,$entry.Value)}
$actual=Join-Path $OutputDirectory 'actual.cs';[IO.File]::WriteAllText($actual,$text)
$exe=Join-Path $OutputDirectory 'actual.exe'
$compiler='C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/MSBuild/Current/Bin/Roslyn/csc.exe'
if(-not(Test-Path -LiteralPath $compiler)){$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe';if(Test-Path -LiteralPath $vswhere){$compiler=[string](@(& $vswhere -latest -products * -find 'MSBuild\**\Bin\Roslyn\csc.exe')|Select-Object -First 1)}}
if(-not$compiler -or -not(Test-Path -LiteralPath $compiler)){throw 'csc.exe not found.'}
$compile=@('/nologo','/langversion:7.3','/target:exe','/warn:0',('/out:'+$exe),$actual)+$domain
& $compiler @compile; if($LASTEXITCODE-ne0){throw 'Actual Horse seat attachment did not compile.'}
$timer=[Diagnostics.Stopwatch]::StartNew();$lines=@(& $exe);$code=$LASTEXITCODE;$timer.Stop();$lines|Write-Host
$pass=@($lines|Where-Object{$_-cmatch'^PASS '}).Count;$fail=@($lines|Where-Object{$_-cmatch'^FAIL '}).Count
$inputs=@($runtimePath,$adapterPath,$profilePath,$TemplatePath)+$domain|ForEach-Object{[pscustomobject]@{path=$_;sha256=(Get-FileHash -LiteralPath $_).Hash.ToLowerInvariant()}}
@{passes=$pass;failures=$fail;seconds=$timer.Elapsed.TotalSeconds;nativeProof=$false;exitCode=$code;inputs=$inputs;actualSha256=(Get-FileHash -LiteralPath $actual).Hash.ToLowerInvariant()}|ConvertTo-Json -Depth 8|Set-Content -LiteralPath (Join-Path $OutputDirectory 'receipt.json')
if($code-ne0 -or $pass-eq0){throw 'Actual Horse seat attachment regressed.'}
Write-Host ('MMR-01 SEAT ATTACHMENT PASS '+$pass+'/0 (offline, not native or visual evidence)')
