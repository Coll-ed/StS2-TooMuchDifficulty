# StS2-TooMuchDifficulty ("This Is Hard Enough!") · Beta Port Branch

English | [中文](../README.md)

> ### Branch identity
> - **Upstream (original design & implementation, copyright held by the original author)**:
>   <https://github.com/bwnotfound/StS2-NotEnoughDifficulty>
> - **Tooling & collaboration**

- **DeepSeek** (DeepSeek Harness / deepseek-flash) — the **AI collaborator** on this port: reading and
  refactoring the code, turning assembly-IL analysis into reusable conclusions, tracking down the in-game issues
  (background ownership, roster drift, rest-site ordering, the self-recursion crash, …), and writing the
  repository documentation (this README, the 37-pitfall guide, the handover notes).
**This branch**: `beta-0.111-port` — a port + expansion branch **commissioned by the original author**
> - **Target environment**: StS2 **v0.113.1** (MegaDot / Godot 4.5.1) + **BaseLib 3.4.8** (since 2026-11-21; 3.4.7 during the v0.111.0 era)
> - **Ported by**: [@Coll-ed](https://github.com/Coll-ed); uses the upstream `LICENSE`

Turns the vanilla 3-act tower of *Slay the Spire 2* into a **5+1 act** run, with per-act control over
difficulty, maps and enemy pools. Works in single-player and co-op; in multiplayer the host's config is
broadcast to every player.

---

## 📊 Project size & delivery

| Item | Value |
|---|---|
| Code | **71 `.cs` files / 14,257 lines / 15 subdirectories** |
| Change surface | **73 `[HarmonyPatch]` declarations / 76 Prefix·Postfix methods**, covering **62 distinct game-side (type + member) targets**; ~**380 logging calls** |
| Localization | Full Chinese + English (every config field has a title and a description) |
| Build quality | `dotnet build --no-incremental` — **0 errors, 0 warnings** |
| Artifacts | `.dll + .pdb + .pck + .json`; the `.pck` is produced by our own `tools/MakePck` — **no Godot install needed** |
| Self-contained build | Game / BaseLib assemblies come from a local `_refs\` folder, NuGet from a local offline feed ⇒ **builds with zero network access** |

---

## 🔗 Compatibility: why it is a first-class requirement here

In a modded setup the fragile part of an "extra acts" mod is not the gameplay — it is **fighting other
mods over the same ground**. This branch treats compatibility as a hard requirement:

| The "quick" way | What breaks | What this branch does | Player-visible effect |
|---|---|---|---|
| Detect the layer by **act type** (`is Hive => 2`) | Act variants from other mods are not recognised ⇒ that act's double boss / scaling **silently does nothing** | Layer index is **derived from data** (`ModelDb.ActsByIndex` / `RunState.Acts` / `act.Index`) | This mod keeps working inside a whole-act modpack |
| Two mods both claim **act 4** | Last loaded wins, or a black screen | If act 4 is taken, this mod's acts **shift to acts 5 and 6** | Coexists with mods such as Act 4 Heart |
| Roster computed from "what is left" | It **changes as you fight**: nodes no longer match rooms, and in the worst case "one boss ends the run" | Roster is computed from the record **before entering the act**; "is this a boss room / may it end the act" is decided by **coordinate** | Stable for the whole act, consistent across save/load |
| Build a fresh background asset and force it | Overwrites another mod's hand-drawn arena | **Rewrite `parentAct`** so the other mod's own hooks run | Their carefully made scene still shows |
| Fight over map nodes / links / travelability | Chained conflicts with other map mods | Replace only our own nodes; chaining and travelability stay with vanilla `RecalculateTravelability` | Coexists with other map-editing mods |
| One failing patch takes everything down | A single incompatibility kills the mod | Every patch class has its own try/catch; failures only print `Patch class X failed (skipped)` | The game still starts in extreme setups |
| No idea what else is loaded | Debugging becomes guesswork | `ModCompat` runtime detection, yielding, and a startup **compatibility report** | You can see at a glance which mods sit on the same patch points |

**The heavy mods this was actually validated against:**

| Mod | Size / nature | What it stresses |
|---|---|---|
| **ActsFromThePast** (+ its dependency **RitsuLib**) | Brings all three *Slay the Spire 1* acts in: its own elites / bosses and **hand-drawn combat backgrounds**, with a >100 MB asset pack | Its acts, elites and bosses feed this mod's act 4/5 draws; its hand-drawn backgrounds are exactly why we ended up **rewriting `parentAct`** instead of building our own assets |
| **YUI Spire Expansion** / **YUI Card Expansion** | Large content expansions (cards, relics, events, bosses) | Many new bosses enter the act-5 plan and new elites enter the act-4 roster; coexists with its own config pages |
| **Act 4 Heart** | Directly **occupies act 4** | Exercises the "shift to acts 5 and 6" path (`Act4HeartAutoShift`) |
| Skin / card-art / localization packs (e.g. Orca skin, Ironclad card art) | Tens of MB of asset replacements | Confirms localization and official-settings injection are not disturbed by asset mods |

**Field case: two consecutive days of full clears inside a 57-mod pack**

> With the mods below (54 of them confirmed initialised in this machine's log) **plus this mod** enabled at the
> same time, the pack was **cleared successfully on two consecutive days, stable, with no errors**.
> This is not theoretical compatibility - it is a run that actually happened.

<details><summary>Expand: the mods enabled in this test (54)</summary>

- [咲夜 Mod] Touhou Sakuya Mod [Sts2TouhouSakuya] (v0.3.5) workshopId=3792102938
- Act 4 Heart [Act4Heart] (1.1.7) workshopId=3747537811
- Acts from the Past [ActsFromThePast] (1.0.5) workshopId=3746969593
- AnimeWaifuSilent (v1.4.3) workshopId=3748864970
- BaseLib (v3.4.7) workshopId=3737335127
- BetterAnimation2 (0.6.1) workshopId=3777276296
- BetterSovereignBlade (0.1.0) workshopId=3747579880
- BossSkin (0.0.4) workshopId=3795439955
- Bullet Time: As Depicted [BulletTimeAnime] (0.3.3) workshopId=3772619739
- CharacterSkinManager (v0.0.3+sts2.0.108.0.2)
- Classic Mode [ClassicMode] (0.1.20) workshopId=3749025602
- CVC-跨版本兼容补丁 [CrossVersionCompat] (v0.9.29) workshopId=3783150604
- Gluton's Ascensions [GlutonsAscensions] (v1.4.6) workshopId=3747530530
- HeartShake (0.1.0) workshopId=3799286717
- Higher Resolution Cards [HighResolutionCards] (v0.1.1) workshopId=3749618558
- Infinite Defect Orb Slots [InfiniteDefectOrbSlots] (v0.2.5) workshopId=3753669351
- Merchant2CuteII (v1.5.3) workshopId=3748331824
- Minty Spire 2 [MintySpire2] (v1.2.0) workshopId=3737336234
- More Upgrades [MoreUpgrades] (v1.1.0) workshopId=3747695713
- MoreCharacterFX (v0.0.1) workshopId=3747579486
- MoreDollRelics (0.8-beta) workshopId=3747525077
- Multiplayer Potion View [STS2-MultiPlayerPotionView] (0.3.3) workshopId=3747606792
- NecrobinderFemPortraits (v0.1.3) workshopId=3747767062
- necrobinderSkin (0.9.1) workshopId=3747597614
- neowSkin (0.0.1) workshopId=3747611326
- RedMist (0.1.0) workshopId=3748217244
- RelicCombo (0.11.4) workshopId=3755470556
- RitsuLib [STS2-RitsuLib] (0.5.20) workshopId=3747602295
- Show Player Hand Cards [STS2-ShowPlayerHandCards] (0.6.4) workshopId=3747606660
- silentSkin (0.7.1) workshopId=3747591649
- SovereignBladeFullArt (v0.0.2) workshopId=3747611023
- StS2 Clone Optimizer [Sts2CloneOptimizer] (v0.1.0) workshopId=3747573917
- STS2 Skin Manager [Sts2SkinManager] (0.27.4) workshopId=3747513223
- VoiceMod [voicemod] (1.13.0) workshopId=3780124701
- Voltaic: As Depicted [VoltaicAnime] (0.1.2) workshopId=3773873081
- Watcher (0.9.28) workshopId=3747526116
- YUICardExpansion (1.0.1) workshopId=3747562908
- YUICore (1.0.1) workshopId=3747562679
- YUISpireExpansion (1.0.1) workshopId=3747563416
- 储君卡图娘化 [RegentFemPortraits] (v1.0) workshopId=3747751411
- 弹幕尖塔 DanmakuSpire [DanmakuSpire] (v1.2.1) workshopId=3779807977
- 更多的假遗物 [Fake Merchant Expansion] (1.2.6) workshopId=3750281026
- 更好的角色遗物 [BetterCharacterRelics] (1.1.4) workshopId=3747717457
- 还不够难！(Not Enough Difficulty) [NotEnoughDifficulty] (1.0.1)
- 尖塔：琐事 [STS2_Things] (1.9.5) workshopId=3747607944
- 奖励附魔 [RewardEnchants] (0.3.0) workshopId=3779541807
- 卡牌融合 [CardFusion] (1.4.6) workshopId=3747615796
- 可重复附魔 [RepeatableEnchantments] (0.2.0) workshopId=3749669062
- 门扉Mod [DoormakerMod] (1.0.0) workshopId=3747565151
- 模组配置 ModConfig [BonModConfig] (0.1.6) workshopId=3749062616
- 能指任何人 [TargetAnyone] (0.4.0) workshopId=3768183266
- 万象辉星[RegentFX] [RegentFX] (0.5.1) workshopId=3747497501
- 向建筑师投掷药水 [ThrowPotionsAtArchitect] (1.4.1) workshopId=3785664177
- 招架弹反 [ParryMod] (0.5.2) workshopId=3747666429

</details>

> Only mod **names** are listed for compatibility validation; none of their assets are included or redistributed.
In one line: **the goal is not "works on my save", it is "does not make a mess inside someone else's modpack".**

---
## ✨ Core features

### 1. Act 4 · Elite gauntlet (rebuilt)

The act is "fight every base elite in the game once" — independent of what you skipped earlier.

- **Dynamic roster**: all base elites of the current version (from `GetAllBaseElites`, so the count follows the
  game version; **12** at the time of the port, beta v0.111.0: Overgrowth 3 +
  Underdocks 3 + Hive 3 + Glory 3), de-duplicated, in a fixed order (layer 1→3, pool order inside an act).
  **No number or act type is hardcoded** — act variants added by whole-act mods, and their elites, are picked
  up automatically.
- **Coordinate placement**: after the map is generated, the roster is pinned onto the combat rooms
  "nearest-to-start first" (BFS depth → column) as a `Dictionary<MapCoord, Encounter>`; when you enter a room
  the encounter is looked up by `RunState.CurrentMapCoord`.
  ⇒ **fully deterministic, duplicates impossible**, and save/load safe (the coordinate is the identity).
- **Adaptive depth**: depth is increased one step at a time until "combat rooms ≥ roster size"; surplus combat
  slots become rest sites, and if we are short, question marks become elites. The depth cap scales with the
  roster, so large content modpacks still fit.
- **Icons & compatibility**: every combat room in this act uses the elite icon, and their count equals the
  roster size exactly. The encounter hook only takes over when "this act is ours **and** the coordinate has a
  placement"; everything else falls through to vanilla.

### 2. Act 5 · Legend / Myth gauntlet

Two modes, switched by the `Act5Difficulty` config:

- **Trial**: Ancient Name → 2 random bosses → final boss (the one currently assigned), no rest sites.
- **Myth**: cycles through bosses "not defeated **before entering this act**", the layer-3 pick headlines as
  the final boss, and **rest sites = fights − 1** (one between every two fights).

Implementation notes:

- **Custom map node `Act5BossNode`** (derived from `NMapPoint`, not a reused vanilla node): its icon follows
  its own encounter (spine skeleton preferred, otherwise `*_icon.png` / `*_icon_outline.png`); clicking is
  gated on the raw state machine (`State == Travelable`, because vanilla's `IsTravelable` is short-circuited
  by debug travel). Focus / press / release, the vote container and the reticle are all re-implemented.
- **Straight-line map `Act5LinearMap`**: start (Ancient Name) → chain slots (disguised boss / rest site
  alternating) → `BossMapPoint` (final boss). The number of slots is generated dynamically and the row count
  adapts.
- **Disguised bosses**: boss icon and boss encounter, but **settled as a monster room** (monster-level
  rewards, does not end the act).
- **Ending gate**: only a fight **on the final-boss node** ends the act (`IsAtFinalBossNode`) — decoupled from
  the roster, so it can never drift.
- **Layout**: ≤3 slots straight / 4–6 forked (rest site centered) / ≥7 serpentine columns; the whole chain is
  scaled and centered so it never leaves the map.
- **Procedural effects**: boss icons are recoloured (Legend = black & gold, Myth = blood), plus a flowing
  light effect on the map veins.

### 3. Double bosses and synthetic map nodes

- **Per-act switches**: `Act1_DoubleBoss` … `Act4_DoubleBoss` (**all on by default**, matching the original mod's balanced setup).
- **Stable sampling**: the second boss is drawn from that act's own pool (first one excluded) using an
  **FNV-1a stable hash** — it never consumes the game's RNG, so host and client compute the same result and
  save/load is consistent.
- **Synthetic nodes**: a synthetic rest site (`InterBossHearth`, on by default) or shop (`InterBossShop`, off
  by default) can be inserted between the two bosses. The technique is "virtual coordinate + vanilla node
  factory + remove direct link + re-chain + redraw paths + recompute travelability", inspired by the workshop
  mod *Boss Gauntlet* (see the teardown notes below).
- **Ascension 10 fix**: N10's double boss is pinned back to **act 3**, so it cannot drift to the end of the
  act list after this mod extends the run.

### 4. Fully procedural visuals (no third-party assets)

- **Combat background redirect**: elite fights inside this mod's acts use "the act the enemy belongs to".
  Implemented by **rewriting `parentAct`**, so vanilla and **third-party background hooks keep working** — we
  do not stomp on another mod's custom arena.
- **Map vein recolouring**: the hue comes from that act's own map art (a saturation-weighted hue histogram
  peak, i.e. its "signature hue"), not from the near-black UI colour; stepping on a question mark / shop /
  treasure / rest site returns to the default purple. The recolouring lives in
  `ActModel.get_MapTopBg/MidBg/BotBg` (cache key includes the hue) and the vanilla re-bind is triggered when
  the layer changes.
- **Act 5 backdrops**: Legend = parchment with **per-run random** golden veins (derived from the run seed);
  Myth = blood-soaked (blood-coloured rim, dark red interior with veins, density driven by low-frequency
  noise).

### 5. Difficulty system

- **New formula** (replacing the upstream "three-stage multiplier chain"): HP
  `1 + ActFloor × 0.1 × Y/100`, damage `1 + ActFloor × 0.05 × X/100`; only applied when that act's extra
  scaling is enabled (`ActX_ExtraScaling`, on by default for acts 4/5).
- **Runtime HP patch**: besides setting HP at spawn, it also intercepts **in-combat max-HP changes**
  (TestSubject revival, ToughEgg hatching, centipede-style revival through `Heal`/`SetMaxHp`) so the
  multiplier cannot be bypassed.
- **Multi-mod aggregation**: pools are aggregated through `ModelDb.ActsByIndex`, so act variants from
  whole-act mods are included.

### 6. Multiplayer guarantees

- **Ack-based config sync**: host broadcasts the config → each client applies it and acks → **the host only
  starts once every client has acked**. Timeouts / failures refuse to start and show a popup instead of
  starting with mismatched configs. Both `StartRunLobby` and `LoadRunLobby` share this flow.
- **Deterministic hash fallback**: makes the `ModelDb` hash computation deterministic, removing handshake
  failures caused by differing mod environments (experimental).
- **Local-only switches**: e.g. the extra-speed multiplier is marked `[ConfigSyncIgnore]`, so every player can
  set their own.

### 7. Official settings screen injection

This mod's switches (e.g. "enable extra speed" / "speed multiplier") are injected into the **game's own
settings screen**, right next to the Fast Mode row: a vanilla row is cloned as a template, given a unique
name, and the vanilla row factory / router is patched to create and refresh it. The official UI, the BaseLib
config UI and the on-disk cfg stay in sync in all three directions.

### 8. Extra speed

Engine-level `TimeScale` acceleration that stacks multiplicatively with the game's built-in Fast Mode. Purely
local, so it does not affect multiplayer sync. Implemented as a static controller rather than a Node subclass,
so it cannot be destroyed with the scene.

### 9. Compatibility layer (a hard requirement here)

| Situation | Strategy |
|---|---|
| Another mod adds act variants | The layer index is **derived from data** (`ModelDb.ActsByIndex` / `RunState.Acts` / `act.Index`) — never hardcoded by type |
| Another mod occupies act 4 | This mod's two acts **shift to acts 5 and 6** and stay at the end of the list; `Act4HeartAutoShift` can disable it; the `Act4_*` / `Act5_*` switches still only control **our own** acts |
| Another mod adds elites / bosses | They enter the act-4 roster / act-5 plan automatically (through each act's own pool) |
| The roster would change as you fight | The roster is computed from the record **before entering the act** ⇒ constant for the whole act, save/load consistent |
| Another mod draws its own background | We only rewrite `parentAct`; the other mod's hooks run as usual — no takeover |
| Another mod changes the map / nodes | We only replace our own nodes; chaining and travelability stay with vanilla `RecalculateTravelability` |
| Another mod patches the same method | `ModCompat` detects it at runtime, yields, and prints a **compatibility report** at startup |
| Old saves | Class and field names are kept; defensive load guards rebuild lost mod-act data deterministically |

### 10. Engineering & tooling

Our own tools (in `tools/`):

- **`MakePck`** — generates the `.pck` programmatically (no Godot install).
- **`DumpIl`** — a **read-only assembly analyser** built on **Mono.Cecil**: it reads the type / method
  signatures and IL of locally installed assemblies to confirm how the game behaves (standard practice when
  developing mods). Every "how the game actually works" conclusion in this project came from it plus real
  logs, not from guessing.
- **`DumpApi` / `DumpStrings` / `FindRef` / `EnumProbe`** — type listings, string-table extraction, call-site
  search and enum probing; also read-only analysis, used to understand behaviour. No game code is produced or
  bundled.
- **`check-patch-targets.ps1`** — verifies that every Harmony patch target really exists in the target DLL, so
  patches cannot fail silently.

> **Compliance note**: the tools above are **read-only** (they read metadata/IL of locally installed
> assemblies) and are used to confirm behaviour and compatibility. This repository **does not contain, modify
> or redistribute** the game itself or any third-party mod's code or assets.

Discipline:

- **Per-class patch isolation** — every patch class runs in its own try/catch; a failure only prints
  `Patch class X failed (skipped)` and never takes the whole mod down.
- **Diagnostics first** — every patch entry logs unconditionally, so you can tell "not called / early return /
  threw" apart at a glance.

### 11. Documentation index

| Document | Content |
|---|---|
| `杀戮尖塔2-mod写作踩坑指南.md` | 37 real-world pitfalls + 12 chapters of methodology (Chinese) |
| `待办与交接-第三阶段.md` | Progress, TODOs, hard facts (handover entry point) |
| `BossGauntlet-合成节点法-拆解笔记.md` | Full teardown of inserting custom nodes into the map |
| `README-移植与构建.md` | Porting differences and offline build steps |

---

## 🎨 Per-act visuals & music: each act uses **the whole set from its own layer**

Rather than assembling a patchwork, every act takes its **map art / rest-site scene / combat background / BGM /
ambience** as one coherent set — and the combat background follows the enemy **fight by fight**:

| Act | Map art | Rest site / scenes | Combat background | BGM / ambience |
|---|---|---|---|---|
| **Acts 1–3** | Vanilla | Vanilla | Vanilla | Vanilla (this mod does not touch them) |
| **Act 4 (elite gauntlet)** | The map art of **this run's dominant source layer** (whichever layer has the most undefeated elites) | That layer's rest-site scene | **Per fight**, the assets of **the act the enemy belongs to** (the top boss included) | That layer's BGM; `AmbientSfx` also switches to that layer |
| **Act 5 (Legend / Myth)** | **Procedurally repainted**: Legend = Overgrowth art → parchment + per-run golden veins; Myth = Hive art → blood-soaked | The matching layer's rest-site scene | Each disguised boss uses **its own source act**; the final boss uses this act's theme | Ambience = act 3's set; every boss plays **its own `CustomBgm`** |

Two deliberate decisions about music (otherwise bosses drawn from other acts would be silent):

- **Load every bank**: acts 4/5 load **all three base layers' music banks** (not just "dominant layer + act 3"),
  because an encounter's own `BgmEvent` (e.g. `event:/music/act2_a2_v2`) lives in the bank of *its* act;
  a missing bank means `cannot find music path` and a **silent** fight.
- **Fallback**: if a boss's `CustomBgm` is still not in memory, `CustomActMissingBgmFallbackPatch` falls back to
  that act's track instead of letting the fight run in silence.
- Conversely, **all of this mod's own visuals are procedurally generated** (parchment / blood / vein recolouring /
  icon recolouring) — no third-party assets are added or redistributed.
## 🔍 Debug logging (the most underrated part)

### Principles

1. **One switch**: `General → Debug logging` (`DebugLogging`, off by default). When on, every decision the mod
   makes leaves a readable log line.
2. **Log first**: every patch entry logs unconditionally, so "was it even called?" is answered immediately.
3. **Logs are the evidence chain**: every internal-mechanism conclusion came from logs + IL; the debugging flow
   is "search by tag → inspect the decision inputs → locate the branch".
4. **Flood warning**: a normal run is tens of KB; if the log jumps to MBs, something is looping (we once
   captured **9.3 MB / 68,000 lines**, of which **42,629 lines** were the same three lines repeating in a
   self-recursion crash).

### Log tag reference

| Tag | Answers | Example |
|---|---|---|
| `[Act4] 精英落位` | Act-4 roster and order for this run | `[Act4] 精英落位: 12 个战斗房 ← 名单 12 个 \| 由下往上 = BYGONE_EFFIGY_ELITE → … → SOUL_NEXUS_ELITE` |
| `[Act4] 战斗房 (c,r) → 指定精英` | Which enemy is on a given cell | `[Act4] 战斗房 (3,5) → 指定精英 'PHROG_PARASITE_ELITE'` |
| `[Act4] 本场来源` | Which act the enemy belongs to | `[Act4] 本场来源 = 'X' → act 层 1 / 'Underdocks'（旅行色 180F24 / 招牌色相 258°）` |
| `[ActDepth]` | Depth solving and convergence | `[ActDepth] 收敛: 深度 8 rooms → 战斗房 15 ≥ 目标 12（逐格 0 轮）` |
| `[Act5] BOSS 编排` | Act-5 boss sequence and mode | `[Act5] BOSS 编排（极限）: 伪装=A → B → … → J \| 火堆间隔=True \| 最终BOSS='AEONGLASS_BOSS'` |
| `[Act5LinearMap] 建图` | Map skeleton parameters | `[Act5LinearMap] 建图: 网格 7x21 \| 链位 19（伪装BOSS 10 + 火堆 9） \| BOSS(3,20) = BossMapPoint` |
| `[Act5Mid] 巡检` | Per-slot travelability and state machine | `[Act5Mid] 巡检 (3,5) Monster: 前一个已走=True … State=Travelable→Travelable 可点=False` |
| `[Act5BossNode]` | Custom node lifecycle | `(3,1) 美术子树已搬入 \| size=(374,306) …` |
| `[Act5] 伪装BOSS` | Room-type rewrite | `[Act5] 'X' 不在最终BOSS节点 ⇒ 房间类型 Boss → Monster（按小怪结算）` |
| `[Act5] …不结束本幕` | Ending gate interception | `[Act5] 伪装BOSS 奖励界面「继续」→ 不结束本幕…` |
| `[背景折返]` | Combat-background ownership | `[背景折返] 'X'：parentAct Act4Model → 'TheBeyondAct'（自带背景=False）` |
| `[Theme]` / `[Stripe]` | Procedural textures and hue | `[Theme] 'Underdocks' 招牌色相 = 258°` / `[Stripe] 地图纹路 → 层 1，色相 258°` |
| `[DoubleBoss]` | Per-act layer detection | `[DoubleBoss] 本局 act 分层判定：1=Overgrowth(Index=0) \| 2=某模组Act2(Index=1)` |
| `[ActLayout]` | Act shift detection | `[ActLayout] 检测到第 4 幕已被 'X（HeartAct）' 占用 ⇒ 本模组自动顺延为第 5/6 幕` |
| `[Gauntlet]` / `[SynthHearth]` | Synthetic node injection | `[Gauntlet] 注入结果 = True` |
| `[MapGuard]` | Stuck-click interception | `[MapGuard] 忽略对「当前所在坐标」的点击 (3,1) —— 不投票` |
| `[ModCompat]` | Startup compatibility report | `[ModCompat] 关键 patch 点上的其它 mod：…` |
| `[Act4] 地图染色` | Why the map veins are tinted this way | `[Act4] 地图染色 ← 'X' 属于 Underdocks（层 1）色相 258°` |
| `[Act4] 地图校正` | Final ledger of depth / combat rooms / rest sites | `[Act4] 地图校正: 目标精英(名单)=12 \| 地图战斗房=14 \| 富余战斗位→火堆=2 \| 最终：战斗房=12` |
| `[Act4Probe]` | Seed-predictor state | `[Act4Probe] 房间数覆盖 patch 已装载（只装一次）` |
| `[Act5Mid] 布局形态 / 定位参照` | Chain layout, scaling and margins | `[Act5Mid] 布局形态=蛇形（4 栏/行 × 3 行）… \| 行距=567px 缩放=1.00 顶部留白=383px` |
| `[Act5Mid] 注入完成` | Cell contents and icon source | `[Act5Mid] 注入完成: 链位 19 \| (3,1) X [贴图] \| (3,3) Y [spine]` |
| `[Theme]` | Procedural textures and hue | `[Theme] 'Underdocks' 招牌色相 = 258°` / `BOSS 图标改色（传奇=黑金）` |
| `[Stripe]` | Map vein recolouring | `[Stripe] 地图纹路 → 层 1，色相 258°（重挂 3 张底图）` |
| `[N10DoubleBoss]` | Ascension-10 double-boss fix | `[N10DoubleBoss] …：清掉 N 个被误加的第二个 boss（act5 的保留不动）` |
| `[Gauntlet]` | Synthetic-node hand-over | `[Gauntlet] 建图前检查: act=… HasSecondBoss=…` / `注入结果 = True` |
| `[SynthHearth]` | Synthetic rest-site injection | `[SynthHearth] act3：N10 已接管双 boss，本 mod 不注入火堆` |
| `[Blueprint]` | Per-act build-window check | `[Blueprint] 第 N 层已构筑过，跳过` |
| `[MapPathsFix]` | Duplicate-key repair | `[MapPathsFix] 已清空 NMapScreen._paths（避免 DrawPaths 重复键崩溃）` |
| `[RunProgress]` | Enemy-ownership resolution | `[RunProgress] 'X' 有 3 个候选 act：Glory(默认) / … ⇒ 取 '…'` |
| `[BossInventory]` | Boss inventory dump | `[BossInventory] 当前层=… BossEncounter=… SecondBoss=…` |
| `[Settings]` / `[Slider]` | Settings-screen injection | `Settings injection: slider row 'MO_ExtraSpeedMultiplierRow' inserted at index 6` |
| `[ConfigSync]` | Multiplayer sync state machine | every step of broadcast / ack / timeout / refusing to start || `[PatchScope]` | Patch isolation | `Patch class X failed (skipped)` |

Sample lines are kept in the original Chinese (that is what the game actually prints).

### A complete evidence chain

A single fight can be reconstructed end-to-end from the log:

```text
[ActDepth]      收敛: 深度 8 rooms → 战斗房 15 ≥ 目标 12（逐格 0 轮）
[Act4] 地图校正: 目标精英(名单)=12 | 地图战斗房=14 | 富余战斗位→火堆=2 | 最终：战斗房=12
[Act4] 精英落位: 12 个战斗房 ← 名单 12 个 | 由下往上 = BYGONE_EFFIGY_ELITE → … → SOUL_NEXUS_ELITE
[Act4] 战斗房 (3,5) → 指定精英 'PHROG_PARASITE_ELITE'
[背景折返] 'PHROG_PARASITE_ELITE'：parentAct Act4Model → 'Overgrowth'（自带背景=False…）
[Act4] 本场来源 = 'PHROG_PARASITE_ELITE' → act 层 1 / 'Overgrowth'（旅行色 28231D / 招牌色相 38°）
[Stripe] 地图纹路 → 层 1，色相 38°（重挂 3 张底图）
```

⇒ From the log alone you can answer: who was chosen for this fight, why, why that background / colour, and
whether the map was recoloured as intended.

### Cases where the logs saved the day

1. **"Background lags one fight"** — the log showed the asset call happening *before* the source act was
   written ⇒ the real cause was "two call sites for background assets, the preload runs earlier", not a logic
   error.
2. **Self-recursion crash** — 9.3 MB of log with 42,629 repeated lines ⇒ located in 30 seconds as "an
   aggregator act picked itself as the source act".
3. **"One boss and straight to the Architect"** — scanning the whole assembly for the single caller of
   `SetLocalPlayerReady` plus a numeric mismatch in the log (room-type rewrite 96 times vs ending-gate
   interception 3 times) ⇒ located the "roster drift".
4. **"Myth rest sites disappeared"** — two log lines disagreed (`[Act5LinearMap]` vs `[Act5]`) ⇒ suspicion went
   straight to ordering (map built before the roster was finalised).
5. **"Modded act variant has no double boss"** — `[DoubleBoss]` prints the detected layer of every act ⇒
   instantly visible that the modded act was not detected at all, pointing at a hardcoded type table.

---

## 🛠️ Engineering highlights

- **Robust patching**: 73 `[HarmonyPatch]` declarations (76 Prefix/Postfix), all isolated per class, plus a target-existence check script.
- **Determinism first**: stable hashing for double-boss picks; the roster only depends on synced data
  (seed + record) so both ends compute the same result — no new random source.
- **Compatibility first**: layer and ownership decisions are all data-driven, and we shift acts instead of
  fighting over them; with third-party background hooks we cooperate rather than override.
- **Verifiable first**: every feature has a log tag, so users can verify it themselves.
- **Zero asset dependency**: all visuals are procedurally generated.
- **Own toolchain**: even the `.pck` packer is ours — no Godot editor required.

---

## ⚠️ Differences from upstream: removed / replaced in this branch

> These were trimmed or replaced **after talking to the original author** (to avoid maintaining two parallel
> implementations). The code has been deleted — only Godot `.uid` leftovers remain. They are **not** current
> features; please do not read this as missing functionality.

| Item | Handling |
|---|---|
| Map length / room density | Removed (`MapLengthPatch`, `MapDensityScalingPatch`, `SkipPruningForLongMapsPatch`) |
| Enemy removal list | Removed (`RemovalListPopup`) |
| Difficulty presets | Removed; only the X/Y factors and per-act switches remain |
| Desync diagnostic patch | Removed (`DesyncDiagnosticPatch`) |
| Act-5 early implementation | **Replaced** by this branch's `Act5/*` (custom node + straight-line map + two modes) |
| Early "map edge mist" overlay | Deleted (disabled on request, then removed: `Act5/ActMapOverlay.cs`) |
| `AvoidAdjacentEncounterDuplicate` / `EncounterDeduplicator` | Deleted (the new "fixed roster + coordinate placement" cannot repeat anyway) |

---

## 📦 Installation

### Requirements

- Slay the Spire 2 **v0.114.0** (this mod's patch surface is rewritten for 0.114; older builds are no longer supported)
- [BaseLib](https://github.com/Alchyr/BaseLib-StS2) **3.4.8** (required, must match the game version)

### Steps

1. Get `TooMuchDifficulty.dll` / `.pdb` / `.pck` / `.json`;
2. Copy them together into `<game>\mods\TooMuchDifficulty\`;
3. Start the game and enable the mod in the mod list.

Logs: `%APPDATA%\SlayTheSpire2\logs\godot.log`.

---

## 🔧 Building (offline, self-contained)

```powershell
# 1) Dependencies (not shipped with this repo)
#    <repo>\_refs\game\       <- sts2.dll / 0Harmony.dll / GodotSharp.dll / MonoMod.*.dll / sts2.*.json
#                                from the game's data_sts2_windows_x86_64 folder
#    <repo>\_refs\baselib\    <- BaseLib.dll
#    <repo>\_refs\nuget-feed\ <- the four Godot 4.5.1 nupkgs
# 2) Compile
dotnet build --no-incremental          # output -> .\dist\ (TooMuchDifficulty.dll / .pdb)
# 3) Pack the .pck (localization etc.; no Godot needed)
dotnet run --project tools\MakePck -- .\dist\TooMuchDifficulty.pck TooMuchDifficulty .\TooMuchDifficulty (Get-ChildItem .\TooMuchDifficulty\localization -Recurse -Filter *.json | % FullName)
```

> See [`README-移植与构建.md`](README-移植与构建.md) for the differences from the upstream build.

---

## ⚙️ Configuration overview

| Section | Content |
|---|---|
| General | Master switch, debug logging |
| Difficulty | Global HP / damage factor X/Y |
| ExtraScalingPerAct | Per-act extra scaling (on by default for acts 4/5) |
| ActComposition | Per-act double boss, hearth / shop between bosses, act-5 mode |
| Act4_EncWeights / EventWeights / BossWeights | Act-4 pool weight mixing |
| Act5Map | Whether act 5 uses the custom straight-line map |
| Dread | Dread mode: whether this mod's acts stack boss dominions (on by default) |
| Compat | Auto-shift when act 4 is taken; force source-act background over self-backed enemies |
| BehaviorToggles / Speed | Behaviour switches, extra speed |

> **Dread mode (new in 1.1.0)**: Act 4 carries the act boss's dominion in every combat room (both dominions when
> its double boss is on); Act 5 Trial carries all three bosses' dominions in every room, Extreme carries only each
> boss's own. Implemented with `ModHelper.SubscribeFor*StateHooks` + a `CreateRoom` seam, documented in
> [`DREAD-DESIGN.md`](DREAD-DESIGN.md).

---

## ⚠️ Known limitations

- This branch builds against a local `_refs\` folder and an offline NuGet feed; merging upstream may require
  switching the reference style back.
- Some fixes only apply to **newly generated maps** (an act already generated in an old save is not repaired,
  e.g. act-5 rest-site counts).
- This English README is a translation of the branch README; the upstream English README is older.
- Multiplayer has **no protocol-level backward compatibility** — everyone must upgrade together.
- With extreme mod combinations another mod may still lose data in the save/load chain (this mod adds
  defensive guards so it does not hard-crash).

---

## 📝 Version history

| Version / commit | Changes |
|---|---|
| `beta-0.111-port` | Ported to beta v0.111.0 + BaseLib 3.4.7; **act 4 rebuilt** as a fixed roster with coordinate placement; **act 5 rebuilt** (custom node class, straight-line map, Legend/Myth modes, rest sites = fights − 1, only the final boss ends the act); **combat background follows the enemy's own act** (by rewriting `parentAct`, third-party friendly); **map veins recoloured per source act** (hue taken from the act's own art); **multi-mod coexistence** (data-driven layer detection, auto-shift to acts 5/6 when act 4 is taken, double bosses for modded act variants); plus 11 classes of in-game issues found and fixed during the port |
| `d914963` | **Fixed: the synthetic rest site between the two bosses was not clickable** — the node lives **off-grid** (virtual row = boss row + 50), and vanilla `RecalculateTravelability` only walks the grid, so it never sees it: the node stayed `Untravelable` and `NMapPoint.OnRelease` rejected the click through `IsTravelable`. Now the node is forced to `Travelable` **while the player stands on the first boss node and the sequence is not finished**, and forced back to `Untravelable` otherwise |
| `183f3d0` | **Fixed: the room-entry transition (circle sweep + fade to black) for the synthetic rest site and the second boss** — we used to **take over `NMapScreen.TravelToMapCoord` entirely** (`return false` plus our own `EnterMapPointInternal` call), but the whole vanilla transition lives *inside that method* (`MapSplitVoteAnimation` sweep, selection VFX + `wipe_map` sfx, `RunManager.FadeOut`, path dots lighting up one by one, room entry, `FadeIn`), so the transition was removed along with it. We now **let vanilla run** and move the takeover down to `RunManager.EnterMapCoord`, which is the step that genuinely has to be rewritten (`State.Map.GetPoint(coord).PointType` returns null for off-grid coordinates) |
| `de8d11a` | **Engineering docs**: the pitfalls guide gains §3.22 ("before taking over a method, look at how much *staging* it wraps") and **chapter 13, Character skin mods** (the three approaches compared, pck layout, the full `skin.json` schema, the animation-name contract with a four-skeleton measured comparison, three real failures, the forensics toolchain, the fix pattern and a checklist) |
| `7d37378` | **Fixed: "no rest site between the two bosses" once Ascension100 was installed** — that mod hooks `NMapScreen.SetMap` with a **purely visual** patch (ascension 11 map flames, deferred by a frame), which tripped this mod's ModCompat rule "someone else patches this method ⇒ surrender": the `SetMap` postfix returned on its first line, so the **entire synthetic-hearth injection (visuals + connectivity) was skipped** (the double boss survived only because the `RunManager.GenerateMap` prefix fallback carries no surrender check). Seams are now split into **coexist vs surrender**: purely additive seams log the other owners and **keep running**, surrender logs are `Warn` (once per target) and key features log `Info` on success. The same pass **woke up three silently dead features**: ① the per-layer double-boss switches and the N10 pin-to-act-3 (`GenerateRooms` surrender → coexist, and the destructive "wipe every other act's second boss" narrowed to just the misplaced **last-act** one); ② the `Ambiguous match` on `CombatManager.AfterCreatureAdded` (overload without argument types ⇒ the whole patch class was **skipped on every launch**); ③ three **zero-call-site orphans** — act 5 vein shimmer/blood-light flow and per-floor cirrus style, plus act 4 map icon recolouring (the runtime shader also gained a compile self-check: if it does not compile, no material is attached). Guide updated with §8.6 (surrender vs coexist), §3.23 (the overload trap) and §0.5 (decomposition) |
| `ca96d86` | **Safety net: the second boss stays enterable even if you never visit the rest site** (no more soft-lock after the first boss) — vanilla `NMapScreen.RecalculateTravelability` handles the double boss in exactly one case: **the last visited coord must equal the first boss coord**, in which case it sets `_secondBossPointNode.State = Travelable` and then **returns**. Two holes follow: ① when skipping the rest site, any mismatch in the map / paths / ordering (another mod rebuilding the map, a failed injection, a save reload) leaves the second boss at `Untravelable`, so you cannot enter it; ② after visiting the rest site, the "last visited coord" is the rest site's **off-grid virtual coord**, so the special case does not apply and vanilla falls back to `MapTravel.GetTravelablePointsFrom(restSitePoint)` — designed for in-grid nodes and not guaranteed to return anything, so the second boss may be unclickable again. Fixed with a **three-layer, additive-only safety net**: `IsBetweenBosses` detects "the double-boss sequence is in progress" (current coord = first boss or any synthetic node) → after every travelability recalculation and on every map `Open`, the second boss is explicitly forced to `Travelable` → plus a **hard interception in the `NMapPoint.OnRelease` prefix** (its IL starts with `if (!IsTravelable) return;`), which re-forces the state at the very moment of the click |
| `f8bce3f` | **Fixed: entering the act-4 rest site froze the game** + **the difficulty multiplier was divided by 100 (monster HP barely moved)** — ① `RunManager.EnterMapPointInternal` **writes its `actFloor` argument into the run state** (IL: `IL_006F ldfld actFloor → IL_0074 callvirt RunState::set_ActFloor`), and synthetic rooms were passed the **off-grid virtual row** `coord.row + 1` (64–68 in practice), so one visit polluted `ActFloor` — which also feeds the difficulty formula and any other floor-based logic. Now it uses the vanilla-equivalent floor: the second boss node's row + 1. ② `SpeedMultiplierController` used to **claim `Engine.TimeScale` unconditionally every frame**, fighting any mod that does hit-stops (measured: HitStop, whose log fills with `[HitStop] detected TimeScale changed to 1.4, forcing back to 0`). Once a 0 sticks in the engine, `Tween` / `SceneTreeTimer` / `AnimationPlayer` — everything that drives the room-entry staging — stops dead, so the screen freezes. It now **never fights an active freeze** and only force-restores after a freeze has lasted more than 3 seconds. ③ The difficulty formula was **100× off** from its own configuration text (text: floor 10 → 10×0.1×Y = **+100%**; code: `1 + ActFloor×0.1×Y/100` → only **+1%**), so the `/100` is gone and the result is clamped to 100× |
| `e3ce085` | **Fixed: already-defeated bosses reappearing in act 5 (this mod's final act)** — Evidence from one run, spanning two logs: `Final act list (6): EXORDIUM#1 → HIVE#2 → **GLORY#3** → THE_ENDING#4 → mod ACT4#5 → mod ACT5#6`; act 3 (GLORY)'s boss was `DOORMAKER_BOSS` (defeated), and act 6's final boss was **`DOORMAKER_BOSS` again**. Root cause: the "Legend/考验" plan used `_finale = Act3FinalBoss(state)` — literally **the boss currently assigned to layer 3**, which the player already beat at the end of act 3, so the finale always repeated. The "Extreme" plan already drew from the *undefeated* layer-3 pool; the Legend plan was missing that rule. Fix: ① the Legend finale is now picked **from the undefeated layer-3 pool** (falling back to `Act3FinalBoss` only if the whole run has no fresh bosses left); ② `Unvisited`'s fallback no longer "rerolls the whole layer pool" (which re-drew fought bosses) but falls back to a **cross-layer, globally undefeated** pool; ③ a per-plan "already chosen" set (whole-act mods register the same boss in several layer pools, so per-layer dedup is not enough); ④ the Extreme sequencing loop gained a **hard step limit** (the old loop relied on an `anyLeft` break, so adding a "skip already-picked" branch could have spun forever and frozen the main thread) |
| `5c6e283` | **Fixed: the "second boss" fight was actually the first boss** (the second double-boss fight repeated the first) — Log evidence from one run, one session, no save reload: in act 4 the player beat `KNOWLEDGE_DEMON_BOSS`, entered the synthetic rest site (coord (53,63)), clicked the second boss node (3,13), and the log shows `Creating NCombatRoom … encounter=KNOWLEDGE_DEMON_BOSS` — **the same encounter again**. Root cause: vanilla `CreateRoom` resolves content as `model as EncounterModel ?? Act.PullNextEncounter(roomType)`, and `PullNextEncounter(Boss)` returns `RoomSet.NextBossEncounter` — **the single fixed boss of the act** (= the first boss). Vanilla's own double boss works because it goes through "beat first boss → rewards screen → proceed", which **passes `SecondBossEncounter` explicitly as the model**; this mod puts a rest site in between, so the player reaches the second boss by **clicking a map node**. Fix: ① new `SecondBossEncounterPatch` (`ActModel.PullNextEncounter` prefix: when the coord being entered is this layer's second boss node, return that layer's `SecondBossEncounter` — **changes only the content, never the flow**); ② the `RunManager.EnterMapCoord` prefix records the coord being entered; ③ a pre-map **invariant guard** that swaps in another boss whenever "second boss == first boss" is detected |
| `1336e73` | **Fixed: act 4's "monster hidden behind a `?` node" used the wrong background (default Glory)** + **difficulty scaling is now observable in the log** — ① the background redirect was gated to **elites only** (a narrowing made earlier to stop this act's own boss scenes being replaced), which meant plain monsters were let through and kept `parentAct` = this act, i.e. its default (Glory) artwork. User report: *"act 4, a `?` node hides a monster and the background is not its own act's but the default Glory one"* (the save confirms the fight was `EVENT.…DOODLE_CASTLE` → `…DOODLE_WARRIORS_NORMAL/monster`). Now `IsSourceActFight()`: **every non-boss fight follows its source act** (monsters and elites alike; boss rooms keep this act's own scene — that red line is unchanged; act 5's disguised bosses are Monster rooms and were always meant to use their own act's scene/BGM). ② The difficulty chain used to be silent (players could only guess from monster HP), so a new run now logs `[难度] 本局强化开关: act1=… act4(本模组第1幕)=… 血量系数Y=…`, and each combat logs either `[难度] 血量强化已应用：… ⇒ 血量 ×1.60` or `[难度] 本场**不缩放**血量：…（强化开关=**关**）` (deduplicated per act/floor) — which immediately separates "the switch is off (or the settings UI did not save)" from "the switch is on but nothing happens" |
| `ab73743` | **Fixed: the double-boss hearth "disappeared again"** (user: *"the double-boss hearth disappeared again"* — it was **act 1**) — three identical exceptions in the log: `InvalidOperationException: Map point child with coord MapCoord (53, 67) is not in the map point dictionary!`, with the stack `NMapScreen.DrawPaths_Patch1` ← `NMapScreen.SetMap_Patch5` ← **`STS2_Things.Map.NCrossroadLayer.<OnChanged>`**; in the same run `[SynthHearth]` reported **twice** that it had injected the node at (53,67) ⇒ **the injection worked; a second `SetMap` threw it away**. Root cause: the newly installed whole-act mod `STS2_Things` has a "crossroad layer" that calls `SetMap` **again** within the same act; the vanilla rebuild replaces `_mapPointDictionary` with the new map's points while our node from the previous round is still sitting in the `_points` container ⇒ vanilla `DrawPaths` fails its dictionary lookup and throws ⇒ **the whole `SetMap` aborts** ⇒ neither the hearth nor the two path segments get drawn. Fix (only the hearth's own bookkeeping): ① a `ConditionalWeakTable<NMapScreen, List<InjectedNode>>` record plus `CleanupInjected`, called from a `SetMap` **prefix** (`Priority.First`) to detach last round's visual nodes, drop only the dictionary entries that are genuinely ours and clear the related `_paths`, with the postfix re-injecting afterwards (clean → vanilla rebuild → re-inject, as a pair); ② chaining now happens **once per `ActMap` instance**, removing the "ghost synthetic point". Verified: build **0 errors / 0 warnings** (offline `_refs` rebuilt from the game's own assemblies, the workshop BaseLib and the four Godot 4.5.1 packages cached locally); a clean worktree reproduces HEAD's artifact at **byte-identical size** to the installed dll (259,072 B); the newly installed dll (262,144 B) matches `dist` by hash; the previous three files are backed up under `杀戮尖塔2mod开发\_backup\NED-before-hearth-cleanup-20261012-2234\`. ⚠️ **Not yet verified in-game** (restart the game: act 1's map should show the hearth between the two bosses, and the log should no longer contain `is not in the map point dictionary`) |
| `576b557` | **Fix (v2): the double-boss hearth "disappearing again"** — v1 (`ab73743`) **did not fix it** (proven by the 10-14 log: the same exception still occurs, and the installed dll's hash matches my build ⇒ the new version really was running). The key insight: vanilla `DrawPaths` walks a point's **data children** and looks each child's coord up in `_mapPointDictionary` to find its visual node — and we leave **two** things behind (the visual node in `_points` *and* the synthetic `MapPoint` in the `ActMap` data chain). v1 detached only the first one, so the data child survived while its dictionary entry was removed ⇒ **the exception became deterministic**. v2 makes `CleanupInjected` detach the whole batch: ① visual nodes ② only the dictionary entries that are genuinely ours ③ the related `_paths` ④ **the data chain** (逐条 `MapPoint.RemoveChildPoint` for every parent→child link we added; only after that is the map removed from `ChainedMaps`, which the injection side consults before re-chaining). Whenever something really gets undone it logs at **Info** level — `[SynthHearth] SetMap 前撤销上一轮合成内容：视觉 N / 字典 N / 连线 N / 数据链 N` — so it can be checked in-game. Verified: build **0 errors / 0 warnings**; API facts taken from the game assembly itself (`tools/DumpApi` dump: `MapPoint : System.Object`, with public `AddChildPoint` / `RemoveChildPoint` / `Children`); an **offline behavioural probe using the game's real `MapPoint` passes 12/12**, and it also proved that `Children` uses **reference equality** (same coord, different instance ⇒ no match), so un-linking must use the very instances recorded at injection time — which is what the implementation does. ⚠️ **Still not verified in-game** (after a restart, act 1's map should show the hearth and that Info line should appear) |
| `d0273bf` | **Diagnostics hardened: hearth skip reasons are now visible by default + a "map is missing its second boss point" sentinel** (new user report: *when starting a **second run in the same process** (lose, immediately start another) the act-1 hearth is **completely invisible**, and quitting + relaunching fixes it; there is no leftover from the previous run on the map*) — the 10-14 20:30 log (4 runs in one process) shows that **every** run logged "已在第 1 层注入 1 个合成节点" for act 1 with **zero** dictionary-lookup exceptions ⇒ so the node **is** injected; the most likely story is that the map is swapped/rebuilt afterwards and the rebuilt map has **no second boss point**, so that round is skipped (the skip reasons used to be DebugLog-only, i.e. invisible, which is why this could not be pinned down). This build therefore **only adds observability, no behaviour change**: ① the four skip reasons in `InjectVisuals` (unknown layer / act 3 taken over by N10 / act 5 boss-rush act / **the map has no second boss point**) were raised from DebugLog to **Info**, the last one also printing `act.HasSecondBoss` and `secondEncounter` for contrast; ② after a successful injection an extra Info line reports the container's child count, whether the node is visible in the tree, whether the screen itself is visible and the screen instance id ⇒ separating "never attached to the container" from "attached to an invisible screen instance"; ③ `NMapScreenSetMapPostfix` gained a sentinel that logs a **Warn** when the act **has** a second boss but the map passed to `SetMap` has **no** second boss point (= direct evidence that another mod rebuilt the map and dropped it). Verified: build **0 errors / 0 warnings**; installed dll 264,704 B matching `dist` by hash; previous version backed up under `杀戮尖塔2mod开发\_backup\NED-before-hearth-diag-20261015-0009\` |
| `ff28d61` | **Fixed: difficulty scaling now applies to *every* act (new master switch, on by default) + a missing act music bank no longer silences the whole run** — the user reported twice that "increasing floors does not raise HP or damage" and "acts 4 and 5 are basically all vanilla HP/damage". The 10-14 20:30 log (4 runs in one process) proves: ① **this mod's acts were already scaling** (`[难度] 血量强化已应用：act=5（配置槽位 4）ActFloor=2 ⇒ ×1.20` → ×1.30 → ×1.50 → ×2.10 → ×2.40 → ×2.50; act 6 / slot 5 likewise up to ×2.30); ② but **act 4 was skipped entirely**: `[难度] 本场**不缩放**血量：act=4（配置槽位 -1，强化开关=**关**）` — the player's 4th act is **another mod's act** (THE_ENDING / Act4Heart), `ActLayout.ConfigLayerOf` cannot classify it and returns -1, and the old rule was "unrecognised ⇒ do not scale" ⇒ the first four acts felt untouched; ③ the per-layer defaults ("1-3 off, 4-5 on") conflict with the expectation that "higher floors are harder". Fix: a new master switch `ExtraScaling_All` (default **true**, `[ConfigSection("Difficulty")]`) — when on, **any act** scales (no need to recognise it); turn it off to fall back to the per-layer switches. The decision was funnelled into one place, `RunProgress.IsScalingActiveFor(configLayer)`, and the damage side gained a visible log line (`[难度] 攻击强化已应用：… ⇒ 攻击 ×1.xx`) because previously only HP was observable. A **new key** was used rather than changing the old defaults, since existing cfg files already contain the old defaults and would not pick up a changed default (a new key is filled in with its default on load). Music side: the log shows `music bank not found: res://banks/desktop/Act4Heart/Act4Heart.bank` ×3 → `[ERROR] Act music bank failed to load after 3 attempts; music will not follow combat state.` ⇒ **Act4Heart does not ship that bank**, vanilla gives up and disables music-following **for the whole run**, so acts 4 *and* 5 go silent (one root cause, two symptoms). Fix: new `ActBankMissingFallbackPatch` (prefix on the private `NRunMusicController.LoadActBank(bankPath, verifyEvent)`): if `Godot.FileAccess.FileExists` is false, swap in a guaranteed-existing base-act (bank ↔ matching event) pair taken from `RunProgress.GetRepresentativeAct(1..3)`'s `MusicBankPaths` / `BgMusicOptions` (index-paired, the same convention as vanilla `ResolveMusic`; **no paths hardcoded**) ⇒ music keeps following the run (the tune becomes a base-act one; Act4Heart's own music still requires that mod to ship its bank). Verified: build **0 errors / 0 warnings**; the `LoadActBank(String bankPath, String verifyEvent)` name and signature come from the game assembly dump; installed dll 266,752 B matching `dist` by hash; backup under `_backup\NED-before-scaling-music-20261016-1717\`. ⚠️ Not yet verified in-game (restart required) |
| `1bd9a89` + `f71d86b` | **Correction (reverting my own over-reach): the "enable for all acts" master switch is gone, and the per-act switches are back to exactly what the player configured** — ① the master switch I added defaulted to `true` and therefore **overrode the per-act settings the player had already made** (user: *"I had already configured it per act — what is this 'enable all' supposed to mean?"*), which made act 1 scale with floor (*"act 1 is brutally hard"*); ② I then changed unrecognised acts to use their *real* layer, which applied the player's `Act4_ExtraScaling` to **another mod's 4th act** (`THE_ENDING`) — the user rejected that too: *"don't scale another mod's act 4; act 4/5 refer specifically to our mod"*. **Final semantics** (now documented in the code to prevent regressions): `act1/2/3` = the three base acts; **`act4/act5` = this mod's own two acts** (even when another mod pushes them to the 5th/6th slot — decided via `ActLayout.ConfigLayerOf`'s config slot, not the absolute layer); **unrecognised acts (another mod's whole act) are never scaled**. The stray `ExtraScaling_All` line was also removed from the player's cfg (the cfg is preserved in the backup). Verified: build **0 errors / 0 warnings**; `grep ExtraScaling_All` returns nothing; installed dll 266,240 B matching `dist` by hash; backups under `_backup\NED-before-remove-allswitch-20261016-1744\` (includes the player's cfg) and `_backup\NED-before-slot-only-20261016-1745\` |
| `333402a` | **Three field reports: progressive lag / already-fought elites repeating in the elite trial / no music in this mod's acts** — ① **Progressive lag**: the log shows `[Act4] 主导来源层 = act2（未打精英分布 …）` printed hundreds of times in a row ⇒ `RunProgress.GetDominantEliteSourceAct` is read **every frame** by `Act4Model`'s act properties (map background / rest-site background / BGM / ambience) and each call runs `GetUnvisitedElites`, which scans the **entire history** ⇒ the longer the run, the slower. Fix: cache by (act, TotalFloor), recompute only on act change or a new room, and clear the cache on a new run (`InvalidateDominantCache`). ② **Repeated elites**: `Act4ElitePlan.Roster()` was hard-wired to "all base elites (12), regardless of whether they were fought", so elites beaten in acts 1-3 showed up again in act 4. Fix: take only the **not-yet-fought** elites (unvisited set ∩ the deterministic order of `GetAllBaseElites`), falling back to the full list with a Warn only when everything has been fought; `TargetCount` shrinks with the roster so no extra rooms fall back to vanilla random picks. ③ **Music**: the previous `ff28d61` bank-substitution fallback proved ineffective (it swapped the bank but not the track, and the substituted base-act bank was rejected by the engine three times) ⇒ **bank substitution removed**; instead the failure state is no longer allowed to survive into the next act: vanilla stores the failed track in the private `_failedTrack` field and stops following combat state **for the whole run**, so it is now cleared on every map build (act change) via `ActMusicRecovery.ClearFailedTrack` hooked on the `NMapScreen.SetMap` postfix, letting the next act retry its own bank ⇒ this mod's act4/act5 music comes back (an act whose bank is genuinely missing stays silent). Verified: build **0 errors / 0 warnings**; the `NRunMusicController.Instance` / `_failedTrack` names come from the game assembly dump; installed dll 266,752 B matching `dist` by hash; backup under `_backup\NED-before-lag-elite-music-20261019-2012\`. ⚠️ Not yet verified in-game |
| `6c0019c` | **Fix (user-specified semantics): difficulty multipliers now use the *cumulative* floor count (`TotalFloor`)** — the user found: *"the elite & boss trial starts counting from the act's own floors … at the opening boss of act 4 it is still vanilla strength, because the counter says I climbed 0 floors — it counts per act instead of reading the global climb"*. Root cause: `GetHpMultiplier` / `GetDmgMultiplier` read `RunState.ActFloor` (**floors within the current act**, restarting at 1 each act) ⇒ this mod's act4/act5 trial always opened at "floor 0-1" = vanilla strength. Fix (the user picked "read the global total directly" out of three options): use `RunState.TotalFloor` (`Int32`, public — confirmed in the API dump) ⇒ strength is continuous across acts and only ever increases; logs now print `总层数=…（幕内 …）` and the startup line plus the config docs document the new formula. **Numeric consequence** (Y=X=1, ~17 floors per act): act 1 floor 10 ≈ ×2.0/×1.5; act 2 opening (total 18) ≈ ×2.8/×1.9; act 3 opening (total 35) ≈ ×4.5/×2.75; **act 4 opening (total 51) ≈ ×6.1/×3.6**; act 6 opening (total ~68) ≈ ×7.8/×4.4 — if that is too brutal, lower `HpScaleFactor`/`DmgScaleFactor` to 0.2-0.3 (act 4 opening ≈ ×2.0-2.5) or switch the layer off. Verified: build **0 errors / 0 warnings**; installed dll 266,752 B matching `dist` by hash; backup `_backup\NED-before-globalfloor-20261019-2029\`. ⚠️ Not yet verified in-game (after a restart the log should show `总层数=51（幕内 2）`) |
| `v1.0.2` | **Adapted to game v0.113.1** (user reports: *"the campfire/shop between the two bosses is gone"*, *"the first two icons of act 5 all turned into monster rooms — the self-injection failed"*) — both symptoms share one root cause: v0.113.1 **deleted `NMerchantRoom.HideScreen(NButton)` and folded it into `OnProceedButtonReleased`**, and Harmony processes patches **per class**, so that single dead target made the whole `BossGauntletStylePatches` class (14 hooks: new-run init, pre-map second boss, `SetMap` cleanup+injection, travelability, click guard, room entry, save load, multiplayer votes, campfire/shop exit) **be skipped entirely**: no campfire/shop injected between the two act-4 bosses, and act 5's disguised boss nodes were never substituted, so the native `PointType.Monster` rendering showed plain monster rooms. Fixes: ① the shop-exit hook now targets `OnProceedButtonReleased`, with a `MerchantFtueCheck()` guard so the first-visit tutorial dialog (which returns early, i.e. the player has *not* left the shop) does not advance the synthetic-room sequence; ② the 14 hooks were **split into 4 `[HarmonyPatch]` classes** (`BossGauntletRunPatches` / `BossGauntletMapScreenPatches` / `BossGauntletTravelPatches` / `SyntheticRoomExitPatches`), so one dead target can only disable one class and the log names it; ③ `MultiplayerScalingModel` moved from `...Models.Singleton` to `...Models` (not hit in single player, but act 4/5 in co-op would throw `ArgumentOutOfRangeException`); ④ `RunManager.ProceedFromTerminalRewardsScreen` split into `void` + `Async` (the return-to-map path after an act-5 disguised boss uses the void one). Build side: offline `_refs` bumped to v0.113.1 / BaseLib 3.4.8; `tools/check-patch-targets.ps1` is now parameterised and no longer mis-resolves fully-qualified type names, writing `docs/patch-target-check.csv`. Verified: build **0 errors / 0 warnings**; **62 patch targets, 0 missing**; every reflected private member (`_points`, `_mapPointDictionary`, `_paths`, `_bossPointNode`, `_secondBossPointNode`, `_startingPointNode`, `MapPoint.coord`, `NRunMusicController._failedTrack`, …) confirmed present in the new dll. Also: the speed controller now **reports how long each time-freeze actually lasted** (Warn above 500 ms) and its "the freezing party never restored" takeover was tightened from 3 s to 1.5 s — this quantifies the reported "the death animation freezes forever"; forensics: in v0.113.1 **only third-party mods** write `Engine.TimeScale` (MeleeAttack's `HitStop`/`MurderEffect`/`AttackZoomEffect`, Watcher's cinematic stop), the base game never does except a debug command, and this mod only steps aside while someone else holds it near zero. ⚠️ **Not yet verified in-game** (restart needed: a campfire/shop should sit between the two act-4 bosses, and act 5's first two nodes should be disguised boss icons rather than monster rooms) |
| `v1.0.3` | **Fix: the run could not start in single-player with an AI teammate (or any peer without this mod)** — the user's screenshot showed `Mod 版本不兼容 / 主机版本：1.0.2`. The log proves it: after the host broadcast its config, the ack timed out (`timeout waiting for ack from clients [2712313857]`, and that id belongs to `AiTeammate`'s bot), while the old code **blocked the run** and blamed an outdated mod version. Two problems: ① no ack merely means "not participating in sync" (AI teammate / mod not installed / different version all look the same), and ② blocking an entire run for a member that will never answer is a bad trade. Now: on timeout we only log a Warn and **start the run anyway** (that player keeps its own config instead of the host's), and the ack timeout drops from 3 s to 1.5 s; the modal popup that froze the lobby (`ShowIncompatibilityPopup`) is deleted rather than left as dead code. Verified: build **0 errors / 0 warnings**; the previous build was confirmed in-game to load as `Loading NotEnoughDifficulty 1.0.2` with **0** `Patch class ... failed`. |
| `v1.0.6` | **Fix: the act where you hold the "Golden Compass" relic had no second boss / campfire** (user report: "the act-2 map that another mod modifies does not get the double boss and the campfire/shop injected") — the log proves it is **not** another mod but the base-game relic `GoldenCompass`: its `ModifyGeneratedMap` swaps that act's map for `GoldenPathActMap` (`newobj GoldenPathActMap::.ctor(IRunState)` — the ctor takes only the run state), and that native map type has **no `hasSecondBoss` and never overrides `SecondBossMapPoint`** (it inherits `ActMap`'s default, always null) ⇒ a second boss cannot exist in its data structure, so our injection could only skip by design. Fix: new `GoldenPathDoubleBossPatch` (postfix) — when that act genuinely wants a second boss, return the original map (`StandardActMap`, which carries the second-boss point), restoring the double boss and the synthetic campfire/shop; acts that do not need one keep the relic untouched. The trade-off is logged as a Warn, not hidden: that act loses the "golden path" fixed route. Verified: build **0 errors / 0 warnings**; **64 patch targets, 0 missing, 0 ambiguous**; installed 253,440 B matching `dist` by hash. ⚠️ Not yet verified in-game (with the relic, the act that has a second boss should now show two boss icons). |
| `v1.0.7` | **Fix (different approach): every map can carry a second boss point — the Golden Compass no longer has to be sacrificed** — 1.0.6's approach was "if this act wants a second boss, hand back the standard map instead of the compass's", which cost the golden route **and did nothing for save-restored `SavedActMap`s** (user test: `SetMap: map=SavedActMap secondBoss=无` — the compass hook never ran that session). Now we **synthesise the point**: the `ActMap.SecondBossMapPoint` getter (base class + `StandardActMap` + `SavedActMap`, three sites because it is virtual and virtual calls never fall back to the base) returns a virtual point at the **native formula** `(columnCount/2, rowCount+1)` — linked into `BossMapPoint.Children` — whenever that act has a second boss and the map itself returns null. Feasibility is grounded in native IL: ① the native second-boss point is already outside the grid; ② `ActMap.GetPoint(col,row)` **checks BossMapPoint / SecondBossMapPoint before the grid**, so a virtual coord resolves and native room entry does not break; ③ `SerializableActMap.SecondBossPoint` exists, so the next save carries it (self-healing). **1.0.6's `GoldenPathDoubleBossPatch` was deleted** — the relic keeps working, the double boss comes back. Verified: build 0 errors / 0 warnings; installed 253,952 B matching `dist` by hash. ⚠️ Not yet verified in-game (after a restart and loading the save, the log should show "这张地图（SavedActMap）没有第二个 BOSS 点…补一个虚拟点" plus two boss icons and a campfire between them in act 2). |
| `v1.0.8` | **Fix: "sequence scrambled after a restart / the second boss can be fought twice"** — user report: the first entry into act 4 crashes at the campfire; after restarting it "jumps straight into the second boss fight → campfire → fights the second boss again → then reaches act 5". Log check: the crash is in the **02:37 file (12,927 lines, no clean shutdown)** — a build *before* 1.0.5, dying right after `Preloading 'RestSite Room'`; every log after 1.0.5 ends cleanly and the newest session prints `RestSiteCharacter: _Ready 结束`, so that crash point is gone. The scrambling mechanism: the synthetic-room sequence lives **only in memory** (`_pendingRoomCount/_pendingStep`, lost on restart), and the "let it be travelable" rule only looked at *where the player currently stands* — after beating the second boss and returning from the reward screen the current coord is still the synthetic/second-boss coord ⇒ the node got promoted to `Travelable` again ⇒ a second fight was possible. Fix: before promoting, require `!state.VisitedMapCoords.Contains(secondBossCoord)` (the base game calls `AddVisitedMapCoord` before creating the room — IL-verified) so a beaten boss is never offered again; plus a new Info-level load breadcrumb (current coord / visited count / whether visited / in-memory step). Verified: build 0 errors / 0 warnings; installed 254,976 B matching `dist` by hash. ⚠️ Not yet verified in-game. |
| `v1.0.11` | **Fix: starting a Dread run immediately pops an "internal error"** — message verbatim `InvalidOperationException: Map point child with coord (53, 67) is not in the map point dictionary!`, stack: `NMapScreen.DrawPaths_Patch1` ← `SetMap` ← `OnMapChanged` ← `RunManager.GenerateMap` ← `EnterAct` ← `NGame.StartRun` ← `NDreadScreen.StartNewSingleplayerRun`. It was our own ordering bug: to make `ActMap.GetPoint(coord)` resolve the synthetic rooms, 1.0.9 put "build the points" and "link them into the data chain" in the same `EnsureDataPoints` — and that method is called by the `GetPoint` fallback postfix, i.e. **during map generation**, when the map screen still has no visual nodes at all. A data-chain child with no `_mapPointDictionary` entry makes `SetMap`'s `DrawPaths` throw. Fix: split the responsibilities — `EnsureDataPoints` **only builds the point table and never links**; new `LinkChain` runs only after every visual node is registered in `_mapPointDictionary`, verifies each dict entry first (if one is missing the whole batch is not linked, with a warning), and records every added link in `InjectedBatch.Links` so the next `SetMap` can undo it. Verified: build 0 warnings / 0 errors; 69 patch targets, 0 missing, 0 ambiguous; installed 274,944 B matching `dist` by hash. ⚠️ Not yet verified in-game; Speed mode is intentionally **not** adapted, as requested. |
| `v1.0.10` | **Fix: choosing "Smith" in the campfire and confirming the upgrade crashed (the same native call, second call site)** — 1.0.9 stopped the crash on **entering** the campfire (verified in-game: the log shows `[音乐守卫] Act4Model 篝火 · UpdateTrack(进火堆)`, the room opens, the options are clickable), but confirming an upgrade crashed again. Second stack obtained: `NRunMusicController.TriggerCampfireGoingOut_Patch2` ← `NRestSiteRoom.ExtinguishFireIfAble()` ← `AfterSelectingOptionAsync` ← `SmithRestSiteOption.OnSelect` ← `NDeckUpgradeSelectScreen.ConfirmSelection` — **the same `godot_icall_2_875`, the same death (0xc0000005)**. Evidence was obtained by dumping the whole `NRunMusicController` method→callback map: the class calls `_updateCampfireAmbienceCallback` in exactly **two** places — `UpdateTrack(RoomType)` (0 = on) and `TriggerCampfireGoingOut()` (1 = fade out) — while the other seven callbacks (`_updateGlobalParameterCallback` / `_updateMusicCallback` / `_updateAmbienceCallback` / `_stopMusic` / `_stopAmbience` / `_updateCustomTrack` / `_updateMusicParameterCallback`) never take this path, and act4 combat rooms, ambience and room exits all work ⇒ only this one callback is broken. Fix: the guard is split into two patch classes (`ActRestSiteMusicTrackGuardPatch` / `ActRestSiteMusicGoingOutGuardPatch`, so one dead target cannot take the other down), both keyed on "this mod's act4/act5 **and** the current room is a rest site", skipping that one native statement and logging the `_proxy` state. Tradeoff: that campfire has no ambience fade in/out (act4 has no bank, so there is no music there anyway). Verified: build 0 warnings / 0 errors; **69 patch targets, 0 missing, 0 ambiguous**; installed 274,432 B matching `dist` by hash. ⚠️ Not yet verified in-game. |
| `v1.0.9` | **Fix: the act4/act5 campfire room-entry crash (localised only after getting the real crash stack)** — until now we only had "the log stops", no stack, so two rounds of guessing were wrong. This time it came from the **Windows event log**: `.NET Runtime` 1026 "process terminated due to an unhandled exception" plus `Application Error` 1000 with exception code **0xc0000005 (access violation, coreclr.dll)**, stack verbatim: `NRunMusicController.UpdateTrack_Patch1(NRunMusicController, RoomType)` → `GodotObject.Call_Patch1` → `godot_icall_2_875` → dead. So the campfire room **was already up** (our `_Ready 结束` forensic line and the `YUIEXTRA` rest-site hook had both run); what dies is the music/ambience switch inside the last step of entry, `RunManager.EnterRoomInternal`. Localisation: `UpdateTrack(RoomType)` contains exactly two `GodotObject.Call` sites (IL verified) — one is `UpdateTrack("Progress", …)` (**runs for every room**; act4 boss/elite/monster rooms all enter fine ⇒ this one is OK), the other is `if (CurrentRoom is RestSiteRoom) _proxy.Call(campfireAmbience)` (**only rest sites run it**, and only rest sites crash). Corroboration: `res://banks/desktop/Act4Heart/Act4Heart.bank` fails to load on this machine (local log `Act music bank failed to load after 3 attempts`), so the proxy is handed an empty campfire event. Fix (narrowest surface): new `ActRestSiteMusicGuardPatch` skips that whole block only when "the current act is this mod's act4/act5 **and** the current room is a rest site", and logs one line with the `_proxy` state; every other act and room type is untouched. **Cannot** be caught with try/catch — an access violation kills the process and managed try cannot intercept it, so the call simply must not be made. Tradeoff: that one campfire loses its "campfire ambience switch" (act4 has no bank, so there is no music there anyway). The same version also made the map data consistent: `SyntheticHearth.EnsureDataPoints` gives every synthetic room a **real `MapPoint`** linked into `Boss → synth → second boss`, and `SyntheticPointResolvePatch` lets `ActMap.GetPoint` resolve it (on load the current coord no longer falls back to the boss room). Verified: build 0 errors / 0 warnings; **68 patch targets, 0 missing, 0 ambiguous**; installed 273,408 B matching `dist` by hash. ⚠️ Not yet verified in-game; one observation is still unexplained — why the first entry crashes while a re-entry after restart works (the guard stops the call in both cases). |

---

## 🙏 Credits

**The original**

- **[bwnotfound](https://github.com/bwnotfound)** — the **design and the entire original implementation** of
  this mod. This branch is a beta port **commissioned by him**; **the copyright is his**, and releases /
  distribution should go through the upstream repository.

**Extension layer & tools**

- [Alchyr](https://github.com/Alchyr) for [BaseLib](https://github.com/Alchyr/BaseLib-StS2) and
  [ModTemplate-StS2](https://github.com/Alchyr/ModTemplate-StS2)
- [Harmony](https://github.com/pardeike/Harmony)
- [GlitchedReme](https://github.com/GlitchedReme) for the Chinese StS2 modding tutorials
- The author of the workshop mod **Boss Gauntlet** (v0.1.3) — the "synthetic hearth / shop between the two bosses" feature was, at a stage when our own technique was not yet mature, **modelled on their implementation** (both the double-boss setup and the hearth insertion benefited from it). If the original author objects, please contact [@Coll-ed](https://github.com/Coll-ed) and the relevant implementation will be **removed immediately**, with the feature rebuilt using our own node-injection design.

**Interoperability (new in this branch)**

- **ritzukage** for **ActsFromThePast** and **RitsuLib** — their acts / elites / bosses are drawn into this
  mod's acts 4 and 5, and their hand-drawn background is why we switched to "rewrite `parentAct` and let
  **their own hooks** run"
- **YUI Spire / Card Expansion**, **Act 4 Heart** and friends — used to validate whole-act mod coexistence
  (this mod shifts to acts 5/6 when act 4 is occupied)
- **Skin / card-art / localization mods** — used to validate that localization and settings injection do not
  clash

**Tooling & collaboration**

- **DeepSeek** (DeepSeek Harness / deepseek-flash) — the **AI collaborator** on this port: reading and
  refactoring the code, turning assembly-IL analysis into reusable conclusions, tracking down the in-game issues
  (background ownership, roster drift, rest-site ordering, the self-recursion crash, …), and writing the
  repository documentation (this README, the 37-pitfall guide, the handover notes).
**This branch**

- [@Coll-ed](https://github.com/Coll-ed) — the beta v0.111.0 port, the act 4/5 rebuilds, the multi-mod
  compatibility work, all the debugging and the documentation. **No third-party assets were added**; all
  visuals are procedurally generated.
