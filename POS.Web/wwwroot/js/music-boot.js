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
    audio.setAttribute('webkit-playsinline', '');
    try { if (navigator.audioSession) navigator.audioSession.type = 'playback'; } catch (e) { /* ignore */ }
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
    try {
      if ('mediaSession' in navigator) {
        navigator.mediaSession.metadata = new MediaMetadata({ title: track.name || track.id, artist: 'Thư viện nhạc Hiên Xanh', album: 'Hiên Xanh POS' });
        navigator.mediaSession.playbackState = 'playing';
        try { navigator.mediaSession.setActionHandler('play', function () { audio.play(); }); } catch (e) { /* ignore */ }
        try { navigator.mediaSession.setActionHandler('pause', function () { audio.pause(); }); } catch (e) { /* ignore */ }
        try { navigator.mediaSession.setActionHandler('stop', function () { audio.pause(); }); } catch (e) { /* ignore */ }
      }
    } catch (e) { /* ignore */ }
    var promise = audio.play();
    if (promise && typeof promise.catch === 'function') {
      promise.catch(function () {
        if (window.__hxMusicBoot) window.__hxMusicBoot.blocked = true;
      });
    }
  } catch (e) { /* ignore unavailable storage or media */ }
})();
