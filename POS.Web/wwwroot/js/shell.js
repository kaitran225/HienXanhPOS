document.querySelectorAll('#theme-btn, [data-theme-toggle]').forEach((btn) => {
  btn.addEventListener('click', () => {
    const root = document.documentElement;
    const next = root.dataset.theme === 'dark' ? 'light' : 'dark';
    root.dataset.theme = next;
    try { localStorage.setItem('hx-theme-v2', next); } catch { /* storage unavailable */ }
  });
});
