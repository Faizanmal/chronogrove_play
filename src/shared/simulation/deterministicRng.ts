import { assertInt32, assertUInt32 } from './fixedPointMath.ts';

/**
 * Deterministic Mulberry32 PRNG using exact unsigned 32-bit wraparound arithmetic.
 * Intentional uint32 wraparound is strictly isolated to this class.
 */
export class DeterministicRng {
  private stateValue: number;

  constructor(seed: number) {
    this.stateValue = assertUInt32(seed, 'seed') >>> 0;
  }

  public get state(): number {
    return this.stateValue >>> 0;
  }

  public clone(): DeterministicRng {
    return new DeterministicRng(this.stateValue);
  }

  public nextUInt32(): number {
    this.stateValue = (this.stateValue + 0x6d2b79f5) >>> 0;
    let t = this.stateValue;
    t = Math.imul(t ^ (t >>> 15), t | 1) >>> 0;
    t = (t ^ (t + Math.imul(t ^ (t >>> 7), t | 61))) >>> 0;
    return (t ^ (t >>> 14)) >>> 0;
  }

  public nextInt(maxExclusive: number): number {
    assertInt32(maxExclusive, 'maxExclusive');
    if (maxExclusive <= 0) {
      throw new RangeError(`maxExclusive must be > 0, received ${maxExclusive}`);
    }
    const raw = this.nextUInt32();
    if (maxExclusive === 1) {
      return 0;
    }
    return (raw % (maxExclusive >>> 0)) | 0;
  }
}
