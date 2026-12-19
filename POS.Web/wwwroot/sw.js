const CACHE = 'hienxanh-pos-v62';
const SHELL = [
  '/',
  '/index.html',
  '/styles.css?v=43',
  '/app.js?v=50',
  '/manifest.webmanifest',
  '/icons/icon.svg',
  '/icons/brand-mark.svg',
  '/icons/icon-192.png',
  '/icons/icon-512.png'
];
self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(CACHE)
      .then((cache) => Promise.all(SHELL.map((url) =>
        fetch(url).then((response) => (response.ok ? cache.put(url, response) : null)).catch(() => null))))
      .then(() => self.skipWaiting())
  );
});
self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys().then((keys) => Promise.all(keys.filter((key) => key !== CACHE).map((key) => caches.delete(key))))
      .then(() => self.clients.claim())
  );
});
self.addEventListener('fetch', (event) => {
  const request = event.request;
  if (request.method !== 'GET') return;
  const url = new URL(request.url);
  if (url.origin !== self.location.origin) return;
  if (url.pathname.startsWith('/api/')) return; // always live data for the POS
  if (request.mode === 'navigate') {
    event.respondWith(
      fetch(request)
        .then(async (response) => {
          const contentType = (response.headers.get('content-type') || '').toLowerCase();
          if (response.ok && contentType.includes('text/html')) {
            const cache = await caches.open(CACHE);
            await cache.put('/index.html', response.clone());
          }
          return response;
        })
        .catch(async () => (await caches.match('/index.html')) || new Response('Offline', {
          status: 503,
          headers: { 'Content-Type': 'text/plain; charset=utf-8' }
        }))
    );
    return;
  }
  // Network-first so UI updates show immediately when online; cache keeps offline shell.
  event.respondWith(
    fetch(request)
      .then(async (response) => {
        if (response && response.ok) {
          const cache = await caches.open(CACHE);
          await cache.put(request, response.clone());
        }
        return response;
      })
      .catch(() => caches.match(request))
  );
});
