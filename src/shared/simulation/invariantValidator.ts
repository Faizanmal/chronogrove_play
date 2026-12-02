import { BiomeType, StructureType, type SimulationState } from './types.ts';

export type InvariantViolation = {
  readonly code: string;
  readonly tileIndex: number;
  readonly message: string;
};

export function validateSimulationInvariants(state: SimulationState): readonly InvariantViolation[] {
  const violations: InvariantViolation[] = [];

  if (state.remainingAP < 0 || state.remainingAP > state.maxAP) {
    violations.push({
      code: 'INV_AP_OUT_OF_BOUNDS',
      tileIndex: -1,
      message: `remainingAP ${state.remainingAP} outside [0, ${state.maxAP}]`,
    });
  }

  for (const [structureType, count] of state.inventory.entries()) {
    if (count < 0) {
      violations.push({
        code: 'INV_NEGATIVE_INVENTORY',
        tileIndex: -1,
        message: `Negative inventory ${count} for structureType ${structureType}`,
      });
    }
  }

  // Exact WaterLedger conservation check
  const latestWater = state.waterLedgers[state.waterLedgers.length - 1];
  if (latestWater && latestWater.tick === state.tick) {
    const lhs = latestWater.finalLiquidWater + latestWater.finalStoredWater;
    const rhs =
      latestWater.initialLiquidWater +
      latestWater.initialStoredWater +
      latestWater.externalGeneration +
      latestWater.rainfallInput -
      latestWater.evaporationLoss -
      latestWater.overflowLoss;
    if (lhs !== rhs) {
      violations.push({
        code: 'INV_WATER_CONSERVATION',
        tileIndex: -1,
        message: `Tick ${state.tick}: end(${lhs}) !== expected(${rhs})`,
      });
    }
  }

  // Exact EnergyLedger conservation check
  const latestEnergy = state.energyLedgers[state.energyLedgers.length - 1];
  if (latestEnergy && latestEnergy.tick === state.tick) {
    if (
      latestEnergy.totalAllocated + latestEnergy.unallocatedSurplus !==
      latestEnergy.totalGenerated
    ) {
      violations.push({
        code: 'INV_ENERGY_CONSERVATION',
        tileIndex: -1,
        message: `Tick ${state.tick}: alloc(${latestEnergy.totalAllocated}) + surplus(${latestEnergy.unallocatedSurplus}) !== gen(${latestEnergy.totalGenerated})`,
      });
    }
    if (latestEnergy.totalAllocated > latestEnergy.totalGenerated) {
      violations.push({
        code: 'INV_ENERGY_OVERALLOCATED',
        tileIndex: -1,
        message: `Tick ${state.tick}: alloc(${latestEnergy.totalAllocated}) > gen(${latestEnergy.totalGenerated})`,
      });
    }
  }

  for (let i = 0; i < state.tiles.length; i++) {
    const t = state.tiles[i];
    if (!t) continue;

    if (t.index !== i) {
      violations.push({
        code: 'INV_TILE_INDEX_MISMATCH',
        tileIndex: i,
        message: `Tile at slot ${i} has index ${t.index}`,
      });
    }
    if (t.water < 0 || t.water > 2000) {
      violations.push({ code: 'INV_WATER_BOUNDS', tileIndex: i, message: `water=${t.water}` });
    }
    if (t.moisture < 0 || t.moisture > 1000) {
      violations.push({
        code: 'INV_MOISTURE_BOUNDS',
        tileIndex: i,
        message: `moisture=${t.moisture}`,
      });
    }
    if (t.generatedEnergy < 0 || t.generatedEnergy > 2000) {
      violations.push({
        code: 'INV_GEN_ENERGY_BOUNDS',
        tileIndex: i,
        message: `generatedEnergy=${t.generatedEnergy}`,
      });
    }
    if (t.allocatedEnergy < 0 || t.allocatedEnergy > 2000) {
      violations.push({
        code: 'INV_ALLOC_ENERGY_BOUNDS',
        tileIndex: i,
        message: `allocatedEnergy=${t.allocatedEnergy}`,
      });
    }
    if (t.fertility < 0 || t.fertility > 1000) {
      violations.push({
        code: 'INV_FERTILITY_BOUNDS',
        tileIndex: i,
        message: `fertility=${t.fertility}`,
      });
    }
    if (t.fire < 0 || t.fire > 1000) {
      violations.push({ code: 'INV_FIRE_BOUNDS', tileIndex: i, message: `fire=${t.fire}` });
    }
    if (t.blight < 0 || t.blight > 1000) {
      violations.push({ code: 'INV_BLIGHT_BOUNDS', tileIndex: i, message: `blight=${t.blight}` });
    }
    if (t.biodiversity < 0 || t.biodiversity > 1000) {
      violations.push({
        code: 'INV_BIODIVERSITY_BOUNDS',
        tileIndex: i,
        message: `biodiversity=${t.biodiversity}`,
      });
    }
    if (t.storedWater < 0 || t.storedWater > 1500) {
      violations.push({
        code: 'INV_STORED_WATER_BOUNDS',
        tileIndex: i,
        message: `storedWater=${t.storedWater}`,
      });
    }
    if (t.stability < 0 || t.stability > 1000) {
      violations.push({
        code: 'INV_STABILITY_BOUNDS',
        tileIndex: i,
        message: `stability=${t.stability}`,
      });
    }
    if (t.biome === BiomeType.Void && t.structureType !== StructureType.SkyBridge) {
      if (
        t.water !== 0 ||
        t.moisture !== 0 ||
        t.fire !== 0 ||
        t.blight !== 0 ||
        t.biodiversity !== 0
      ) {
        violations.push({
          code: 'INV_VOID_ISOLATION',
          tileIndex: i,
          message: 'Void tile without SkyBridge holds non-zero environmental state',
        });
      }
    }
  }

  return violations;
}
