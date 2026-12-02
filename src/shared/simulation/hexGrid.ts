import { absInt, assertInt32 } from './fixedPointMath.ts';

export const MIN_BOARD_RADIUS = 1;
export const MAX_BOARD_RADIUS = 5;

export type HexDirection = 0 | 1 | 2 | 3 | 4 | 5;

export const HEX_DIRECTIONS: readonly HexDirection[] = [0, 1, 2, 3, 4, 5];

export type HexCoord = {
  readonly q: number;
  readonly r: number;
};

const DIRECTION_DELTAS: readonly HexCoord[] = [
  { q: 1, r: 0 },   // 0: E
  { q: 0, r: 1 },   // 1: SE
  { q: -1, r: 1 },  // 2: SW
  { q: -1, r: 0 },  // 3: W
  { q: 0, r: -1 },  // 4: NW
  { q: 1, r: -1 },  // 5: NE
];

export function isHexDirection(value: number): value is HexDirection {
  return Number.isInteger(value) && value >= 0 && value <= 5;
}

export function oppositeDirection(dir: HexDirection): HexDirection {
  const opp = (dir + 3) % 6;
  if (isHexDirection(opp)) {
    return opp;
  }
  throw new RangeError(`Invalid direction: ${String(dir)}`);
}

export function hexCoordEquals(a: HexCoord, b: HexCoord): boolean {
  return a.q === b.q && a.r === b.r;
}

export function hexCubeS(coord: HexCoord): number {
  return -(coord.q + coord.r);
}

export function hexDistance(a: HexCoord, b: HexCoord): number {
  const dq = absInt(a.q - b.q);
  const dr = absInt(a.r - b.r);
  const ds = absInt(hexCubeS(a) - hexCubeS(b));
  return (dq + dr + ds) / 2;
}

export function hexNeighbor(coord: HexCoord, dir: HexDirection): HexCoord {
  const delta = DIRECTION_DELTAS[dir];
  if (!delta) {
    throw new RangeError(`Invalid HexDirection: ${String(dir)}`);
  }
  return { q: coord.q + delta.q, r: coord.r + delta.r };
}

export function cellCountForRadius(radius: number): number {
  assertInt32(radius, 'radius');
  if (radius < MIN_BOARD_RADIUS || radius > MAX_BOARD_RADIUS) {
    throw new RangeError(`Board radius must be in [${MIN_BOARD_RADIUS}, ${MAX_BOARD_RADIUS}], received ${radius}`);
  }
  return 1 + 3 * radius * (radius + 1);
}

export function isWithinRadius(coord: HexCoord, radius: number): boolean {
  const qAbs = absInt(coord.q);
  const rAbs = absInt(coord.r);
  const sAbs = absInt(hexCubeS(coord));
  return Math.max(qAbs, rAbs, sAbs) <= radius;
}

export function compareHexCoordsCanonical(a: HexCoord, b: HexCoord): number {
  if (a.r !== b.r) {
    return a.r - b.r;
  }
  return a.q - b.q;
}

/**
 * Canonical pointy-top hexagonal board indexed strictly by ascending (r, q).
 */
export class HexGrid {
  public readonly radius: number;
  public readonly cellCount: number;
  private readonly coords: readonly HexCoord[];
  private readonly coordToIndex: ReadonlyMap<string, number>;

  constructor(radius: number) {
    this.cellCount = cellCountForRadius(radius);
    this.radius = radius;

    const list: HexCoord[] = [];
    const lookup = new Map<string, number>();

    for (let r = -radius; r <= radius; r++) {
      const qMin = Math.max(-radius, -r - radius);
      const qMax = Math.min(radius, -r + radius);
      for (let q = qMin; q <= qMax; q++) {
        const index = list.length;
        list.push({ q, r });
        lookup.set(`${q},${r}`, index);
      }
    }

    this.coords = list;
    this.coordToIndex = lookup;
  }

  public isValidIndex(index: number): boolean {
    return Number.isInteger(index) && index >= 0 && index < this.cellCount;
  }

  public getCoord(index: number): HexCoord {
    const coord = this.coords[index];
    if (!coord) {
      throw new RangeError(`Tile index ${index} out of bounds [0, ${this.cellCount - 1}]`);
    }
    return coord;
  }

  public getIndex(coord: HexCoord): number {
    const idx = this.coordToIndex.get(`${coord.q},${coord.r}`);
    return idx === undefined ? -1 : idx;
  }

  public getNeighborIndex(index: number, dir: HexDirection): number {
    const coord = this.getCoord(index);
    return this.getIndex(hexNeighbor(coord, dir));
  }

  public getNeighbors(index: number): readonly number[] {
    const result: number[] = [];
    for (const dir of HEX_DIRECTIONS) {
      const nIdx = this.getNeighborIndex(index, dir);
      if (nIdx >= 0) {
        result.push(nIdx);
      }
    }
    return result;
  }

  public getRingIndices(centerIndex: number, ringRadius: number): readonly number[] {
    assertInt32(ringRadius, 'ringRadius');
    if (ringRadius < 0) {
      throw new RangeError(`ringRadius must be >= 0, received ${ringRadius}`);
    }
    const center = this.getCoord(centerIndex);
    if (ringRadius === 0) {
      return [centerIndex];
    }
    const result: number[] = [];
    for (let i = 0; i < this.cellCount; i++) {
      const c = this.coords[i];
      if (c && hexDistance(center, c) === ringRadius) {
        result.push(i);
      }
    }
    return result;
  }

  public getWithinRadiusIndices(centerIndex: number, maxDist: number): readonly number[] {
    assertInt32(maxDist, 'maxDist');
    if (maxDist < 0) {
      throw new RangeError(`maxDist must be >= 0, received ${maxDist}`);
    }
    const center = this.getCoord(centerIndex);
    const result: number[] = [];
    for (let i = 0; i < this.cellCount; i++) {
      const c = this.coords[i];
      if (c && hexDistance(center, c) <= maxDist) {
        result.push(i);
      }
    }
    return result;
  }

  public getAllIndices(): readonly number[] {
    const result: number[] = [];
    for (let i = 0; i < this.cellCount; i++) {
      result.push(i);
    }
    return result;
  }

  public getFilteredIndices(predicate: (index: number) => boolean): readonly number[] {
    const result: number[] = [];
    for (let i = 0; i < this.cellCount; i++) {
      if (predicate(i)) {
        result.push(i);
      }
    }
    return result;
  }

  /**
   * Canonical connected components via BFS seeded in ascending tileIndex order.
   */
  public getConnectedComponents(
    isIncluded: (index: number) => boolean,
    canTraverseEdge?: (fromIndex: number, toIndex: number, dir: HexDirection) => boolean
  ): readonly (readonly number[])[] {
    const visited = new Uint8Array(this.cellCount);
    const components: number[][] = [];

    for (let start = 0; start < this.cellCount; start++) {
      if (visited[start] === 1 || !isIncluded(start)) {
        continue;
      }
      const component: number[] = [];
      const queue: number[] = [start];
      visited[start] = 1;
      let head = 0;

      while (head < queue.length) {
        const current = queue[head];
        head++;
        if (current === undefined) {
          continue;
        }
        component.push(current);

        for (const dir of HEX_DIRECTIONS) {
          const next = this.getNeighborIndex(current, dir);
          if (next < 0 || visited[next] === 1 || !isIncluded(next)) {
            continue;
          }
          if (canTraverseEdge && !canTraverseEdge(current, next, dir)) {
            continue;
          }
          visited[next] = 1;
          queue.push(next);
        }
      }

      component.sort((a, b) => a - b);
      components.push(component);
    }

    return components;
  }
}
