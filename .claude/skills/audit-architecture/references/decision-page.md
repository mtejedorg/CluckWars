# Presenting the audit: the decision page

The audit's value is that the owner can act on it in minutes. Present it with the `review-site` skill (an interactive Artifact built from one JSON file by its `build_site.py`); do not paste raw reviewer output into chat or into a page. Read the `review-site` skill's `references/schema.md` and `presenting.md` for the data format; this file records the choices that made the 2026-11-13 page work.

## Shape of the page (in this order)
1. **Headline**: one sentence a non-specialist understands ("The foundations are sound, but the same job is done several ways and four of those gaps are real multiplayer bugs"). No grades or jargon in it.
2. **Lede**: what was judged (how many lenses, how many files), how claims were verified (you re-read the code behind every pre-release claim), that nothing was run if nothing was run, and the owner's job ("answer the decisions below").
3. **Grades**: one per lens plus an overall (`total: true`); `trail` only on a re-audit (`C+ -> B-`). Take the previous grades from the last audit page or `docs/STATE.md`.
4. **Tally**: findings to fix before release, findings for after, claims you re-read in code, findings confirmed in a LIVE match (be honest: usually 0 on the first audit).
5. **A callout answering the owner's own question** in plain words. In 2026-11 it was "is there one event system?": one rule for writes (all 21 RPCs to the state authority), none for reads (four routes to visuals, four to audio).
6. **Decisions** (the owner's job). Each: id, title, `why` carrying evidence and stakes, `backing` ("5/5 reviewers", "networking reviewer; peck path re-read by the coordinator"), options that are concrete and mutually exclusive, EXACTLY ONE `recommended: true`. Only things that change design, look, balance or that the owner explicitly owns; clear defects are findings.
7. **Findings ledger**, ranked: gameplay bugs first, then small pre-release items, then debt. Each: category, status (`fix` = before release, `open` = after), title (the problem, not the fix), evidence with `path:line` and numbers, fix (concrete), `verification` label, `sources` (which lenses). Honest labels: "Confirmed in code by the coordinator; not run" / "Reviewer's reading, not re-checked" / "Confirmed live". Merge duplicates across lenses and list the sources. Drop what you could not support, and say in the footer what you rejected and why.
8. **Add-one cost table**: files touched today vs achievable to add an ability, a status effect, a class, a match rule.
9. **Proposed rule set** and **Keep list** (what works; protects good parts from "fixes").
10. **Looking ahead** callout (for example Server-Mode readiness).
11. **Footer**: method, what was NOT covered, that no finding is confirmed live unless it is.

## Mechanics
- Tabs: items 1 to 5 stay above the tab bar; give the rest a `view`: "Decisions" (6), "Findings" (7), "Rules" (8, 9), "Ahead" (10). A decision between two or more approaches that differ on the same criteria (cost, risk, files touched) is clearer as a `compare` table than as text options; proposed rules the owner should accept or refuse one by one go in `steps` with `review: true`. Those answers land in the `feedback` collection, decisions in `decisions`: read both.
- Theme `slate` for engineering work. Title two to four words, stable across re-audits ("Cluck Wars Architecture Audit"); a re-audit republishes to the SAME url.
- First publish: `capabilities: {db: {}, user: {}}` so the decisions are interactive and shared; omit on republish. Publish private; the owner shares.
- After publishing, verify once with `ArtifactData` `list` on the `decisions` collection.
- The owner answers on the page or pastes the copy-answers string (`d1a d2 later d3b(note: ...)`). Read it, then record it in memory: decision, the owner's note, the reason, and how to apply it (see the memory file `arch-audit-decisions-2026-11-12` for the shape). Interpretations of a note are YOURS: label them so, and ask once if unsure ("Events carry ids only" was confirmed that way).
- Chat summary must stand alone: verdict and grades, the two or three findings that matter, the decisions with your recommendation, what you verified and downgraded, the link, and that the decisions can be answered on the page.

## Re-audit
Compare against `references/baseline.json` and the previous grades; show before and after; mark decided items `done`. Update, do not restart.
