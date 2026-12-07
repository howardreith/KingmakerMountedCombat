using System;
using System.Collections;
using System.Globalization;

namespace KingmakerMountedCombat.Domain
{
    // MMR-07 owner-log evidence (reviews R1-F13, R2-F4): one line per native strike of the exact KMC Horse, read at the
    // strike's own act event. It states handle facts literally (none, or its action, started/acted/interrupted, speedScale and
    // variant) and the installed playback boundary's facts for that handle (the active AnimationBase's clip, weight and state).
    // It does not claim what was rendered: whether the bite is visible is a footage comparison the owner makes.
    public static class HorseStrikeDiagnostic
    {
        public static string HandleState(bool hasHandle, bool started, bool acted, bool interrupted) =>
            !hasHandle ? "none" : (started ? "started" : "not-started") + "," + (acted ? "acted" : "not-acted") + (interrupted ? ",interrupted" : string.Empty);

        // PR-5 review R1-F5: the strike's actual native slot, resolved by reference against the Horse's body: primary or
        // secondary hand, or additional limb i (limb0 is the Bite, limb1 and limb2 the two hooves sharing one blueprint).
        // Independent of the routine ordinal: repeated strikes from one limb resolve to the same slot.
        public static string Slot(object hand, object primaryHand, object secondaryHand, IEnumerable additionalLimbs)
        {
            if (hand == null) return "none";
            if (primaryHand != null && ReferenceEquals(hand, primaryHand)) return "primary";
            if (secondaryHand != null && ReferenceEquals(hand, secondaryHand)) return "secondary";
            if (additionalLimbs != null)
            {
                var index = 0;
                foreach (var limb in additionalLimbs)
                {
                    if (limb != null && ReferenceEquals(limb, hand)) return "limb" + index.ToString(CultureInfo.InvariantCulture);
                    index++;
                }
            }
            return "unresolved";
        }

        // PR-5 review R1-F6: an unreadable group is stated as unreadable (with the failing exception type), never as absent.
        public static string Format(HorseStrikeRecord record) =>
            "Horse strike: horse=" + (record.Horse ?? "<none>") + "; index=" + record.Index.ToString(CultureInfo.InvariantCulture) + "/" +
            record.Count.ToString(CultureInfo.InvariantCulture) + "; slot=" + (record.Slot ?? "<none>") +
            (record.WeaponUnreadable != null
                ? "; weapon=unreadable(" + record.WeaponUnreadable + "); special=unreadable"
                : "; weapon=" + (record.Weapon ?? "<none>") + "; special=" + (record.Special ?? "<none>")) +
            "; handle=" + HandleText(record) + "; target=" + (record.Target ?? "<none>") + ".";

        private static string HandleText(HorseStrikeRecord record)
        {
            if (!record.HasHandle)
                return record.HandleFactsUnreadable != null ? "unreadable(" + record.HandleFactsUnreadable + ")" : "none";
            // PR-5 review R2-F4: each handle fact is read on its own; a failed fact is stated in place and the others, and the
            // playback group, are still shown.
            var failed = record.HandleFactsUnreadable;
            var state = Failed(failed, "started") || Failed(failed, "acted") || Failed(failed, "interrupted")
                ? "present" : HandleState(true, record.Started, record.Acted, record.Interrupted);
            return state + (failed != null ? ",facts-unreadable(" + failed + ")" : string.Empty) +
                "; action=" + (Failed(failed, "action") ? "unreadable" : record.Action ?? "<unnamed>") +
                "; speedScale=" + (Failed(failed, "speedScale") ? "unreadable" : record.SpeedScale.ToString("R", CultureInfo.InvariantCulture)) + "; variant=" +
                (Failed(failed, "variant") ? "unreadable" : record.Variant.ToString(CultureInfo.InvariantCulture)) + "/" +
                (Failed(failed, "variants") ? "unreadable" : record.Variants.ToString(CultureInfo.InvariantCulture)) +
                (record.PlaybackUnreadable != null
                    ? "; playback=unreadable(" + record.PlaybackUnreadable + ")"
                    : "; activeClip=" + (record.ActiveClip ?? "<none>") + "; clipWeight=" + record.ClipWeight.ToString("R", CultureInfo.InvariantCulture) +
                      "; animationState=" + (record.AnimationState ?? "<none>"));
        }

        // PR-5 review R1-F4/R1-F11: the pair command terminal line's horseBite fields, invariant culture throughout. observed is
        // the Bite as seen at its own strike: handle (with that handle's facts), no-handle (the Bite struck without one), or
        // not-reached (the exact Horse command ended before a Bite strike).
        public static string FormatTerminalBite(HorseBiteObservationKind kind, string action, string source, float speedScale, int routineAttacks,
            bool acted, bool finished, bool interrupted, string unreadable = null)
        {
            var routine = ",routineAttacks=" + routineAttacks.ToString(CultureInfo.InvariantCulture);
            if (kind == HorseBiteObservationKind.Unreadable) return "{observed=unreadable(" + (unreadable ?? "unknown") + ")" + routine + "}";
            if (kind == HorseBiteObservationKind.NoHandle) return "{observed=no-handle" + routine + "}";
            if (kind != HorseBiteObservationKind.Handle) return "{observed=not-reached" + routine + "}";
            return "{observed=handle,action=" + (action ?? "<unnamed>") + ",source=" + (source ?? HorseBiteTerminal.Unrecorded) +
                ",speedScale=" + speedScale.ToString("R", CultureInfo.InvariantCulture) + routine + ",acted=" + (acted ? "True" : "False") +
                ",finished=" + (finished ? "True" : "False") + ",interrupted=" + (interrupted ? "True" : "False") + "}";
        }

        internal static string Reason(Exception exception) => exception == null ? "unknown" : exception.GetType().Name;

        // Whether the comma-separated failure list ("name:Type,...") names this fact.
        private static bool Failed(string failures, string name) =>
            failures != null && ("," + failures).Contains("," + name + ":");
    }

    // Per-command, read-only samples of the currently planned limb collected before its native act. The act snapshot can
    // miss a clip which ended earlier. Never credit an earlier handle or limb with playback on the current one.
    public struct HorseStrikeWindup<TClip> where TClip : class
    {
        private object nativeHandle;
        private int strikeIndex, firstFrame, lastFrame, samples, activeSamples, unreadable;
        private TClip peakClip;
        private float peakWeight;
        private bool otherHandlePlayedSameAction, earlierHandleHadWeightedClip;
        // PR #73 review: an earlier handle of the same strike that showed any playback signal (a weighted clip, an active animation,
        // another handle playing the action) or could not be read. ShowedNoPlayback never calls such a strike silent.
        private bool earlierHandleNotSilent;

        public void BeginSample(int index, object handle, int frame)
        {
            if (samples == 0 || index != strikeIndex || !ReferenceEquals(nativeHandle, handle))
            {
                bool sameStrike = samples != 0 && index == strikeIndex;
                bool earlierPlayback = sameStrike && (earlierHandleHadWeightedClip || peakWeight > 0f);
                bool earlierNotSilent = sameStrike && (earlierHandleNotSilent || peakWeight > 0f || peakClip != null || activeSamples != 0 ||
                    otherHandlePlayedSameAction || unreadable != 0);
                this = new HorseStrikeWindup<TClip>();
                earlierHandleHadWeightedClip = earlierPlayback;
                earlierHandleNotSilent = earlierNotSilent;
                nativeHandle = handle;
                strikeIndex = index;
                firstFrame = frame;
            }
            lastFrame = frame;
            samples++;
        }

        public void Record(bool active, TClip clip, float weight, bool otherHandlePlaying)
        {
            if (active) activeSamples++;
            if (clip != null && weight > peakWeight)
            {
                peakWeight = weight;
                peakClip = clip;
            }
            otherHandlePlayedSameAction |= otherHandlePlaying;
        }

        public void MarkUnreadable() => unreadable++;

        // This strike's windup was sampled on this handle, every sample was readable, no sample (on it or an earlier handle of the
        // strike) had an active animation or a weighted clip, and no other handle played the same action.
        public bool ShowedNoPlayback(int index, object handle) =>
            samples != 0 && index == strikeIndex && ReferenceEquals(nativeHandle, handle) && unreadable == 0 && activeSamples == 0 &&
            !(peakWeight > 0f) && peakClip == null && !otherHandlePlayedSameAction && !earlierHandleHadWeightedClip && !earlierHandleNotSilent;

        public string Describe(int index, object handle, Func<TClip, string> clipName)
        {
            if (samples == 0 || index != strikeIndex || !ReferenceEquals(nativeHandle, handle)) return "unsampled";
            return "samples=" + samples + ",frameSpan=" + (lastFrame - firstFrame) + ",activeSamples=" + activeSamples +
                ",peakClip=" + (peakClip == null ? "<none>" : clipName(peakClip)) + ",peakWeight=" +
                peakWeight.ToString("R", CultureInfo.InvariantCulture) + ",otherHandlePlayedSameAction=" +
                otherHandlePlayedSameAction + ",earlierHandleHadWeightedClip=" + earlierHandleHadWeightedClip + ",unreadable=" + unreadable +
                ",earlierHandleNotSilent=" + earlierHandleNotSilent;
        }
    }

    // The acting Horse strike as HorseBiteHoofPresentation reads it before native OnAction.
    public struct HorseSilentBiteFacts
    {
        // The exact KMC Horse's Bite (registered weapon and slot), not a hoof or another mount's natural attack.
        public bool ExactBite;
        // Its planned native handle is the command's animation and has started and acted with no clip at the act.
        public bool ActedWithoutClip;
        // HorseStrikeWindup.ShowedNoPlayback for this strike and handle.
        public bool WindupShowedNoPlayback;
        // The Bite handle's native speed scale, given to the Hoof.
        public float SpeedScale;
    }

    public enum HorseBiteHoofOutcome { None, NativePlayback, Presented, Unavailable, Faulted }

    // Owner playtest of 0.2.16-alpha.7 (PR #73 review): seven exact Horse Bites acted with no clip and zero weight while every hoof
    // played; native UnitAnimationActionSpecialAttack acts 0.1 s after a start that produced no playback. After such a silent Bite's
    // native act, the Horse shows one Hoof clip. Visual only: Prepare runs before native OnAction and only reads, and
    // PresentAfterNativeAct runs after it returned, so the native Bite keeps its act (impact timing), attack rule, damage and spending,
    // and an interrupted strike (no act) shows nothing. A strike that showed native Bite playback on any of its handles, or whose
    // windup was not observed, is never given a Hoof. Every failure is contained and leaves native untouched.
    public sealed class HorseBiteHoofPresentation
    {
        private bool pending;
        private float pendingSpeed;

        public int PresentedCount { get; private set; }
        public int StrikeIndex { get; private set; } = -1;
        public HorseBiteHoofOutcome Outcome { get; private set; }
        public string Detail { get; private set; }

        public void Prepare(int strikeIndex, Func<HorseSilentBiteFacts> read)
        {
            pending = false;
            HorseSilentBiteFacts facts;
            try { facts = read(); }
            catch (Exception exception)
            {
                Record(strikeIndex, HorseBiteHoofOutcome.Faulted, "facts unreadable (" + exception.GetType().Name + ")");
                return;
            }
            if (!facts.ExactBite) return;
            if (!facts.ActedWithoutClip || !facts.WindupShowedNoPlayback)
            {
                Record(strikeIndex, HorseBiteHoofOutcome.NativePlayback, facts.ActedWithoutClip ? "playback observed in windup" :
                    "not a silent act (a clip at the act, or the handle was not the command's started, acted animation)");
                return;
            }
            Record(strikeIndex, HorseBiteHoofOutcome.None, null);
            pending = true;
            pendingSpeed = facts.SpeedScale > 0f && !float.IsInfinity(facts.SpeedScale) ? facts.SpeedScale : 1f;
        }

        // strikeIndexNow is native's attack index now: the Hoof waits until native advanced it past the prepared strike, which it does only
        // after that strike's attack rule (so a native OnAction that threw, or a call from inside the rule, shows nothing). start returns
        // null when the Hoof clip started, otherwise why it was not shown. True when a silent Bite was handled (logged).
        public bool PresentAfterNativeAct(int strikeIndexNow, Func<float, string> start)
        {
            if (!pending || strikeIndexNow <= StrikeIndex) return false;
            pending = false;
            try
            {
                var refusal = start(pendingSpeed);
                if (refusal == null)
                {
                    PresentedCount++;
                    Record(StrikeIndex, HorseBiteHoofOutcome.Presented, null);
                }
                else Record(StrikeIndex, HorseBiteHoofOutcome.Unavailable, refusal);
            }
            catch (Exception exception)
            {
                Record(StrikeIndex, HorseBiteHoofOutcome.Faulted, exception.GetType().Name);
            }
            return true;
        }

        // A pending Hoof that can no longer follow its act (the command already finished) is dropped.
        public void Discard() => pending = false;

        public string Describe() =>
            "strike=" + (StrikeIndex + 1) + "; silentBite=" + Outcome + (Detail == null ? string.Empty : "; detail=" + Detail);

        private void Record(int strikeIndex, HorseBiteHoofOutcome outcome, string detail)
        {
            StrikeIndex = strikeIndex;
            Outcome = outcome;
            Detail = detail;
        }
    }

    // PR-5 review R2-F2: Unreadable is a recognized Horse strike whose plan, limb or handle could not be read.
    public enum HorseBiteObservationKind { NotReached, Handle, NoHandle, Unreadable }

    // PR-5 review R2-F2 (round 4): a strike's classification. Unavailable means the inputs that prove Bite or not-Bite (plan, hand,
    // weapon, the Horse's runtime and registered limbs, the registered Bite identity) are missing, which is not a positive non-Bite.
    public enum HorseBiteClass { Bite, NotBite, Unavailable }

    // PR-5 review R1-F4: the Bite as actually observed at its strike, kept apart from the binding's registration (which stays
    // historical for idempotence). Only a strike of the proven Bite limb is an observation; a hoof never changes it. The
    // latest Bite strike of the command wins. PR-5 review R2-F2: a strike that could not be classified replaces any earlier
    // observation with an explicit unreadable one, so stale evidence never stands for the current strike.
    public sealed class HorseBiteObservation<THandle> where THandle : class
    {
        public HorseBiteObservationKind Kind { get; private set; }
        public THandle Handle { get; private set; }
        public int BiteStrikes { get; private set; }
        public string UnreadableReason { get; private set; }
        // PR-5 review R3-F4: the observed handle's registration source captured at the strike (null when not captured), so a later
        // registration refresh cannot rewrite the source of a Bite that was already observed.
        public string Source { get; private set; }

        public void Observe(bool biteStrike, THandle handle) => Observe(biteStrike, handle, null);

        public void Observe(bool biteStrike, THandle handle, string source)
        {
            if (!biteStrike) return;
            BiteStrikes++;
            Handle = handle;
            Source = handle == null ? null : source;
            UnreadableReason = null;
            Kind = handle == null ? HorseBiteObservationKind.NoHandle : HorseBiteObservationKind.Handle;
        }

        public void ObserveUnreadable(string reason)
        {
            Handle = null;
            Source = null;
            UnreadableReason = reason ?? "unknown";
            Kind = HorseBiteObservationKind.Unreadable;
        }
    }

    // PR-5 review R2-F2: the whole diagnostic observation of one exact-Horse strike, contained: plan acquisition, limb
    // classification, the handle read and the strike line. It never throws, so the command's single native OnAction
    // delegation always follows it. A failed read records an explicit unreadable observation and still emits exactly one
    // identifiable strike line for the Horse.
    public static class HorseStrikeObservationStep
    {
        public static void Observe<TPlan, THandle>(HorseBiteObservation<THandle> observation, Func<TPlan> readPlan, Func<TPlan, HorseBiteClass> classify,
            Func<TPlan, THandle> handleOf, Func<THandle, string> sourceOf, Func<TPlan, string> strikeLine, Func<string> horseId, Action<string> log)
            where TPlan : class where THandle : class
        {
            try
            {
                string unreadable = null;
                TPlan plan = null;
                var planRead = false;
                var bite = false;
                THandle handle = null;
                string source = null;
                try { plan = readPlan(); planRead = true; }
                catch (Exception exception) { unreadable = "plan:" + HorseStrikeDiagnostic.Reason(exception); }
                // PR-5 review R2-F2 (round 4): a missing plan, or missing classification inputs, is an unavailable observation, never a
                // positive non-Bite that would leave an earlier Bite standing.
                if (planRead && plan == null) unreadable = "plan:missing";
                if (unreadable == null)
                {
                    var bite3 = HorseBiteClass.Unavailable;
                    try { bite3 = classify(plan); }
                    catch (Exception exception) { unreadable = "limb:" + HorseStrikeDiagnostic.Reason(exception); }
                    if (unreadable == null && bite3 == HorseBiteClass.Unavailable) unreadable = "limb:unavailable";
                    bite = unreadable == null && bite3 == HorseBiteClass.Bite;
                    if (bite)
                    {
                        try { handle = handleOf(plan); source = handle == null ? null : sourceOf(handle); }
                        catch (Exception exception) { unreadable = "handle:" + HorseStrikeDiagnostic.Reason(exception); }
                    }
                }
                try
                {
                    if (unreadable != null) observation.ObserveUnreadable(unreadable);
                    else observation.Observe(bite, handle, source);
                }
                catch (Exception) { }
                string line = null;
                if (planRead && plan != null) { try { line = strikeLine(plan); } catch (Exception) { line = null; } }
                if (line == null)
                {
                    string id = null;
                    try { id = horseId(); } catch (Exception) { id = null; }
                    line = "Horse strike: horse=" + (id ?? "<unreadable>") + "; planned=" + (planRead ? (plan == null ? "missing" : "read; strike facts unreadable") : "unreadable") + ".";
                }
                if (unreadable != null) line = line.TrimEnd('.') + "; biteObservation=unreadable(" + unreadable + "); the native strike proceeds unchanged.";
                try { log(line); } catch (Exception) { }
            }
            catch (Exception)
            {
                // Diagnostics never affect the native strike.
            }
        }
    }

    // PR-5 review R1-F4: the structured playback evidence of the observed Bite (the handle seen at its own strike), with the
    // binding's registration kept as separate historical facts.
    public struct HorseBitePlayback
    {
        // handle, no-handle, not-reached or unreadable(<what>:<type>); null outside an exact KMC Horse primary command.
        public string Observation;
        public bool HandleObserved;
        public string Source, ActionName, ActionType, FactsUnreadable;
        public bool Acted, Finished, Interrupted;
        public bool RegisteredHandle;
        public string RegisteredSource;
    }

    // PR-5 review R2-F3: the terminal outcome is the detailed one or, when describing it throws, the minimal one; the Bite
    // disposition is attached on this common path, so both carry it. Attachment failures are contained.
    public static class HorseTerminalOutcome
    {
        public static T Compose<T>(Func<T> detailed, Func<Exception, T> minimal, Action<T> attachBite) where T : class
        {
            T outcome;
            try { outcome = detailed(); }
            catch (Exception exception) { outcome = minimal(exception); }
            if (outcome != null)
            {
                try { attachBite(outcome); } catch (Exception) { }
            }
            return outcome;
        }
    }

    public static class HorseBiteTerminal
    {
        public const string Unrecorded = "unrecorded";

        // PR-5 review R1-F4: the structured projection of the observed Bite. The playback fields describe the handle observed at
        // the Bite strike (its own facts; its source only when it is the registered handle); the registration stays separate.
        public static HorseBitePlayback Project<THandle>(HorseBiteObservation<THandle> observation, THandle recordedHandle, string recordedSource,
            Func<THandle, string> actionName, Func<THandle, string> actionType, Func<THandle, bool> acted, Func<THandle, bool> finished,
            Func<THandle, bool> interrupted) where THandle : class
        {
            var playback = new HorseBitePlayback { RegisteredHandle = recordedHandle != null, RegisteredSource = recordedHandle != null ? recordedSource : null };
            var kind = observation?.Kind ?? HorseBiteObservationKind.NotReached;
            switch (kind)
            {
                case HorseBiteObservationKind.NoHandle: playback.Observation = "no-handle"; return playback;
                case HorseBiteObservationKind.Unreadable: playback.Observation = "unreadable(" + (observation.UnreadableReason ?? "unknown") + ")"; return playback;
                case HorseBiteObservationKind.Handle: break;
                default: playback.Observation = "not-reached"; return playback;
            }
            var handle = observation.Handle;
            playback.Observation = "handle";
            playback.HandleObserved = true;
            playback.Source = SourceOf(observation, recordedHandle, recordedSource);
            try
            {
                playback.ActionName = actionName(handle);
                playback.ActionType = actionType(handle);
                playback.Acted = acted(handle);
                playback.Finished = finished(handle);
                playback.Interrupted = interrupted(handle);
            }
            catch (Exception exception) { playback.FactsUnreadable = HorseStrikeDiagnostic.Reason(exception); }
            return playback;
        }

        // The playback judgement the scenario checks use: a Bite handle observed at the strike, bound by the exact stock adoption or
        // KMC supply, its facts readable and not interrupted. A handle-less or unreached Bite, or one whose handle is not the
        // registered one, is rejected whatever the registration says.
        // PR-5 review R3-F4: the source captured with the observed handle at its strike; the terminal comparison is only the fallback
        // for an observation recorded without one.
        private static string SourceOf<THandle>(HorseBiteObservation<THandle> observation, THandle recordedHandle, string recordedSource) where THandle : class =>
            observation.Source ?? (recordedHandle != null && ReferenceEquals(observation.Handle, recordedHandle) ? recordedSource : Unrecorded);

        // PR-5 review R3-F3: one complete decision for the component check and the scenario checks: an observed handle with an exact
        // source, readable facts, not interrupted.
        public static bool PlaybackAccepted(HorseBitePlayback playback) =>
            PlaybackAccepted(playback.HandleObserved, playback.Source, playback.Interrupted, playback.FactsUnreadable);

        public static bool PlaybackAccepted(bool handleObserved, string source, bool interrupted, string factsUnreadable) =>
            handleObserved && factsUnreadable == null && IsExactPlaybackSource(source) && !interrupted;

        public static bool IsExactPlaybackSource(string source) =>
            string.Equals(source, HorseStrikeHandleBinding.StockCreated, StringComparison.Ordinal) ||
            string.Equals(source, HorseStrikeHandleBinding.KmcSupplied, StringComparison.Ordinal);

        // The terminal horseBite fields from the observation: the observed handle's own facts, read at the terminal; its source is
        // the registration's only when the observed handle is the registered one, otherwise "unrecorded". A failing fact read is
        // stated, never replaced by another handle's facts.
        public static string Describe<THandle>(HorseBiteObservation<THandle> observation, THandle recordedHandle, string recordedSource,
            int routineAttacks, Func<THandle, string> actionName, Func<THandle, float> speedScale, Func<THandle, bool> acted,
            Func<THandle, bool> finished, Func<THandle, bool> interrupted) where THandle : class
        {
            if (observation == null || observation.Kind != HorseBiteObservationKind.Handle)
                return HorseStrikeDiagnostic.FormatTerminalBite(observation?.Kind ?? HorseBiteObservationKind.NotReached, null, null, float.NaN,
                    routineAttacks, false, false, false, observation?.UnreadableReason);
            var handle = observation.Handle;
            var source = SourceOf(observation, recordedHandle, recordedSource);
            try
            {
                return HorseStrikeDiagnostic.FormatTerminalBite(HorseBiteObservationKind.Handle, actionName(handle), source, speedScale(handle),
                    routineAttacks, acted(handle), finished(handle), interrupted(handle));
            }
            catch (Exception exception)
            {
                return "{observed=handle,facts=unreadable(" + HorseStrikeDiagnostic.Reason(exception) + "),source=" + (source ?? Unrecorded) +
                    ",routineAttacks=" + routineAttacks.ToString(CultureInfo.InvariantCulture) + "}";
            }
        }
    }

    // The authored facts of the planned Bite action and its handle that decide whether native starts a clip (2.1.7b, read from the
    // installed IL): UnitAnimationActionSpecialAttack.OnStart selects Entry m_Attacks[SpecialAttackCount % length]; with a range blend
    // whose BlendRanges match its Variants (and not a Rend) it starts the blend through AnimationManager.AddAnimationClip with the empty
    // avatar mask; otherwise GetVariant's clip goes through AnimationActionHandle.StartClip, which passes the action's own AvatarMasks
    // and UseEmptyAvatarMask. AddAnimationClip adds nothing, silently, when the count of non-null masks plus UseEmptyAvatarMask is zero,
    // and refuses (an error) a handle that is not the manager's current action unless it or its action is additive or DontRelease.
    // Native then acts a handle with no ActiveAnimation 0.1 s after its start (OnUpdate) and releases it.
    public struct HorseBiteClipFacts
    {
        public bool ExactBite;
        public bool HandleIsCommandAnimation;
        // PR #75 review F4: the handle is the exact one the Bite adapter recorded for this command, playing the exact recorded Bite
        // action (the adapter refuses a genuine Bite limb's mismatched special handle; such a handle is never played here).
        public bool AdapterAcceptedHandle;
        public bool Started;
        public bool Acted;
        public bool Released;
        public bool HasActiveAnimation;
        public bool IsCurrentAction;
        public bool Additive;
        public bool DontReleaseOnInterrupt;
        public bool UseEmptyAvatarMask;
        public int NonNullAvatarMasks;
        public int AvatarMaskEntries;
        // The selected entry takes native's blended path (HasRangeBlend, matching BlendRanges, not a Rend).
        public bool BlendedPath;
        // The clip native GetVariant selects for this handle (Rend or Variants[Variant], else Variants[0]) is present.
        public bool VariantClipPresent;
        public string ExecutionMode;
        public string EntryLayout;
    }

    public enum HorseBiteClipOutcome { NotApplicable, NativePlayback, Started, Unavailable, Faulted }

    // alpha.8 playtest (L15604-L16198): all ten exact Bites acted with no clip, zero weight and no windup playback, while the BiteAttack
    // clip kept its four Unity events (native moves them into AnimationClipEventsCache at a clip's first play), so the clip never
    // played. Every hoof clip played. When the facts show native's plain path reached a present variant clip on the current, started,
    // unacted, unreleased Bite handle and native's own mask gate is what added nothing (no non-null mask, no empty mask, not additive),
    // the same handle starts that same clip through native AddAnimationClip(handle, clip, Oneshot), which is the empty-mask base mixer
    // the blended path already uses, at the handle's own speed. The clip's own act event then marks the handle acted (native
    // AnimationClipEventsCache), so native keeps the act, attack rule, damage and spending; a clip without an act event is acted by
    // native at its end ("done but not acted"). Anything else is left exactly to native and reported.
    public static class HorseBiteClipStartPolicy
    {
        public static bool NativeMaskGateAddsNothing(int nonNullMasks, bool useEmptyAvatarMask) =>
            nonNullMasks + (useEmptyAvatarMask ? 1 : 0) <= 0;

        // null when the clip may be started; otherwise why native keeps the handle as it is.
        public static string Refusal(HorseBiteClipFacts facts)
        {
            if (!facts.ExactBite) return "not the exact KMC Horse Bite";
            if (!facts.HandleIsCommandAnimation) return "the handle is not the command's own animation";
            if (!facts.Started) return "the handle has not started";
            if (!facts.AdapterAcceptedHandle) return "the handle or its action is not the exact Bite the adapter accepted";
            if (facts.HasActiveAnimation) return null;
            if (facts.Acted || facts.Released) return "native already acted or released the handle";
            if (!facts.IsCurrentAction) return "the handle is not the Horse manager's current action";
            if (facts.Additive || facts.DontReleaseOnInterrupt) return "the action is additive or DontRelease";
            if (facts.BlendedPath) return "native took the blended path";
            if (!facts.VariantClipPresent) return "the selected entry has no clip";
            if (!NativeMaskGateAddsNothing(facts.NonNullAvatarMasks, facts.UseEmptyAvatarMask))
                return "native's mask gate admits a clip, so its absence has another cause";
            return null;
        }

        public static string DescribeAction(HorseBiteClipFacts facts) =>
            "mode=" + (facts.ExecutionMode ?? "<unknown>") + ",additive=" + facts.Additive + ",dontRelease=" + facts.DontReleaseOnInterrupt +
            ",emptyMask=" + facts.UseEmptyAvatarMask + ",masks=" + facts.NonNullAvatarMasks.ToString(CultureInfo.InvariantCulture) + "/" +
            facts.AvatarMaskEntries.ToString(CultureInfo.InvariantCulture) + ",current=" + facts.IsCurrentAction + ",blended=" + facts.BlendedPath +
            ",entries=" + (facts.EntryLayout ?? "<unknown>");
    }

    // One decision per strike, recorded for the strike line. Started at most once per strike index; a fault is contained.
    public sealed class HorseBiteClipStart
    {
        public int StrikeIndex { get; private set; } = -1;
        public HorseBiteClipOutcome Outcome { get; private set; }
        public string Detail { get; private set; }
        public int StartedCount { get; private set; }

        // read returns the facts; start plays the clip and returns whether the handle then has an ActiveAnimation.
        public void Apply(int strikeIndex, Func<HorseBiteClipFacts> read, Func<bool> start)
        {
            if (strikeIndex == StrikeIndex && Outcome != HorseBiteClipOutcome.NotApplicable) return;
            HorseBiteClipFacts facts;
            try { facts = read(); }
            catch (Exception exception) { Record(strikeIndex, HorseBiteClipOutcome.Faulted, "facts unreadable (" + exception.GetType().Name + ")"); return; }
            if (!facts.ExactBite || !facts.HandleIsCommandAnimation || !facts.Started) return;
            var action = HorseBiteClipStartPolicy.DescribeAction(facts);
            // PR #75 review round 2: identity first, so a playing hoof special on the Bite limb is never logged as native Bite playback.
            if (!facts.AdapterAcceptedHandle)
            {
                Record(strikeIndex, HorseBiteClipOutcome.Unavailable, "the handle or its action is not the exact Bite the adapter accepted" +
                    (facts.HasActiveAnimation ? " (it is playing)" : string.Empty) + ";" + action);
                return;
            }
            if (facts.HasActiveAnimation) { Record(strikeIndex, HorseBiteClipOutcome.NativePlayback, action); return; }
            var refusal = HorseBiteClipStartPolicy.Refusal(facts);
            if (refusal != null) { Record(strikeIndex, HorseBiteClipOutcome.Unavailable, refusal + ";" + action); return; }
            try
            {
                if (start())
                {
                    StartedCount++;
                    Record(strikeIndex, HorseBiteClipOutcome.Started, action);
                }
                else Record(strikeIndex, HorseBiteClipOutcome.Unavailable, "native added no clip on the base mixer;" + action);
            }
            catch (Exception exception) { Record(strikeIndex, HorseBiteClipOutcome.Faulted, exception.GetType().Name + ";" + action); }
        }

        public string Describe(int strikeIndex) =>
            strikeIndex != StrikeIndex ? "unobserved" : Outcome + (Detail == null ? string.Empty : "(" + Detail + ")");

        private void Record(int strikeIndex, HorseBiteClipOutcome outcome, string detail)
        {
            StrikeIndex = strikeIndex;
            Outcome = outcome;
            Detail = detail;
        }
    }
}
