import React, { useState } from 'react';
import { Check, History, Pencil, Printer, X } from 'lucide-react';
import { Order, StoreSettings } from '../types';
import {
  formatDateShort,
  formatVND,
  ORDER_STATUS_META,
  PAYMENT_LABELS,
} from '../utils/format';
import { useI18n } from '../i18n';

interface ReceiptModalProps {
  order: Order | null;
  settings: StoreSettings;
  onClose: () => void;
  onEdit?: (order: Order) => void;
  onUpdateStatus?: (orderId: string, status: Order['status']) => void;
  onPrintKitchen?: (order: Order) => void;
}

export const ReceiptModal: React.FC<ReceiptModalProps> = ({
  order,
  settings,
  onClose,
  onEdit,
  onUpdateStatus,
  onPrintKitchen,
}) => {
  const { lang, t } = useI18n();
  const [showLog, setShowLog] = useState(false);

  if (!order) return null;

  const statusMeta = ORDER_STATUS_META[order.status];
  const change =
    order.paymentMethod === 'cash' && order.cashReceived
      ? Math.max(0, order.cashReceived - order.total)
      : 0;

  return (
    <div
      className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 backdrop-blur-[2px] p-0 sm:p-4 animate-backdrop-enter"
      onClick={onClose}
      role="dialog"
      aria-modal="true"
      aria-label={`Hóa đơn ${order.code}`}
    >
      <div
        className="w-full sm:max-w-[400px] max-h-[90vh] overflow-y-auto rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] shadow-2xl animate-modal-enter"
        onClick={(e) => e.stopPropagation()}
      >
        {/* Mobile grab handle */}
        <div className="sm:hidden flex justify-center pt-3 pb-1">
          <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
        </div>

        {/* Modal header */}
        <div className="flex items-center justify-between px-5 py-3.5 border-b border-[#EAEBE8] dark:border-white/[0.07]">
          <div className="flex items-center gap-2 text-xs text-[#5F6662] dark:text-[#9AA39E]">
            <span className="font-mono font-semibold text-[#141715] dark:text-[#EEF2F0]">
              {order.code}
            </span>
            <span aria-hidden="true">·</span>
            <span className={statusMeta.colorClass}>{statusMeta.label}</span>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="flex h-9 w-9 items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:text-[#9AA39E] dark:hover:bg-white/[0.08] transition-colors cursor-pointer"
            aria-label="Đóng hóa đơn"
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        {/* Crisp thermal receipt body */}
        <div className="px-6 py-6">
          <div className="text-center pb-5 border-b border-dashed border-[#D5D8D4] dark:border-white/[0.14]">
            <h3 className="text-lg font-bold tracking-[-0.02em] text-[#141715] dark:text-[#EEF2F0]">
              {settings.shopName}
            </h3>
            <p className="font-editorial italic text-[17px] text-[#5F6662] dark:text-[#9AA39E] -mt-0.5">
              {settings.tagline}
            </p>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-2">
              {settings.address}
            </p>
            <p className="text-xs font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
              {formatDateShort(order.createdAt)} · {order.timeLabel}
            </p>
          </div>

          <div className="py-3.5 text-xs text-[#5F6662] dark:text-[#9AA39E] space-y-1 border-b border-dashed border-[#D5D8D4] dark:border-white/[0.14]">
            <div className="flex justify-between">
              <span>Kênh bán</span>
              <span className="font-medium text-[#141715] dark:text-[#EEF2F0]">
                {order.tableLabel ?? order.channel}
              </span>
            </div>
            <div className="flex justify-between">
              <span>Thanh toán</span>
              <span className="font-medium text-[#141715] dark:text-[#EEF2F0]">
                {PAYMENT_LABELS[order.paymentMethod]}
              </span>
            </div>
            {order.customerName && (
              <div className="flex justify-between">
                <span>Khách hàng</span>
                <span className="font-medium text-[#141715] dark:text-[#EEF2F0]">
                  {order.customerName}
                </span>
              </div>
            )}
          </div>

          {/* Line items */}
          <div className="py-4 space-y-3 border-b border-dashed border-[#D5D8D4] dark:border-white/[0.14]">
            {order.items.map((item, idx) => (
              <div key={`${item.menuItemId}-${idx}`} className="flex items-start justify-between gap-3">
                <div className="min-w-0">
                  <div className="text-sm font-medium text-[#141715] dark:text-[#EEF2F0]">
                    {item.name}
                    <span className="ml-1.5 font-mono text-xs text-[#5F6662] dark:text-[#9AA39E]">
                      ×{item.quantity}
                    </span>
                  </div>
                  <div className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                    Size {item.size} · Đường {item.sugar} · {item.ice}
                    {item.note ? ` · ${item.note}` : ''}
                  </div>
                </div>
                <div className="font-mono text-sm tabular-nums font-medium text-[#141715] dark:text-[#EEF2F0] whitespace-nowrap shrink-0">
                  {formatVND(item.unitPrice * item.quantity)}
                </div>
              </div>
            ))}
          </div>

          {/* Totals */}
          <div className="py-4 space-y-1.5 text-sm">
            <div className="flex justify-between text-[#5F6662] dark:text-[#9AA39E]">
              <span>Tạm tính</span>
              <span className="font-mono tabular-nums">{formatVND(order.subtotal)}</span>
            </div>
            {order.discount > 0 && (
              <div className="flex justify-between text-emerald-700 dark:text-emerald-400">
                <span>Giảm giá</span>
                <span className="font-mono tabular-nums">-{formatVND(order.discount)}</span>
              </div>
            )}
            <div className="flex justify-between pt-2 text-base font-bold text-[#141715] dark:text-[#EEF2F0]">
              <span>Tổng cộng</span>
              <span className="font-mono tabular-nums">{formatVND(order.total)}</span>
            </div>
            {order.paymentMethod === 'cash' && order.cashReceived ? (
              <div className="flex justify-between text-xs text-[#5F6662] dark:text-[#9AA39E] pt-1">
                <span>Khách đưa {formatVND(order.cashReceived)}</span>
                <span className="font-mono tabular-nums">
                  Thối {formatVND(change)}
                </span>
              </div>
            ) : null}
          </div>

          <div className="pt-3 text-center text-xs text-[#5F6662] dark:text-[#9AA39E] border-t border-dashed border-[#D5D8D4] dark:border-white/[0.14]">
            <p className="mt-1">
              WiFi: <span className="font-mono">{settings.wifiName}</span> /{' '}
              <span className="font-mono">{settings.wifiPassword}</span>
            </p>
            <p className="mt-2 leading-relaxed">{settings.receiptFooter}</p>
          </div>
          {order.editLog && order.editLog.length > 0 && (
            <div className="mt-4 pt-3 border-t border-dashed border-[#D5D8D4] dark:border-white/[0.14]">
              <button
                type="button"
                onClick={() => setShowLog((v) => !v)}
                className="w-full flex items-center justify-between text-xs text-[#5F6662] dark:text-[#9AA39E] hover:text-[#141715] dark:hover:text-[#EEF2F0] cursor-pointer"
              >
                <span className="inline-flex items-center gap-1.5 font-medium">
                  <History className="h-3.5 w-3.5" />
                  {lang === 'vi'
                    ? `Đã chỉnh sửa ${order.editLog.length} lần`
                    : `Edited ${order.editLog.length} ${order.editLog.length === 1 ? 'time' : 'times'}`}
                </span>
                <span className="text-[11px] font-medium">
                  {showLog ? (lang === 'vi' ? 'Ẩn' : 'Hide') : lang === 'vi' ? 'Xem' : 'View'}
                </span>
              </button>
              {showLog && (
                <div className="mt-2.5 space-y-2 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.04] p-3">
                  {order.editLog.map((entry) => (
                    <div key={entry.id} className="text-[11px] space-y-0.5">
                      <div className="flex items-center justify-between gap-2 text-[#5F6662] dark:text-[#9AA39E]">
                        <span className="font-mono tabular-nums">{entry.at}</span>
                        {entry.previousTotal !== entry.newTotal && (
                          <span className="font-mono tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                            {formatVND(entry.previousTotal)} → {formatVND(entry.newTotal)}
                          </span>
                        )}
                      </div>
                      <p className="text-[#141715] dark:text-[#EEF2F0]">{entry.summary}</p>
                      {entry.reason && (
                        <p className="text-[#5F6662] dark:text-[#9AA39E]">{entry.reason}</p>
                      )}
                    </div>
                  ))}
                </div>
              )}
            </div>
          )}
        </div>

        {/* Actions */}
        <div className="px-5 pb-6 pt-2 flex flex-wrap gap-2">
          {onUpdateStatus && order.status === 'preparing' && (
            <button
              type="button"
              onClick={() => onUpdateStatus(order.id, 'completed')}
              className="flex-1 min-h-[44px] flex items-center justify-center gap-1.5 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-sm font-medium transition-all active:scale-[0.98] cursor-pointer whitespace-nowrap px-3"
            >
              <Check className="h-4 w-4" />
              {t('complete')}
            </button>
          )}
          {onPrintKitchen && order.status === 'preparing' && (
            <button
              type="button"
              onClick={() => onPrintKitchen(order)}
              className="min-h-[44px] flex items-center justify-center gap-1.5 rounded-xl bg-amber-50 hover:bg-amber-100 dark:bg-amber-500/15 dark:hover:bg-amber-500/25 text-amber-800 dark:text-amber-300 text-sm font-medium transition-all active:scale-[0.98] cursor-pointer whitespace-nowrap px-3.5"
            >
              <Printer className="h-4 w-4" />
              {lang === 'vi' ? 'In bếp' : 'Kitchen'}
            </button>
          )}
          {onEdit && (
            <button
              type="button"
              onClick={() => onEdit(order)}
              className="min-h-[44px] flex items-center justify-center gap-1.5 rounded-xl bg-[#F2F3F0] hover:bg-[#E7E9E4] dark:bg-white/[0.08] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0] text-sm font-medium transition-all active:scale-[0.98] cursor-pointer whitespace-nowrap px-4"
            >
              <Pencil className="h-4 w-4" />
              {t('editOrder')}
            </button>
          )}
          <button
            type="button"
            onClick={() => window.print()}
            className="flex-1 min-h-[44px] flex items-center justify-center gap-1.5 rounded-xl bg-[#F2F3F0] hover:bg-[#E7E9E4] dark:bg-white/[0.08] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0] text-sm font-medium transition-all active:scale-[0.98] cursor-pointer whitespace-nowrap px-3"
          >
            <Printer className="h-4 w-4" />
            {t('printBill')}
          </button>
        </div>
      </div>
    </div>
  );
};
