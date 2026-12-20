// Quick percentage refund selection on the order detail page.
const refundInput = document.querySelector('#refund-amount');
const refundButtons = Array.from(document.querySelectorAll('[data-refund-percent]'));
if (refundInput && refundButtons.length) {
  const remaining = Math.max(0, Number(refundInput.getAttribute('max')) || 0);
  const setActive = (active) => {
    refundButtons.forEach((button) => button.classList.toggle('active', button === active));
  };
  refundButtons.forEach((button) => {
    button.addEventListener('click', () => {
      const key = button.dataset.refundPercent;
      if (key === 'custom') {
        setActive(button);
        refundInput.value = '';
        refundInput.focus();
        return;
      }
      const percent = Math.max(0, Math.min(100, Number(key) || 0));
      const amount = percent >= 100 ? Math.round(remaining) : Math.max(1, Math.round(remaining * percent / 100));
      if (remaining <= 0) return;
      refundInput.value = String(Math.min(remaining, amount));
      refundInput.dispatchEvent(new Event('input', { bubbles: true }));
      setActive(button);
    });
  });
  refundInput.addEventListener('input', () => {
    const current = Number(refundInput.value) || 0;
    const match = refundButtons.find((button) => {
      const key = button.dataset.refundPercent;
      if (key === 'custom') return false;
      const expected = Number(key) >= 100 ? remaining : Math.round(remaining * Number(key) / 100);
      return current > 0 && current === expected;
    });
    refundButtons.forEach((button) => button.classList.toggle('active', button === match));
  });
}
