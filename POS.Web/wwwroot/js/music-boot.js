(function () {
  try {
    var raw = localStorage.getItem('hx-music-playback-v1');
    if (!raw) return;
    var saved = JSON.parse(raw);
    var track = saved && saved.track;
    if (!saved || !saved.playing || !track || typeof track.url !== 'string' || !track.url) return;
    if (track.url.indexOf('blob:') === 0) return;
    var audio = new Audio();
    audio.preload = 'metadata';
    audio.setAttribute('playsinline', '');
    audio.src = track.url;
    var vol = Number(saved.volume);
    audio.volume = Number.isFinite(vol) ? Math.min(1, Math.max(0, vol)) : 0.8;
    var pos = Math.max(0, Number(saved.position) || 0);
    if (pos > 0) {
      var seek = function () { try { audio.currentTime = pos; } catch (e) { /* ignore */ } };
      audio.addEventListener('loadedmetadata', seek, { once: true });
      try { audio.currentTime = pos; } catch (e) { /* ignore */ }
    }
    window.__hxMusicAudio = audio;
    window.__hxMusicBoot = { url: track.url, at: Date.now(), blocked: false };
    var promise = audio.play();
    if (promise && typeof promise.catch === 'function') {
      promise.catch(function () {
        if (window.__hxMusicBoot) window.__hxMusicBoot.blocked = true;
      });
    }
  } catch (e) { /* ignore unavailable storage or media */ }
})();
