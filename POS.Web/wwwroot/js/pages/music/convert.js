import { apiFetch } from '../../core/api.js';

const form = document.querySelector('#music-form');
const input = document.querySelector('#music-url');
const errorRoot = document.querySelector('#music-error');
const resultRoot = document.querySelector('#music-result');

form?.addEventListener('submit', async (event) => {
  event.preventDefault();
  if (errorRoot) errorRoot.textContent = '';
  if (resultRoot) resultRoot.innerHTML = '';
  const url = input?.value.trim();
  if (!url) return;
  try {
    const res = await fetch('/api/music/youtube', {
      method: 'POST',
      credentials: 'same-origin',
      headers: {
        'Content-Type': 'application/json',
        RequestVerificationToken: await (await import('../../core/api.js')).getCsrfToken()
      },
      body: JSON.stringify({ url })
    });
    if (!res.ok) {
      const data = await res.json().catch(() => null);
      throw new Error(data?.error || `Lỗi ${res.status}`);
    }
    const blob = await res.blob();
    const name = decodeURIComponent(res.headers.get('X-Track-Name') || 'youtube.mp3');
    const href = URL.createObjectURL(blob);
    const audio = document.createElement('audio');
    audio.controls = true;
    audio.src = href;
    const link = document.createElement('a');
    link.href = href;
    link.download = name;
    link.textContent = `Tải ${name}`;
    if (resultRoot) { resultRoot.appendChild(audio); resultRoot.appendChild(link); }
  } catch (err) {
    if (errorRoot) errorRoot.textContent = err.message;
  }
});
