import { apiFetch } from '../../core/api.js';

const backupFile = document.querySelector('#backup-file');
const backupStatus = document.querySelector('#backup-status');
const backupError = document.querySelector('#backup-error');
backupFile?.addEventListener('change', async () => {
  const file = backupFile.files?.[0];
  backupFile.value = '';
  if (!file) return;
  if (backupStatus) backupStatus.textContent = '';
  if (backupError) backupError.textContent = '';
  try {
    const text = await file.text();
    const payload = JSON.parse(text);
    const restoreMessage = 'Khôi phục dữ liệu từ tệp sao lưu? Dữ liệu hiện tại của các bảng danh mục sẽ bị thay thế.';
    const confirmed = window.hxConfirm
      ? await window.hxConfirm(restoreMessage, { title: 'Khôi phục dữ liệu', confirmLabel: 'Khôi phục' })
      : confirm(restoreMessage);
    if (!confirmed) return;
    const res = await apiFetch('/api/settings/restore', { method: 'POST', body: payload });
    if (backupStatus) backupStatus.textContent = res?.message || 'Đã khôi phục dữ liệu.';
    window.hxToast?.(res?.message || 'Đã khôi phục dữ liệu.');
  } catch (err) {
    if (backupError) backupError.textContent = err.message || 'Không thể đọc tệp sao lưu.';
  }
});
