import React, { useMemo, useState } from 'react';
import { Pencil, Plus, Trash2, X } from 'lucide-react';
import {
  ManualSaleEntry,
  MenuItem,
  Order,
  ReportIncludeMode,
} from '../types';
import { isManualEntryCounted, TODAY_KEY } from '../data/seed';
import { formatVND } from '../utils/format';

interface LedgerViewProps {
  menu: MenuItem[];
  orders: Order[];
  manualSales: ManualSaleEntry[];
  onAddManualSale: (entry: Omit<ManualSaleEntry, 'id'>) => void;
  onUpdateManualSale: (id: string, patch: Partial<ManualSaleEntry>) => void;
  onDeleteManualSale: (id: string) => void;
}

export const LedgerView: React.FC<LedgerViewProps> = ({
  menu,
  orders,
  manualSales,
  onAddManualSale,
  onUpdateManualSale,
  onDeleteManualSale,
}) => {
  const [subTab, setSubTab] = useState<'ledger' | 'input'>('ledger');
  const [editing, setEditing] = useState<ManualSaleEntry | null>(null);

  // Input form state
  const [date, setDate] = useState(TODAY_KEY);
  const [itemName, setItemName] = useState(menu[0]?.name ?? 'Cà phê đen');
  const [quantity, setQuantity] = useState('1');
  const [unitPrice, setUnitPrice] = useState(String(menu[0]?.price ?? 20000));
  const [reportMode, setReportMode] = useState<ReportIncludeMode>('auto');
  const [note, setNote] = useState('');

  const posDateKeys = useMemo(
    () =>
      new Set(
        orders.filter((o) => o.status !== 'cancelled').map((o) => o.dateKey)
      ),
    [orders]
  );

  // Group entries by date descending
  const grouped = useMemo(() => {
    const map: Record<string, ManualSaleEntry[]> = {};
    manualSales.forEach((entry) => {
      if (!map[entry.date]) map[entry.date] = [];
      map[entry.date].push(entry);
    });
    return Object.keys(map)
      .sort()
      .reverse()
      .map((dateKey) => {
        const entries = map[dateKey];
        const totalCups = entries.reduce((s, e) => s + e.quantity, 0);
        const totalRev = entries.reduce((s, e) => s + e.quantity * e.unitPrice, 0);
        return { dateKey, entries, totalCups, totalRev };
      });
  }, [manualSales]);

  const stats = useMemo(() => {
    let rawTotal = 0;
    let countedTotal = 0;
    let totalCups = 0;
    const itemNames = new Set<string>();
    const dayKeys = new Set<string>();

    manualSales.forEach((e) => {
      const amount = e.quantity * e.unitPrice;
      rawTotal += amount;
      totalCups += e.quantity;
      itemNames.add(e.itemName);
      dayKeys.add(e.date);
      if (isManualEntryCounted(e.reportMode, e.date, posDateKeys).counted) {
        countedTotal += amount;
      }
    });

    return {
      rawTotal,
      countedTotal,
      totalCups,
      distinctItems: itemNames.size,
      distinctDays: dayKeys.size,
    };
  }, [manualSales, posDateKeys]);

  const handleSelectMenuPreset = (item: MenuItem) => {
    setItemName(item.name);
    setUnitPrice(String(item.price));
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const qtyNum = Math.max(1, Number(quantity) || 1);
    const priceNum = Number(unitPrice.replace(/[^0-9]/g, '')) || 0;
    if (!itemName.trim() || priceNum <= 0) return;

    const matched = menu.find((m) => m.name === itemName.trim());
    onAddManualSale({
      date,
      menuItemId: matched?.id,
      itemName: itemName.trim(),
      quantity: qtyNum,
      unitPrice: priceNum,
      reportMode,
      note: note.trim() || undefined,
    });
    setQuantity('1');
    setNote('');
    setSubTab('ledger');
  };

  const cycleReportMode = (entry: ManualSaleEntry) => {
    const order: ReportIncludeMode[] = ['auto', 'include', 'exclude'];
    const next = order[(order.indexOf(entry.reportMode) + 1) % order.length];
    onUpdateManualSale(entry.id, { reportMode: next });
  };

  return (
    <div className="space-y-5 pb-6">
      {/* 2 real sub-tabs from old app */}
      <div className="grid grid-cols-2 gap-1 rounded-2xl bg-[#ECEDEA] dark:bg-white/[0.06] p-1">
        <button
          type="button"
          onClick={() => setSubTab('ledger')}
          className={`min-h-[38px] rounded-xl text-xs font-medium transition-colors cursor-pointer ${
            subTab === 'ledger'
              ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
              : 'text-[#5F6662] dark:text-[#9AA39E]'
          }`}
        >
          Sổ bán hàng
        </button>
        <button
          type="button"
          onClick={() => setSubTab('input')}
          className={`min-h-[38px] rounded-xl text-xs font-medium transition-colors cursor-pointer ${
            subTab === 'input'
              ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
              : 'text-[#5F6662] dark:text-[#9AA39E]'
          }`}
        >
          Nhập số liệu
        </button>
      </div>

      {subTab === 'ledger' ? (
        <div className="space-y-5">
          <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-4">
            <div>
              <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
                Sổ ghi tay riêng — không tự tạo từ đơn POS. Dòng trùng ngày POS được tự bỏ qua khi tính báo cáo.
              </p>
              <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
                Số lượng món bán theo ngày
              </h1>
            </div>
            <button
              type="button"
              onClick={() => setSubTab('input')}
              className="min-h-[42px] px-4 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-xs font-semibold inline-flex items-center gap-1.5 whitespace-nowrap self-start sm:self-auto cursor-pointer"
            >
              <Plus className="h-4 w-4" />
              Thêm số liệu
            </button>
          </div>

          {/* 3 real KPI summary figures */}
          <div className="grid grid-cols-3 border-y border-[#E3E5E0] dark:border-white/[0.08] py-4 gap-3">
            <div>
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                Tính vào báo cáo
              </p>
              <p className="font-mono text-lg sm:text-2xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
                {formatVND(stats.countedTotal)}
              </p>
              <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5 font-mono tabular-nums">
                Sổ tay: {formatVND(stats.rawTotal)}
              </p>
            </div>
            <div className="border-x border-[#E3E5E0] dark:border-white/[0.08] px-3 sm:px-6">
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Tổng ly</p>
              <p className="font-mono text-lg sm:text-2xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
                {stats.totalCups}
              </p>
              <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                {stats.distinctItems} món
              </p>
            </div>
            <div className="pl-2 sm:pl-4">
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Ngày có bán</p>
              <p className="font-mono text-lg sm:text-2xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
                {stats.distinctDays}
              </p>
              <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                ngày ghi nhận
              </p>
            </div>
          </div>

          {/* Grouped by date */}
          <div className="space-y-4">
            <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
              Theo ngày ({grouped.length})
            </h2>

            {grouped.map((group) => (
              <section
                key={group.dateKey}
                className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden"
              >
                <div className="flex items-center justify-between px-5 py-3 bg-[#F9FAF8] dark:bg-white/[0.03] border-b border-[#EAEBE8] dark:border-white/[0.06]">
                  <span className="font-mono text-sm font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                    {group.dateKey}
                  </span>
                  <span className="font-mono text-xs tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                    {group.totalCups} ly · {formatVND(group.totalRev)}
                  </span>
                </div>

                <div className="divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
                  {group.entries.map((entry) => {
                    const check = isManualEntryCounted(
                      entry.reportMode,
                      entry.date,
                      posDateKeys
                    );
                    return (
                      <div
                        key={entry.id}
                        className="flex flex-col sm:flex-row sm:items-center justify-between gap-2.5 px-5 py-3.5"
                      >
                        <div className="min-w-0 flex-1 flex flex-wrap items-center gap-x-2.5 gap-y-1">
                          <span className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
                            {entry.itemName}
                          </span>
                          <button
                            type="button"
                            onClick={() => cycleReportMode(entry)}
                            title="Chạm để đổi: Tự động / Luôn tính / Không tính"
                            className={`text-xs font-medium hover:underline cursor-pointer ${
                              check.counted
                                ? 'text-emerald-700 dark:text-emerald-400'
                                : 'text-amber-700 dark:text-amber-400'
                            }`}
                          >
                            {check.reason}
                          </button>
                        </div>

                        <div className="flex items-center justify-between sm:justify-end gap-3 shrink-0">
                          <div className="font-mono text-xs sm:text-sm tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                            {entry.quantity} × {formatVND(entry.unitPrice)}{' '}
                            <strong className="ml-1.5 text-[#141715] dark:text-[#EEF2F0]">
                              {formatVND(entry.quantity * entry.unitPrice)}
                            </strong>
                          </div>

                          <div className="flex items-center gap-1.5">
                            <button
                              type="button"
                              onClick={() => setEditing(entry)}
                              className="min-h-[34px] px-2.5 rounded-lg bg-[#F4F5F2] hover:bg-[#E7E9E4] dark:bg-white/[0.06] text-xs font-medium text-[#141715] dark:text-[#EEF2F0] inline-flex items-center gap-1 cursor-pointer"
                            >
                              <Pencil className="h-3 w-3" />
                              Sửa
                            </button>
                            <button
                              type="button"
                              onClick={() => onDeleteManualSale(entry.id)}
                              className="min-h-[34px] px-2.5 rounded-lg bg-[#F4F5F2] hover:bg-rose-50 hover:text-rose-700 dark:bg-white/[0.06] text-xs font-medium text-[#5F6662] inline-flex items-center gap-1 cursor-pointer"
                            >
                              <Trash2 className="h-3 w-3" />
                              Xoá
                            </button>
                          </div>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </section>
            ))}
          </div>
        </div>
      ) : (
        <form
          onSubmit={handleSubmit}
          className="max-w-xl rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6 space-y-4"
        >
          <div>
            <h2 className="text-lg font-bold text-[#141715] dark:text-[#EEF2F0]">
              Nhập số liệu bán theo ngày
            </h2>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
              Chọn nhanh từ thực đơn hoặc nhập tay món bán ngoài quầy.
            </p>
          </div>

          <div className="flex flex-wrap gap-1.5">
            {menu.slice(0, 6).map((item) => (
              <button
                key={item.id}
                type="button"
                onClick={() => handleSelectMenuPreset(item)}
                className={`px-3 py-1.5 rounded-lg text-xs font-medium cursor-pointer ${
                  itemName === item.name
                    ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                    : 'bg-[#F2F3F0] dark:bg-white/[0.06] text-[#141715] dark:text-[#EEF2F0]'
                }`}
              >
                {item.name}
              </button>
            ))}
          </div>

          <div className="space-y-3.5">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Ngày bán
                </label>
                <input
                  type="date"
                  required
                  value={date}
                  onChange={(e) => setDate(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Chế độ tính báo cáo
                </label>
                <select
                  value={reportMode}
                  onChange={(e) => setReportMode(e.target.value as ReportIncludeMode)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
                >
                  <option value="auto">Tự động (bỏ qua nếu trùng ngày POS)</option>
                  <option value="include">Luôn tính vào báo cáo</option>
                  <option value="exclude">Không tính vào báo cáo</option>
                </select>
              </div>
            </div>

            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Tên món *
              </label>
              <input
                required
                value={itemName}
                onChange={(e) => setItemName(e.target.value)}
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Số lượng (ly)
                </label>
                <input
                  type="number"
                  min={1}
                  required
                  value={quantity}
                  onChange={(e) => setQuantity(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Đơn giá (đ)
                </label>
                <input
                  inputMode="numeric"
                  required
                  value={unitPrice}
                  onChange={(e) => setUnitPrice(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
            </div>

            <input
              value={note}
              onChange={(e) => setNote(e.target.value)}
              placeholder="Ghi chú (tùy chọn)..."
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
          </div>

          <button
            type="submit"
            className="w-full min-h-[48px] rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-sm font-semibold cursor-pointer"
          >
            Lưu vào sổ ·{' '}
            {formatVND(
              (Math.max(1, Number(quantity) || 1)) *
                (Number(unitPrice.replace(/[^0-9]/g, '')) || 0)
            )}
          </button>
        </form>
      )}

      {/* Edit Manual Sale Entry Modal */}
      {editing && (
        <div
          className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 backdrop-blur-[2px] p-0 sm:p-4"
          onClick={() => setEditing(null)}
          role="dialog"
          aria-modal="true"
        >
          <div
            onClick={(e) => e.stopPropagation()}
            className="w-full sm:max-w-[400px] rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] p-6 space-y-4 shadow-2xl"
          >
            <div className="flex items-center justify-between">
              <h2 className="text-lg font-bold text-[#141715] dark:text-[#EEF2F0]">
                Sửa dòng sổ bán
              </h2>
              <button
                type="button"
                onClick={() => setEditing(null)}
                className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] cursor-pointer"
                aria-label="Đóng"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <div className="space-y-3">
              <input
                value={editing.itemName}
                onChange={(e) => setEditing({ ...editing, itemName: e.target.value })}
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
              <div className="grid grid-cols-2 gap-3">
                <input
                  type="number"
                  min={1}
                  value={editing.quantity}
                  onChange={(e) =>
                    setEditing({
                      ...editing,
                      quantity: Math.max(1, Number(e.target.value) || 1),
                    })
                  }
                  className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
                <input
                  inputMode="numeric"
                  value={editing.unitPrice}
                  onChange={(e) =>
                    setEditing({
                      ...editing,
                      unitPrice: Number(e.target.value.replace(/[^0-9]/g, '')) || 0,
                    })
                  }
                  className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <select
                value={editing.reportMode}
                onChange={(e) =>
                  setEditing({
                    ...editing,
                    reportMode: e.target.value as ReportIncludeMode,
                  })
                }
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              >
                <option value="auto">Tự động (bỏ qua nếu trùng ngày POS)</option>
                <option value="include">Luôn tính vào báo cáo</option>
                <option value="exclude">Không tính vào báo cáo</option>
              </select>
            </div>
            <button
              type="button"
              onClick={() => {
                onUpdateManualSale(editing.id, editing);
                setEditing(null);
              }}
              className="w-full min-h-[44px] rounded-xl bg-[#1C4B38] text-white text-sm font-semibold cursor-pointer"
            >
              Lưu thay đổi
            </button>
          </div>
        </div>
      )}
    </div>
  );
};
