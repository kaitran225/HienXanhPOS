import React, { useEffect, useMemo, useState } from 'react';
import { Check, Clock, Printer, RotateCcw } from 'lucide-react';
import { Order, OrderStatus } from '../types';
import { useI18n } from '../i18n';

interface BaristaViewProps {
  orders: Order[];
  onUpdateStatus: (orderId: string, status: OrderStatus) => void;
  onSelectOrder: (order: Order) => void;
  onPrintKitchen?: (order: Order) => void;
}

function formatElapsed(iso: string, nowMs: number): { label: string; mins: number } {
  const start = new Date(iso).getTime();
  const diffSec = Math.max(0, Math.floor((nowMs - start) / 1000));
  const mins = Math.floor(diffSec / 60);
  const secs = diffSec % 60;
  if (mins >= 60) {
    return { label: `${Math.floor(mins / 60)}h ${mins % 60}m`, mins };
  }
  return { label: `${mins}:${String(secs).padStart(2, '0')}`, mins };
}

export const BaristaView: React.FC<BaristaViewProps> = ({
  orders,
  onUpdateStatus,
  onSelectOrder,
  onPrintKitchen,
}) => {
  const { lang } = useI18n();
  const [nowMs, setNowMs] = useState(() => Date.now());
  const [checkedLines, setCheckedLines] = useState<Record<string, boolean>>({});

  useEffect(() => {
    const timer = window.setInterval(() => setNowMs(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, []);

  // Oldest preparing order first (FIFO for baristas)
  const queue = useMemo(
    () =>
      orders
        .filter((o) => o.status === 'preparing')
        .sort(
          (a, b) =>
            new Date(a.createdAt).getTime() - new Date(b.createdAt).getTime()
        ),
    [orders]
  );

  const recentDone = useMemo(
    () => orders.filter((o) => o.status === 'completed').slice(0, 4),
    [orders]
  );

  const toggleLine = (key: string) => {
    setCheckedLines((prev) => ({ ...prev, [key]: !prev[key] }));
  };

  return (
    <div className="space-y-6 pb-6">
      <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-3">
        <div>
          <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
            {lang === 'vi'
              ? 'Màn hình pha chế theo thứ tự đến trước (FIFO)'
              : 'Barista drink preparation queue (FIFO order)'}
          </p>
          <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
            {lang === 'vi' ? 'Hàng chờ pha chế' : 'Barista queue'}{' '}
            <span className="font-mono text-[#1C4B38] dark:text-[#6EE7B7]">
              ({queue.length})
            </span>
          </h1>
        </div>
      </div>

      {queue.length === 0 ? (
        <div className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] py-16 px-6 text-center">
          <div className="mx-auto mb-3 h-12 w-12 rounded-2xl bg-[#EEF3EF] dark:bg-[#1C4B38]/30 text-[#1C4B38] dark:text-[#6EE7B7] flex items-center justify-center">
            <Check className="h-6 w-6" />
          </div>
          <h2 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0]">
            {lang === 'vi' ? 'Đã pha xong toàn bộ đơn' : 'All drinks are ready'}
          </h2>
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-1">
            {lang === 'vi'
              ? 'Đơn mới từ Quầy bán hàng sẽ tự động xuất hiện tại đây.'
              : 'New orders from the POS counter will appear here automatically.'}
          </p>
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-4 items-start">
          {queue.map((order) => {
            const elapsed = formatElapsed(order.createdAt, nowMs);
            const isLate = elapsed.mins >= 10;
            const isWarn = elapsed.mins >= 5 && elapsed.mins < 10;
            const allChecked =
              order.items.length > 0 &&
              order.items.every((_, idx) => checkedLines[`${order.id}-${idx}`]);

            return (
              <article
                key={order.id}
                className="flex flex-col rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.07] dark:border-white/[0.08] overflow-hidden"
              >
                {/* Ticket header */}
                <div className="flex items-center justify-between gap-3 px-5 py-3.5 border-b border-[#EAEBE8] dark:border-white/[0.07] bg-[#F9FAF8] dark:bg-white/[0.03]">
                  <button
                    type="button"
                    onClick={() => onSelectOrder(order)}
                    className="text-left cursor-pointer"
                  >
                    <div className="font-mono text-base font-bold text-[#141715] dark:text-[#EEF2F0]">
                      {order.code}
                    </div>
                    <div className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">
                      {order.tableLabel ?? order.channel}
                      {order.customerName ? ` · ${order.customerName}` : ''}
                    </div>
                  </button>

                  <div
                    className={`flex items-center gap-1.5 font-mono text-xs font-semibold tabular-nums ${
                      isLate
                        ? 'text-rose-700 dark:text-rose-400'
                        : isWarn
                        ? 'text-amber-700 dark:text-amber-400'
                        : 'text-[#5F6662] dark:text-[#9AA39E]'
                    }`}
                  >
                    <Clock className="h-3.5 w-3.5" />
                    <span>{elapsed.label}</span>
                  </div>
                </div>

                {/* Drink prep checklist */}
                <div className="divide-y divide-[#EAEBE8] dark:divide-white/[0.06] flex-1">
                  {order.items.map((item, idx) => {
                    const key = `${order.id}-${idx}`;
                    const done = Boolean(checkedLines[key]);
                    return (
                      <button
                        key={key}
                        type="button"
                        onClick={() => toggleLine(key)}
                        className="w-full flex items-start gap-3 px-5 py-3.5 text-left hover:bg-[#F8F9F7] dark:hover:bg-white/[0.03] transition-colors cursor-pointer"
                      >
                        <span
                          className={`mt-0.5 h-5 w-5 rounded-md border flex items-center justify-center shrink-0 transition-colors ${
                            done
                              ? 'bg-[#1C4B38] border-[#1C4B38] text-white dark:bg-[#3D9A72] dark:border-[#3D9A72]'
                              : 'border-[#C9CEC9] dark:border-white/25'
                          }`}
                        >
                          {done && <Check className="h-3.5 w-3.5" />}
                        </span>
                        <div className={`min-w-0 flex-1 ${done ? 'opacity-45 line-through' : ''}`}>
                          <div className="flex items-baseline justify-between gap-2">
                            <span className="text-[15px] font-bold text-[#141715] dark:text-[#EEF2F0]">
                              {item.name}
                            </span>
                            <span className="font-mono text-sm font-bold text-[#1C4B38] dark:text-[#6EE7B7] shrink-0">
                              ×{item.quantity}
                            </span>
                          </div>
                          <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                            Size {item.size} · Đường {item.sugar} · {item.ice}
                          </p>
                          {item.note && (
                            <p className="text-xs font-semibold text-amber-700 dark:text-amber-400 mt-1">
                              {lang === 'vi' ? 'Ghi chú:' : 'Note:'} {item.note}
                            </p>
                          )}
                        </div>
                      </button>
                    );
                  })}
                </div>

                {order.note && (
                  <div className="px-5 py-2.5 text-xs bg-amber-50/70 dark:bg-amber-500/10 text-amber-800 dark:text-amber-300 border-t border-[#EAEBE8] dark:border-white/[0.06]">
                    {order.note}
                  </div>
                )}

                {/* Complete & Print Kitchen Ticket CTAs */}
                <div className="p-4 pt-3 border-t border-[#EAEBE8] dark:border-white/[0.06] space-y-2">
                  {order.kitchenPrintedAt && (
                    <p className="text-[11px] font-mono tabular-nums text-emerald-700 dark:text-emerald-400 text-center">
                      {lang === 'vi'
                        ? `Đã gửi bếp lúc ${order.kitchenPrintedAt} (${order.kitchenPrintCount ?? 1} lần)`
                        : `Printed to kitchen at ${order.kitchenPrintedAt} (×${order.kitchenPrintCount ?? 1})`}
                    </p>
                  )}
                  <div className="flex items-center gap-2">
                    {onPrintKitchen && (
                      <button
                        type="button"
                        onClick={() => onPrintKitchen(order)}
                        className="h-[48px] px-3.5 rounded-xl bg-[#F2F3F0] hover:bg-[#E5E8E2] dark:bg-white/[0.08] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0] text-xs font-semibold inline-flex items-center justify-center gap-1.5 transition-all active:scale-[0.98] cursor-pointer whitespace-nowrap shrink-0"
                        title={lang === 'vi' ? 'Gửi phiếu in bếp' : 'Send kitchen ticket'}
                        aria-label={lang === 'vi' ? `In bếp đơn ${order.code}` : `Print kitchen ticket ${order.code}`}
                      >
                        <Printer className="h-4 w-4" />
                        <span>{lang === 'vi' ? 'In bếp' : 'Print'}</span>
                      </button>
                    )}
                    <button
                      type="button"
                      onClick={() => onUpdateStatus(order.id, 'completed')}
                      className={`flex-1 min-h-[48px] rounded-xl text-sm font-semibold flex items-center justify-center gap-2 transition-all active:scale-[0.98] cursor-pointer ${
                        allChecked
                          ? 'bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white'
                          : 'bg-[#141715] hover:bg-black dark:bg-[#EEF2F0] dark:text-[#0E110F] text-white'
                      }`}
                    >
                      <Check className="h-4 w-4" />
                      {lang === 'vi' ? 'Hoàn thành' : 'Mark ready'}
                    </button>
                  </div>
                </div>
              </article>
            );
          })}
        </div>
      )}

      {/* Recently completed recall bar */}
      {recentDone.length > 0 && (
        <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 space-y-3">
          <h2 className="text-xs font-semibold text-[#5F6662] dark:text-[#9AA39E]">
            {lang === 'vi' ? 'Vừa hoàn thành gần đây' : 'Recently completed'}
          </h2>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-2.5">
            {recentDone.map((order) => (
              <div
                key={order.id}
                className="flex items-center justify-between gap-2 rounded-2xl bg-[#F6F6F4] dark:bg-white/[0.04] px-3.5 py-2.5"
              >
                <div className="min-w-0">
                  <div className="font-mono text-xs font-semibold text-[#141715] dark:text-[#EEF2F0]">
                    {order.code}
                  </div>
                  <div className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] truncate">
                    {order.items.map((i) => `${i.quantity} ${i.name}`).join(', ')}
                  </div>
                </div>
                <button
                  type="button"
                  onClick={() => onUpdateStatus(order.id, 'preparing')}
                  title={lang === 'vi' ? 'Đưa lại vào hàng chờ' : 'Recall to queue'}
                  className="h-8 w-8 shrink-0 rounded-lg bg-white dark:bg-[#171B18] text-[#5F6662] hover:text-[#141715] dark:hover:text-[#EEF2F0] flex items-center justify-center cursor-pointer"
                  aria-label={`Recall ${order.code}`}
                >
                  <RotateCcw className="h-3.5 w-3.5" />
                </button>
              </div>
            ))}
          </div>
        </section>
      )}
    </div>
  );
};
