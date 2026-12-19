import React, { useEffect, useState } from 'react';
import { Check, Printer, Send, X } from 'lucide-react';
import { Order, StoreSettings } from '../types';
import { formatDateShort } from '../utils/format';
import { useI18n } from '../i18n';

interface KitchenTicketModalProps {
  order: Order | null;
  settings: StoreSettings;
  onClose: () => void;
  onMarkPrinted: (orderId: string) => void;
}

export const KitchenTicketModal: React.FC<KitchenTicketModalProps> = ({
  order,
  settings,
  onClose,
  onMarkPrinted,
}) => {
  const { lang } = useI18n();
  const [sendState, setSendState] = useState<'idle' | 'sending' | 'sent'>('idle');
  const [printerTarget, setPrinterTarget] = useState<'bar' | 'kitchen'>('bar');

  useEffect(() => {
    setSendState('idle');
  }, [order?.id]);

  if (!order) return null;

  const totalCups = order.items.reduce((sum, item) => sum + item.quantity, 0);

  const handleSendToPrinter = (triggerBrowserPrint: boolean) => {
    setSendState('sending');
    onMarkPrinted(order.id);

    window.setTimeout(() => {
      setSendState('sent');
      if (triggerBrowserPrint) {
        document.body.classList.add('printing-kitchen-ticket');
        window.print();
        window.setTimeout(() => {
          document.body.classList.remove('printing-kitchen-ticket');
        }, 400);
      }
    }, 380);
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 backdrop-blur-[2px] p-0 sm:p-4 animate-backdrop-enter"
      onClick={onClose}
      role="dialog"
      aria-modal="true"
      aria-label={
        lang === 'vi' ? `Phiếu bếp đơn ${order.code}` : `Kitchen ticket ${order.code}`
      }
    >
      <div
        className="w-full sm:max-w-[380px] max-h-[92vh] overflow-y-auto rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] shadow-2xl animate-modal-enter"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="sm:hidden flex justify-center pt-3 pb-1">
          <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
        </div>

        {/* Header */}
        <div className="flex items-center justify-between px-5 py-3.5 border-b border-[#EAEBE8] dark:border-white/[0.07]">
          <div className="flex items-center gap-2">
            <Printer className="h-4 w-4 text-[#1C4B38] dark:text-[#6EE7B7]" />
            <span className="text-sm font-bold text-[#141715] dark:text-[#EEF2F0]">
              {lang === 'vi' ? 'Máy in bếp / Quầy pha' : 'Kitchen Ticket Printer'}
            </span>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="flex h-9 w-9 items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:text-[#9AA39E] dark:hover:bg-white/[0.08] transition-colors cursor-pointer"
            aria-label={lang === 'vi' ? 'Đóng' : 'Close'}
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        {/* Printer station selector */}
        <div className="px-5 pt-4">
          <div className="grid grid-cols-2 gap-1.5 rounded-xl bg-[#F2F3F0] dark:bg-white/[0.06] p-1">
            {(
              [
                ['bar', lang === 'vi' ? 'Quầy pha chế (Bar)' : 'Barista Station'],
                ['kitchen', lang === 'vi' ? 'Máy in bếp (Kitchen)' : 'Kitchen Printer'],
              ] as const
            ).map(([id, label]) => (
              <button
                key={id}
                type="button"
                onClick={() => setPrinterTarget(id)}
                className={`min-h-[34px] rounded-lg text-xs font-medium transition-all cursor-pointer ${
                  printerTarget === id
                    ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                    : 'text-[#5F6662] dark:text-[#9AA39E]'
                }`}
              >
                {label}
              </button>
            ))}
          </div>
        </div>

        {/* Thermal ticket preview (isolated for print) */}
        <div className="px-5 py-4">
          <div className="print-ticket-zone rounded-2xl border border-dashed border-[#CFD4CF] dark:border-white/[0.18] bg-[#FCFBF9] dark:bg-[#111512] p-5 text-[#141715] dark:text-[#EEF2F0] font-mono">
            <div className="text-center pb-3 border-b border-dashed border-[#CFD4CF] dark:border-white/[0.16]">
              <p className="text-[11px] uppercase tracking-[0.14em] text-[#5F6662] dark:text-[#9AA39E]">
                {printerTarget === 'bar'
                  ? 'PHIẾU QUẦY PHA CHẾ'
                  : 'PHIẾU GỌI MÓN · BẾP'}
              </p>
              <p className="mt-1 text-2xl font-bold tracking-tight tabular-nums">
                {order.code}
              </p>
              <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-1">
                {settings.shopName} · {order.tableLabel ?? order.channel}
              </p>
              <p className="text-[11px] tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                {formatDateShort(order.createdAt)} · {order.timeLabel}
              </p>
              {order.customerName && (
                <p className="mt-1 text-xs font-semibold">
                  {lang === 'vi' ? 'Khách:' : 'Guest:'} {order.customerName}
                </p>
              )}
              {order.kitchenPrintCount && order.kitchenPrintCount > 0 && (
                <p className="mt-1 text-[10px] font-semibold uppercase tracking-wide text-amber-700 dark:text-amber-400">
                  {lang === 'vi'
                    ? `Bản in lại #${order.kitchenPrintCount + 1}`
                    : `Reprint #${order.kitchenPrintCount + 1}`}
                </p>
              )}
            </div>

            <div className="py-3.5 space-y-3 border-b border-dashed border-[#CFD4CF] dark:border-white/[0.16]">
              {order.items.map((item, idx) => (
                <div key={`${item.menuItemId}-${idx}`} className="space-y-0.5">
                  <div className="flex items-start justify-between gap-2 text-sm font-bold">
                    <span>
                      {item.quantity}× {item.name}
                    </span>
                    <span className="text-xs px-1.5 py-0.5 rounded bg-black/[0.06] dark:bg-white/[0.1] shrink-0">
                      {item.size}
                    </span>
                  </div>
                  <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] pl-5">
                    Đường {item.sugar} · {item.ice}
                  </p>
                  {item.note && (
                    <p className="text-[11px] font-semibold text-amber-800 dark:text-amber-300 pl-5">
                      → {item.note}
                    </p>
                  )}
                </div>
              ))}
            </div>

            {order.note && (
              <div className="py-2.5 text-xs border-b border-dashed border-[#CFD4CF] dark:border-white/[0.16]">
                <span className="font-bold">
                  {lang === 'vi' ? 'GHI CHÚ:' : 'NOTE:'}
                </span>{' '}
                {order.note}
              </div>
            )}

            <div className="pt-3 flex items-center justify-between text-xs font-bold">
              <span>{lang === 'vi' ? 'TỔNG SỐ MÓN' : 'TOTAL ITEMS'}</span>
              <span className="tabular-nums">{totalCups}</span>
            </div>
          </div>
        </div>

        {/* Status feedback + Actions */}
        <div className="px-5 pb-6 space-y-2.5">
          {sendState === 'sent' && (
            <div className="flex items-center justify-center gap-1.5 rounded-xl bg-emerald-50 dark:bg-emerald-500/15 py-2 px-3 text-xs font-medium text-emerald-700 dark:text-emerald-300 animate-expand-enter">
              <Check className="h-3.5 w-3.5" />
              <span>
                {lang === 'vi'
                  ? `Đã gửi phiếu ${order.code} đến ${printerTarget === 'bar' ? 'quầy pha chế' : 'máy in bếp'}`
                  : `Ticket ${order.code} sent to ${printerTarget === 'bar' ? 'barista station' : 'kitchen printer'}`}
              </span>
            </div>
          )}

          <div className="grid grid-cols-2 gap-2">
            <button
              type="button"
              disabled={sendState === 'sending'}
              onClick={() => handleSendToPrinter(false)}
              className="min-h-[46px] flex items-center justify-center gap-1.5 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] disabled:opacity-60 dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-xs font-semibold transition-all active:scale-[0.98] cursor-pointer px-3"
            >
              <Send className="h-4 w-4" />
              {sendState === 'sending'
                ? lang === 'vi'
                  ? 'Đang gửi...'
                  : 'Sending...'
                : lang === 'vi'
                ? 'Gửi lệnh in'
                : 'Send to printer'}
            </button>

            <button
              type="button"
              disabled={sendState === 'sending'}
              onClick={() => handleSendToPrinter(true)}
              className="min-h-[46px] flex items-center justify-center gap-1.5 rounded-xl bg-[#141715] hover:bg-black disabled:opacity-60 dark:bg-[#EEF2F0] dark:text-[#0E110F] text-white text-xs font-semibold transition-all active:scale-[0.98] cursor-pointer px-3"
            >
              <Printer className="h-4 w-4" />
              {lang === 'vi' ? 'In phiếu ngay' : 'Print ticket'}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
};
