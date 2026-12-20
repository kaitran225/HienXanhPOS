// Barista queue: live elapsed timers (warn >= 5m, late >= 10m) and line checklist.

const cards = Array.from(document.querySelectorAll('.ticket-card[data-elapsed]'));
const startedAt = Date.now();

function formatElapsed(sec) {
  const s = Math.max(0, Math.floor(sec));
  if (s >= 3600) return `${Math.floor(s / 3600)}h ${Math.floor((s % 3600) / 60)}m`;
  return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`;
}

function tick() {
  const delta = Math.floor((Date.now() - startedAt) / 1000);
  for (const card of cards) {
    const elapsed = (Number(card.dataset.elapsed) || 0) + delta;
    const timer = card.querySelector('.ticket-timer');
    if (timer) timer.textContent = formatElapsed(elapsed);
    const minutes = elapsed / 60;
    card.classList.toggle('is-warn', minutes >= 5 && minutes < 10);
    card.classList.toggle('is-late', minutes >= 10);
    const time = card.querySelector('.ticket-time');
    if (time) {
      time.classList.toggle('is-warn', minutes >= 5 && minutes < 10);
      time.classList.toggle('is-late', minutes >= 10);
    }
  }
}

if (cards.length > 0) {
  tick();
  setInterval(tick, 1000);
}

function toggleLine(target) {
  if (target.disabled) return;
  const checked = target.getAttribute('aria-checked') === 'true';
  target.setAttribute('aria-checked', String(!checked));
  target.classList.toggle('done', !checked);
}

document.addEventListener('click', (event) => {
  const line = event.target.closest('.ticket-line');
  if (line) toggleLine(line);
});

document.addEventListener('keydown', (event) => {
  if (event.key !== 'Enter' && event.key !== ' ') return;
  const line = event.target.closest('.ticket-line');
  if (!line) return;
  event.preventDefault();
  toggleLine(line);
});

document.addEventListener('click', (event) => {
  if (event.target.closest('[data-action="print-tickets"]')) window.print();
});
