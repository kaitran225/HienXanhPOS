try { document.documentElement.dataset.theme = localStorage.getItem('hx-theme-v2') || 'light'; } catch { /* storage unavailable */ }
