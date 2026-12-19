try {
  const theme = localStorage.getItem('hx-theme-v2') || 'light';
  document.documentElement.dataset.theme = theme;
  document.querySelector('meta[name="theme-color"]')?.setAttribute('content', theme === 'dark' ? '#0E110F' : '#F6F6F4');
} catch { /* storage unavailable */ }
