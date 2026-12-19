import { PaymentMethod } from '../types';

export function formatVND(amount: number): string {
  const rounded = Math.round(amount);
  return `${rounded.toLocaleString('vi-VN')} đ`;
}

export function formatShortVND(amount: number): string {
  if (amount >= 1_000_000) {
    const m = amount / 1_000_000;
    return `${m % 1 === 0 ? m.toFixed(0) : m.toFixed(1).replace('.', ',')}tr`;
  }
  if (amount >= 1_000) {
    return `${Math.round(amount / 1_000)}k`;
  }
  return `${amount}`;
}

export function formatNumber(value: number): string {
  return value.toLocaleString('vi-VN');
}

export function formatTimeNow(): string {
  const now = new Date();
  const h = String(now.getHours()).padStart(2, '0');
  const m = String(now.getMinutes()).padStart(2, '0');
  return `${h}:${m}`;
}

export function formatDateShort(iso?: string): string {
  const d = iso ? new Date(iso) : new Date();
  const day = String(d.getDate()).padStart(2, '0');
  const month = String(d.getMonth() + 1).padStart(2, '0');
  const year = d.getFullYear();
  return `${day}/${month}/${year}`;
}

export const PAYMENT_LABELS: Record<PaymentMethod, string> = {
  cash: 'Tiền mặt',
  vietqr: 'VietQR',
  transfer: 'Chuyển khoản',
  momo: 'MoMo',
};

export const ORDER_STATUS_META = {
  preparing: {
    label: 'Đang pha',
    colorClass: 'text-amber-700 dark:text-amber-400',
    dotClass: 'bg-amber-600 dark:bg-amber-400',
  },
  completed: {
    label: 'Hoàn thành',
    colorClass: 'text-emerald-700 dark:text-emerald-400',
    dotClass: 'bg-emerald-600 dark:bg-emerald-400',
  },
  cancelled: {
    label: 'Đã hủy',
    colorClass: 'text-rose-700 dark:text-rose-400',
    dotClass: 'bg-rose-600 dark:bg-rose-400',
  },
} as const;

export function formatDuration(seconds: number): string {
  const m = Math.floor(seconds / 60);
  const s = seconds % 60;
  return `${m}:${String(s).padStart(2, '0')}`;
}
