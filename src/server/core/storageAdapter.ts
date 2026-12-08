import { redis } from '@devvit/web/server';

export type SortedEntry = {
  readonly member: string;
  readonly score: number;
};

export type KeyValueStore = {
  get(key: string): Promise<string | undefined>;
  set(key: string, value: string): Promise<void>;
  hGet(key: string, field: string): Promise<string | undefined>;
  hSet(key: string, field: string, value: string): Promise<void>;
  hSetNx(key: string, field: string, value: string): Promise<boolean>;
  hGetAll(key: string): Promise<Record<string, string>>;
  zAdd(key: string, score: number, member: string): Promise<void>;
  zRangeDesc(key: string, limit: number): Promise<SortedEntry[]>;
};

export function createDevvitRedisStore(): KeyValueStore {
  return {
    async get(key: string): Promise<string | undefined> {
      const val = await redis.get(key);
      return val === null || val === undefined ? undefined : val;
    },
    async set(key: string, value: string): Promise<void> {
      await redis.set(key, value);
    },
    async hGet(key: string, field: string): Promise<string | undefined> {
      const val = await redis.hGet(key, field);
      return val === null || val === undefined ? undefined : val;
    },
    async hSet(key: string, field: string, value: string): Promise<void> {
      await redis.hSet(key, { [field]: value });
    },
    async hSetNx(key: string, field: string, value: string): Promise<boolean> {
      const existing = await redis.hGet(key, field);
      if (existing !== null && existing !== undefined) {
        return false;
      }
      await redis.hSet(key, { [field]: value });
      return true;
    },
    async hGetAll(key: string): Promise<Record<string, string>> {
      const all = await redis.hGetAll(key);
      return all ?? {};
    },
    async zAdd(key: string, score: number, member: string): Promise<void> {
      await redis.zAdd(key, { score, member });
    },
    async zRangeDesc(key: string, limit: number): Promise<SortedEntry[]> {
      const items = await redis.zRange(key, 0, Math.max(0, limit - 1), {
        by: 'rank',
        reverse: true,
      });
      return items.map((it) => ({ member: it.member, score: it.score }));
    },
  };
}

export function createInMemoryStore(): KeyValueStore {
  const strings = new Map<string, string>();
  const hashes = new Map<string, Map<string, string>>();
  const zsets = new Map<string, Map<string, number>>();

  return {
    get(key: string): Promise<string | undefined> {
      return Promise.resolve(strings.get(key));
    },
    set(key: string, value: string): Promise<void> {
      strings.set(key, value);
      return Promise.resolve();
    },
    hGet(key: string, field: string): Promise<string | undefined> {
      return Promise.resolve(hashes.get(key)?.get(field));
    },
    hSet(key: string, field: string, value: string): Promise<void> {
      let map = hashes.get(key);
      if (!map) {
        map = new Map<string, string>();
        hashes.set(key, map);
      }
      map.set(field, value);
      return Promise.resolve();
    },
    hSetNx(key: string, field: string, value: string): Promise<boolean> {
      let map = hashes.get(key);
      if (!map) {
        map = new Map<string, string>();
        hashes.set(key, map);
      }
      if (map.has(field)) {
        return Promise.resolve(false);
      }
      map.set(field, value);
      return Promise.resolve(true);
    },
    hGetAll(key: string): Promise<Record<string, string>> {
      const map = hashes.get(key);
      const out: Record<string, string> = {};
      if (map) {
        for (const [k, v] of map.entries()) {
          out[k] = v;
        }
      }
      return Promise.resolve(out);
    },
    zAdd(key: string, score: number, member: string): Promise<void> {
      let z = zsets.get(key);
      if (!z) {
        z = new Map<string, number>();
        zsets.set(key, z);
      }
      z.set(member, score);
      return Promise.resolve();
    },
    zRangeDesc(key: string, limit: number): Promise<SortedEntry[]> {
      const z = zsets.get(key);
      if (!z) {
        return Promise.resolve([]);
      }
      const sorted = Array.from(z.entries())
        .map(([member, score]) => ({ member, score }))
        .sort((a, b) => (b.score !== a.score ? b.score - a.score : a.member.localeCompare(b.member)))
        .slice(0, Math.max(0, limit));
      return Promise.resolve(sorted);
    },
  };
}
