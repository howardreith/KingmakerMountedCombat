# Sprint 08C · The validator of the ledger

**This program is not part of the candidate, and work on it has ended** (19 December 2026, after ten reviews). It stays on this branch as a private aid. The documents that count are on
`codex/kmc-cav-08-verdict-docs`; those on this branch are older. The tenth review left four findings open in the program:

- It takes a verdict with any words in brackets, such as `VERDICT 08B (BATCH 1): ACCEPT`, for an acceptance of the whole child, and one that is only quoted too.
- It does not compare a review's text with the reviewer's last message in `events.jsonl`.
- It asks for the selection of a launch but not for its batch, and does not count the five selections and two attempts of a batch.
- It cannot match a launch that was started without a run ID.

So its "COMPLETE" must not be used in place of a review. Its `-DescribeRun` and its walk can be used.

`scripts/cavalier/CavalierVerdict.ps1` asks the questions of [SPRINT-08C-VERDICT.md](SPRINT-08C-VERDICT.md), section 2, of the ledger and the lab. The documents stand without it.

Its answer is **HOLD**, or at best **"COMPLETE: READY FOR INDEPENDENT REVIEW"**: the evidence is whole and fits together. It recommends nothing. Each answer lists what was asked and what it does not
say: whether the matrix asks the right questions, whether records were forged to agree, what was lost without any trace, what a person sees when playing, and whether to publish.

```powershell
.\scripts\Test-CavalierVerdict.ps1             # the gate, in four parts that can run at the same time
.\scripts\Test-CavalierVerdictRefusals.ps1
.\scripts\Test-CavalierVerdictEvidence.ps1
.\scripts\Test-CavalierVerdictWalk.ps1         # a whole honest candidate, and one thing lost at each place, as tables
.\scripts\Test-CavalierVerdict.ps1 -DescribeRun cav08-public-create-01   # one run's entry for the ledger, with its launch and hashes
.\scripts\Test-CavalierVerdict.ps1 -Ledger docs\missions\cavalier\SPRINT-08C-LEDGER.json
```

- `scripts/cavalier/cavalier-verdict-contract.json` is the matrix as data. [SPRINT-08C-MATRIX.md](SPRINT-08C-MATRIX.md) is written from it, and the gate refuses a matrix that lacks a point, an assertion or
  a record. Each point quotes its row of the charter word for word, and nothing of a row may be left out. The case names are read in the plans themselves, at the commits the contract names or in this tree
  once they are merged, so a renamed or removed case fails the gate.
- The readers are the candidate's own, from a checkout of its source below the lab's `analysis-cache`, in a process of their own (`scripts/cavalier/Read-CavalierVerdictRuns.ps1`). The start without the mod is
  composed again from its observer's two files.
- A refused launch counts as refused only if nothing at all lies under its run ID, or if every file there is shown to be another launch's by its time, run and transaction.
- Three old receipts without a settlement are named in the contract, bound to their bytes, each with the one fault it is excused from.
- For the six children of Sprints 01 to 03 the contract names the owner's merge of each. A review counts with the reviewer's preserved text on that child and the commit he was given.
- A failure needs a real cause. `-DescribeRun` leaves it empty, and a field that still says it is to be written refuses the ledger.
- It writes nothing into the lab but that checkout, and it starts no game, launcher or budget.
