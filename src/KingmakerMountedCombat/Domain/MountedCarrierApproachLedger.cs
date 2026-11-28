using System.Runtime.CompilerServices;

namespace KingmakerMountedCombat.Domain
{
    // PR #70 R17-F1/R18-F2 (round 19): where an exact carrier stands in its own native approach lifecycle.
    public enum MountedCarrierApproachPhase
    {
        // Not a carrier the pair admitted (no record).
        NotAdmitted,
        // Admitted (the pair issued it to the mount's Move slot) and native has not issued a path request for it.
        AwaitingFirstRequest,
        // Native issued this carrier's request (its own PathTo) and that request is still the agent's outstanding request.
        RequestPending,
        // Native issued this carrier's request and ended it without delivering it (a failed or not-found completion, a request replaced by
        // another, or Stop clearing it in flight). Never a delivery.
        RequestUndelivered,
        // Native delivered this carrier's own request (OnPathComplete made it the agent's Path; a pooled Path object included) and the agent
        // still holds that delivery.
        Delivered,
        // Native delivered this carrier's own request and has since ended it: the agent no longer holds that delivery (Stop / CompleteMovement
        // cleared it, or another delivery replaced it) and no newer request of this carrier is outstanding.
        EndedByNative
    }

    // PR #70 R17-F1/R18-F2 (round 19): ONE lifecycle record per exact carrier, written only at the installed approach boundaries, replacing the
    // round-17/18 Move-slot markers (a positive tick and a non-null Path seen by the delegated movement hook, each credited to whatever command
    // held the Move slot). The pair admits each carrier it issues (Admit); the production hooks on UnitMovementAgent.PathTo (060018A3) record
    // the request THAT carrier issued (the exact command PathTo carries and the requested Path object, m_RequestedPath) and the hooks on
    // OnPathComplete (060018B9) record that request's delivery (native accepted it as the outstanding request and made it the agent's Path) or
    // its undelivered end. These facts are written when native issues and delivers, before any later movement tick, so neither native denial
    // route (the paired movement prefix returning to native before the delegated adapter, or the adapter's zero tick; both reach
    // CanMoveInTurnBased -> CompleteMovement) can erase them; and a carrier that merely holds the Move slot while a predecessor's path remains
    // acquires nothing, because that path answered no request of its own. The movement fact (MovedAlongDelivery) is credited only to the
    // carrier whose own delivered path the agent is steering on the positive tick (RecordMovement), never to the Move-slot occupant.
    // Engine-free (carriers, agents and paths are opaque objects); weakly keyed, so finished carriers and their agents leave nothing behind.
    public static class MountedCarrierApproachLedger
    {
        private sealed class Record
        {
            internal readonly object Agent;
            internal object RequestedPath, DeliveredPath;
            internal bool RequestOutstanding, EverDelivered, MovedAlongDelivery;
            internal int Requests, Deliveries;
            // R23-F2 (round 24): the per-agent occurrence identity of this carrier's latest request (distinguishes successive issuances).
            internal long RequestSequence;
            internal Record(object agent) { Agent = agent; }
        }

        // PR #70 R23-F2 (round 24): one native completion in progress, captured in the OnPathComplete prefix and settled in its postfix: the exact
        // completing request object, the occurrence that owned it (owner and its request sequence at capture), the agent's delivery version at
        // capture, and whether a nested completion on the same agent observed this path installed as the agent's Path.
        private sealed class Completion
        {
            internal object Path;
            internal Record Owner;
            internal long Sequence, DeliveryVersion;
            internal bool HeldBefore, InstalledObserved;
            internal Completion Outer;
        }

        // Per agent: the admitted carrier whose request is the agent's outstanding request, and the admitted carrier whose delivered path the
        // agent was last given (null once a path no admitted carrier requested, e.g. a forced path, replaced it).
        private sealed class AgentSlot
        {
            internal Record Pending, Holder;
            // R23-F2 (round 24): the next request occurrence, the version of the Holder (advanced at every holder change) and the completions in
            // progress on this agent, innermost first.
            internal long NextRequestSequence, DeliveryVersion;
            internal Completion Completing;
        }

        private static readonly ConditionalWeakTable<object, Record> carriers = new ConditionalWeakTable<object, Record>();
        private static readonly ConditionalWeakTable<object, AgentSlot> agents = new ConditionalWeakTable<object, AgentSlot>();

        // The pair issued this carrier to the mount whose movement agent is given. Idempotent for one carrier.
        public static void Admit(object carrier, object agent)
        {
            if (carrier == null || agent == null) return;
            Record existing;
            if (carriers.TryGetValue(carrier, out existing)) return;
            carriers.Add(carrier, new Record(agent));
            agents.GetValue(agent, key => new AgentSlot());
        }

        // The cheap filter of both boundaries: only an agent some admitted carrier was issued to is observed.
        public static bool Tracks(object agent)
        {
            AgentSlot slot;
            return agent != null && agents.TryGetValue(agent, out slot);
        }

        // Installed PathTo issued a NEW request object for this agent on behalf of the command it carried.
        public static void RecordRequest(object agent, object command, object requestedPath)
        {
            AgentSlot slot;
            if (agent == null || requestedPath == null || !agents.TryGetValue(agent, out slot)) return;
            // set_RequestedPath replaced any earlier outstanding request: it can no longer be delivered (OnPathComplete ignores it).
            if (slot.Pending != null) slot.Pending.RequestOutstanding = false;
            slot.Pending = null;
            Record record;
            if (command == null || !carriers.TryGetValue(command, out record) || !ReferenceEquals(record.Agent, agent)) return;
            record.RequestedPath = requestedPath;
            record.RequestOutstanding = true;
            record.Requests++;
            record.RequestSequence = ++slot.NextRequestSequence;
            slot.Pending = record;
        }

        // PR #70 R23-F2 (round 24): installed OnPathComplete is about to act on this path (it is the agent's outstanding request). Captures the
        // exact completing occurrence: the admitted carrier whose outstanding request this path is (with its request sequence), or none. A
        // pending record whose request is not this path was already replaced by native before this completion and is released. A nested
        // completion that sees an outer completion's path installed as the agent's Path records that the outer path was delivered.
        public static object CaptureCompletion(object agent, object path, object agentPathBefore)
        {
            AgentSlot slot;
            if (agent == null || path == null || !agents.TryGetValue(agent, out slot)) return null;
            for (var outer = slot.Completing; outer != null; outer = outer.Outer)
                if (!outer.HeldBefore && agentPathBefore != null && ReferenceEquals(outer.Path, agentPathBefore)) outer.InstalledObserved = true;
            var pending = slot.Pending;
            if (pending != null && !ReferenceEquals(pending.RequestedPath, path))
            {
                pending.RequestOutstanding = false;
                slot.Pending = null;
                pending = null;
            }
            var completion = new Completion
            {
                Path = path, Owner = pending != null && pending.RequestOutstanding ? pending : null, HeldBefore = ReferenceEquals(agentPathBefore, path),
                DeliveryVersion = slot.DeliveryVersion, Outer = slot.Completing
            };
            if (completion.Owner != null) completion.Sequence = completion.Owner.RequestSequence;
            slot.Completing = completion;
            return completion;
        }

        // PR #70 R23-F2 (round 24): installed OnPathComplete finished acting on the captured completion. It settles exactly that occurrence: the
        // owner's outstanding flag and the pending slot are released only while they still describe the captured occurrence (a newer request
        // stays pending); the path was delivered when native made it the agent's Path (still held now, or observed installed by a nested
        // completion); the owner becomes the holder only when no newer delivery happened since the capture (a newer holder is never
        // overwritten, and the older request is never restored). A completion no admitted carrier owned clears the holder under the same rule.
        public static void RecordCompletion(object agent, object capture, object agentPathAfter)
        {
            var completion = capture as Completion;
            AgentSlot slot;
            if (completion == null || agent == null || !agents.TryGetValue(agent, out slot)) return;
            for (var entry = slot.Completing; entry != null; entry = entry.Outer)
                if (ReferenceEquals(entry, completion)) { slot.Completing = completion.Outer; break; }
            var delivered = !completion.HeldBefore && (ReferenceEquals(agentPathAfter, completion.Path) || completion.InstalledObserved);
            var owner = completion.Owner;
            var noNewerDelivery = slot.DeliveryVersion == completion.DeliveryVersion;
            if (owner != null)
            {
                if (owner.RequestSequence == completion.Sequence)
                {
                    owner.RequestOutstanding = false;
                    if (ReferenceEquals(slot.Pending, owner)) slot.Pending = null;
                }
                if (!delivered) return;
                owner.EverDelivered = true;
                owner.Deliveries++;
                if (noNewerDelivery)
                {
                    owner.DeliveredPath = completion.Path;
                    slot.Holder = owner;
                    slot.DeliveryVersion++;
                }
                else if (owner.DeliveredPath == null) owner.DeliveredPath = completion.Path;
                return;
            }
            // A path no admitted carrier requested now steers (a forced path, or another command's request).
            if (delivered && noNewerDelivery)
            {
                slot.Holder = null;
                slot.DeliveryVersion++;
            }
        }

        // The delegated movement hook returned a positive tick while the agent steered this path: credited to the carrier whose own delivered
        // path it is, if any.
        public static void RecordMovement(object agent, object agentPath)
        {
            AgentSlot slot;
            if (agent == null || agentPath == null || !agents.TryGetValue(agent, out slot)) return;
            var holder = slot.Holder;
            if (holder != null && ReferenceEquals(holder.DeliveredPath, agentPath)) holder.MovedAlongDelivery = true;
        }

        // PR #70 R19-F5 (round 21): this carrier was admitted for exactly this agent.
        public static bool IsAdmittedOn(object carrier, object agent)
        {
            Record record;
            return carrier != null && agent != null && carriers.TryGetValue(carrier, out record) && ReferenceEquals(record.Agent, agent);
        }

        public static bool HasDelivery(object carrier)
        {
            Record record;
            return carrier != null && carriers.TryGetValue(carrier, out record) && record.EverDelivered;
        }

        public static bool MovedAlongDelivery(object carrier)
        {
            Record record;
            return carrier != null && carriers.TryGetValue(carrier, out record) && record.MovedAlongDelivery;
        }

        public static int RequestCount(object carrier)
        {
            Record record;
            return carrier != null && carriers.TryGetValue(carrier, out record) ? record.Requests : 0;
        }

        // The carrier's phase against the agent's current Path and outstanding request (m_RequestedPath).
        public static MountedCarrierApproachPhase PhaseOf(object carrier, object agentPath, object agentRequestedPath)
        {
            Record record;
            if (carrier == null || !carriers.TryGetValue(carrier, out record)) return MountedCarrierApproachPhase.NotAdmitted;
            AgentSlot slot;
            agents.TryGetValue(record.Agent, out slot);
            if (record.RequestOutstanding && slot != null && ReferenceEquals(slot.Pending, record) && ReferenceEquals(agentRequestedPath, record.RequestedPath))
                return MountedCarrierApproachPhase.RequestPending;
            if (record.EverDelivered)
                return slot != null && ReferenceEquals(slot.Holder, record) && ReferenceEquals(agentPath, record.DeliveredPath)
                    ? MountedCarrierApproachPhase.Delivered : MountedCarrierApproachPhase.EndedByNative;
            return record.Requests > 0 ? MountedCarrierApproachPhase.RequestUndelivered : MountedCarrierApproachPhase.AwaitingFirstRequest;
        }
    }
}
