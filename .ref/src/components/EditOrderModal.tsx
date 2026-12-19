import React, { useMemo, useState } from 'react';
import { History, Minus, Plus, Trash2, X } from 'lucide-react';
import {
  Customer,
  DiscountRule,
  MenuItem,
  Order,
  OrderItemSummary,
  OrderStatus,
  PaymentMethod,
} from '../types';
import { formatVND, PAYMENT_LABELS } from '../utils/format';
import { useI18n } from '../i18n';

interface EditOrderModalProps {
  order: Order | null;
  menu: MenuItem[];
  customers: Customer[];
  discounts: DiscountRule[];
  onClose: () => void;
  onSave: (updated: Order, reason?: string) => void;
  onDelete: (orderId: string) => void;
}

const SIZE_DIFF = 6000;

export const EditOrderModal: React.FC<EditOrderModalProps> = ({
  order,
  menu,
  customers,
  discounts,
  onClose,
  onSave,
  onDelete,
}) => {
  const { lang, t } = useI18n();
  const [items, setItems] = useState<OrderItemSummary[]>(() => order?.items ?? []);
  const [discount, setDiscount] = useState<string>(() => String(order?.discount ?? 0));
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>(
    () => order?.paymentMethod ?? 'cash'
  );
  const [status, setStatus] = useState<OrderStatus>(() => order?.status ?? 'preparing');
  const [customerId, setCustomerId] = useState<string>(() => order?.customerId ?? '');
  const [note, setNote] = useState<string>(() => order?.note ?? '');
  const [editReason, setEditReason] = useState<string>('');
  const [cashReceived, setCashReceived] = useState<string>(() =>
    order?.cashReceived ? String(order.cashReceived) : ''
  );
  const [addItemId, setAddItemId] = useState<string>(menu[0]?.id ?? '');
  const [confirmDelete, setConfirmDelete] = useState(false);

  const subtotal = useMemo(
    () => items.reduce((sum, line) => sum + line.unitPrice * line.quantity, 0),
    [items]
  );

  const discountNum = useMemo(
    () => Math.min(subtotal, Math.max(0, Number(discount.replace(/[^0-9]/g, '')) || 0)),
    [discount, subtotal]
  );

  const total = Math.max(0, subtotal - discountNum);

  const cashReceivedNum = Number(cashReceived.replace(/[^0-9]/g, '')) || 0;
  const changeAmount =
    paymentMethod === 'cash' && cashReceivedNum > total
      ? cashReceivedNum - total
      : 0;

  if (!order) return null;

  const updateLine = (idx: number, patch: Partial<OrderItemSummary>) => {
    setItems((prev) =>
      prev.map((line, i) => (i === idx ? { ...line, ...patch } : line))
    );
  };

  const changeLineQty = (idx: number, delta: number) => {
    setItems((prev) =>
      prev
        .map((line, i) =>
          i === idx ? { ...line, quantity: line.quantity + delta } : line
        )
        .filter((line) => line.quantity > 0)
    );
  };

  const toggleLineSize = (idx: number) => {
    setItems((prev) =>
      prev.map((line, i) => {
        if (i !== idx) return line;
        const nextSize: 'M' | 'L' = line.size === 'M' ? 'L' : 'M';
        const priceDelta = nextSize === 'L' ? SIZE_DIFF : -SIZE_DIFF;
        return {
          ...line,
          size: nextSize,
          unitPrice: Math.max(0, line.unitPrice + priceDelta),
        };
      })
    );
  };

  const handleAddLine = () => {
    const selected = menu.find((m) => m.id === addItemId);
    if (!selected) return;
    setItems((prev) => [
      ...prev,
      {
        menuItemId: selected.id,
        name: selected.name,
        quantity: 1,
        unitPrice: selected.price,
        size: 'M',
        sugar: '70%',
        ice: 'Vừa',
      },
    ]);
  };

  const handleApplyRule = (ruleId: string) => {
    const rule = discounts.find((d) => d.id === ruleId);
    if (!rule) return;
    const next =
      rule.type === 'percent'
        ? Math.round((subtotal * (rule.value / 100)) / 1000) * 1000
        : rule.value;
    setDiscount(String(Math.min(subtotal, next)));
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (items.length === 0) return;
    const customer = customers.find((c) => c.id === customerId);
    onSave(
      {
        ...order,
        items,
        subtotal,
        discount: discountNum,
        total,
        paymentMethod,
        status,
        customerId: customer?.id,
        customerName: customer?.name,
        cashReceived:
          paymentMethod === 'cash' && cashReceivedNum > 0
            ? cashReceivedNum
            : undefined,
        note: note.trim() || undefined,
      },
      editReason.trim() || undefined
    );
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 backdrop-blur-[2px] p-0 sm:p-4 animate-backdrop-enter"
      onClick={onClose}
      role="dialog"
      aria-modal="true"
      aria-label={`Sửa đơn ${order.code}`}
    >
      <form
        onSubmit={handleSubmit}
        onClick={(e) => e.stopPropagation()}
        className="w-full sm:max-w-[540px] max-h-[92vh] flex flex-col rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] shadow-2xl overflow-hidden animate-modal-enter"
      >
        {/* Mobile drag handle */}
        <div className="sm:hidden flex justify-center pt-3 pb-1 shrink-0">
          <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
        </div>

        {/* Header */}
        <div className="flex items-center justify-between px-5 py-3.5 border-b border-[#EAEBE8] dark:border-white/[0.07] shrink-0">
          <div>
            <h2 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0]">
              Sửa đơn <span className="font-mono">{order.code}</span>
            </h2>
            <p className="text-xs font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
              {order.dateKey} · {order.timeLabel} · {order.channel}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:text-[#9AA39E] dark:hover:bg-white/[0.08] cursor-pointer"
            aria-label="Đóng"
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        {/* Scrollable body */}
        <div className="flex-1 overflow-y-auto px-5 py-4 space-y-5">
          {/* Items section */}
          <div className="space-y-3">
            <div className="flex items-center justify-between">
              <h3 className="text-xs font-semibold text-[#5F6662] dark:text-[#9AA39E]">
                Món trong đơn ({items.reduce((s, i) => s + i.quantity, 0)} ly)
              </h3>
            </div>

            {items.length === 0 ? (
              <div className="rounded-2xl bg-[#F6F6F4] dark:bg-white/[0.04] p-4 text-center text-xs text-[#5F6662] dark:text-[#9AA39E]">
                Chưa có món nào — hãy thêm ít nhất 1 món bên dưới để lưu đơn.
              </div>
            ) : (
              <div className="divide-y divide-[#EAEBE8] dark:divide-white/[0.06] rounded-2xl border border-[#EAEBE8] dark:border-white/[0.07] overflow-hidden">
                {items.map((line, idx) => (
                  <div
                    key={`${line.menuItemId}-${idx}`}
                    className="p-3.5 space-y-2.5 bg-[#FAFAF8]/60 dark:bg-white/[0.02]"
                  >
                    <div className="flex items-start justify-between gap-3">
                      <div className="min-w-0 flex-1">
                        <div className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                          {line.name}
                        </div>
                        <div className="font-mono text-xs tabular-nums text-[#1C4B38] dark:text-[#6EE7B7] mt-0.5">
                          {formatVND(line.unitPrice)} × {line.quantity} ={' '}
                          <strong>{formatVND(line.unitPrice * line.quantity)}</strong>
                        </div>
                      </div>

                      <div className="flex items-center gap-1 shrink-0 bg-[#EFEFEA] dark:bg-white/[0.06] rounded-xl p-1">
                        <button
                          type="button"
                          onClick={() => changeLineQty(idx, -1)}
                          className="h-7 w-7 flex items-center justify-center rounded-lg bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] cursor-pointer"
                          aria-label={`Giảm ${line.name}`}
                        >
                          <Minus className="h-3.5 w-3.5" />
                        </button>
                        <span className="w-6 text-center font-mono text-xs font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                          {line.quantity}
                        </span>
                        <button
                          type="button"
                          onClick={() => changeLineQty(idx, 1)}
                          className="h-7 w-7 flex items-center justify-center rounded-lg bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] cursor-pointer"
                          aria-label={`Tăng ${line.name}`}
                        >
                          <Plus className="h-3.5 w-3.5" />
                        </button>
                      </div>
                    </div>

                    {/* Inline size / sugar / ice controls */}
                    <div className="flex flex-wrap items-center gap-2 text-xs">
                      <button
                        type="button"
                        onClick={() => toggleLineSize(idx)}
                        className="h-8 px-2.5 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] font-mono text-[11px] font-medium text-[#141715] dark:text-[#EEF2F0] cursor-pointer"
                      >
                        Size {line.size}
                      </button>
                      <select
                        value={line.sugar}
                        onChange={(e) => updateLine(idx, { sugar: e.target.value })}
                        className="h-8 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] px-2 text-[11px] text-[#141715] dark:text-[#EEF2F0]"
                        aria-label="Mức đường"
                      >
                        <option value="0%">Đường 0%</option>
                        <option value="50%">Đường 50%</option>
                        <option value="70%">Đường 70%</option>
                        <option value="100%">Đường 100%</option>
                      </select>
                      <select
                        value={line.ice}
                        onChange={(e) => updateLine(idx, { ice: e.target.value })}
                        className="h-8 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] px-2 text-[11px] text-[#141715] dark:text-[#EEF2F0]"
                        aria-label="Mức đá"
                      >
                        <option value="Ít đá">Ít đá</option>
                        <option value="Vừa">Vừa</option>
                        <option value="Nóng">Nóng</option>
                      </select>
                      <input
                        value={line.note ?? ''}
                        onChange={(e) =>
                          updateLine(idx, { note: e.target.value || undefined })
                        }
                        placeholder="Ghi chú món..."
                        className="flex-1 min-w-[110px] h-8 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] px-2.5 text-[11px] text-[#141715] dark:text-[#EEF2F0]"
                      />
                    </div>
                  </div>
                ))}
              </div>
            )}

            {/* Add extra item row */}
            <div className="flex items-center gap-2">
              <select
                value={addItemId}
                onChange={(e) => setAddItemId(e.target.value)}
                className="flex-1 h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-xs text-[#141715] dark:text-[#EEF2F0]"
                aria-label="Chọn món cần thêm"
              >
                {menu.map((m) => (
                  <option key={m.id} value={m.id}>
                    {m.name} · {formatVND(m.price)}
                  </option>
                ))}
              </select>
              <button
                type="button"
                onClick={handleAddLine}
                className="h-10 px-3.5 rounded-xl bg-[#141715] hover:bg-black dark:bg-[#EEF2F0] dark:text-[#0E110F] text-white text-xs font-medium inline-flex items-center gap-1 whitespace-nowrap cursor-pointer"
              >
                <Plus className="h-3.5 w-3.5" />
                Thêm món
              </button>
            </div>
          </div>

          {/* Order meta fields */}
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 pt-1">
            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Trạng thái đơn
              </label>
              <select
                value={status}
                onChange={(e) => setStatus(e.target.value as OrderStatus)}
                className="w-full h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-xs font-medium text-[#141715] dark:text-[#EEF2F0]"
              >
                <option value="preparing">Đang pha</option>
                <option value="completed">Hoàn thành</option>
                <option value="cancelled">Đã hủy</option>
              </select>
            </div>

            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Phương thức thanh toán
              </label>
              <select
                value={paymentMethod}
                onChange={(e) => setPaymentMethod(e.target.value as PaymentMethod)}
                className="w-full h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-xs font-medium text-[#141715] dark:text-[#EEF2F0]"
              >
                {(['cash', 'vietqr', 'transfer', 'momo'] as PaymentMethod[]).map(
                  (m) => (
                    <option key={m} value={m}>
                      {PAYMENT_LABELS[m]}
                    </option>
                  )
                )}
              </select>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Khách hàng
              </label>
              <select
                value={customerId}
                onChange={(e) => setCustomerId(e.target.value)}
                className="w-full h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-xs text-[#141715] dark:text-[#EEF2F0]"
              >
                <option value="">Khách lẻ</option>
                {customers.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name} · {c.points} điểm
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Giảm giá (đ)
              </label>
              <div className="flex items-center gap-1.5">
                <input
                  inputMode="numeric"
                  value={discount}
                  onChange={(e) => setDiscount(e.target.value)}
                  className="flex-1 min-w-0 h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-xs tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
                {discounts.filter((d) => d.active).length > 0 && (
                  <select
                    defaultValue=""
                    onChange={(e) => {
                      if (e.target.value) handleApplyRule(e.target.value);
                      e.target.value = '';
                    }}
                    className="h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-2 text-[11px] text-[#141715] dark:text-[#EEF2F0]"
                    aria-label="Áp dụng mã giảm giá"
                  >
                    <option value="">Mã</option>
                    {discounts
                      .filter((d) => d.active)
                      .map((d) => (
                        <option key={d.id} value={d.id}>
                          {d.code}
                        </option>
                      ))}
                  </select>
                )}
              </div>
            </div>
          </div>

          {paymentMethod === 'cash' && (
            <div className="flex items-center gap-3 text-xs">
              <div className="flex-1">
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Tiền khách đưa (đ)
                </label>
                <input
                  inputMode="numeric"
                  value={cashReceived}
                  onChange={(e) => setCashReceived(e.target.value)}
                  placeholder={String(total)}
                  className="w-full h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-xs tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div className="pt-5 font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] shrink-0">
                Thối:{' '}
                <strong className="text-[#141715] dark:text-[#EEF2F0]">
                  {formatVND(changeAmount)}
                </strong>
              </div>
            </div>
          )}

          <div>
            <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
              {lang === 'vi' ? 'Ghi chú đơn' : 'Order note'}
            </label>
            <input
              value={note}
              onChange={(e) => setNote(e.target.value)}
              placeholder={
                lang === 'vi' ? 'Ghi chú chung cho đơn hàng...' : 'General order note...'
              }
              className="w-full h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-xs text-[#141715] dark:text-[#EEF2F0]"
            />
          </div>

          <div>
            <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
              {lang === 'vi' ? 'Lý do chỉnh sửa (nhật ký đối soát)' : 'Edit reason (audit log)'}
            </label>
            <input
              value={editReason}
              onChange={(e) => setEditReason(e.target.value)}
              placeholder={t('editReasonPlaceholder')}
              className="w-full h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-xs text-[#141715] dark:text-[#EEF2F0]"
            />
            <p className="mt-1 text-[11px] text-[#5F6662] dark:text-[#9AA39E]">
              {lang === 'vi'
                ? 'Khi lưu, hệ thống tự động tính lại tồn kho nguyên liệu, điểm khách hàng và doanh thu.'
                : 'Saving automatically recalculates ingredient stock, loyalty points, and revenue.'}
            </p>
          </div>

          {order.editLog && order.editLog.length > 0 && (
            <div className="rounded-2xl border border-[#EAEBE8] dark:border-white/[0.07] bg-[#FAFAF8]/70 dark:bg-white/[0.02] p-3.5 space-y-2.5">
              <div className="flex items-center gap-1.5 text-xs font-semibold text-[#5F6662] dark:text-[#9AA39E]">
                <History className="h-3.5 w-3.5" />
                <span>
                  {t('editLogTitle')} ({order.editLog.length})
                </span>
              </div>
              <div className="divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
                {order.editLog.map((entry) => (
                  <div key={entry.id} className="py-2 first:pt-0 last:pb-0 text-xs space-y-0.5">
                    <div className="flex items-center justify-between gap-2">
                      <span className="font-mono text-[11px] tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                        {entry.at}
                      </span>
                      {entry.previousTotal !== entry.newTotal && (
                        <span className="font-mono text-[11px] tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                          {formatVND(entry.previousTotal)} → <strong>{formatVND(entry.newTotal)}</strong>
                        </span>
                      )}
                    </div>
                    <p className="text-[#141715] dark:text-[#EEF2F0]">{entry.summary}</p>
                    {entry.reason && (
                      <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">
                        {lang === 'vi' ? 'Lý do:' : 'Reason:'} {entry.reason}
                      </p>
                    )}
                  </div>
                ))}
              </div>
            </div>
          )}
        </div>

        {/* Sticky Footer */}
        <div className="border-t border-[#EAEBE8] dark:border-white/[0.07] bg-[#FAFAF8] dark:bg-[#141816] px-5 py-4 space-y-3 shrink-0">
          <div className="flex items-baseline justify-between">
            <span className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
              Tạm tính {formatVND(subtotal)}
              {discountNum > 0 ? ` · Giảm -${formatVND(discountNum)}` : ''}
            </span>
            <span className="font-mono text-xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
              {formatVND(total)}
            </span>
          </div>

          <div className="flex items-center gap-2">
            {confirmDelete ? (
              <div className="flex items-center gap-1.5">
                <button
                  type="button"
                  onClick={() => onDelete(order.id)}
                  className="min-h-[44px] px-3.5 rounded-xl bg-rose-600 hover:bg-rose-700 text-white text-xs font-semibold cursor-pointer whitespace-nowrap"
                >
                  Xác nhận xoá
                </button>
                <button
                  type="button"
                  onClick={() => setConfirmDelete(false)}
                  className="min-h-[44px] px-3 rounded-xl bg-[#ECEEE9] dark:bg-white/[0.08] text-xs font-medium text-[#141715] dark:text-[#EEF2F0] cursor-pointer"
                >
                  {t('cancel')}
                </button>
              </div>
            ) : (
              <button
                type="button"
                onClick={() => setConfirmDelete(true)}
                className="h-[44px] w-[44px] shrink-0 rounded-xl bg-[#ECEEE9] hover:bg-rose-50 hover:text-rose-700 dark:bg-white/[0.07] dark:hover:bg-rose-500/15 dark:hover:text-rose-400 text-[#5F6662] dark:text-[#9AA39E] flex items-center justify-center cursor-pointer"
                aria-label="Xoá đơn hàng"
                title="Xoá đơn hàng"
              >
                <Trash2 className="h-4 w-4" />
              </button>
            )}

            <button
              type="submit"
              disabled={items.length === 0}
              className="flex-1 min-h-[44px] rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] disabled:bg-[#CFD3CE] dark:bg-[#3D9A72] dark:hover:bg-[#348562] dark:disabled:bg-white/[0.1] disabled:cursor-not-allowed text-white text-sm font-semibold transition-colors cursor-pointer"
            >
              {t('saveChanges')}
            </button>
          </div>
        </div>
      </form>
    </div>
  );
};
