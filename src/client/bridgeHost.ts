import { showToast } from '@devvit/web/client';

type UnityBridgeTarget = {
  SendMessage: (objectName: string, methodName: string, value?: string | number) => void;
};

type BridgeRequestEnvelope = {
  readonly protocolVersion: string;
  readonly requestId: string;
  readonly action: string;
  readonly payloadJson: string;
};

function isRecord(val: unknown): val is Record<string, unknown> {
  return typeof val === 'object' && val !== null;
}

function parseEnvelope(raw: string): BridgeRequestEnvelope | null {
  try {
    const parsed: unknown = JSON.parse(raw);
    if (!isRecord(parsed)) return null;
    if (
      typeof parsed['protocolVersion'] !== 'string' ||
      typeof parsed['requestId'] !== 'string' ||
      typeof parsed['action'] !== 'string' ||
      typeof parsed['payloadJson'] !== 'string'
    ) {
      return null;
    }
    return {
      protocolVersion: parsed['protocolVersion'],
      requestId: parsed['requestId'],
      action: parsed['action'],
      payloadJson: parsed['payloadJson'],
    };
  } catch {
    return null;
  }
}

export function attachChronogroveBridgeHost(unityInstance: UnityBridgeTarget): void {
  let cachedDateKey = '';
  const cachedDigests = new Map<string, string>();

  const sendBack = (requestId: string, ok: boolean, payload: unknown, errorCode = '', errorMessage = ''): void => {
    const resp = JSON.stringify({
      protocolVersion: '1.0.0',
      requestId,
      ok,
      errorCode,
      errorMessage,
      payloadJson: JSON.stringify(payload),
    });
    unityInstance.SendMessage('ChronogroveBridge', 'OnHostResponse', resp);
  };

  const enrichSubmissionPayload = (rawJson: string): string => {
    try {
      const parsed: unknown = JSON.parse(rawJson);
      if (!isRecord(parsed)) return rawJson;
      const next: Record<string, unknown> = { ...parsed };
      if (typeof next['dateKey'] !== 'string' && cachedDateKey) {
        next['dateKey'] = cachedDateKey;
      }
      if (typeof next['puzzleDigest'] !== 'string' && typeof next['puzzleId'] === 'string') {
        const digest = cachedDigests.get(next['puzzleId']);
        if (digest) {
          next['puzzleDigest'] = digest;
        }
      }
      return JSON.stringify(next);
    } catch {
      return rawJson;
    }
  };

  const handler = async (rawEnvelope: string): Promise<void> => {
    const env = parseEnvelope(rawEnvelope);
    if (!env) return;

    try {
      let url = '';
      let method: 'GET' | 'POST' = 'GET';
      let body: string | undefined;

      switch (env.action) {
        case 'getDaily':
          url = '/api/v1/daily/today';
          break;
        case 'saveDraft':
          url = '/api/v1/session/draft';
          method = 'POST';
          body = env.payloadJson;
          break;
        case 'submitSolution':
        case 'remixSolution':
          url = '/api/v1/solutions/submit';
          method = 'POST';
          body = enrichSubmissionPayload(env.payloadJson);
          break;
        case 'getLeaderboard':
          url = '/api/v1/leaderboard';
          break;
        case 'getGallery':
          url = '/api/v1/gallery';
          break;
        case 'submitCouncilVote':
          url = '/api/v1/council/vote';
          method = 'POST';
          body = env.payloadJson;
          break;
        case 'getWorldState':
          url = '/api/v1/world/state';
          break;
        case 'shareResult': {
          const text = env.payloadJson;
          if (navigator.clipboard) {
            await navigator.clipboard.writeText(text);
          }
          showToast('Chronogrove result copied to clipboard!');
          sendBack(env.requestId, true, { copied: true });
          return;
        }
        default:
          sendBack(env.requestId, false, {}, 'ERR_UNKNOWN_BRIDGE_ACTION', `Unsupported action: ${env.action}`);
          return;
      }

      const fetchOpts: RequestInit =
        method === 'POST' && body !== undefined
          ? { method, headers: { 'Content-Type': 'application/json' }, body }
          : { method };
      const response = await fetch(url, fetchOpts);
      const data: unknown = await response.json();

      if (env.action === 'getDaily' && response.ok && isRecord(data)) {
        if (typeof data['dateKey'] === 'string') {
          cachedDateKey = data['dateKey'];
        }
        const pr = data['puzzleRecord'];
        if (isRecord(pr) && typeof pr['puzzleId'] === 'string' && typeof pr['puzzleDigest'] === 'string') {
          cachedDigests.set(pr['puzzleId'], pr['puzzleDigest']);
        }
        const digests = data['availableDigests'];
        if (isRecord(digests)) {
          for (const [k, v] of Object.entries(digests)) {
            if (typeof v === 'string') cachedDigests.set(k, v);
          }
        }
      }

      if (env.action === 'submitSolution' || env.action === 'remixSolution') {
        if (response.ok && isRecord(data) && isRecord(data['data'])) {
          const score = typeof data['data']['totalScore'] === 'number' ? data['data']['totalScore'] : 0;
          const crowns = typeof data['data']['crowns'] === 'number' ? data['data']['crowns'] : 0;
          showToast(`Ranked score ${score} verified & submitted! (${crowns} Crowns)`);
        } else if (!response.ok) {
          const errMsg =
            isRecord(data) && typeof data['message'] === 'string'
              ? data['message']
              : `Submission failed (HTTP ${response.status})`;
          showToast(errMsg);
        }
      }

      sendBack(env.requestId, response.ok, data, response.ok ? '' : `HTTP_${response.status}`);
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Bridge network failure';
      sendBack(env.requestId, false, {}, 'ERR_BRIDGE_NETWORK', msg);
    }
  };

  Reflect.set(window, '__chronogroveHandleUnityRequest', (raw: string) => {
    void handler(raw);
  });
}
