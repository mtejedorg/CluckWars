# Independent review brief (one read-only reviewer per risky batch)

Run this on every batch that touches networking, scoring/economy, replicated state, authority, or a "protocol change". Reviewing batches 1 and 2 found real defects in both (food credited FIFO with no request id so one refused steal destroyed the next report; late reports lost; unvalidated RPCs; a listener exception dropping every later subscriber; a doc claim the code broke). Batches 3-6 were not independently reviewed and the live runs found no regression, but a review is far cheaper than a live run: do it for them too next time.

- Agent type: `qa-reviewer`, model opus. Read-only.
- Pin the review to a COMMIT RANGE and read through `git show <sha>:<path>`. Another session or agent may be editing the working tree; line numbers must refer to the pinned commit.
- Fix review findings BEFORE stacking more work on the batch (send them back to the implementer with SendMessage, same agent, context intact).

---

You are a senior {{multiplayer / Unity / UI}} engineer doing a read-only deep review of one diff in Cluck Wars before more work is stacked on it. {{what the diff does and why a regression is costly: score path, replicated state, first alpha playtest.}}

<hard_rules>
- READ-ONLY: edit, stage, commit nothing; no Unity, no tests, no sub-agents, never the fable model, no cravify.
- Review exactly `git diff {{from}}..{{to}} -- Assets docs` on `{{branch}}`. Read file contents with `git show {{to}}:<path>` (and `{{from}}:<path>` for the before state), never the working tree.
- Every claim needs `path:line` at the pinned commit that you opened. Mark what you could not establish from code `[unverified]`. Report only issues you would stake your name on: no style nits.
</hard_rules>

<what_changed>
{{commit list with one line each; the rule being introduced; the old behaviour}}
</what_changed>

<questions>
Answer each with a verdict (sound / defect / risk) and evidence. Tailor the list; these are the ones that paid off:
1. Conservation / lost or doubled work: trace every path where one side has already changed state and the other side then fails to (late or reordered report, ring or ledger wrap, despawn, death, respawn, authority change in Shared Mode, round reset, capacity change). How likely at 100-300 ms RTT? Smallest change that makes it impossible?
2. Forgery: can a modified client mint score, food or state through any new RPC or networked field? What does each RPC verify about `RpcInfo.Source` and about ids passed as arguments?
3. Events (if events changed): can any beat fire twice, never, or a frame late (disable/enable, respawn, late join, local chicken changing, two watchers observing in one frame, an exception in one listener)? Is the baseline seeded exactly once per spawn on every peer?
4. Feel: how many round trips now sit between a press and the number changing? Is any local presentation delayed or doubled?
5. Order of operations on a proxy: can a getter be read before the replicated value has been applied (Spawned ordering, late join, pooling)? Any per-frame allocation or lookup?
6. Authority edge cases: master-client change mid-match; a message in flight from the old master.
7. Tests: which new tests execute production code and which only grep source text? List tests that would still pass if the fix were reverted.
8. Anything else wrong in this diff.
</questions>

<output_format>
Markdown, at most about 900 words.
1. Verdict: ship as is / fix before building on it / rework, in two sentences.
2. Findings table, most severe first: ID (R-n) | severity (blocker/high/medium/low) | defect or risk | evidence `path:line` | concrete failure scenario (inputs -> wrong result) | smallest fix.
3. One or two lines per question not already covered by a finding.
4. What you did not check.
</output_format>
