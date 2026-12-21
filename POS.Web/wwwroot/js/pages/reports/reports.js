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
