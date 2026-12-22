const CACHE = 'hienxanh-pos-v71';
const SHELL = [
  '/css/tokens.css',
  '/css/base.css',
  '/css/layout.css',
  '/css/components.css',
  '/css/motion.css',
  '/js/theme-init.js',
  '/js/music-boot.js',
  '/manifest.webmanifest',
  '/offline.html',
  '/images/brand/logo-light.png',
  '/images/brand/logo-dark.png',
  '/images/brand/text-brown.png',
  '/images/brand/text-white.png',
  '/icons/icon.png',
  '/icons/icon-192.png',
  '/icons/icon-512.png'
];

self.addEventListener('install', (event) => {
  event.waitUntil(
    caches.open(CACHE)
      .then((cache) => Promise.all(SHELL.map((url) =>
        fetch(url, { cache: 'no-cache' })
          .then((response) => (response.ok ? cache.put(url, response) : null))
          .catch(() => null))))
      .then(() => self.skipWaiting())
  );
});

self.addEventListener('activate', (event) => {
  event.waitUntil(
    caches.keys()
      .then((keys) => Promise.all(keys.filter((key) => key !== CACHE).map((key) => caches.delete(key))))
      .then(() => self.clients.claim())
  );
});

self.addEventListener('fetch', (event) => {
  const request = event.request;
  if (request.method !== 'GET') return;
  const url = new URL(request.url);
  if (url.origin !== self.location.origin) return;
  if (url.pathname.startsWith('/api/')) return;
  // Never intercept audio/range streaming: partial responses must stay uncached.
  if (request.destination === 'audio' || request.headers.has('range') || url.pathname.startsWith('/music/')) return;
  // Serve the early audio resume script from cache immediately before parsing the page.
  if (url.pathname === '/js/music-boot.js') {
    event.respondWith(
      caches.match('/js/music-boot.js').then((cached) => {
        if (cached) return cached;
        return fetch(request).then((response) => {
          if (response && response.ok) {
            const copy = response.clone();
            caches.open(CACHE).then((cache) => cache.put('/js/music-boot.js', copy));
          }
          return response;
        });
      })
    );
    return;
  }
  if (request.mode === 'navigate') {
    event.respondWith(
      fetch(request).catch(async () => (await caches.match('/offline.html')) || new Response('Offline', {
        status: 503,
        headers: { 'Content-Type': 'text/plain; charset=utf-8' }
      }))
    );
    return;
  }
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
