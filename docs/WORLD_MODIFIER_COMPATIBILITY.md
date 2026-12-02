# CHRONOGROVE — World Modifier Compatibility Specification

**Document Status:** Phase 04 Implemented (`tools/puzzle_gen/puzzle_gen/intelligence.py::revalidate_world_variant`)

---

## 1. Versioned `WorldModifier` Contract

Every World Council directive that mutates a subsequent daily puzzle uses the explicit `WorldModifier` contract:
- `modifierId` (`^[A-Za-z0-9._-]{1,64}$`), `name`, `description`
- Bounded deltas: `apDelta`, `tempDelta`, `evapDelta`, `moistureDelta`, `bonusInventory`

## 2. Mandatory Revalidation & Safe Fallback Rule
1. Applying a `WorldModifier` ALWAYS produces a new `puzzleId` (`<baseId>-<modifierId>`) and a fresh canonical `puzzleDigest`.
2. A modified variant is **NEVER** published without passing deterministic revalidation:
   - Zero-action replay MUST still fail (`victory == false`).
   - Authoritative solver MUST verify at least one legal winning solution without weakening mandatory objectives.
3. If any variant fails revalidation, `fallbackRequired = true` and the Daily Content Director falls back cleanly to the unmodified verified base puzzle (or emergency fallback pack).
4. Three verified branching variants are exported in `content/world-variants/branching-sample.json` (`mod-verdant-canopy`, `mod-sky-cisterns`, `mod-ember-bastion`) with separate private evidence.
