import { context, requestExpandedMode } from '@devvit/web/client';

function isRecord(val: unknown): val is Record<string, unknown> {
  return typeof val === 'object' && val !== null;
}

const startButton = document.getElementById('start-button');
if (startButton instanceof HTMLButtonElement) {
  startButton.addEventListener('click', (e) => {
    void requestExpandedMode(e, 'game');
  });
}

const userPill = document.getElementById('cg-user-pill');
if (userPill instanceof HTMLElement && context.username) {
  userPill.textContent = `u/${context.username}`;
}

async function hydrateDailySummary(): Promise<void> {
  try {
    const res = await fetch('/api/v1/daily/today');
    if (!res.ok) return;
    const data: unknown = await res.json();
    if (!isRecord(data) || !isRecord(data['puzzleRecord'])) return;

    const rec = data['puzzleRecord'];
    const titleEl = document.getElementById('cg-mission-title');
    const dispatchEl = document.getElementById('cg-mission-dispatch');
    const diffEl = document.getElementById('cg-difficulty-pill');
    const famEl = document.getElementById('cg-family-pill');
    const dayEl = document.getElementById('cg-day-badge');

    if (dayEl instanceof HTMLElement && typeof data['dateKey'] === 'string') {
      dayEl.textContent = `DAILY CRISIS • ${data['dateKey']}`;
    }
    if (titleEl instanceof HTMLElement && typeof rec['title'] === 'string') {
      titleEl.textContent = rec['title'];
    }
    if (dispatchEl instanceof HTMLElement && typeof rec['dispatch'] === 'string') {
      dispatchEl.textContent = rec['dispatch'];
    }
    if (diffEl instanceof HTMLElement && typeof rec['difficultyTier'] === 'string') {
      diffEl.textContent = rec['difficultyTier'];
    }
    if (famEl instanceof HTMLElement && typeof rec['crisisFamily'] === 'string') {
      famEl.textContent = rec['crisisFamily'].replace(/_/g, ' ');
    }
  } catch {
    // Offline fallback uses default baked mission text cleanly
  }
}

void hydrateDailySummary();
