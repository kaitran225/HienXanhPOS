// Report toolbar: compact range picker and export menu.
const reportRange = document.querySelector('#report-range');
reportRange?.addEventListener('change', () => {
  if (reportRange.value === 'custom') {
    document.querySelector('.report-date-filter input[name="from"]')?.focus();
    return;
  }
  window.location.href = `/reports?range=${encodeURIComponent(reportRange.value)}`;
});
document.querySelector('[data-action="print-report"]')?.addEventListener('click', () => {
  document.querySelector('.report-export-menu')?.removeAttribute('open');
  window.print();
});
document.addEventListener('click', (event) => {
  const menu = document.querySelector('.report-export-menu');
  if (menu?.open && !event.target.closest('.report-export-menu')) menu.removeAttribute('open');
});

// Collapsible report sections with sub-tabs.
document.querySelectorAll('[data-report-tabs]').forEach((group) => {
  const section = group.closest('.report-section') || document;
  const tabs = Array.from(group.querySelectorAll('[data-report-tab]'));
  const panels = Array.from(section.querySelectorAll('[data-report-panel]'));
  tabs.forEach((tab) => {
    tab.addEventListener('click', () => {
      const id = tab.dataset.reportTab;
      tabs.forEach((t) => {
        const on = t === tab;
        t.classList.toggle('active', on);
        t.setAttribute('aria-selected', on ? 'true' : 'false');
      });
      panels.forEach((panel) => { panel.hidden = panel.dataset.reportPanel !== id; });
    });
  });
});
