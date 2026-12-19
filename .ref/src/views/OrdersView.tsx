import React, { useMemo, useState } from 'react';
import { Check, Coffee, Pencil, Printer, Search, XCircle } from 'lucide-react';
import { Order, OrderStatus } from '../types';
import {
  formatVND,
  ORDER_STATUS_META,
  PAYMENT_LABELS,
} from '../utils/format';
import { useI18n } from '../i18n';

interface OrdersViewProps {
  orders: Order[];
  onSelectOrder: (order: Order) => void;
  onEditOrder: (order: Order) => void;
  onUpdateStatus: (orderId: string, status: OrderStatus) => void;
  onOpenBarista?: () => void;
  onPrintKitchen?: (order: Order) => void;
}

export const OrdersView: React.FC<OrdersViewProps> = ({
  orders,
  onSelectOrder,
  onEditOrder,
  onUpdateStatus,
  onOpenBarista,
  onPrintKitchen,
}) => {
  const { lang, t } = useI18n();
  const [filter, setFilter] = useState<'all' | OrderStatus>('all');
  const [query, setQuery] = useState('');

  const FILTERS: { id: 'all' | OrderStatus; label: string }[] = [
    { id: 'all', label: t('all') },
    { id: 'preparing', label: lang === 'vi' ? 'Đang pha' : 'Preparing' },
    { id: 'completed', label: t('complete') },
    { id: 'cancelled', label: lang === 'vi' ? 'Đã hủy' : 'Cancelled' },
  ];

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return orders.filter((o) => {
      const matchStatus = filter === 'all' || o.status === filter;
      const matchQ =
        !q ||
        o.code.toLowerCase().includes(q) ||
        (o.customerName ?? '').toLowerCase().includes(q) ||
        o.items.some((i) => i.name.toLowerCase().includes(q));
      return matchStatus && matchQ;
    });
  }, [orders, filter, query]);

  const counts = useMemo(() => {
    return {
      all: orders.length,
      preparing: orders.filter((o) => o.status === 'preparing').length,
      completed: orders.filter((o) => o.status === 'completed').length,
      cancelled: orders.filter((o) => o.status === 'cancelled').length,
    };
  }, [orders]);

  return (
    <div className="space-y-5 pb-6">
      <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-4">
        <div>
          <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
            {lang === 'vi'
              ? `Quản lý đơn · ${orders.length} đơn hôm nay`
              : `Order manager · ${orders.length} orders today`}
          </p>
          <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
            {lang === 'vi' ? 'Đơn hàng' : 'Orders'}
          </h1>
        </div>

        <div className="flex flex-col sm:flex-row sm:items-center gap-2.5 w-full sm:w-auto">
          {onOpenBarista && (
            <button
              type="button"
              onClick={onOpenBarista}
              className="h-11 px-4 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-xs font-semibold inline-flex items-center justify-center gap-1.5 whitespace-nowrap cursor-pointer shrink-0"
            >
              <Coffee className="h-4 w-4" />
              <span>{lang === 'vi' ? 'Hàng chờ pha chế' : 'Barista queue'}</span>
              {counts.preparing > 0 && (
                <span className="font-mono opacity-90">({counts.preparing})</span>
              )}
            </button>
          )}
          <div className="relative w-full sm:w-64">
            <Search className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-[#5F6662] dark:text-[#9AA39E]" />
            <input
              type="text"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder={
                lang === 'vi'
                  ? 'Tìm mã đơn, tên khách, món...'
                  : 'Search code, customer, drink...'
              }
              className="w-full h-11 rounded-xl bg-white dark:bg-[#171B18] border border-black/[0.07] dark:border-white/[0.08] pl-9 pr-3 text-sm text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38] dark:focus:border-[#3D9A72]"
            />
          </div>
        </div>
      </div>

      {/* Filter segmented bar */}
      <div className="flex items-center gap-1.5 overflow-x-auto no-scrollbar pb-1">
        {FILTERS.map((f) => {
          const active = filter === f.id;
          return (
            <button
              key={f.id}
              type="button"
              onClick={() => setFilter(f.id)}
              className={`min-h-[38px] px-4 rounded-xl text-xs font-medium whitespace-nowrap shrink-0 transition-colors cursor-pointer ${
                active
                  ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                  : 'bg-white dark:bg-[#171B18] text-[#5F6662] dark:text-[#9AA39E] border border-black/[0.06] dark:border-white/[0.07]'
              }`}
            >
              {f.label} <span className="font-mono opacity-75 ml-1">{counts[f.id]}</span>
            </button>
          );
        })}
      </div>

      {/* Orders list */}
      <div className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
        {filtered.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-medium text-[#141715] dark:text-[#EEF2F0]">
              Không có đơn hàng nào
            </p>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-1">
              Thử đổi bộ lọc hoặc tạo đơn mới từ Quầy bán hàng.
            </p>
          </div>
        ) : (
          filtered.map((order) => {
            const meta = ORDER_STATUS_META[order.status];
            return (
              <div
                key={order.id}
                className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 px-5 sm:px-6 py-4 hover:bg-[#F8F9F7] dark:hover:bg-white/[0.025] transition-colors"
              >
                <button
                  type="button"
                  onClick={() => onSelectOrder(order)}
                  className="min-w-0 flex-1 text-left cursor-pointer"
                >
                  <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5 text-xs">
                    <span className="font-mono font-semibold text-[#141715] dark:text-[#EEF2F0]">
                      {order.code}
                    </span>
                    <span className="font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                      {order.timeLabel}
                    </span>
                    <span aria-hidden="true" className="text-[#C6CBC7] dark:text-white/20">
                      ·
                    </span>
                    <span className={`font-medium ${meta.colorClass}`}>
                      {meta.label}
                    </span>
                    <span aria-hidden="true" className="text-[#C6CBC7] dark:text-white/20">
                      ·
                    </span>
                    <span className="text-[#5F6662] dark:text-[#9AA39E]">
                      {order.tableLabel ?? order.channel}
                    </span>
                    {order.customerName && (
                      <>
                        <span aria-hidden="true" className="text-[#C6CBC7] dark:text-white/20">
                          ·
                        </span>
                        <span className="text-[#141715] dark:text-[#EEF2F0] font-medium">
                          {order.customerName}
                        </span>
                      </>
                    )}
                  </div>

                  <p className="mt-1 text-sm text-[#3F4642] dark:text-[#C4CCC8]">
                    {order.items
                      .map((i) => `${i.quantity}× ${i.name}`)
                      .join(', ')}
                  </p>
                </button>

                <div className="flex items-center justify-between sm:justify-end gap-4 shrink-0">
                  <div className="text-left sm:text-right">
                    <div className="font-mono text-sm font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                      {formatVND(order.total)}
                    </div>
                    <div className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">
                      {PAYMENT_LABELS[order.paymentMethod]}
                    </div>
                  </div>

                  <div className="flex items-center gap-1.5">
                    <button
                      type="button"
                      onClick={() => onEditOrder(order)}
                      className="min-h-[38px] px-3 rounded-xl bg-[#F2F3F0] hover:bg-[#E5E8E2] dark:bg-white/[0.06] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0] text-xs font-medium inline-flex items-center gap-1.5 cursor-pointer whitespace-nowrap"
                    >
                      <Pencil className="h-3.5 w-3.5" />
                      {t('edit')}
                    </button>
                    {order.status === 'preparing' && (
                      <>
                        {onPrintKitchen && (
                          <button
                            type="button"
                            onClick={() => onPrintKitchen(order)}
                            className={`h-[38px] w-[38px] rounded-xl flex items-center justify-center transition-all active:scale-[0.96] cursor-pointer ${
                              order.kitchenPrintedAt
                                ? 'bg-emerald-50 text-emerald-700 hover:bg-emerald-100 dark:bg-emerald-500/15 dark:text-emerald-400'
                                : 'bg-[#F2F3F0] hover:bg-[#E5E8E2] dark:bg-white/[0.06] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0]'
                            }`}
                            title={
                              lang === 'vi'
                                ? order.kitchenPrintedAt
                                  ? `Đã in bếp lúc ${order.kitchenPrintedAt}`
                                  : 'Gửi phiếu in bếp'
                                : order.kitchenPrintedAt
                                ? `Sent to kitchen at ${order.kitchenPrintedAt}`
                                : 'Print kitchen ticket'
                            }
                            aria-label={lang === 'vi' ? 'Gửi phiếu bếp' : 'Print kitchen ticket'}
                          >
                            <Printer className="h-4 w-4" />
                          </button>
                        )}
                        <button
                          type="button"
                          onClick={() => onUpdateStatus(order.id, 'completed')}
                          className="min-h-[38px] px-3 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-xs font-medium inline-flex items-center gap-1.5 transition-all active:scale-[0.98] cursor-pointer whitespace-nowrap"
                        >
                          <Check className="h-3.5 w-3.5" />
                          {t('done')}
                        </button>
                        <button
                          type="button"
                          onClick={() => onUpdateStatus(order.id, 'cancelled')}
                          className="h-[38px] w-[38px] rounded-xl bg-[#F2F3F0] hover:bg-rose-50 hover:text-rose-600 dark:bg-white/[0.06] dark:hover:bg-rose-500/15 dark:hover:text-rose-400 text-[#5F6662] dark:text-[#9AA39E] flex items-center justify-center cursor-pointer"
                          aria-label="Hủy đơn"
                        >
                          <XCircle className="h-4 w-4" />
                        </button>
                      </>
                    )}
                  </div>
                </div>
              </div>
            );
          })
        )}
      </div>
    </div>
  );
};
