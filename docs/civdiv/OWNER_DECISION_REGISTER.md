# Owner decision register

The single authoritative list of the owner's decisions for the God of the Island project. Every design and planning document defers to it. When two documents disagree, the later decision set here wins; the owning document is then corrected or carries a "superseded" notice that points here.

**How to use it**
- A decision has an id (`D5.7`) and links to where it is worked out. Cite the id in design docs, package specs and commit messages.
- Implementation choices that are minor and reversible are **not** owner decisions. Agents take a sensible, configurable default and record it in [DEV_LOG.md](../stage4/DEV_LOG.md) under "Design decisions taken during implementation" (owner instruction, brief §52).
- New owner decisions are appended as a new set (D6, D7, …). Never edit an old row's meaning; mark it superseded and add the new one.

## Decision sets

| Set | Date | Given | Where recorded in full | Status |
|---|---|---|---|---|
| Q1–Q23 and §14 requirements | 26 Nov 2026 (labelled "27 Nov" in the docs) | Answers to the Stage 4 design questions | [DESIGN_CONVENTIONS.md §2, §13, §14](../stage4/DESIGN_CONVENTIONS.md#13-resolved-owner-decisions-27-nov-2026) | Binding, except where D5 supersedes (below) |
| D2 | 26 Nov 2026 | After checkpoint 4A: L2 investigation; behavioural M3 evidence; M4/M5 in parallel behind contracts; I-BS gate; recording per milestone | [DEV_LOG.md "Owner directions D2"](../stage4/DEV_LOG.md#owner-directions-d2-26-nov-2026) | Binding |
| D3 | 26 Nov 2026 | After M3b: M3 accepted as functional; survival; LS3/LS4; criteria amendments; Hawk/Bully first-blow variant; F0; spatial ontology; M4; M5; I-BS extended | [DEV_LOG.md "Owner decisions D3"](../stage4/DEV_LOG.md#owner-decisions-d3-26-nov-2026-after-m3b) | Binding |
| D4 | 26 Nov 2026 | After M4: population viability experiments; relationship ontology; fertility; mixed-age founders; ecology; care; M4 partially accepted; M5 presentation; I-BS; demographic reports | [DEV_LOG.md "Owner decisions D4"](../stage4/DEV_LOG.md#owner-decisions-d4-26-nov-2026-after-the-m4-report) | Binding |
| **D5** | **26 Nov 2026** | **Civilisation and Divinity: the player is a god; preparation for the 18-hour run** | [OWNER_BRIEF_2026-11-26.md](OWNER_BRIEF_2026-11-26.md) (verbatim) and below | **Binding; supersedes contradicting earlier text** |

## D5: Civilisation and Divinity (26 Nov 2026)

The decisions in brief §51, in its order. The design is worked out in the documents in the last column.

| Id | Decision | Worked out in |
|---|---|---|
| D5.1 | **The player is a god only.** The player never directly controls a state, government, army or institution. | [DIVINE_PLAYER_DESIGN.md](../stage4/DIVINE_PLAYER_DESIGN.md) |
| D5.2 | **Governments are autonomous NPC organisations** with their own decision-making; they may reject divine instructions. Religious, political, economic and institutional authority stay distinct. | [ORGANISATIONS_AND_INSTITUTIONS_DESIGN.md](../stage4/ORGANISATIONS_AND_INSTITUTIONS_DESIGN.md), [STATE_DESIGN.md](../stage4/STATE_DESIGN.md) |
| D5.3 | **Every initial faction has an associated god.** Rival gods are controlled by independently replaceable AI policies; sandbox may allow switching gods. | DIVINE_PLAYER_DESIGN |
| D5.4 | **Gods persist independently** of faction, state, government, religion, population and territory. | DIVINE_PLAYER_DESIGN, [SHARED_ARCHITECTURAL_CONTRACTS.md](SHARED_ARCHITECTURAL_CONTRACTS.md) |
| D5.5 | **A god cannot permanently lose** or cease to exist. Recovery is through migration, conversion, resurrection or other legitimate interventions; extinct populations are never regenerated automatically. | DIVINE_PLAYER_DESIGN |
| D5.6 | **Ordinary NPC autonomy remains fundamental.** Every NPC is a persistent autonomous individual (brief §3); the civilisation must develop without any divine intervention; no faction-level or institutional abstraction secretly does the meaningful work. | [VISION_AND_PHILOSOPHY.md](../stage4/VISION_AND_PHILOSOPHY.md), DESIGN_CONVENTIONS |
| D5.7 | **Temporary compulsion is permitted.** It may override priorities, including survival, but never physical constraints; it expires on completion, timeout, cancellation or death. | DIVINE_PLAYER_DESIGN |
| D5.8 | **Possession is permitted.** One NPC at a time at first; the body, identity, memory and learning continue; actions are recorded as divinely controlled. | [POSSESSION_AND_AVATAR_DESIGN.md](../stage4/POSSESSION_AND_AVATAR_DESIGN.md) |
| D5.9 | **Physical divine avatars are permitted.** Distinct divine identity; existing movement and interaction; no hunger or ageing; can be attacked. | POSSESSION_AND_AVATAR_DESIGN |
| D5.10 | **Possession and compulsion consume Mythic** (possession continuously). | [MYTHIC_AND_MIRACLES_DESIGN.md](../stage4/MYTHIC_AND_MIRACLES_DESIGN.md) |
| D5.11 | **Physical miracles are permitted.** They are validated deterministic commands that genuinely change authoritative state, with ledger entries for created or destroyed goods. | MYTHIC_AND_MIRACLES_DESIGN |
| D5.12 | **Resurrection is permitted** and restores the same persistent individual (genealogy, memories, learned associations, relationship history). | [RESURRECTION_DESIGN.md](../stage4/RESURRECTION_DESIGN.md) |
| D5.13 | **Resurrection does not reverse inheritance.** Estates stay with their owners; partnerships, employment and households are not restored automatically; the death stays recorded. | RESURRECTION_DESIGN |
| D5.14 | **Avatar destruction does not destroy the god;** the god returns to divine existence. | POSSESSION_AND_AVATAR_DESIGN |
| D5.15 | **Religious affiliation and citizenship are distinct** (and so are belief, faith, trust, fear, loyalty and cultural membership). | [COMMANDMENTS_AND_RELIGION_DESIGN.md](../stage4/COMMANDMENTS_AND_RELIGION_DESIGN.md) |
| D5.16 | **Institutions can emerge independently** of government, from actual needs, knowledge, resources and cooperation. A threshold may make an opportunity available; it never builds a staffed institution. | ORGANISATIONS_AND_INSTITUTIONS_DESIGN |
| D5.17 | **Institutions support multiple ownership models:** state, private, communal, cooperative (and religious organisations on the same framework). | ORGANISATIONS_AND_INSTITUTIONS_DESIGN |
| D5.18 | **The Catan grid is hidden during normal gameplay.** | [VISUAL_WORLD_DESIGN.md](../stage4/VISUAL_WORLD_DESIGN.md) |
| D5.19 | **Fine movement nodes are developer-visible only.** | VISUAL_WORLD_DESIGN |
| D5.20 | **The island appears seamless and natural;** rendered geography stays consistent with accessibility and resources. | VISUAL_WORLD_DESIGN |
| D5.21 | **Stylised low-poly characters** that show age, development, equipment, activity, pregnancy, injury, illness, fatigue, emotion, carried goods and divine effects. | VISUAL_WORLD_DESIGN, [NPC_ANIMATION_DESIGN.md](../stage4/NPC_ANIMATION_DESIGN.md) |
| D5.22 | **Hybrid diegetic and analytical interface:** world interaction first; panels for analysis, history and doctrine. | [PLAYER_UI_DESIGN.md](../stage4/PLAYER_UI_DESIGN.md) |
| D5.23 | **Desktop-first with a mobile-compatible architecture.** | [CAMERA_AND_CONTROLS_DESIGN.md](../stage4/CAMERA_AND_CONTROLS_DESIGN.md) |
| D5.24 | **Non-verbal NPC communication** in normal play (gestures, pointing, posture, objects). | NPC_ANIMATION_DESIGN, [COMMUNICATION_AND_COGNITION_DESIGN.md](../stage4/COMMUNICATION_AND_COGNITION_DESIGN.md) |
| D5.25 | **Optional accessibility and developer decoding** of messages (the decoded text overlay, off by default). | PLAYER_UI_DESIGN, NPC_ANIMATION_DESIGN |
| D5.26 | **Configurable divine power:** Mythic maximum, fixed regeneration at first, action costs, upkeep, cooldowns; human and AI gods under the same rules. | MYTHIC_AND_MIRACLES_DESIGN |
| D5.27 | **An unlimited-power sandbox** (and a disabled-intervention mode). | MYTHIC_AND_MIRACLES_DESIGN, [GAMEPLAY_SCENARIOS.md](../stage4/GAMEPLAY_SCENARIOS.md) |
| D5.28 | **Divine and institutional knowledge are separate.** Divine observation follows configured rules; government records may be incomplete or wrong; no institution or AI policy reads the warehouse or debug truth. | [INFORMATION_AND_MEDIA_DESIGN.md](../stage4/INFORMATION_AND_MEDIA_DESIGN.md) |
| D5.29 | **Autonomous civilian, military, institutional and faction policies.** The human never fills the faction-policy seat in the god-only game. | DESIGN_CONVENTIONS §7, ORGANISATIONS_AND_INSTITUTIONS_DESIGN |
| D5.30 | **Future AI god policies** behind a replaceable seam, under the same rules as the human god. | DIVINE_PLAYER_DESIGN, [AI_TRAINING_DESIGN.md](../stage4/AI_TRAINING_DESIGN.md) |
| D5.31 | **No neural network training during this run;** keep readiness. | AI_TRAINING_DESIGN |
| D5.32 | **Sandbox-first progression;** optional objectives including the existing victory-point mode. | GAMEPLAY_SCENARIOS |
| D5.33 | **No predetermined political or economic outcomes;** the simulation is never forced to validate a theory. | VISION_AND_PHILOSOPHY |

Further D5 requirements that are binding but not in the §51 list (each is worked out in the owning documents): the four interaction modes A–D on one authoritative world (brief §6); the six distinct intervention types (§8); the divine action vocabulary reusing existing primitives (§9); the commandment system without run-time free-text interpretation (§12); divine learning through the NPC's own attribution (§14); the healthcare, education, finance, justice and military principles (§§19–23); seamless presentation and camera modes (§§25–26); analytics and KPI extensions (§§33–36); deterministic replay of all divine inputs (§46); the 18 end-to-end scenarios (§47); performance benchmarks (§48).

## D6: Industrialisation, OpenRA and Power Grid (27 Nov 2026)

From [OWNER_BRIEF_2026-11-27_INDUSTRY.md](OWNER_BRIEF_2026-11-27_INDUSTRY.md) (verbatim). Worked out in the D6 design documents named below and in [SHARED_ARCHITECTURAL_CONTRACTS.md](SHARED_ARCHITECTURAL_CONTRACTS.md) "Industry addendum".

| Id | Decision |
|---|---|
| D6.1 | **A third workstream, Industrialisation,** inside the same persistent NPC, biological, social, economic and institutional simulation. No competing architecture: it shares the ownership, inventory, action, population, institutional and event contracts. |
| D6.2 | **One monetary and accounting architecture.** No OpenRA credits, no Power Grid money. Delivering ore, refining or generating electricity never creates money; revenue comes only from actual payments. Money is issued or destroyed only by explicitly defined monetary mechanisms; lending accounts for claims and liabilities. **The external ore buyer is removed** from the normal design. Production creates goods and services, not money. |
| D6.3 | **New physical resources:** iron ore, copper, crude oil, refined fuels, industrial metals, uranium as abstract nuclear material, waste, scrap and recyclable materials; existing chains and coal are kept. Finite geological deposits, mines, manual and mechanised extraction, refineries, industrial chains. |
| D6.4 | **Vehicles are persistent physical assets operated by actual NPCs,** with ownership, location, condition, cargo capacity, operators and operating requirements. Harvesters travel automatically between sources and processing facilities in the OpenRA style, but are driven by NPC operators. |
| D6.5 | **Factories** have production orders, finite capacity, material inputs, workers, electricity requirements and completed physical products. |
| D6.6 | **No central fuel market.** Fuel is allocated through the existing mechanisms: purchase, owned extraction, supply contracts, internal transfers, communal distribution, government provision. Markets are one mechanism, not a requirement. |
| D6.7 | **Electricity:** generating technologies (coal, oil, hybrid, waste, nuclear, renewable) differ in construction cost, fuel, efficiency, capacity and operating cost. Fuel is physically delivered and consumed. Electricity flows only through connected networks (an abstract deterministic network model first), with demand tied to actual activities and equipment, allocation priorities, shortages and outages with production consequences. Revenue only from actual payments or agreed funding. Private, public, cooperative and communal provision. |
| D6.8 | **Military production on the same economy.** OpenRA-inspired categories (infantry, engineers, reconnaissance, armoured transports, tanks, artillery, aircraft, naval, defences), prioritising infantry, transports, tanks and simple defences. Infantry are recruited existing NPCs; vehicles are manufactured assets needing crew, fuel, ammunition and maintenance. Military and civilian organisations compete for the same labour, materials, fuel, capital and electricity. The god acts through the existing divine rules (instructions, compulsion, possession of operators). |
| D6.9 | **Knowledge ontology:** individual knowledge, formal designs, physical knowledge artefacts and their ownership, patents, licences, trade secrets and practical ability are distinct. Knowledge copies without loss to the holder. Designs are data-driven definitions of productive capability and construction requirements. |
| D6.10 | **Research and invention** consume real time, labour and resources; a discovery may be formalised into a design; a design never builds an asset by itself. Divine revelation of knowledge confers no legal ownership or patent. |
| D6.11 | **Patents and licences are legal claims,** recognised per government, registered, transferred, auctioned, licensed, challenged, revoked or expired; copying stays physically possible when prohibited; enforcement through courts and evidence. Open knowledge, public ownership, cooperative research, secrecy and compulsory licensing are supported; no universal patent system is assumed. |
| D6.12 | **Auctions** (reinterpreting Power Grid) for designs, patents, exclusive and non-exclusive licences and existing assets, using the one auction and monetary system. Winning a design never produces a power station. |
| D6.13 | **Waste and circular production:** waste arises from consumption, production and destruction, is accounted in the ledgers, and can be collected, transported, stored, disposed of, recycled or burned for electricity; environmental damage may follow. |
| D6.14 | **Nuclear material is abstract and fictional;** civilian nuclear power and OpenRA-style superweapons are fictional game capabilities with real political, economic, environmental and demographic consequences. No real-world weapon engineering is simulated. |
| D6.15 | **New organisation types** on the generic framework: universities, research organisations, patent offices, commercial courts, electricity utilities, transport companies, waste authorities, recycling enterprises, environmental regulators. The god influences them only through divine mechanics. |
| D6.16 | **The ontology distinguishes** matter, energy, money, financial claims, knowledge, knowledge artefacts, legal rights, productive assets and organisations, each with warehouse facts, histories and reconciliation rules. |
| D6.17 | **An industrial starting scenario** (established population, knowledge, mines, vehicles, organisations, grid) on the same simulation as Living Island; industrial tests never wait for prehistoric development. Autonomous technological progression stays the long-term goal. |
| D6.18 | **Priority:** the industrial vertical slice (NPC-driven harvester → ore → refinery → recorded sale → fuel to a power station → power to a factory → a vehicle from real inputs → an NPC operates it → disruption matters → warehouse and replay) comes after, and must not compromise, the population, civilisation, institutional and divine objectives. Patent litigation, advanced research, energy markets and nuclear warfare are later extensions. |
| D6.19 | **Presentation:** visible deposits and mines, moving harvesters with visible cargo, industrial buildings and animations, vehicle inspection, production queues, electricity and logistics overlays, shortage indicators, inspection of power stations and industrial organisations, all within the seamless island. |

## What D5 supersedes

These earlier statements no longer hold. The owning documents carry a notice pointing here.

| Earlier statement | Where | Replaced by |
|---|---|---|
| "The player operates the institutions of a state through policies, taxes, investment and incentives." | DESIGN_CONVENTIONS §2 "The state and its institutions"; INSTITUTIONAL_STATE_DESIGN; STATE_DESIGN; POLITICAL_ECONOMY_DESIGN | D5.1, D5.2: the state is an NPC organisation; the god influences its members (suggestions, commands, compulsion, possession, commandments, miracles), and they may refuse. |
| "Construction: the state designates building, road and HQ sites and commits treasury resources." (with the player as the state) | DESIGN_CONVENTIONS §2 "Economy" | The state organisation's NPC decision-makers designate sites; the god may suggest, command or compel. NPC labour still does the building. |
| `IFactionPolicy` decides "a faction's state (AI or human)". | DESIGN_CONVENTIONS §7 | D5.29: the faction policy is always autonomous in the god-only game; the human acts through the god seam (`IGodPolicy` / god commands, see SHARED_ARCHITECTURAL_CONTRACTS). The Stage 3 mode keeps the human faction seat as a temporary mechanism. |
| The player gets near-complete reports on "the faction's own affairs". | DESIGN_CONVENTIONS §2 "Information and data" | D5.28: the god's divine observation follows configured rules and is distinct from the faction's institutional records. |
| The player commands the army or sets military doctrine directly. | MILITARY_DESIGN | D5.1, brief §23: the god influences military leaders and soldiers through divine actions. |
| Message text above NPC heads as normal presentation. | M5 GestureLayer as built | D5.24, D5.25 (already in D4 §8): developer or accessibility overlay only. |

The Stage 3 game (player as a faction placing buildings, setting priorities and ordering units) stays playable as the existing **temporary mechanism** "Stage 3 mode" ([DEV_LOG Temporary mechanisms](../stage4/DEV_LOG.md#temporary-mechanisms)) until the owner decides to retire it (M14). The new god-only game is the default for population games.

## Genuinely open owner questions

None block tomorrow's run. Questions raised while planning are listed in [CIVILISATION_AND_DIVINITY_MASTER_PLAN.md](CIVILISATION_AND_DIVINITY_MASTER_PLAN.md) under "Open questions", each with the default the run will use until the owner answers.

## D7: Terrain and raw materials (owner, 27 Nov 2026, evening) — proposed, to confirm next session

The owner's intended basic economy. Not yet implemented; the next session reconciles it with the current code and earlier decisions (notably D4 §5 "meaningful carrying capacity and depletion" vs infinite forage) before any change.

| Hex (abstract, never visible as hexes) | Raw material (Catan-style roll; appears gradually, not at once) | Infinite forageable food |
|---|---|---|
| Forest | Wood | Mushrooms |
| Mountain | Stone | Roots |
| Wetland | Clay | Wild eggs |
| Pasture | Sheep | Rabbit |
| Field | Hay | Wild vegetables |
| Desert | nothing | Cactus fruit |
| Sea | Fish | Seaweed |

- D7.1 The world is 6 land hex types plus sea; the island is one continuous landscape with no visible hex boundaries (consistent with D5.18–D5.20).
- D7.2 Each hex type yields its raw material on a Catan-style production roll; the material comes into being gradually after a successful roll.
- D7.3 Every hex has an infinite supply of its forageable food, which can be eaten directly. **Open point:** "infinite" conflicts with D4 §5 (carrying capacity, depletion, commons); options to confirm: infinite total but rate-limited per place, or slowly regenerating.
- D7.4 Raw materials are not eaten; they are processed and combined into more complex goods to be used, consumed or traded.

## D8: Unification of the artificial world (owner, 28 Nov 2026)

From [../unification/OWNER_BRIEF_2026-11-28_UNIFICATION.md](../unification/OWNER_BRIEF_2026-11-28_UNIFICATION.md) (verbatim; Part B supersedes Part A). **D8 confirms D7** (terrain, raw materials, forage) and resolves its open point: forage is infinite, rate-limited per individual, with shared-location throughput configurable (off by default). The design is worked out in `docs/unification/`. D8 takes priority over further industrial and institutional expansion.

| Id | Decision |
|---|---|
| D8.1 | **One simulation.** Catan defines geography and resource opportunities; Widelands defines production recipes; Creatures-style cognition decides what people do. No faction-level AI plays the economy for the individuals; the NPC population is the sole source of ordinary economic decisions and productive labour. |
| D8.2 | **Seven abstract hex types** (Forest/Wood/Mushrooms, Mountain/Stone/Roots, Wetland/Clay/Wild eggs, Pastures/Sheep/Rabbit, Fields/Hay/Wild vegetables, Desert/none/Cactus fruit, Sea/Fish/Seaweed), presented as one continuous landscape. |
| D8.3 | **Forageable food** is always available in its environment, independent of dice, never permanently exhausted; collected by physically visiting, spending time, carrying or eating; no building or tool needed. Foods differ in nutrition, collection time, spoilage and accessibility (configurable). |
| D8.4 | **Raw materials** come from Catan-style rolls: a successful roll creates a production allowance that **materialises gradually** in the region; resources exist physically in the environment and never go straight into any inventory. |
| D8.5 | **Raw materials can only be collected with access to an operational collection building** of the right kind, which is also the designated deposit with finite storage. No collection when storage is full (unless capacity elsewhere is reserved). The building enables collection; an NPC must choose to do the work. |
| D8.6 | **Six collection building types** (woodcutter's, stonecutter's, clay gatherer's, shepherd's, hay gatherer's, fisher's shelter); none for desert. **Level 1 costs only labour and time**; levels 2 and 3 cost materials (illustrative: 10 wood; 20 wood + 10 stone) and improve storage, sleeping capacity, shelter quality, collection efficiency and worker capacity — never the natural resource supply. All values configurable. |
| D8.7 | **Every collection building is also a basic sleeping shelter** with finite capacity and quality; no separate primitive housing system. |
| D8.8 | **One building architecture with capabilities** (shelter, storage, collection, production, ownership, access, employment/worker capacity, condition, upgrade), reused for later residential, industrial, military and institutional buildings. Building ownership, collection rights, sleeping rights, storage access and ownership of collected goods stay distinct. Buildings can be built jointly, owned personally/jointly/communally/cooperatively, shared, abandoned, sold, inherited, upgraded while operating. |
| D8.9 | **Starting conditions:** six tribes (Amber, Crimson, Azure, Jade, Violet, Ivory), each 7 adults and 5 children (72 people), one founding settlement and one communal building each; deterministic, biologically consistent families, varied ages and personalities; no government, military, currency, employers, production chains, institutions or professions. A tribe is a social affiliation, not a state, employer, owner or collective intelligence. |
| D8.10 | **Settlements** occupy valid hex intersections with Catan's distance rule; they create a development area for buildings but own nothing automatically; a settlement is geographical and infrastructural, not a government. |
| D8.11 | **Roads** follow valid Catan edges between settlements (and towards a planned settlement site). No flags, no segment carriers, no handover points, no required road connection, no magical transfer: roads only make walking faster; NPCs may walk anywhere accessible. |
| D8.12 | **Production chains** (initial): wood→planks (carpenter), stone→building blocks (stonecutter), clay→pottery (potter), clay→bricks (kiln), sheep→wool (shearing), wool→cloth (weaver), hay→bedding, fish→prepared food (cooking), wood+stone→axe/hammer (toolmaker). Each needs materials, knowledge, labour and equipment. They extend later into industry; there is no separate industrial game. |
| D8.13 | **Bounded, interruptible multi-step goal planning** added alongside associative learning: an NPC derives intermediate objectives (materials, site, exchange, work) from its own knowledge, abandons them when hungry, in danger or a better option appears; no hard-coded faction strategies. Learning, skills, knowledge and capability stay distinct. |
| D8.14 | **No permanent professions;** specialisation, trade, employment and productive ownership arise from tools, knowledge, skills, assets, relationships and access. Barter and gifts first. |
| D8.15 | **Informal groups** are a fundamental capability: individuals propose a collective objective (building, road, settlement, hauling, shared assets, defence, care, trade), others decide to join; contributions are real materials, time or labour; refusal, withdrawal and free-riding are possible; groups may later become organisations, never automatically by threshold. |
| D8.16 | **Reconciliation:** keep Catan geography, dice (now gradual), settlement and road rules, the movement lattice, Widelands recipes, NPC cognition, families, learning, barter, employment, organisations and divine mechanics. Remove from normal gameplay: Widelands flags, segment carriers, anonymous builders and harvesters, faction stockpiles (replaced by owned physical inventories), faction economic AI and automatic faction construction. The Stage 3 game stays as an isolated regression scenario until replacements pass their tests. |
| D8.17 | **Defaults confirmed** from brief Part A §14 and Part B §7 (walk anywhere; buildings outside settlement areas only basic/temporary; settlements and tribes own nothing automatically; cross-tribe work allowed; rolls make resources available, not owned; basic survival and construction knowledge with individual variation; defined recipes first). Exception: no manual raw-material collection without a building (D8.5). |
| D8.18 | **Next milestone = Unification** (before industrial expansion). Its demonstration: leave the 72 people running with no divine intervention and find workshops, trade, roads, new settlements and communal organisations emerging, deterministic and reconcilable. Existing institutional, divine, industrial, energy, patent and monetary work is kept and rebuilt on the unified world. |

## D9: Embodied NPCs, emergent property, conflict and trained founders (owner, 28 Nov 2026)

Sources: [../unification/LATEST_OWNER_AMENDMENT.md](../unification/LATEST_OWNER_AMENDMENT.md) (controlling; highest precedence), brief Parts C and D in [../unification/OWNER_BRIEF_2026-11-28_UNIFICATION.md](../unification/OWNER_BRIEF_2026-11-28_UNIFICATION.md), [../unification/CLAUDE_UPDATE_PLAN_PROMPT.md](../unification/CLAUDE_UPDATE_PLAN_PROMPT.md), and the workbook [../unification/God_of_the_Island_Core_Design.xlsx](../unification/God_of_the_Island_Core_Design.xlsx). Direct owner decisions are D9.1–D9.9; the engineering recommendations in the amendment are binding planning defaults (D9.10–D9.14), not owner quotations. **D9 supersedes D8 wherever D8 or older contracts, packages or tests assume authoritative ownership, permission, automatic reciprocity or prescriptive action selection (D8.5 permission wording, D8.8 rights model, D8.13 planning wording, R74).** Legacy Stage 3/M3–M5 scenarios and their hashes are preserved.

| Id | Decision |
|---|---|
| D9.1 | **Hard-code physics and biology, not intelligent behaviour or social conventions.** No scripted build orders, professions, retaliation or moral judgement. |
| D9.2 | **NPCs act through twelve primitive embodied controls** (stepping, turning, generic USE of a good on self, another good, a building or another NPC, take/drop/gesture etc., per the workbook `NPC Actions` tab) and **twelve needs**. Fleeing, foraging and approaching are reasons to use the controls, not extra actions. No new primitive verb for a profession or recipe. The same executor serves learned policy, possession and test fixtures. |
| D9.3 | **Objects and buildings define the available interactions** (data-defined, from the workbook `Objects` and `Buildings` tabs: 138 object and 65 building types as the master authoring backlog; implement the reachable initial subset first; old ownership wording in the workbook is superseded). |
| D9.4 | **Ownership is not hard-coded.** The world records physical possession, location, containment, condition, provenance, barriers, occupancy and actual transfers, never a rightful owner, permission or theft. NPCs may place goods for communal use, conceal them, share or claim them, by their own beliefs and communication. |
| D9.5 | **Trade is communication plus separate voluntary hand-overs:** an offer or promise (gesture and referents), then giving; the other party may fulfil, partly fulfil, delay, refuse or keep both. No atomic trade, automatic reciprocity, title change or enforced debt. |
| D9.6 | **Construction emerges from individual intelligence and knowledge:** a known design + USE on a valid site places an unfinished site; delivering materials and labour by USE advances it; cooperation, interruption, abandonment and resumption are physical; builders gain provenance, not title or privilege. NPCs choose what, where and when. Roads only connect existing settlements; no flags or carriers. |
| D9.7 | **Aggression, retaliation, avoidance, exploitation and cooperation are allowed and emerge,** within and across tribes, through the same controls (USE as a strike, gestures as threat/submission/protest, retreat by movement), with injury, pain, fear and death. Hawk, Dove, Bully, Retaliator, reciprocal cooperator and cheat are measured patterns, never assigned classes. |
| D9.8 | **The founding population is trained** to competent survival and meaningful interaction before an autonomous society is claimed; later generations learn by experience, observation and teaching, inheriting temperament and biology, not adult memories or knowledge. |
| D9.9 | **Kept from D8:** six tribes of 7 adults and 5 children, seven terrains, infinite time-limited forage independent of dice, dice-generated raw materials, building-gated raw extraction (a completed compatible collection building with storage capacity — a physical, not permission, requirement), labour-only level-1 collection shelters, persistent individuals, the god-only player. |
| D9.10 | *Default:* founder training is on the critical path (package UN6t): offline training against the authoritative simulator and the same controls, versioned deterministic inference, predeclared held-out thresholds with untrained/frozen controls; a failed training gate is not a green UA and no scripted fallback is counted as trained. |
| D9.11 | *Default:* UA separates mechanical, learned/autonomous and long-run viability evidence; acceptance additions EC-01–EC-02, EP-01–EP-05, CF-01–CF-02, TR-01–TR-02, QA-01–QA-02. |
| D9.12 | *Default (brief Part C):* all non-desert hexes including sea receive production numbers; standalone residential hut disabled initially; each tribe's hall accommodates all 12 founders (supersedes R80's 8 beds); varied valid families; water accessible without a circular tool dependency if thirst is a need. |
| D9.13 | *Default:* legacy Owner/UseRight/estate/permission fields stay only for legacy serialisation and regression, neutral in unified physical logic; every reader and writer is audited; no adapter recreates title or access control. Death leaves goods where they physically are; no automatic succession. |
| D9.14 | *Default:* industry (I1a…) stays deferred until UB plus credible autonomous primitive viability, unless the owner decides otherwise. Run constraints unchanged: 18-hour window, six-agent limit, worktrees, Opus/Sonnet (no Fable), determinism, legacy hash pins, no main changes without the owner, final build and assurance window. |

## D10: Scale target (owner, 28 Nov 2026)

| Id | Decision |
|---|---|
| D10.1 | **Long-term target:** six fully functioning factions, each with 3–4 settlements made of collections of different buildings, **100–200 NPCs per faction** (owner correction, 28 Nov 2026; about 600–1,200 in total), with back-and-forth conflict between factions emerging from individuals and groups (no faction AI). |
| D10.2 | **The island may be made bigger** so it does not run out of space: island size, hex count and settlement sites are configurable and must scale. |
| D10.3 | *Lead default:* this is a later checkpoint (**UC "Scale"** (6 factions × 100–200 NPCs)) after UB; UA and UB keep their scope, but every unification package must avoid blocking it (bounded per-NPC brain cost, spatial indexing, decision staggering by sim state never by camera, no all-pairs scans, geometry not assuming 30 hexes). A performance package runs alongside where it does not touch the same files. |

## D11: Refocus on the headless artificial life (owner, 28 Nov 2026)

| Id | Decision |
|---|---|
| D11.1 | **Build the artificial life simulation first; the game around it afterwards.** Focus on five systems only: world, objects, buildings, NPC bodies, NPC brains, run headless. |
| D11.2 | **Vertical slices, each proven before extending the next:** (1) one trained NPC survives independently; (2) one NPC builds and uses a collection shelter; (3) two NPCs communicate, exchange and respond to aggression; (4) twelve form a community; (5) children learn from adults; (6) six communities interact and expand; (7) larger populations and settlements. |
| D11.3 | **Defer:** Unity visuals and UI, god mode and possession UI, HUDs, institutions, courts, industrialisation, full catalogue, heavy performance work. Existing functionality stays compiled and regression-tested but is not extended. |
| D11.4 | **Token discipline:** one or two agents on the critical path; integrate existing work rather than restart; no further planning rewrites; one short checklist (`docs/unification/IMPLEMENTATION_CHECKLIST.md`) plus this register; targeted tests during development, full suites at checkpoints; test output to files, summaries only. |
| D11.5 | **Evidence:** a training harness is not intelligence. Each slice is demonstrated by learned behaviour in the real headless simulation on unseen seeds. No scripted survival, construction, trade or community behaviour described as emergence. |

## D12: Brain perception input map 2 confirmed (owner, 28 Nov 2026)

D12.1 The founder network keeps input map 2 (R89): rescaled Obs v1 fields plus derived nearest fresh water and nearest edible forage inputs computed only from the agent's own percept. Proceed with slice 2.

## D13: Slice 2 V4 training direction (owner, 28 Nov 2026)

D13.1 Train FounderPolicyV4 with the needs that shelters physically relieve switched on, so that building pays off through the body's needs rather than through a building reward. Thresholds are unchanged; V3's result stands.

## D14: Heuristic reference brain first (owner, 28 Nov 2026)

D14.1 Pause intensive neural network training. Next priority: a competent, reusable heuristic NPC brain as reference implementation, world-viability test and future teacher. The ultimate objective (neural, Creatures-style individuals that learn and develop culture) is unchanged.
D14.2 Brains are interchangeable policies over the same percept, knowledge limits, twelve primitive controls and authoritative physics: heuristic, imitation-trained neural, further-trained/adaptive neural. The world does not care which brain drives an individual; mixed populations are allowed.
D14.3 The heuristic brain is per individual: utility-based choice of intention plus bounded goal-oriented planning that reasons backwards over the data-defined objects, buildings and recipes. No central coordinator, faction build order, assigned professions, omniscient world access or bespoke per-object decision code. Persistent intentions, interruption, memory and personality parameters (aggression, risk aversion, reciprocity, forgiveness, sociability, curiosity, nurturing, patience, trust, resource preference), varying genetically and by experience. Strategy labels (Hawk, Dove etc.) are measured, never assigned.
D14.4 Heuristic baseline acceptance checklist (15): survive independently; construct collection shelters; collect and transport all six raw resources; combine and manufacture goods; construct workshops and improved buildings; manufacture and use tools and furniture; communicate offers and promises; exchange goods voluntarily; break promises and respond to deception; share, conceal and take stored goods; initiate violence, retaliate and retreat; develop productive specialisations; care for children and reproduce; form informal communities; establish new settlements.
D14.5 Next major milestone: a headless island of 72 heuristic NPCs running for multiple generations with a functioning productive economy and independently developing communities. Report construction, production, consumption, exchanges, conflicts, demography and individual behaviour, not only survival or a first building.
D14.6 Sequence: complete the physical simulation; heuristic brain; heuristic communities; balance the world (broken recipes, impossible requirements, unsustainable needs); record demonstrations; train neural brains (BC, DAgger, then RL); mixed communities; improve beyond the teacher. Heuristic NPCs stay as a permanent baseline and debugging tool.
D14.7 Unchanged: no hard-coded ownership, enforced reciprocity or permanent strategies; representative complete economic web first, then the Core Design workbook; preserve completed work and regression tests; reuse policy seams; one focused agent; concise reports; headless before UI.
## D15: Make building, making and numbers pay off physically (owner, 28 Nov 2026)

D15.1 The world must reward the chain goods -> buildings -> housing -> children -> numbers -> power -> territory -> more goods, through physics and biology only (D9). Brains decide whether to pursue it.
D15.2 Scarcity: forage regrows at a finite rate per hex, with a lean season each sim year (supersedes the infinite forage of D7/D8 in unified mode). Raw food spoils fast; cooked, dried and stored food keeps.
D15.3 Housing and reproduction: conception needs well-fed adults who sleep in a dwelling; infant survival depends on warmth, food and nearby care (cradle, adult). Wood and stone build dwellings with sleeping places (hut, longhouse, hall), so housing caps how many children a group can raise. Founders start younger (R90).
D15.4 Tools and processing multiply labour: tools speed collection and construction, cooking relieves more hunger per unit, bedding and beds improve sleep. Lead sets default magnitudes and tunes from measurements.
D15.5 Numbers and weapons are physical: strike damage depends on strength and the held item; injury slows and stops work; pain drives retreat; several attackers beat one. Stores are physical places; taking is TAKE; defence is presence. Raiding is allowed as a heuristic utility option (expected gain, odds given observed numbers and weapons, injury risk, aggression, risk aversion, memory of attacks); strategies are measured, never assigned.
D15.6 Territory: carrying and travel cost make nearby good land valuable; outgrowing housing or food pushes groups to build in new land; new settlements arise physically.
D15.7 Measure prosperity per lineage and group (children raised, survival, housing, goods made, fights, land used), grouped by actual behaviour; the viewer gains per-tribe population over time and occupied territory.
D15.8 Order for the next run: R90 fixes -> scarcity and storage -> housing and reproduction -> tools and recipes (H4) -> numbers and weapons -> territory; prove each in the viewer and the report before the next.
## D16: Seven-day sequence toward a functioning artificial society (owner, 28 Nov 2026)

D16.1 Continue D14 (heuristic first) and the existing checklist; no restart, architecture rewrite or planning exercise. Goal for the next seven sessions: a functioning artificial society, not better survival or construction statistics.
D16.2 Sequence (milestones, not daily deadlines): (1) viable world and all six raw chains; (2) generic manufacturing and recipe planning, useful objects and buildings, so collection feeds consumption, production and construction; (3) families, housing, generations; (4) communication, voluntary exchange, promises, deception, sharing, contested possessions, specialisation, informal communities (H7-H10, H12, H14); (5) competition, disputes, combat, retaliation, protection of kin, collective defence; (6) communities, settlement expansion, scale (D10: 600-1,200 people); (7) integration, long runs, save/load, behavioural analysis, and recording neural training demonstrations if the baseline is rich enough.
D16.3 Cooperation and economic interdependence come before territorial warfare. Combat already built (unity/p5) is merged, but its expansion waits for stage 5.
D16.4 All twelve needs stay motivations; population growth, resource control and territory are possible outcomes, not compulsory objectives. A small, comfortable, peaceful community can succeed (refines D15).
D16.5 The planner must support multi-step intentions and subgoals that persist across decisions, recipe planning and individual memory for the growing economic web, without simply raising search depth until performance collapses.
D16.6 A representative, complete economy comes before the full catalogue; adding a recipe must not need a new decision function.
D16.7 Evidence: sustained production, consumption, construction, exchange, conflict, reproduction and community development in extended headless runs; individual life histories and replay samples that explain why individuals differ.
D16.8 Save/load and hashing of individual minds before any claim of long-running civilisation. Intensive neural training resumes only when the heuristic society is rich and sustainable; the heuristic baseline stays permanently.
D16.9 Headless; one or two focused agents; concise documentation; all regression guarantees kept. Create the conditions in which civilisation can emerge, without prescribing the civilisation that must emerge.
## D17: Richer world after S6/S7 (owner, 29 Nov 2026)

D17.0 Finish S6 and S7, then refocus. No architecture restart or new planning exercise. Work in sequence on unity/poc, one focused agent at a time; concise reports; tested vertical slices. Keep determinism, the twelve primitive controls, interchangeable policies, legacy regression guarantees and the heuristic baseline. Neural training stays paused.
D17.1 Full economic catalogue: `docs/unification/God_of_the_Island_Core_Design.xlsx` is the implementation target (all 138 objects, 65 buildings, 12 needs, 12 controls), in dependency order, through generic data-defined interactions, recipes and the existing planner. Track every row for definition, reachability, mechanical function, usefulness, planner support, autonomous demonstration and integration; definitions or isolated fixture tests do not count as autonomous function. Resolve provisional costs, circular dependencies and missing interactions. Every useful object gives a material physical, biological, productive or social benefit (tools, buildings, clothing, furniture, weapons, medicine, entertainment, transport, information). Investigate the narrow manufacturing economy, repetitive TAKE, missing ware ids in take events, rare upgrades and weak specialisation.
D17.2 Factions and communities: separate biological kinship, birth tribe, settlement, familiarity, personal relationships and current allegiance. Audit same-faction perception and conflict rules: faction members are not kin, and conflict between them is allowed. Individuals can join, leave, split, merge and found groups, migrate, defect, cooperate across groups and ally. Factions emerge and persist only through individual participation (no faction AI, no automatic ownership) and can decline, be displaced, absorbed or go extinct.
D17.3 Evolutionary competition: inherited variation with trade-offs, mutation, recombination and differential reproductive success; genetic inheritance, lifetime learning and cultural transmission kept distinct. Show better-adapted individuals and lineages outcompeting others without assigning fitness or forcing outcomes. Keep the game-theory laboratories and add controlled experiments inside the physical sim for Hawk, Dove, Retaliator, Bully, Prober-Retaliator, Sucker, Cheat, Grudger, Tit for Tat, Bourgeois, kin selection and free-riding, measuring real costs, gains, survival, reproduction, strategy frequencies and invasion resistance. Heuristic rules alone are not called evolved strategies.
D17.4 Technology, exploitation and conflict: technology changes labour productivity, food, accommodation, transport, health and fighting. Complete equipment, armour, wound treatment, concealment, resource disputes and individual and collective conflict. Organised raiding, defence, coercion, exploitation, migration, displacement and faction extinction come from individual decisions and communicated group intentions. Conflict within factions is possible. War and conquest are never forced; peaceful cooperation and defensive strategies stay viable.
D17.5 Unity performance and integration: a minimal live 3D prototype driven by the authoritative headless sim, sim logic independent of presentation (snapshot/event interface, interpolation, spatial index, pooled views, shared animations, visual LOD). Profile 72, 600, 1,200 and 2,400 NPCs (sim ticks, frame times, allocations, memory growth, pathfinding, planner cost). Never reduce off-screen intelligence or change outcomes by camera. Optimise only where profiling shows a need.
D17.6 Evidence: the replay viewer gains searchable biographies, family histories, current intentions, relationships, possessions, skills, manufacturing chains and faction membership histories. Report sustained economic activity, technological differences, specialisation, lineage success, strategy frequencies, territorial change and faction extinction or absorption, from extended multi-generation runs on several seeds, with controlled comparisons and fresh final evaluation seeds.
## D18: Close the knowledge -> prosperity -> reproduction chain (owner, 29 Nov 2026 night)

Evidence: `docs/unification/experiments/SENSITIVITY_2026-11-29.md` (mixed personalities: production +77%, strikes about 18x; retaliators did well; forage places do not deplete; knowledge raises production but not reproduction; gear gives no lasting advantage; trade is rare; subsistence foragers often out-reproduce producers).
D18.1 Priority within the existing plan: complete the causal chain knowledge/technology -> productivity -> material prosperity -> survival -> reproduction (D15).
D18.2 World: finite regenerating forage, meaningful tool benefits, productive food chains, storage, economic scarcity and geographical interdependence (realises D15.2-D15.4 and P2, not built so far).
D18.3 Investigate whether the existing trade and production mechanics stop NPCs benefiting from specialisation; fix generic blockers.
D18.4 Measurement: separate ordinary store withdrawals from coercive acquisition, and follow acquired goods to their later use and economic consequence.
D18.5 Method: short paired experiments (same seeds) during development, then longer multi-generation validation of promising configurations.
D18.6 Expose experiment parameters as runner options (forage places and regeneration, founder gear, personality mix, initial knowledge share, personality offsets), reusing `docs/unification/experiments/SENSITIVITY_HOOKS_2026-11-29.patch`, instead of repeatedly editing sim source. Defaults stay byte-identical to current behaviour.
D18.7 Not to be implemented: explicit social classes, slavery, professions or fixed behavioural strategies. These stay observable consequences of individual behaviour (the mixed-archetype arm is an experiment option only). The MVP plan's scope is unchanged: no new stages.

## D19: Established multi-faction economies and a working economy (owner, 30 Nov 2026 night)

Evidence: `docs/unification/experiments/REVIEW_2026-11-30_2e7b778.md` (review of 2e7b778), `D18_GATE.md`, `E1_REPORT.md`, rulings R103-R105. The plan in force stays `docs/unification/IMPLEMENTATION_CHECKLIST.md` (D19 block); the run prompt is `docs/unification/NEXT_RUN_PROMPT.md`.

**MVP objective (explicit).** A functioning prehistoric artificial society in which autonomous individuals develop productive economies, technological advantages, cooperation, exploitation, competition and changing communities. The island should eventually hold about 600 living NPCs through natural economic carrying capacity, never a hard population cap.

**Explicit owner decisions**

D19.1 Starting scenarios. Configurable *developed* starts sit beside the existing wilderness baseline, which stays the default and stays byte-identical.
- A developed faction is 5 connected Catan-style settlements of 15 adult NPCs each.
- Each settlement has access to 2-3 adjoining resource hexes and up to 15 buildings: 1 central settlement building, 2 extractors per productive adjoining hex, about 3 processing buildings, and the rest flexible.
- The five settlements carry complementary production chains.
- Sizes: 1 faction (75 NPCs, 5 settlements; a diagnostic control), 2 (150, 10), 3 (225, 15), 6 (450, 30). The multi-faction scenarios are the objective.
- Developed and primitive factions can be mixed.
- Use the currently functional buildings first and extend as the catalogue grows.
- Placement feasibility, resource distribution, spacing, throughput and transport distance are measured per seed. Do not assume every seed fits the maximum (superseded by D19.14: 30 settlements are expected to fit on every seed).
- Not allowed: assigned professions, automatic faction inventories, scripted production orders, mandatory trade routes or absolute ownership.

D19.2 Make the economy work. Resolve the measured blockers:
- fish spoilage (about 89%);
- congested output bins;
- unused wool, cloth, leather and armour chains;
- accumulating hides;
- manufacturing diversity below the E1 target;
- unproven net tool productivity;
- negligible stored food;
- rare trade and specialisation;
- inefficient siting searches for the fisher's shelter.

Prefer generic perception, valuation, planning, stock and physical-production improvements to recipe-specific AI rules. Complete meaningful prehistoric chains before metallurgy or military expansion.

D19.3 Economic and biological consequences. Establish whether knowledge and technology measurably improve productivity, health, available time, household prosperity, survival and descendants. Assess prosperity at the individual, household, settlement and lineage levels.

D19.4 Paternity. Replace paternity-by-proximity with biologically meaningful encounters influenced by individual relationships. This answers R104 question 3.

D19.5 Infant hydration. Infants can obtain hydration through their carers, with physical resource accounting: the water comes from the carer's or the world's stock, not from nowhere. This answers R104 question 4.

D19.6 Physical advantages. Tools, skills, knowledge and infrastructure must give meaningful physical advantages. This answers the substance of R104 question 5; the mechanisms are proposed in D19.11.

D19.7 Gates.
- Keep the existing D18 gate and its results. Propose complementary causal tests, and never lower a threshold retrospectively.
- **Peace is valid**: S5 is accepted on pooled evidence. This confirms R103.

D19.8 Competition. Test multiple established factions under each of these:
- equal starts;
- unequal technology, knowledge and equipment;
- unequal resource access;
- mixed personalities;
- developed against primitive groups;
- rising ecological scarcity.

Observe trade, migration, cooperation, coercion, wealth, technological competition and faction decline. Individuals can cooperate across factions and compete within them. Never implement slavery, employment, classes, professions or fixed strategies; exploitation may arise only from possession, access, productive advantage, threats and conflict. Threat-backed acquisition stays distinct from ordinary store withdrawals.

D19.9 Evidence.
- Finish the post-thirst-fix R run and the multi-generation validation.
- `god-train trace` accepts the scenario and D18 options, and trace and counter runs give equal hashes for equal configurations.
- Make fresh recordings of established multi-faction economies.
- Measure goods moving between settlements and factions, building use, diversity, productivity, household prosperity, lineages and biographies.
- Use short paired runs during development and held-out validation at checkpoints.

D19.10 Constraints. These stay unchanged:
- the twelve primitive controls;
- autonomous individual intelligence;
- generic catalogue interactions;
- determinism and the legacy pins;
- neural training paused;
- R91 (sequential agents: Opus for cognition and architecture, Sonnet for routine work);
- no needless full-suite runs, and no concurrent loads during performance tests.

Prefer a few completed, demonstrated improvements to many partial systems.

**Provisional (owner leaning; the lead validates, then adopts or reports)**

D19.11 Proposed mechanisms for D19.6. Each is behind an option until a paired run shows a benefit, then recorded as a default:
- tool yield (option `--tool-yield`);
- practice skill already exists;
- known-recipe access;
- infrastructure such as stores with slower spoilage, hearths and pens.

Catalogue additions that give leather, cloth and hide a near-term use (clothing warmth, carrying, bedding) are catalogue changes: each new value is listed as an owner default in LEAD_RULINGS.

D19.12 P is provisionally favoured (`--provision 1 --food-portions 6 --lean-reserve 2`). It becomes the unified heuristic default only after post-thirst-fix validation: 120 d held-out, 20 seeds, with S3/S4/S6/R98 kept, pooled S5 met, and alive at d120 not below the default world. If the validation fails, P stays an option and the lead reports why.

D19.13 Finite forage (F) stays a configurable option, not the default, until productive food chains can sustain a population.

**Open (owner to answer; defaults in force)**
- R105: perception priority for a needed fixed source. Default: percept unchanged.
- Scout's Hut as dwelling (S5-1), population limit wording (S7-2), E1-1/E1-3/E1-5, R83, V2/V3 labels: unchanged.
- (Answered 1 Dec, D19.14: 30 settlements must fit; no shrink rule.)

**D19.14 Settlement capacity (owner, 1 Dec 2026).** This corrects the 30 Nov plan, which wrongly treated 30 settlements as tight.
- Settlements stand on corner nodes. The island has about 80 distinct land corners, and the Catan distance rule (no settlement on a corner next to another settlement's corner) still leaves room for 30 settlements.
- Expected capacity: at least 20 with inefficient placement, about 40 with efficient placement.
- Lead check on seed 900001: 80 land corners (42 touch 3 land hexes, 16 touch 2, 22 touch 1). A rough, non-optimal search under the distance rule fits 39 when a coastal corner counts the sea as its fishing resource, and 27 when both resource hexes must be land.
- So the 6-faction scenario (30 settlements) is expected to fit on every seed. A seed where it does not fit is a placement or search defect to investigate, not a reason to shrink factions.
- Space per settlement: up to **30 buildings** (the D19.1 start still uses up to 15; the rest is growth room).


## D20: Catan HQ settlement mechanics in the unified sim (owner, 1 Dec 2026, mid-run course correction)

Context: the D19 scenario generator (WP2) picks corners but places BLD-001 halls nearby, registers settlements only in the observer, and lets extractors stand outside any development area. The legacy Catan HQ and territory system (BoardTopology, TerritoryState, HQ, build circle) is not integrated into the unified sim. Completed work from WP0-WP4 stays; the run is not restarted.

**Explicit owner decisions**

D20.1 **HQ count at start.** Every faction starts with one completed settlement HQ in the wilderness scenario. A developed faction starts with five completed HQs.

D20.2 **Where an HQ may stand.** An HQ occupies an exact vertex where three hexes meet. Allowed combinations: 3 land, 2 land + 1 sea, or 1 land + 2 sea. The Catan minimum-distance rule applies between all HQs, whatever their faction.

D20.3 **Development area.**
- A *completed* HQ unlocks a faction-specific construction radius. An unfinished HQ unlocks nothing.
- Ordinary buildings, raw extractors included, must be built inside a development area of a completed HQ of the builder's faction.

D20.4 **Building new HQs.** New HQs are built with the same knowledge, placement, materials and labour mechanics as any other building. NPCs decide for themselves when and where to found new settlements; there is no faction AI.

D20.5 **One authoritative system.** Reuse the existing BoardTopology, TerritoryState, HQ and development-radius infrastructure. Do not create a second authoritative settlement system; observer-only settlements do not count as HQs.

D20.6 **Affiliation is not ownership.** A building's faction affiliation does not mean absolute ownership and does not stop outsiders from physical access. Autonomous exchange, possession, cooperation and conflict stay as they are.

D20.7 **The developed scenario is rebuilt on real HQ mechanics.**
- Per developed faction: 5 connected settlements, 15 adults each, 2-3 adjoining productive hexes, 2 extractors per productive hex where appropriate, about 15 starting buildings with room to grow to about 30, and complementary chains.
- Development radius, building spacing, collection reach and coastal constraints are chosen together, from deterministic geometry experiments.
- The 6-faction target stays at 30 settlements (30 completed HQs) and 450 founders, legal on 20/20 test seeds. No silent relaxation.

D20.8 **Priorities after the correction.**
- Continue: useful hide, leather, wool and cloth chains; food production, preservation and storage; workshop congestion; tool productivity and specialisation; transport and exchange between settlements and factions; household prosperity and reproduction; carrying capacity approaching 600.
- Functional prehistoric economics comes before catalogue breadth.

D20.9 **Demonstrate expansion and competition:**
- primitive factions building additional HQs on their own;
- multiple developed factions running their five-settlement economies;
- developed against primitive factions;
- unequal technology and resource access;
- expansion, abandonment, migration, cooperation and conflict.

No forced warfare, professions, classes, slavery or faction-level intelligence.

D20.10 **Run management.** Opus for the HQ architecture and cognition; Sonnet for geometry experiments, tests and routine work. Keep the legacy regression guarantees, determinism, the twelve controls and generic catalogue interactions. Neural training stays paused. Keep enough time for integration tests, fresh multi-faction recordings and a committed hand-over. Record assumptions and report real incompatibilities.

D20 supersedes D19.1's "central settlement building" wording (it is now a completed HQ on a vertex) and R106(c)/R107 where they conflict.

## D21: Revised development roadmap (owner, 1 Dec 2026)

All existing work, architecture, tests and evidence are kept. The remaining checklist is reorganised into this dependency order. These are explicit owner decisions.

D21.1 **Phase 1: physical world.** Complete the unified Catan-style HQ, settlement, faction development radius and construction rules (D20). Wilderness and developed multi-faction scenarios use the same authoritative mechanics.

D21.2 **Phase 2: complete catalogue.**
- Implement the whole existing catalogue of 138 goods and 65 buildings, in dependency order.
- Every good and building gets functional physical interactions, production recipes, a consumption or use path, meaningful effects and automated **mechanical** tests.
- Autonomous heuristic demonstration of a row is **not** required before moving to the next dependency: mechanical completeness is separate from intelligence.
- Missing inputs, circular dependencies and provisional specifications are resolved explicitly.

D21.3 **Phase 3: heuristic reference intelligence.**
- Competent heuristic reference policies for survival, manufacturing, logistics, construction, commerce, cooperation, relationships, childcare, competition and defence.
- These are experimental reference policies, not professions or classes. They use the same perception, memory, knowledge and twelve controls as neural NPCs, with no omniscience, privileged actions, central coordination or scripted orders.
- Demonstrate the catalogue through fixtures and increasingly complex autonomous runs, in this order:
  1. single chains;
  2. one settlement of 15;
  3. one developed faction of 5 settlements and 75 NPCs;
  4. several developed factions;
  5. 6 developed factions (30 settlements, 450 NPCs);
  6. mixed developed and primitive factions;
  7. wilderness starts.
- First prove that NPCs exploit existing infrastructure and run complex economies, then expect them to build economies themselves.

D21.4 **Phase 4: neural reference capability.**
- Return to the Creatures-style neural brain once the heuristic reference is competent.
- Generate training examples from heuristic observations, actions and consequences, and use imitation learning plus curriculum training.
- Use the same environments, physics and metrics as the heuristic. No neural-only mechanics.

D21.5 **Phase 5: independent learning and multi-generational adaptation.**
- Remove teacher help gradually.
- Keep inherited traits, lifetime learning and cultural transmission distinct.
- Evaluate generations, adaptation, productivity, cooperation, exploitation, competition, reproductive success and strategy diversity, in neural-only and mixed populations.
- Nothing is guaranteed to succeed: advantages come only from physical, economic, biological and social consequences.

D21.6 **General constraints.**
- Keep determinism, legacy regression guarantees, generic catalogue mechanics, individual autonomy and the twelve controls.
- No professions, slavery, classes, predetermined strategies or forced warfare.
- The long-term goal is a sustainable society near a natural carrying capacity of about 600.

D21.7 **For the rest of the 1 Dec run.**
- Complete Phase 1, then progressive catalogue implementation with mechanical verification.
- Neural training stays paused until the world, catalogue and heuristic reference are proven.
- Sequential agents, verified checkpoints and a committed hand-over.

How D21 relates to earlier sets:
- D21 reorders D17 (E1-E6) and D19/D20 without cancelling them. D17.1 (full catalogue) becomes Phase 2, with the "autonomous demonstration" column moved to Phase 3.
- The D19 economic work (WP3-WP5) and the D19/D20 competition matrix belong to Phase 3.

## D22: Phase 2 completion rules (owner, 1 Dec 2026, evening)

D22.1 **Scope.** Complete all 138 goods and 65 building rows mechanically, in dependency order, using the generic test framework (CatalogueMechanicsTests, Audits.SourceSink, ROW_STATUS). The next run is prepared mainly around finishing Phase 2.

D22.2 **Generic physical mechanics.** Implement them where rows need them, in particular:
- containers and water transport;
- agriculture;
- roads and transport;
- equipment;
- ranged combat;
- training.

D22.3 **Keep resource dependencies.**
- A meaningful dependency is not removed permanently just to make implementation easier.
- Reed must come from wetlands. The 1 Dec reed yard (1 hay -> 2 reed, in a settlement) is an interim stand-in and must be corrected.
- Once containers exist, water-dependent recipes use physically accounted water. The charcoal and mortar recipes that dropped water are interim.

D22.4 **HQ cost kept, provisionally** (Log 8, Stone 4, 1,200 labour). Poor local access to wood and stone should drive exchange and cooperation; it is not, by itself, a reason to make construction cheaper. The low HQ completion rate (W 120 d: 2,188 placed, 105 completed) is recorded for Phase 3 investigation.

D22.5 **Settlement measurement.** Audit settlement observers and gates against the authoritative HQ system and development radius, not only the old building-cluster observer. The S6 drop from 20/20 to 2/20 under HQ mode is the first case.

D22.6 **Scenarios.** Newly implemented buildings must be usable in developed multi-faction starting scenarios.

D22.7 **Keep three things separate:**
- mechanical completeness;
- planner support;
- autonomous demonstration.

Four-seed catalogue audits are not compared directly with twenty-seed broad acceptance gates.

D22.8 D21 sequencing, determinism, legacy neutrality and the sequential-agent rules are unchanged. Neural training stays paused. Substantial Phase 3 heuristic optimisation does not start in the 1 Dec run.

## D23: Catan construction, roads and the central economic loop (owner, 1 Dec 2026, evening)

These are corrections to Phase 1 within D21. Completed catalogue work is kept. They are made before Phase 3 heuristic optimisation.

D23.1 **Construction costs.** All provisional, all needing physical materials plus NPC labour:
- road: 1 wood + 1 clay;
- settlement HQ: 1 wood + 1 clay + 1 sheep + 1 hay;
- city HQ upgrade: 2 hay + 3 stone.

These replace D20's Log 8 + Stone 4 + 1,200 labour for the HQ, and D22.4 where they conflict.

D23.2 **Radii.**
- An ordinary HQ's development radius is 6 lattice steps (provisional), replacing 10 (R110).
- A city upgrade raises the radius, accommodation, storage and raw production allowance. Provisional values: radius 10, production x2.

D23.3 **Placement.** HQs stand on legal 3-hex vertices, coastal vertices included. The Catan minimum-distance rule stays.

D23.4 **Roads.**
- Roads run along hex edges.
- A road must connect to an existing HQ of its faction, or to that faction's road network.
- A new HQ needs a completed road connection to an existing HQ of its faction.
- Completed roads improve movement and extend development areas along their corridors.
- Unfinished infrastructure gives no benefit.
- Reuse the existing board topology, territory, road and construction mechanics, with one authoritative representation.

D23.5 **Resource economy.**
- Raw stocks replenish through the existing Catan production roll.
- Production accounting must be consistent across hexes, settlements, cities and extraction buildings.
- Extraction buildings improve access and collection throughput; they never create unlimited extra resources.
- Goods stay physical: collected, transported, stored, processed and consumed by individuals.

D23.6 **The central NPC loop.** Every technology and building should contribute to it:
1. collect resources;
2. meet personal and family needs;
3. accumulate surplus;
4. make useful goods and tools;
5. improve productive infrastructure;
6. build roads and more HQs;
7. raise productive capacity;
8. support larger, more prosperous populations.

D23.7 **Bootstrapping.** A start HQ touches at most 3 hexes, but expansion needs 4 resource types. Investigate whether expansion is feasible, and make sure viable routes exist: exchange, cooperation, acquisition, or suitably limited starting endowments. Meaningful scarcity must not be removed.

D23.8 **Developed scenarios.**
- Keep 5 connected settlements per developed faction, 15 starting NPCs per settlement, and the 6-faction / 30-settlement scenario.
- Generate the completed road networks and suitable HQ/city configurations.
- Revalidate building capacity under the revised radii.
- Never relax placement rules silently.

D23.9 **The eventual Phase 3 benchmark.** Start with 6 factions, 1 HQ each and 72 NPCs, and show autonomous economic bootstrapping across several generations. Measure:
- production, extraction and consumption;
- surplus investment;
- tool and infrastructure productivity;
- road building and connected HQ founding;
- city upgrades;
- trade and resource movement between factions;
- household prosperity, survival and reproduction;
- faction economic and territorial growth;
- competition, cooperation, conflict and relative dominance.

Successful factions should expand and outcompete less productive ones through genuine economic advantage, and the population should approach a natural carrying capacity of about 600.

D23.10 **Unchanged.** No scripted winners, forced conflict, professions or central faction intelligence. The D21 phase order stays.

**Provisional tuning introduced by D23:** road cost, HQ cost, city cost, ordinary radius 6, city radius 10, city production x2, corridor width of the area extension along roads, movement bonus on roads, and any starting endowment chosen for bootstrapping.

## D24: Time budget and productivity audit (owner, 1 Dec 2026, evening)

D24.1 **Principle.** Technology buys time, time enables investment, investment enables prosperity, and prosperity allows population growth and territorial expansion. Industrialisation should be the rational consequence of NPCs pursuing their own needs, never a prescribed behaviour.

D24.2 **Daily time budget.** An NPC has 1,200 ticks per day (SimCalendar.DefaultTicksPerDay). Balance around the time an acceptable standard of living takes:

  T_surplus = T_day - T_maintenance.

Maintenance covers food, water, sleep, sanitation, socialising, travel and care of dependants. Activities that relieve several needs at once count once.

D24.3 **Balancing hypothesis (provisional, not a hard-coded allocation).** Maintenance share of the day by stage:

| Stage | Maintenance share |
|---|---|
| Primitive hunter-gatherer | about 85% |
| Basic tools and shelter | 70% |
| Established settlement | 55% |
| Developed city | 40% |
| Advanced economy | 25% |

NPCs choose freely what to do with the remaining time.

D24.4 **Every catalogue good and building must give a meaningful return relative to its cost.** The return can be:
- time saved;
- more relief per tick;
- reliability;
- safety, health or quality of life.

The return is measured as a payback period: total investment ticks, including inputs and transport, divided by ticks saved per day, with maintenance and replacement included.

D24.5 **Primitive viability.** A primitive NPC must satisfy all twelve needs at a basic level without manufactured goods. Advanced goods make relief easier, faster or more reliable. They are never a survival prerequisite: no circular dependencies.

D24.6 **Time and productivity audit**, part of Phase 2 (physical costs and benefits) and Phase 3 (whether heuristic NPCs exploit them). For every good, building and activity, measure:
- need relief per tick;
- total production cost, including inputs and transport;
- labour productivity before and after the technology;
- the payback period;
- resource availability and replenishment;
- time spent on personal and family needs;
- the surplus time available;
- the additional population the infrastructure sustainably supports.

Test primitive subsistence first, then add technologies one at a time and show measurable improvement.

D24.7 **Cooperation follows from the arithmetic.** Shared provisioning, specialisation by choice, trade and shared childcare should pay through the time budget. They are not assigned. No professions, no central faction intelligence. D21 order, determinism and the existing rules are unchanged.

**Evidence cited by the owner:** D18 cooked-fish relief per tick rose from 0.7 at 1 portion to 4.0 at 6 portions, against basic foraging at 1.7 (earlier D18 measurements, not re-measured on the current world).

**Provisional:** the stage shares in D24.3 and any thresholds derived from them.

## D25: Owner answers to the 1 Dec review, and direction for 2 Dec (owner, 2 Dec 2026)

These answer docs/unification/OWNER_REVIEW_2026-12-01.md (DIR-1..4, Q1-Q15). They supersede the lead defaults there, and D23/D24 where they differ. All numbers are provisional balancing values, to be evaluated through D24 and the bootstrapping experiments.

D25.1 **Order (DIR-1).**
1. Verify the unfinished 1 Dec checkpoint.
2. D23 Slices 2-4.
3. P2-0 widening.
4. P2-1..P2-8 in dependency order, with the D24 audit started early alongside.
5. Phase 3 only once the world and catalogue are mechanically complete.
6. Neural stays paused until Phase 3 capabilities are shown.

Minimal heuristic changes needed to demonstrate new mechanics are allowed in Phases 1-2.

D25.2 **Phase 2 row complete (DIR-2).** A row is complete when all of these hold:
- its physical mechanics are implemented and tested;
- it has a meaningful source and purpose;
- its dependencies are reachable;
- it can be legally made, built or introduced through a scenario;
- it has a meaningful physical effect;
- its cost and benefit are recorded through D24;
- relevant buildings fit developed scenarios.

A passing recipe test alone is not enough. Rows that duplicate a mechanic are resolved explicitly as aliases or upgrades.

D25.3 **D24 stage shares accepted (DIR-3)** as experimental targets: maintenance 85/70/55/40/25%. They are not allocations.

D25.4 **Run (DIR-4).** A 12-hour run: verify D23, then widening, then catalogue. Do not rush foundations. Reserve time for final verification and hand-over.

D25.5 **Radius (Q1).** Keep 6 for a settlement and 10 for a city. Classify each failing construction test as one of:
- no legal site: a world or geography problem;
- materials inaccessible: an economic problem;
- site and materials available but no build: a heuristic problem.

Mechanical tests must prove that legal construction works. Unmet behavioural gates stay explicitly open. Never raise the radius or weaken a test to make the heuristic pass.

D25.6 **Costs (Q2).**

| Building | Log | Clay | Sheep | Hay | Labour ticks |
|---|---|---|---|---|---|
| Road | 3 | 3 | 0 | 0 | 120 |
| Settlement HQ | 5 | 5 | 5 | 5 | 600 |

The minimum expansion (two roads plus an HQ) is therefore 11 Log, 11 Clay, 5 Sheep, 5 Hay and 840 labour. All of it is physically obtained, carried and contributed.

D25.7 **City (Q3).** BLD-001 level 2: 10 Hay + 15 Stone + 900 labour. It has radius 10, production weight 2, storage 80, sleep 20 and fixtures 20. The communal hall is level 1. The upgrade must pay economically.

D25.8 **Roll accounting (Q4).**
- Per productive hex: 6 × (sum of adjacent HQ weights), where a settlement weighs 1 and a city 2.
- Prefer a neutral unclaimed baseline. Founding a settlement must not reduce production; the proposed unclaimed weight of 2 is rejected unless justified.
- Also required:
  - multiple HQs add correctly;
  - stocks stay physical;
  - extractors raise throughput, not stock;
  - caps and materialisation rates do not nullify the city's ×2;
  - production and extraction stay distinct;
  - no output from empty stocks.
- The rules are documented and tested.

D25.9 **Wilderness bootstrapping (Q5).**
- Each faction starts with 1 completed HQ, 12 adults, and the primitive equipment and knowledge.
- Paired runs:
  - A: no extra endowment;
  - B: a minimal physical stock of the otherwise inaccessible materials for one expansion, recalculated at D25.6 costs.
- Investigate whether road corridors reach inaccessible raws before a second HQ exists.
- Exchange, cooperation, exploration and acquisition are legitimate routes.
- No invisible faction inventories and no guaranteed expansion. Scarcity is kept.

D25.10 **Roads (Q6).**
- Catan edges, connected to the own network.
- A new HQ needs a completed road connection, and the distance rule stays.
- Each road gets a corridor 2 steps wide.
- Unfinished roads give nothing.
- **Remove the road speed bonus for now.** Roads are territorial infrastructure and do not move goods.
- Keep the 4-day site expiry, but check whether it destroys viable progress.
- Revalidate the developed scenarios.

D25.11 **BLD-062 (Q7)** is an alias or retired duplicate of BLD-001. There is one settlement mechanic, and the catalogue audit records this.

D25.12 **Agriculture (Q8).**
- Real crop growth over simulation days. Labour covers planting, maintenance and harvest, never growth itself.
- The chain: seed plot → wheat seed → planting → growth → harvest → wheat and replacement seeds.
- Seeds come from field resources or seed plots, never from hay.
- There must be a viable first seed source, physical accounting, sustainable generations, and a meaningful productivity and reliability gain.
- Nutrition values (bread 400, ration 500, beer 150 + Thirst 400, infusion Thirst 300) and flour at the stone workshop remain provisional.

D25.13 **Water (Q9).**
- Physical water from springs and wells, carried in reusable finite containers that need refilling and are consumed by drinking or by recipes. A jug is never an unlimited well.
- Restore water to mortar, bread, beer and infusion. Do not add water without a physical reason.
- Pottery, its containers, consumers and construction sinks form one dependency group.

D25.14 **Secondary extraction (Q10).**
- Primary Catan raws come from terrain. Secondary raws come from terrain-specific buildings:
  - mountain: coal, iron, gold, copper, tin, granite;
  - wetland: reeds (clay is the primary);
  - fields: seeds and produce;
  - pasture: husbandry;
  - sea: further marine resources.
- Reed yards take reeds from wetlands, never from hay. Mines need mountain terrain and an available resource.
- Secondary extractors need construction, labour and a physically accounted operating food requirement. Do not double-charge nutrition.
- Document whether each secondary resource is a finite deposit, a regenerating stock or a roll allowance. No unaccounted production.

D25.15 **Equipment (Q11).**
- One offensive slot (sword, spear, axe, bow, sling) and one defensive slot (shield, armour, helmet). No further slots for now.
- Anyone can equip; "soldier" describes behaviour, not a class.
- Productive tools stay separate where appropriate.
- Armour values are provisional.
- Ranged rows are complete only with proper ranged mechanics; reach is an interim approximation.

D25.16 **Recipes (Q12).**
- Keep the original catalogue's physical recipes.
- Never change ingredients only because two recipes share an input set. Use explicit recipe selection through USE and recipe ids; several recipes may share inputs at one station.
- Restore dependencies that were substituted only to avoid ambiguity.
- Justified alternatives are allowed. Record every deviation.

D25.17 **Ware ids (Q13).** Widening is approved as P2-0.
- Investigate a future-proof range, preferring a larger one if its cost is comparable.
- Preserve: stable ids, deterministic hashing, legacy compatibility, save/load, and efficient inventory, perception and neural encodings.
- Avoid another migration later.

D25.18 **Primitive standard (Q14).**
- All twelve needs at a basic level without manufactured goods, leaving about 10-20% discretionary time for a competent primitive adult.
- Assess per need, not by one mean threshold:
  - hunger, thirst and warmth: no prolonged critical pressure and no systematic preventable deaths;
  - energy: sustainable sleep;
  - safety and pain: manageable in peace;
  - social, fun and comfort: basic satisfaction possible;
  - hygiene, bladder and room: natural solutions;
  - vulnerable individuals named;
  - time left for investment.
- Use a 10-day baseline first, then longer runs.
- Separate three things:
  1. physically achievable maintenance with competent reference actions;
  2. actual heuristic maintenance;
  3. time lost to bad decisions, failed actions and needless journeys.

D25.19 **Payback (Q15).**
- Count the full cost: acquisition, processing, labour, transport, maintenance, replacement, spoilage and waste.
- Weigh it against realised benefits over the useful lifetime: time, capacity, health, access, reliability.
- Hypothesis targets in days:

  | Investment | Days |
  |---|---|
  | Stone tools | 1-3 |
  | Bedding and shelter | 2-5 |
  | Extraction buildings | 3-10 |
  | Workshops | 5-15 |
  | Roads | 5-15 |
  | New HQ | 10-30 |
  | City | 15-40 |

- These are not thresholds or decision rules.

D25.20 **D24 reporting.**
- Per need:
  - rate and modifiers (age, personality, activity, environment);
  - basic and advanced reliefs;
  - relief per use and duration;
  - travel and resources;
  - effective relief per tick.
- Per productive infrastructure:
  - units per labour tick;
  - chain labour;
  - transport;
  - availability;
  - operating food;
  - multipliers;
  - investment;
  - net benefit.
- A daily NPC time-budget report in these categories, with no double counting:
  - sleep;
  - food and water;
  - other needs;
  - childcare and social;
  - travel;
  - extraction;
  - manufacturing;
  - construction;
  - exchange;
  - failed actions and searching;
  - waiting and discretionary.
- Compare across stages.

D25.21 **Benchmarks.**
- **Developed:**
  - 5 connected settlements per faction × 15 adults;
  - about 15 buildings, growing towards 30;
  - complementary chains and completed roads, with legal HQs and cities;
  - 1, 2, 3 and 6 factions, plus mixed;
  - 6 × 30 validated on at least 20 seeds;
  - real construction rules only;
  - mechanics added as they land.
- **Wilderness:** 6 factions × 1 HQ × 72 adults. The goal is the 12-step autonomous progression, from subsistence to multiple generations, with some factions growing to several settlements and a possible dominant faction through genuine advantage.
- No scripted winner and no forced conflict. The carrying capacity target is about 600 and is not a cap.

D25.22 **Phases 3-5** are as D21. Reference policies may differ in emphasis but never use professions, classes or central roles. They use the same perception, memory, interactions and 12 controls as the neural brains. No artificial rewards for particular behaviours.

D25.23 **Execution.**
- Each work package states its objective, dependencies, agent and model, time, acceptance, tests, stop condition and fallback.
- Opus does architecture and mechanics; Sonnet does bounded implementation, data, tests and experiments. Sequential agents work directly on unity/poc.
- Provisional choices are recorded in LEAD_RULINGS.
- Required deliverables are listed in the 2 Dec brief §9:
  - register, checklist and verified checkpoint;
  - D23 results;
  - catalogue coverage;
  - remaining blockers;
  - D24 baseline findings;
  - developed-scenario validation;
  - recordings where useful;
  - DEV_LOG and NEXT_RUN_PROMPT.

## D26: Answers to R118, and direction for 3 Dec (owner, 3 Dec 2026)

D26.1 **Abandoned city upgrades (R118.1).**
- Unfinished city-upgrade (L2) sites expire under the same progress-sensitive expiry as other construction sites.
- Their contributed materials return to the physical world.
- City upgrades are not prohibited before a second HQ exists: that is an individual economic decision, never a hard-coded progression rule.

D26.2 **Starting resources (R118.2).**
- The eventual wilderness scenario: six factions, one completed HQ each, twelve NPCs per faction.
- Keep two experimental configurations: (a) no extra construction-material endowment; (b) a physical starting stock for two roads and one additional HQ, covering all four required resource types. (b) is a diagnostic benchmark, not necessarily the final default.
- Factions should ultimately obtain expansion materials through production, exchange, cooperation or other legitimate physical acquisition. Do not keep raising starting endowments to compensate for weak heuristics.

D26.3 **Construction-site perception (R118.3).** NPCs may inspect nearby construction sites and see required materials, contributed materials, outstanding quantities and remaining labour. This is local perception, not omniscience. They may remember and communicate it under the normal memory and perception limits. Neural brains must eventually get equivalent information.

D26.4 **Competing settlement projects (R118.4).** No faction-level AI, automatic coordination or compulsory shared targets. NPCs should eventually communicate intentions, recognise existing projects, contribute to shared construction and negotiate cooperation; for now make these actions physically possible and observable. Collective decision optimisation is Phase 3.

D26.5 **Run direction.**
- Verify the 2 Dec checkpoint with a full suite run alone; keep the H1-H3 gate and performance thresholds; never weaken tests.
- Finish the D23 physical work (corridor-access geometry) and prove the physical chain with controlled fixtures: road, area expansion through roads, extraction in the new area, connected HQ, city upgrade, increased production from settlement/city weighting, cooperation between individuals on a site. Natural founding is a Phase 3 benchmark; stop spending hours on the heuristic.
- Primitive needs: every one of the twelve needs must have basic relief without manufactured goods (hunger: forage and eat; thirst: natural fresh water; energy: sleep outdoors; warmth: natural shelter, sun or huddling; safety: distance from threats; pain: natural recovery and herbs; social: company; fun: simple play; comfort: resting in suitable surroundings; hygiene: washing in natural water; bladder: outdoor relief; room: moving away from crowding). Inspect passive and environmental relief before assuming a missing row is missing functionality. Use the twelve controls and generic interactions. Primitive discretionary time provisionally 10-20%. The 85/70/55/40/25% stage maintenance targets stay hypotheses.
- P2-0 ware-id widening is mandatory this run, before further substantial catalogue expansion; prefer capacity beyond 256 where practical.
- Catalogue: follow P2-1 to P2-8, generic mechanics first; earlier owner decisions stand (reeds from wetland, mines need mountain terrain and deposits, secondary extraction needs labour and accounted food, wheat grows over time, water is finite and physical, one offensive + one defensive equipped item, roads extend areas but give no speed, recipes keep original ingredients, identical inputs resolved by explicit recipe selection).
- Mechanical acceptance per row (definition, reachable source, meaningful use, accounting, mechanics, automated tests, placement rules, recorded benefit, scenario compatibility) stays separate from planner support and autonomous use (Phase 3). The neural action encoding must be able to select every recipe and interaction the heuristic can; record encoding gaps for Phase 4.
- Developed scenarios: 5 settlements x 15 adults per faction, up to 6 x 30 = 450 adults; add new chains to developed configurations; Phase 2 tests availability and legal placement.
- The ~600 carrying capacity is an ecological target, not a cap. No scripted winner, forced war, permanent professions or central faction intelligence.
- D21 phase order stands; neural training stays paused.

## D27: Six-hour extension of the 3 Dec run (owner, 3 Dec 2026, evening)

D27.1 **Objective.** Extend the 3 Dec run by six hours without restarting completed work. Produce the most complete functioning economic sandbox achievable, with meaningful autonomous behavioural demonstrations. Neural training stays paused.

D27.2 **WP1: finish the current work.**
- Complete P2-2 and P2-3, resolve genuine regressions, then verify and push.
- Confirm all of the following:
  - physical water accounting;
  - reusable containers;
  - real crop growth;
  - independent hay extraction;
  - tools, equipment and the restored recipes.
- Reuse existing suite results; say which commits they cover.
- Regenerate ROW_STATUS and list the exact remaining rows and blockers.

D27.3 **WP2: remaining catalogue.**
- Aim for all 138 goods and 65 building rows, allowing explicitly approved aliases or retired duplicates.
- Batch by generic mechanic:
  - copper, tin, bronze and the remaining metals;
  - advanced tools, weapons and workshop upgrades;
  - deeper mines and specialised extraction;
  - cattle and husbandry;
  - advanced food, hospitality, storage and commerce;
  - military infrastructure, training, defence and ranged combat;
  - transport, ferries, ships and ports;
  - information, alarms and the remaining recreation.
- No superficial rows without a physical function.
- Record the precise blocker for any mechanic that cannot be finished.

D27.4 **WP3: developed-world scenario.**
- ScenarioBuilder gets a comprehensive developed-economy configuration: 6 factions × 5 connected settlements × 15 adult founders, giving 30 HQs and 450 adults.
- Cities, roads, legal development areas and diversified infrastructure are included, with all implemented chains where geography allows.
- Starting inputs are physically accounted and recorded. Knowledge and recipe access are provided.
- No jobs, scripted production, faction inventories or central coordination.
- Placement, dependencies, production access and determinism are validated. Geography and construction rules are never relaxed silently.
- Smaller developed configurations are kept for fast experiments.

D27.5 **WP4: bounded Phase 3 exploratory slice.**
- Authorised once the latest catalogue batch is stable.
- Reuse `--archetypes 1` (Hawk/Dove/Retaliator), personality offsets and the game-theory lab infrastructure. No abstract payoff matrices: physical goods, time, injuries, relationships, survival and reproduction decide outcomes.
- Paired runs on identical seeds:
  1. developed baseline;
  2. developed mixed personalities;
  3. mixed personalities with finite scarcity;
  4. unequal technology (developed against primitive);
  5. six developed factions;
  6. wilderness control.
- Start at 30 days on a small seed set, then extend the most informative configurations to 60-120 days.
- Archetypes remain experimental, not NPC classes.
- Narrowly targeted heuristic fixes are allowed where a mechanically functional interaction is inaccessible. No wholesale brain rewrite.

D27.6 **WP5: measures.**
- Report:
  - goods produced, consumed, exchanged and wasted;
  - building utilisation and idle infrastructure;
  - prosperity of persons, households and factions;
  - time budgets and productive investment;
  - territory, roads, settlements and cities;
  - exchange and sharing;
  - promises, deception, trust and retaliation;
  - threats, injuries, fights and defensive cooperation;
  - survival, children and descendants by personality;
  - whether productive or cooperative individuals outperform aggressive or subsistence ones.
- Separate store withdrawals from theft and threat-backed acquisition, and assigned personality from observed strategy.
- Do not claim learned evolution from hand-written policies.
- Include representative biographies.
- Do not force conflict or engineer a winner.

D27.7 **WP6: replay recordings.**
- Record, in this order of priority:
  1. the six-faction developed island;
  2. a developed mixed-personality run;
  3. a scarcity or unequal-development run;
  4. a wilderness control, if time allows.
- The viewer must handle widened ware ids and the new goods, buildings and interactions.
- Expose counters and personality information where this is cheap.
- No scripted events.

D27.8 **WP7: verification and handover.**
- Keep time for verification.
- Never weaken thresholds.
- Push verified checkpoints to unity/poc.
- Preserve determinism, legacy neutrality, physical accounting and the twelve primitive controls.
- Update the register, checklist, PHASE2_REPORT, ROW_STATUS, DEV_LOG and NEXT_RUN_PROMPT.
- Report:
  - the remaining rows and mechanics;
  - D24 findings;
  - experiment results;
  - replay paths;
  - any unverified work.
- Do not sacrifice demonstrations and verification for the last few rows.

## D28: Long-duration simulation and Phase 3 foundations (owner, 4 Dec 2026), with the mid-run addendum

Verbatim text: [OWNER_DIRECTION_2026-12-04_D28.md](../unification/OWNER_DIRECTION_2026-12-04_D28.md) (work packages WP1-WP6) and [OWNER_DIRECTION_2026-12-04_D28_ADDENDUM.md](../unification/OWNER_DIRECTION_2026-12-04_D28_ADDENDUM.md) (items A1-A7, received mid-run). Where the two differ, the addendum wins. Documents of the run cite the work packages as "D28 WP1" to "D28 WP6" and the addendum items as "D28.A1" to "D28.A7"; the ids below map onto them. Lead implementation choices are in LEAD_RULINGS R141-R150, not here.

D28.1 **Objective.** Resume from the verified 3 Dec checkpoint. Make the simulation capable of efficient long-duration, multi-generational experiments, ultimately 30,000 simulated days per run. A substantial performance-engineering package is authorised alongside initial Phase 3 heuristic work. Neural training remains paused.

D28.2 **WP1: performance baselines.**
- Profile the real simulation on the final catalogue, Release builds, at 12, 72, 225, 450, 600 and 1,200 people where practical.
- Measure ticks/s, living person-ticks/s, real seconds per simulated day, CPU, memory and growth, allocations and GC, the cost of perception, pathfinding, planning, body, economy and relationships, and the overhead of observers, recording, hashing and serialization.
- Compare minimal headless with fully instrumented execution; identical seeds and configurations; no competing workloads; no assumed bottlenecks.

D28.3 **WP2: performance optimisation.**
- Measured bottlenecks first. Investigate spatial indexing, incremental perception, cached recipe graphs, path reuse, redundant planning, sparse relationships, indexed sites, allocation and inventory access; and mathematically equivalent batching of body, need, crop and resource updates.
- Exact optimisations keep the deterministic state hashes. Do not change physical rules, reduce population or meaningful observations, or weaken tests to improve benchmarks.
- Event-driven processing: investigate as a future architecture; introduce it only with convincing equivalence tests or as a clearly distinguished experimental mode.
- Report measured speedups after each meaningful optimisation.

D28.4 **WP3: long-duration execution.**
- A minimal-output headless research/evolution mode for 1,000, 3,000 and eventually 30,000 days, with identical physics and AI rules.
- Support periodic resumable checkpoints, deterministic save/load continuation, configurable aggregate statistics, bounded event recording, compact historical and lineage records, memory monitoring, selective detailed replay from checkpoints, and independent parallel workers.
- Remove unnecessary retention of dead NPC brains, obsolete relationships and historical working state, keeping lineage and required mechanics. Audit integer counters, identifiers, tick arithmetic and serialization. Never keep every tick of every person in memory.

D28.5 **WP4: Phase 3 productive intelligence (initial, bounded).**
- Generic planner support for planting, tending and harvesting; complete food chains; physically accounted water; food storage and spoilage; tool selection and lifetime productivity; level upgrades and MinLevel recipes; smelting and metal.
- Isolate capabilities in developed scenarios before requiring primitive factions to bootstrap.
- Objective: show that an advanced economy can feed itself more efficiently than a population relying on foraging. Measure time budgets, resource use, food productivity, survival and reproduction.
- No professions and no central faction intelligence.

D28.6 **WP5: longer experiments.**
- Keep the short regression experiments. Run 300-day and 1,000-day experiments where throughput allows; attempt 3,000 days if practical. 30,000 days is the engineering target, not a requirement to spend the budget on.
- Compare normal personalities, Hawk/Dove/Retaliator mixtures, scarcity, wilderness and developed scenarios.
- Track birth cohorts, generations, lineage survival, personality distributions, production, territory, population stability and extinction.
- Distinguish assigned personality, observed behaviour, lifetime learning, inherited traits and cultural transmission. Do not describe repeated hand-written heuristic behaviour as evolved intelligence.

D28.7 **WP6: future evolutionary infrastructure.** Audit the genetic, learning and cultural-transmission architecture; identify how inherited characteristics, mutable neural parameters, reproduction and lifetime learning should interact. Goal: eventual evolution of increasingly capable NPC intelligence through many generations of physical and social experience. Do not resume large-scale neural training until the reference policies, the observation/action encoding and the long-duration infrastructure are ready.

D28.8 **Acceptance and handover.**
- Keep every verification guarantee and regression threshold.
- Record: before/after performance; memory scaling over population and duration; determinism and save/load equivalence; the longest completed simulation; long-term population, economy and lineage results; updated autonomous catalogue coverage; remaining physical mechanics and heuristic blockers; estimated runtime of a 30,000-day run at measured throughput.
- Meaningful verified speed and functioning productive intelligence come before superficial catalogue content.
- Update the register, checklist, DEV_LOG and NEXT_RUN_PROMPT; push verified checkpoints to unity/poc.
- Do not force an evolutionary outcome or economic strategy. The ultimate objective remains a physically grounded, self-developing civilisation of independently learning and evolving NPCs.

D28.9 **(A1) Release of the dead in research mode.** Approved for long-duration research mode once equivalence is demonstrated. Keep compact historical, genetic, behavioural and lineage records. Verify future reproduction, relationships, decisions and save/load continuation, not only the current living-state hash.

D28.10 **(A2) The Creatures learning overlay.** Investigate disabling it in heuristic-only research mode; do so only if it has no meaningful effect on physical, biological or heuristic behaviour. Preserve it for future neural and mixed-population experiments.

D28.11 **(A3) Agricultural upper bound first.** Complete the physical upper-bound calculation for agricultural food production before further substantial heuristic tuning. If a perfectly executed chain cannot beat foraging, identify the physical costs and yields that need adjustment. A competent developed economy should give substantially more nutrition per labour tick than primitive subsistence.

D28.12 **(A4) Long experiments.** Continue the 300-, 1,000- and 3,000-day experiments as planned. Record population, memory, execution time, generations, resource use, economic development and extinction. Clearly distinguish results from different frozen builds.

D28.13 **(A5) Exact optimisations only.** Prioritise measured exact optimisations. No approximate physics and no reduced NPC intelligence merely to run faster.

D28.14 **(A6) Final benchmark.** At the final checkpoint, benchmark the integrated build on an otherwise idle machine and give updated 30,000-day estimates at 72, 450, 600 and 1,200 living NPCs.

D28.15 **(A7) Architecture question.** Record whether event-driven processing or mathematically exact batching is a worthwhile next architectural improvement.

D28.16 **Addendum closing direction.** Continue the optimisation, long-duration and planner workstreams. Keep neural training paused, preserve all regression thresholds, continue towards a competent reference economy, and finish the existing work before expanding scope.

## D29: Food-chain physics, set C from R139 (owner, 4 Dec 2026)

D29.1 **Set C from R139 chosen.** The owner's answer to R139 (food-chain physics) was "Set C". Set C is: bread nutrition 800 (was 400), tended wheat 6 a plot (was 3), recipe labour halved. Which rows "recipe labour halved" covers is recorded with the change in LEAD_RULINGS R139 and `D28_PHASE3_RESULTS.md` ("Set C").

D29.2 **Not answered.** The owner did not answer R139's side questions (should portions compound; 8 field plots for about 225 founders) or the carry-sized TAKE ruling. They stay open with their defaults. The runner default of 6 portions per made-food unit (R108, D19.12) stays.

## D30: Complete the prehistoric economy and the reference intelligence (owner, 5 Dec 2026)

Verbatim text: [OWNER_DIRECTION_2026-12-05_D30.md](../unification/OWNER_DIRECTION_2026-12-05_D30.md). It is the authority for the 5 Dec run. Documents of the run cite its work packages as "D30 WP1" to "D30 WP6". Lead implementation choices are in LEAD_RULINGS R159 onwards, not here.

D30.1 **Scope.** Two objectives only: complete the physical prehistoric economy, and develop competent heuristic NPC intelligence that can exploit it. No neural training, neural architecture, Unity development, major performance work or unrelated research. The owner wants a functioning artificial prehistoric civilisation, not more experimental planner switches.

D30.2 **WP1: physical and economic correctness.**
- **The carry-sized TAKE correction is approved.** This supersedes the open owner question on it (4 Dec hand-over, question 2; R139's TAKE side question; D29.2). The legality check must agree with the motor's ability to take part of a merged lot, generically, keeping capacity, access and conservation.
- Food accounting: explicit catalogue servings, no compounding of portions through successive recipes, correct nutrition, consumption, spoilage and storage, reusable vessels and physically accounted water; historical configurations kept for comparison.
- Set C stays provisionally. No further general productivity rebalancing until competent NPCs can run the chains.
- Complete the remaining meaningful prehistoric catalogue mechanics (goods, recipes, upgrades, markets and exchange, information and alarm objects, ranged combat and ammunition, husbandry and draught, water transport, environment and recreation). Resolve aliases and duplicates explicitly. Name the precise blocker of anything not finished; do not retire it silently.

D30.3 **WP2: one coherent reference policy.** Stop adding independent utility switches; consolidate useful capabilities into one reference policy: catalogue-driven goal planning, dependency resolution, local knowledge, execution. Intermediate goods get value from a feasible purpose. Address the listed generic problems (partial takes, stale beliefs, knowledge, multi-stage dependencies, water transport, contention, stock and storage, tools, construction sites, upgrades, persistence and abandonment, communication). Keep the twelve controls and individual decisions. No omniscience, professions, central coordinator, faction inventories, scripted production or artificial rewards.

D30.4 **WP3: competence benchmarks.** Individual (one NPC, complete chains, mechanical fixtures kept apart from autonomous runs), small community (3-15 NPCs), settlement, then larger settlements and factions. Measure nutrition, labour, investment, waste, surplus and flows. The economy must beat exclusive foraging when competently run. Intermediate planning improvements are not required to raise whole-population survival on their own before the chain operates.

D30.5 **WP4: Darwinian social and economic behaviour.** Hawk, Dove and Retaliator strategies, reciprocity, kin help, trust, reputation and grudges, opportunism, accumulation, trade, competition, theft, threats, exploitation of the weaker, collective defence, investment in productive and military advantage. Unequal and oppressive as well as cooperative outcomes must be possible, from individual decisions and physical circumstances only. No hard-coded classes, institutions, morality or winners; no artificial fitness points. Keep assigned personality, observed strategy and inherited characteristics apart; never call heuristic behaviour learned or evolved.

D30.6 **WP5: integrated demonstrations.** Once the smaller benchmarks pass: developed and wilderness scenarios showing agriculture, mining to metal tools, construction and roads, exchange, investment, cooperative and aggressive acquisition, material consequences and production after the founders die. Short runs first; extend only what succeeds or explains. Peace is a valid outcome.

D30.7 **WP6: completion and verification.** Regenerate the catalogue audit with six separate columns (defined, mechanical, reachable, planner, autonomous, integrated); list outstanding rows and intelligence limitations exactly; one reference configuration with alternatives only where useful; keep determinism, research infrastructure and legacy guarantees; document rule changes and re-pin; never weaken tests; targeted tests, static audits, health check and a final full suite; push verified checkpoints and update the hand-over documents.

D30.8 **Definition of success and next phase.** A prehistoric world in which NPCs independently exploit the meaningful catalogue, run productive economies, cooperate, trade, compete and may exploit one another. The heuristic must be competent, not optimal. The next phase is neural intelligence and the graphical Unity world; not to be started on 5 Dec.

D30.9 **What D30 settled from the 4 Dec owner questions.** The carry-sized TAKE (question 2) is approved (D30.2). The compounding side question of R139 (question 1 (a)) and the ration side effect (question 12) are settled by the no-compounding rule in D30.2; the exact servings and the two ration input counts are lead rulings (R161) and stay provisional. WP1's "markets and physical exchange" is the ground for superseding the R130 market deferral (lead ruling, R159 onwards). The other 4 Dec questions stay open with their defaults (NEXT_RUN_PROMPT "State at hand-over (5 Dec)").
