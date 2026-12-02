# Owner review: direction and design questions (1 Dec 2026, end of run)

> **Answered 2 Dec 2026: see register D25** (it overrides the lead defaults below).

Use this page to pick tomorrow's long run.
- Each question has the **lead default** that is in force now.
- Write your answer after **Answer:**.
  - Leave it blank to accept the default.
  - Write "change: ..." to override it.
- Sources: the register (D20-D24), LEAD_RULINGS R113-R114, PHASE2_REPORT.md, D20_HQ.md, D23_DESIGN.md and P20_WIDEN_DESIGN.md.

---

## 1. Where we are

| Phase (D21) | State |
|---|---|
| 1. Physical world | D20 HQs done. D23 corrections: **Slice 1 done** (roads on hex edges, new HQ/road costs, radius 6, corridors, road speed, connected scenario road networks). Slice 2 (cities, roll accounting), Slice 3 (heuristic road step) and Slice 4 (bootstrapping measurement) are **open**. |
| 2. Full catalogue, mechanically | T0-T5 done. **79 of 138 objects and 26 of 65 buildings** defined (77 objects mechanical). The rest need code mechanics: containers and water, agriculture growth, tool bonus, transport, mining, ranged and training, information. Ware ids run out at 159, so widening (P2-0) comes first. |
| 3. Heuristic reference | Not started on purpose. Open findings are listed in section 4. |
| 4-5. Neural | Paused. |

**Verification at hand-over (honest):**
- T5 passed the full targeted and legacy set, 365/365, and is pushed.
- D23 Slice 1:
  - compiles with 0 errors;
  - the agent's targeted tests pass;
  - dev:6 fits on 20/20 seeds.
- The **full suite was cut short by the stop**. So far it shows 3 failures:
  - Two are the known load-sensitive timing tests, `World_Scale_NoAllPairs` and `LabAll_UnderSixtySeconds`. Other work was running at the same time.
  - One is real: `H1_H2_H3_TwelvePersons...` builds 1 thing instead of 2 in 3 days. This is most likely the same radius-6 effect as Q1.
- The legacy-neutrality part of the suite had not finished.
- Slice 1 is pushed so you can review it, but it is **not a verified checkpoint**.

---

## 2. Direction check (yes/no plus comments)

**DIR-1. Order of work.** The plan is:
1. finish the D23 Phase 1 corrections (Slices 2-4);
2. then Phase 2: P2-0 widening, then the tiers P2-1 to P2-8;
3. with the D24 time audit (D24-a baseline, D24-b report) started early in Phase 2;
4. then Phase 3.

Is that the right order for tomorrow's long run? The alternatives are: (b) Phase 2 first and D23 Slices 2-4 later, or (c) D24 audit first, before anything else.
**Answer:**

**DIR-2. Phase 2 "done" bar.** A row counts when:
- it is mechanically tested;
- the source and sink are clean;
- it can be placed in a developed scenario;
- it has a recorded D24 return (time saved, or a stated non-time benefit).

Autonomous use by NPCs is Phase 3. Agree?
**Answer:**

**DIR-3. D24 stage shares** (85/70/55/40/25% maintenance) are treated as a hypothesis to measure, never an allocation. Agree?
**Answer:**

**DIR-4. Long-run size.** A 12 h run realistically covers either D23 Slices 2-4 plus P2-0 plus one or two tiers, or P2-0 plus three to four tiers. Which do you prefer, or is it a longer run?
**Answer:**

---

## 3. Design questions

### Physical world (D23)

**Q1. Radius 6 and the wilderness tribes.** At radius 6 the wilderness tribes build no woodcutter or station within 3-8 days.
- Lead default: three D18 tests run at a test-only radius 10.
- One more test fails: the H1-H3 build count drops from 2 to 1.

Options:
- (a) keep the defaults and move those tests to radius 10, treating this as a Phase 3 heuristic issue;
- (b) let the tests fail at radius 6 as a Phase 3 signal;
- (c) use a larger ordinary radius, say 8.

**Answer:**

**Q2. HQ cost.** Currently 1 Log + 1 Clay + 1 Sheep + 1 Hay + 600 labour; a road is 1 Log + 1 Clay + 120 labour. Is the labour on these right? D20 used 1,200 for the HQ.
**Answer:**

**Q3. City (level 2).** Proposed: 2 Hay + 3 Stone + 900 labour, radius 10, production x2, storage 80, sleep 20, fixtures 20. Accept as provisional?
**Answer:**

**Q4. Roll accounting.** Each rolled hex grants 6 × w, where w = 1 per adjacent settlement and 2 per city, and 2 if no HQ is adjacent. Extractors raise throughput only. Accept?
**Answer:**

**Q5. Bootstrapping.** No start HQ (0 of 120 checked) can expand using only its own hexes. One expansion needs about 3 Log, 3 Clay, 1 Sheep and 1 Hay. The options are:
- (a) measure first with no endowment, hoping exchange or cooperation solves it;
- (b) a minimal endowment of exactly one expansion's missing types (design option `StartEndowMissing`);
- (c) both, as a paired comparison. **Lead default: (c).**

**Answer:**

**Q6. Road speed and corridor.** Road step 4 ticks instead of 6; the development area extends 2 steps either side of a completed road; road sites expire after 4 days. OK?
**Answer:**

**Q7. Settlement row BLD-062 against the BLD-001 HQ.** Lead default: BLD-062 stays an alias or staged row, and BLD-001 levels 1 and 2 are settlement and city. OK?
**Answer:**

### Catalogue (Phase 2) values: lead defaults in force

**Q8. Food chain (T5):**
- wheat seed comes from hay;
- crop growth is modelled as labour;
- nutrition: bread 400, ration 500, beer Hunger 150 + Thirst 400, infusion Thirst 300;
- flour is made at the stone workshop.

Accept, or should real growth over days (P2-3) replace "growth as labour"?
**Answer:**

**Q9. Water.** Water was dropped from the charcoal and mortar recipes because water cannot be carried yet. D22 says to restore it once containers (P2-2) exist. Confirm: a kept jug is **not** an unlimited well.
**Answer:**

**Q10. Reed.** Currently 1 Hay -> 2 Reed at a reed yard, which is provisional. D22 wants reed to come from wetlands. Is there a wetland terrain, or should reed be a collection node on Pasture or coast hexes?
**Answer:**

**Q11. Equipment:**
- light armour gives warmth 800 and has a 2 hide + 1 wood recipe;
- the shield and armour share one worn slot;
- sling (reach 2) and bow (reach 3) approximate ranged combat until P2-7.

Do we want more worn slots, such as helmet, armour and shield?
**Answer:**

**Q12. Recipe substitutions:**
- cloth replaces reed in the sleeping mat;
- the bow uses leather;
- the sling and shield moved to the tannery.

These avoid duplicate input sets. OK?
**Answer:**

**Q13. Ware ids.** Widen to 256 with a stable hash key (P20_WIDEN_DESIGN.md, about 4 h). Ids 138 and 139 (blackwood, food stall) are already outside the old R88 plan. OK to widen first thing in Phase 2?
**Answer:**

### Time budget (D24)

**Q14. Primitive baseline.** Measure maintenance against surplus on wilderness seeds with no manufactured goods. What does an "acceptable standard of living" mean for the test? The lead proposes: every need under 600 pressure on average, with no deaths from thirst, starvation or exposure in 10 days.
**Answer:**

**Q15. Payback threshold.** What payback period counts as "reasonable" for a good? The lead proposes 10 days or less for a primitive tool and 30 days or less for a building. Anything slower is retuned or justified by a non-time benefit.
**Answer:**

---

## 4. Open findings for Phase 3 (not fixed; for awareness)

- **S6 settlement gate.** S6 is 2/20 with HQ mode at W 120 d; it was 20/20 before. The observer may not count HQ-founded settlements. Audit the observer against the HQ system first (D22.5).
- **Low HQ completion.** 2,188 sites were placed and 105 completed over 20 seeds, at the old D20 cost. D23 has since changed the cost, so this needs re-measuring.
- **HQ mode costs about 17% of alive at day 120** (384 against 462).
- **The heuristic does not yet use the new rows.** It builds no kilns. Until Slice 3 it also plans no roads, so wilderness founding is 0.
- **Cooked fish versus foraging (D24 evidence).** Cooked fish beats foraging only at 6 or more portions. This was measured in earlier D18 experiments and needs re-measuring on the current world.

---

## 5. Anything else

Free comments, new decisions, things you want stopped:
**Answer:**
