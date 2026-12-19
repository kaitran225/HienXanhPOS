import React, { useEffect, useRef, useState } from 'react';
import {
  Download,
  FileSpreadsheet,
  Globe,
  Moon,
  Pause,
  Play,
  Plus,
  Printer,
  RotateCcw,
  SkipBack,
  SkipForward,
  Sun,
  Upload,
  Volume2,
  X,
} from 'lucide-react';
import {
  AppState,
  Customer,
  ShiftRecord,
  StoreSettings,
} from '../types';
import { CAFE_PLAYLIST } from '../data/seed';
import { formatDateShort, formatDuration, formatVND } from '../utils/format';
import { VIET_BANKS } from '../components/VietQRModal';
import { PWAInstallButton } from '../components/PWAInstall';
import {
  exportFullExcelWorkbook,
  exportFullJsonBackup,
  exportInventoryCsv,
  exportManualSalesCsv,
  exportOrdersCsv,
} from '../utils/export';
import { useI18n } from '../i18n';

/* ---------------- CUSTOMERS ---------------- */
interface CustomersViewProps {
  customers: Customer[];
  onAddCustomer: (name: string, phone: string) => void;
}

export const CustomersView: React.FC<CustomersViewProps> = ({
  customers,
  onAddCustomer,
}) => {
  const [name, setName] = useState('');
  const [phone, setPhone] = useState('');

  const handleAdd = (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim() || !phone.trim()) return;
    onAddCustomer(name.trim(), phone.trim());
    setName('');
    setPhone('');
  };

  return (
    <div className="space-y-6 pb-6">
      <div>
        <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
          Tích điểm đổi ưu đãi · {customers.length} thành viên
        </p>
        <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
          Khách hàng
        </h1>
      </div>

      <form
        onSubmit={handleAdd}
        className="flex flex-col sm:flex-row gap-2.5 rounded-2xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-4"
      >
        <input
          required
          value={name}
          onChange={(e) => setName(e.target.value)}
          placeholder="Tên khách hàng..."
          className="flex-1 h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38]"
        />
        <input
          required
          value={phone}
          onChange={(e) => setPhone(e.target.value)}
          placeholder="Số điện thoại..."
          className="sm:w-48 h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38]"
        />
        <button
          type="submit"
          className="min-h-[44px] px-5 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-sm font-medium inline-flex items-center justify-center gap-1.5 whitespace-nowrap cursor-pointer"
        >
          <Plus className="h-4 w-4" />
          Thêm
        </button>
      </form>

      <div className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
        {customers.map((c) => (
          <div
            key={c.id}
            className="flex items-center justify-between gap-4 px-5 sm:px-6 py-4"
          >
            <div className="min-w-0">
              <div className="flex items-center gap-2">
                <span className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
                  {c.name}
                </span>
                <span className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                  · {c.tier}
                </span>
              </div>
              <p className="text-xs font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                {c.phone} · {c.visits} lượt ghé · {formatVND(c.totalSpent)}
              </p>
            </div>
            <div className="text-right shrink-0">
              <div className="font-mono text-base font-bold tabular-nums text-[#1C4B38] dark:text-[#6EE7B7]">
                {c.points}
              </div>
              <div className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">
                điểm
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
};

/* ---------------- SHIFTS WITH RECONCILIATION & PRINTABLE SUMMARY ---------------- */
interface ShiftsViewProps {
  shifts: ShiftRecord[];
  cashSalesToday: number;
  nonCashSalesToday: number;
  cashExpensesToday: number;
  orderCountToday: number;
  shopName: string;
  onCloseShift: (summary: {
    closingCash: number;
    expectedCash: number;
    cashSales: number;
    nonCashSales: number;
    cashExpenses: number;
    orderCount: number;
    variance: number;
    note?: string;
  }) => ShiftRecord | null;
  onOpenShift: (name: string, staff: string, openingCash: number) => void;
}

export const ShiftsView: React.FC<ShiftsViewProps> = ({
  shifts,
  cashSalesToday,
  nonCashSalesToday,
  cashExpensesToday,
  orderCountToday,
  shopName,
  onCloseShift,
  onOpenShift,
}) => {
  const openShift = shifts.find((s) => s.status === 'open');
  const [staff, setStaff] = useState('Lan Anh');
  const [shiftName, setShiftName] = useState('Ca chiều');
  const [cashInput, setCashInput] = useState('1000000');
  const [countedCashInput, setCountedCashInput] = useState('');
  const [shiftNote, setShiftNote] = useState('');
  const [summaryShift, setSummaryShift] = useState<ShiftRecord | null>(null);

  const expectedCash = openShift
    ? openShift.openingCash + cashSalesToday - cashExpensesToday
    : 0;
  const countedNum =
    countedCashInput.trim() === ''
      ? expectedCash
      : Number(countedCashInput.replace(/[^0-9]/g, '')) || 0;
  const variance = countedNum - expectedCash;

  const handleConfirmClose = () => {
    const closed = onCloseShift({
      closingCash: countedNum,
      expectedCash,
      cashSales: cashSalesToday,
      nonCashSales: nonCashSalesToday,
      cashExpenses: cashExpensesToday,
      orderCount: orderCountToday,
      variance,
      note: shiftNote.trim() || undefined,
    });
    if (closed) setSummaryShift(closed);
    setCountedCashInput('');
    setShiftNote('');
  };

  return (
    <div className="space-y-6 pb-6">
      <div>
        <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
          Mở / đóng ca, đối soát tiền két &amp; in phiếu bàn giao ca
        </p>
        <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
          Ca làm việc
        </h1>
      </div>

      {openShift ? (
        <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6 space-y-5">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <p className="text-xs font-medium text-emerald-700 dark:text-emerald-400">
                Đang mở ca · {orderCountToday} đơn hợp lệ
              </p>
              <h2 className="text-xl font-bold text-[#141715] dark:text-[#EEF2F0] mt-0.5">
                {openShift.name} · {openShift.staff}
              </h2>
            </div>
          </div>

          <div className="grid grid-cols-2 lg:grid-cols-4 border-y border-[#EAEBE8] dark:border-white/[0.08] py-4 gap-y-4 gap-x-3">
            <div>
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Tiền đầu ca</p>
              <p className="font-mono text-lg font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
                {formatVND(openShift.openingCash)}
              </p>
            </div>
            <div>
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Bán tiền mặt</p>
              <p className="font-mono text-lg font-semibold tabular-nums text-emerald-700 dark:text-emerald-400 mt-1">
                +{formatVND(cashSalesToday)}
              </p>
            </div>
            <div>
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Chi tiền mặt</p>
              <p className="font-mono text-lg font-semibold tabular-nums text-rose-700 dark:text-rose-400 mt-1">
                -{formatVND(cashExpensesToday)}
              </p>
            </div>
            <div>
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Dự kiến trong két</p>
              <p className="font-mono text-lg font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
                {formatVND(expectedCash)}
              </p>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
            <div className="rounded-2xl bg-[#F6F6F4] dark:bg-white/[0.04] px-4 py-3 flex items-center justify-between">
              <span className="text-[#5F6662] dark:text-[#9AA39E]">
                Chuyển khoản / QR / MoMo
              </span>
              <span className="font-mono font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                {formatVND(nonCashSalesToday)}
              </span>
            </div>
            <div className="rounded-2xl bg-[#F6F6F4] dark:bg-white/[0.04] px-4 py-3 flex items-center justify-between">
              <span className="text-[#5F6662] dark:text-[#9AA39E]">
                Tổng doanh thu trong ca
              </span>
              <span className="font-mono font-semibold tabular-nums text-[#1C4B38] dark:text-[#6EE7B7]">
                {formatVND(cashSalesToday + nonCashSalesToday)}
              </span>
            </div>
          </div>

          {/* Reconciliation calculator */}
          <div className="space-y-3 pt-1">
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Tiền thực tế kiểm két (đ)
                </label>
                <input
                  inputMode="numeric"
                  value={countedCashInput}
                  onChange={(e) => setCountedCashInput(e.target.value)}
                  placeholder={String(expectedCash)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div className="flex flex-col justify-end">
                <div className="h-11 rounded-xl border border-[#EAEBE8] dark:border-white/[0.08] px-3.5 flex items-center justify-between text-xs">
                  <span className="text-[#5F6662] dark:text-[#9AA39E]">Chênh lệch</span>
                  <span
                    className={`font-mono text-sm font-bold tabular-nums ${
                      variance === 0
                        ? 'text-emerald-700 dark:text-emerald-400'
                        : variance > 0
                        ? 'text-amber-700 dark:text-amber-400'
                        : 'text-rose-700 dark:text-rose-400'
                    }`}
                  >
                    {variance === 0
                      ? 'Khớp đủ 0 đ'
                      : `${variance > 0 ? 'Thừa +' : 'Thiếu '}${formatVND(variance)}`}
                  </span>
                </div>
              </div>
            </div>

            <input
              value={shiftNote}
              onChange={(e) => setShiftNote(e.target.value)}
              placeholder="Ghi chú bàn giao ca (tùy chọn)..."
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
            />

            <button
              type="button"
              onClick={handleConfirmClose}
              className="w-full sm:w-auto min-h-[46px] px-6 rounded-xl bg-[#141715] hover:bg-black dark:bg-[#EEF2F0] dark:text-[#0E110F] text-white text-sm font-semibold cursor-pointer"
            >
              Chốt ca &amp; Xem phiếu bàn giao
            </button>
          </div>
        </section>
      ) : (
        <form
          onSubmit={(e) => {
            e.preventDefault();
            onOpenShift(
              shiftName.trim() || 'Ca mới',
              staff.trim() || 'Nhân viên',
              Number(cashInput.replace(/[^0-9]/g, '')) || 0
            );
          }}
          className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-6 space-y-4"
        >
          <h2 className="text-base font-semibold text-[#141715] dark:text-[#EEF2F0]">
            Mở ca làm việc mới
          </h2>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <input
              value={shiftName}
              onChange={(e) => setShiftName(e.target.value)}
              placeholder="Tên ca"
              className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
            <input
              value={staff}
              onChange={(e) => setStaff(e.target.value)}
              placeholder="Nhân viên trực"
              className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
            <input
              value={cashInput}
              onChange={(e) => setCashInput(e.target.value)}
              placeholder="Tiền đầu ca"
              inputMode="numeric"
              className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
            />
          </div>
          <button
            type="submit"
            className="min-h-[44px] px-5 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-sm font-semibold cursor-pointer"
          >
            Bắt đầu ca
          </button>
        </form>
      )}

      <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
        <div className="px-6 py-4 text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
          Lịch sử ca gần đây
        </div>
        {shifts.map((s) => (
          <div key={s.id} className="flex items-center justify-between gap-4 px-6 py-4">
            <div>
              <div className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
                {s.name} · {s.staff}
              </div>
              <div className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                {s.status === 'open' ? 'Đang hoạt động' : 'Đã chốt ca'} · Đầu ca{' '}
                <span className="font-mono tabular-nums">{formatVND(s.openingCash)}</span>
                {s.variance !== undefined && s.variance !== 0 && (
                  <span className="ml-2 font-mono text-amber-700 dark:text-amber-400">
                    (Lệch {s.variance > 0 ? '+' : ''}
                    {formatVND(s.variance)})
                  </span>
                )}
              </div>
            </div>
            {s.closingCash !== undefined && (
              <button
                type="button"
                onClick={() => setSummaryShift(s)}
                className="min-h-[36px] px-3 rounded-xl bg-[#F4F5F2] hover:bg-[#E7E9E4] dark:bg-white/[0.06] text-xs font-medium text-[#141715] dark:text-[#EEF2F0] inline-flex items-center gap-1.5 cursor-pointer whitespace-nowrap"
              >
                <Printer className="h-3.5 w-3.5" />
                Phiếu ca
              </button>
            )}
          </div>
        ))}
      </section>

      {/* Printable Shift Summary Modal */}
      {summaryShift && (
        <div
          className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 backdrop-blur-[2px] p-0 sm:p-4"
          onClick={() => setSummaryShift(null)}
          role="dialog"
          aria-modal="true"
        >
          <div
            onClick={(e) => e.stopPropagation()}
            className="w-full sm:max-w-[400px] rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] shadow-2xl overflow-hidden"
          >
            <div className="flex items-center justify-between px-5 py-3.5 border-b border-[#EAEBE8] dark:border-white/[0.07]">
              <span className="text-sm font-bold text-[#141715] dark:text-[#EEF2F0]">
                Phiếu tổng kết ca
              </span>
              <button
                type="button"
                onClick={() => setSummaryShift(null)}
                className="h-8 w-8 rounded-full flex items-center justify-center text-[#5F6662] cursor-pointer"
                aria-label="Đóng"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <div className="px-6 py-5 space-y-3 text-xs">
              <div className="text-center pb-3 border-b border-dashed border-[#D5D8D4] dark:border-white/[0.14]">
                <h3 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0]">
                  {shopName}
                </h3>
                <p className="font-mono text-[#5F6662] dark:text-[#9AA39E] mt-1">
                  {summaryShift.name} · {summaryShift.staff} · {formatDateShort(summaryShift.openedAt)}
                </p>
              </div>
              <div className="space-y-1.5">
                <div className="flex justify-between">
                  <span className="text-[#5F6662] dark:text-[#9AA39E]">Tiền đầu ca</span>
                  <span className="font-mono tabular-nums font-medium">{formatVND(summaryShift.openingCash)}</span>
                </div>
                {summaryShift.cashSales !== undefined && (
                  <div className="flex justify-between">
                    <span className="text-[#5F6662] dark:text-[#9AA39E]">Doanh thu tiền mặt</span>
                    <span className="font-mono tabular-nums text-emerald-700 dark:text-emerald-400">
                      +{formatVND(summaryShift.cashSales)}
                    </span>
                  </div>
                )}
                {summaryShift.nonCashSales !== undefined && (
                  <div className="flex justify-between">
                    <span className="text-[#5F6662] dark:text-[#9AA39E]">Chuyển khoản / QR / MoMo</span>
                    <span className="font-mono tabular-nums">{formatVND(summaryShift.nonCashSales)}</span>
                  </div>
                )}
                {summaryShift.cashExpenses !== undefined && (
                  <div className="flex justify-between">
                    <span className="text-[#5F6662] dark:text-[#9AA39E]">Chi tiền mặt</span>
                    <span className="font-mono tabular-nums text-rose-700 dark:text-rose-400">
                      -{formatVND(summaryShift.cashExpenses)}
                    </span>
                  </div>
                )}
                {summaryShift.expectedCash !== undefined && (
                  <div className="flex justify-between pt-2 border-t border-dashed border-[#D5D8D4] dark:border-white/[0.14]">
                    <span className="text-[#5F6662] dark:text-[#9AA39E]">Dự kiến trong két</span>
                    <span className="font-mono tabular-nums font-semibold">{formatVND(summaryShift.expectedCash)}</span>
                  </div>
                )}
                {summaryShift.closingCash !== undefined && (
                  <div className="flex justify-between text-sm font-bold text-[#141715] dark:text-[#EEF2F0]">
                    <span>Thực tế bàn giao</span>
                    <span className="font-mono tabular-nums">{formatVND(summaryShift.closingCash)}</span>
                  </div>
                )}
                {summaryShift.variance !== undefined && (
                  <div className="flex justify-between">
                    <span className="text-[#5F6662] dark:text-[#9AA39E]">Chênh lệch</span>
                    <span
                      className={`font-mono tabular-nums font-semibold ${
                        summaryShift.variance === 0
                          ? 'text-emerald-700 dark:text-emerald-400'
                          : 'text-amber-700 dark:text-amber-400'
                      }`}
                    >
                      {summaryShift.variance === 0
                        ? 'Khớp đủ 0 đ'
                        : `${summaryShift.variance > 0 ? '+' : ''}${formatVND(summaryShift.variance)}`}
                    </span>
                  </div>
                )}
              </div>
              {summaryShift.note && (
                <p className="pt-2 border-t border-dashed border-[#D5D8D4] dark:border-white/[0.14] text-[#5F6662] dark:text-[#9AA39E]">
                  {summaryShift.note}
                </p>
              )}
            </div>
            <div className="px-5 pb-5 flex gap-2">
              <button
                type="button"
                onClick={() => window.print()}
                className="flex-1 min-h-[44px] rounded-xl bg-[#1C4B38] text-white text-sm font-semibold inline-flex items-center justify-center gap-2 cursor-pointer"
              >
                <Printer className="h-4 w-4" />
                In phiếu ca
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};

/* ---------------- MUSIC PLAYER ---------------- */
export const MusicView: React.FC = () => {
  const [trackIndex, setTrackIndex] = useState(0);
  const [playing, setPlaying] = useState(false);
  const [elapsed, setElapsed] = useState(42);
  const [volume, setVolume] = useState(65);

  const track = CAFE_PLAYLIST[trackIndex];

  useEffect(() => {
    if (!playing) return;
    const id = window.setInterval(() => {
      setElapsed((prev) => {
        if (prev + 1 >= track.durationSec) {
          setTrackIndex((idx) => (idx + 1) % CAFE_PLAYLIST.length);
          return 0;
        }
        return prev + 1;
      });
    }, 1000);
    return () => window.clearInterval(id);
  }, [playing, track.durationSec]);

  const pct = Math.min(100, (elapsed / track.durationSec) * 100);

  return (
    <div className="space-y-6 pb-6">
      <div>
        <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
          Không gian âm thanh quán · Playlist mặc định
        </p>
        <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
          Nhạc quán
        </h1>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
        <section className="lg:col-span-5 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-6 space-y-5">
          <div>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
              {playing ? 'Đang phát' : 'Tạm dừng'} · {track.mood}
            </p>
            <h2 className="text-xl font-bold text-[#141715] dark:text-[#EEF2F0] mt-1">
              {track.title}
            </h2>
            <p className="font-editorial italic text-lg text-[#5F6662] dark:text-[#9AA39E]">
              {track.artist}
            </p>
          </div>

          <div className="space-y-2">
            <div className="h-1.5 rounded-full bg-[#ECEEE9] dark:bg-white/[0.1] overflow-hidden">
              <div
                className="h-full rounded-full bg-[#1C4B38] dark:bg-[#3D9A72] transition-all duration-300"
                style={{ width: `${pct}%` }}
              />
            </div>
            <div className="flex justify-between font-mono text-[11px] tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
              <span>{formatDuration(elapsed)}</span>
              <span>{formatDuration(track.durationSec)}</span>
            </div>
          </div>

          <div className="flex items-center justify-center gap-4">
            <button
              type="button"
              onClick={() => {
                setTrackIndex((i) => (i - 1 + CAFE_PLAYLIST.length) % CAFE_PLAYLIST.length);
                setElapsed(0);
              }}
              className="h-11 w-11 rounded-full flex items-center justify-center bg-[#F2F3F0] dark:bg-white/[0.07] text-[#141715] dark:text-[#EEF2F0] cursor-pointer"
              aria-label="Bài trước"
            >
              <SkipBack className="h-4 w-4" />
            </button>
            <button
              type="button"
              onClick={() => setPlaying((p) => !p)}
              className="h-14 w-14 rounded-full flex items-center justify-center bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white cursor-pointer transition-transform active:scale-95"
              aria-label={playing ? 'Tạm dừng' : 'Phát nhạc'}
            >
              {playing ? (
                <Pause className="h-5 w-5" />
              ) : (
                <Play className="h-5 w-5 ml-0.5" />
              )}
            </button>
            <button
              type="button"
              onClick={() => {
                setTrackIndex((i) => (i + 1) % CAFE_PLAYLIST.length);
                setElapsed(0);
              }}
              className="h-11 w-11 rounded-full flex items-center justify-center bg-[#F2F3F0] dark:bg-white/[0.07] text-[#141715] dark:text-[#EEF2F0] cursor-pointer"
              aria-label="Bài tiếp"
            >
              <SkipForward className="h-4 w-4" />
            </button>
          </div>

          <div className="flex items-center gap-3 pt-2">
            <Volume2 className="h-4 w-4 text-[#5F6662] dark:text-[#9AA39E]" />
            <input
              type="range"
              min={0}
              max={100}
              value={volume}
              onChange={(e) => setVolume(Number(e.target.value))}
              className="flex-1 accent-[#1C4B38] dark:accent-[#3D9A72] cursor-pointer"
              aria-label="Âm lượng"
            />
            <span className="w-9 text-right font-mono text-xs tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
              {volume}%
            </span>
          </div>
        </section>

        <section className="lg:col-span-7 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
          {CAFE_PLAYLIST.map((t, idx) => {
            const active = idx === trackIndex;
            return (
              <button
                key={t.id}
                type="button"
                onClick={() => {
                  setTrackIndex(idx);
                  setElapsed(0);
                  setPlaying(true);
                }}
                className={`w-full flex items-center justify-between gap-4 px-6 py-4 text-left transition-colors cursor-pointer ${
                  active
                    ? 'bg-[#F1F5F2] dark:bg-[#1C4B38]/25'
                    : 'hover:bg-[#F8F9F7] dark:hover:bg-white/[0.03]'
                }`}
              >
                <div>
                  <div className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
                    {t.title}
                  </div>
                  <div className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                    {t.artist} · {t.mood}
                  </div>
                </div>
                <span className="font-mono text-xs tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                  {formatDuration(t.durationSec)}
                </span>
              </button>
            );
          })}
        </section>
      </div>
    </div>
  );
};

/* ---------------- SETTINGS ---------------- */
interface SettingsViewProps {
  settings: StoreSettings;
  fullState: AppState;
  darkMode: boolean;
  onToggleDark: () => void;
  onSaveSettings: (next: StoreSettings) => void;
  onImportJsonBackup: (nextState: AppState) => void;
  onResetDemoData: () => void;
}

export const SettingsView: React.FC<SettingsViewProps> = ({
  settings,
  fullState,
  darkMode,
  onToggleDark,
  onSaveSettings,
  onImportJsonBackup,
  onResetDemoData,
}) => {
  const { lang, setLang, t } = useI18n();
  const [form, setForm] = useState<StoreSettings>(settings);
  const [savedNotice, setSavedNotice] = useState(false);
  const [importError, setImportError] = useState<string | null>(null);
  const fileRef = useRef<HTMLInputElement>(null);

  const handleSave = (e: React.FormEvent) => {
    e.preventDefault();
    onSaveSettings(form);
    setSavedNotice(true);
    window.setTimeout(() => setSavedNotice(false), 2000);
  };

  const handleImportFile = (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setImportError(null);
    const reader = new FileReader();
    reader.onload = () => {
      try {
        const parsed = JSON.parse(String(reader.result)) as AppState;
        if (parsed && Array.isArray(parsed.menu) && Array.isArray(parsed.orders)) {
          onImportJsonBackup(parsed);
        } else {
          setImportError(lang === 'vi' ? 'File JSON không đúng định dạng Hiên Xanh.' : 'Invalid backup JSON structure.');
        }
      } catch {
        setImportError(lang === 'vi' ? 'Không đọc được file sao lưu.' : 'Unable to parse backup file.');
      }
    };
    reader.readAsText(file);
    e.target.value = '';
  };

  return (
    <div className="space-y-6 pb-6 max-w-3xl">
      <div>
        <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
          {lang === 'vi'
            ? 'Thông tin quán, ngôn ngữ, hóa đơn in & sao lưu Excel/CSV'
            : 'Store info, language, receipt layout & Excel/CSV backups'}
        </p>
        <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
          {lang === 'vi' ? 'Cài đặt' : 'Settings'}
        </h1>
      </div>

      {/* Theme & Language */}
      <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 flex items-center justify-between gap-3">
          <div>
            <h2 className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
              {lang === 'vi' ? 'Giao diện' : 'Appearance'}
            </h2>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
              {darkMode ? t('darkMode') : t('lightMode')}
            </p>
          </div>
          <button
            type="button"
            onClick={onToggleDark}
            className="min-h-[40px] px-3.5 rounded-xl bg-[#F2F3F0] hover:bg-[#E7E9E4] dark:bg-white/[0.08] text-[#141715] dark:text-[#EEF2F0] text-xs font-medium inline-flex items-center gap-1.5 cursor-pointer"
          >
            {darkMode ? <Sun className="h-4 w-4" /> : <Moon className="h-4 w-4" />}
            {darkMode ? 'Light' : 'Dark'}
          </button>
        </section>

        <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 flex items-center justify-between gap-3">
          <div>
            <h2 className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0] flex items-center gap-1.5">
              <Globe className="h-4 w-4 text-[#1C4B38] dark:text-[#6EE7B7]" />
              {t('language')}
            </h2>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
              {lang === 'vi' ? 'Tiếng Việt' : 'English'}
            </p>
          </div>
          <div className="inline-flex rounded-xl bg-[#ECEDEA] dark:bg-white/[0.06] p-1">
            {(['vi', 'en'] as const).map((code) => (
              <button
                key={code}
                type="button"
                onClick={() => setLang(code)}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold uppercase cursor-pointer ${
                  lang === code
                    ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                    : 'text-[#5F6662] dark:text-[#9AA39E]'
                }`}
              >
                {code}
              </button>
            ))}
          </div>
        </section>
      </div>

      {/* Installable App (PWA) Card */}
      <PWAInstallButton variant="card" />

      {/* Receipt & Counter Settings */}
      <form
        onSubmit={handleSave}
        className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-6 space-y-4"
      >
        <h2 className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
          {lang === 'vi' ? 'Thông tin in trên hóa đơn' : 'Receipt details'}
        </h2>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
              {lang === 'vi' ? 'Tên quán' : 'Cafe name'}
            </label>
            <input
              value={form.shopName}
              onChange={(e) => setForm({ ...form, shopName: e.target.value })}
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
          </div>
          <div>
            <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
              {lang === 'vi' ? 'Số điện thoại' : 'Phone'}
            </label>
            <input
              value={form.phone}
              onChange={(e) => setForm({ ...form, phone: e.target.value })}
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
          </div>
        </div>

        <div>
          <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
            {lang === 'vi' ? 'Địa chỉ' : 'Address'}
          </label>
          <input
            value={form.address}
            onChange={(e) => setForm({ ...form, address: e.target.value })}
            className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
          />
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
              WiFi
            </label>
            <input
              value={form.wifiName}
              onChange={(e) => setForm({ ...form, wifiName: e.target.value })}
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
          </div>
          <div>
            <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
              {lang === 'vi' ? 'Mật khẩu WiFi' : 'WiFi password'}
            </label>
            <input
              value={form.wifiPassword}
              onChange={(e) => setForm({ ...form, wifiPassword: e.target.value })}
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
          </div>
        </div>

        <div>
          <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
            {lang === 'vi' ? 'Lời chào cuối bill' : 'Receipt footer message'}
          </label>
          <input
            value={form.receiptFooter}
            onChange={(e) => setForm({ ...form, receiptFooter: e.target.value })}
            className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
          />
        </div>

        {/* VietQR & Floor Table Configuration */}
        <div className="pt-4 border-t border-[#EAEBE8] dark:border-white/[0.07] space-y-3">
          <h3 className="text-xs font-semibold uppercase tracking-wide text-[#5F6662] dark:text-[#9AA39E]">
            {lang === 'vi' ? 'VietQR & Sơ đồ bàn' : 'VietQR & Floor Tables'}
          </h3>
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
            <div>
              <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
                {lang === 'vi' ? 'Ngân hàng' : 'Bank'}
              </label>
              <select
                value={form.bankBin ?? '970422'}
                onChange={(e) => setForm({ ...form, bankBin: e.target.value })}
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              >
                {VIET_BANKS.map((bank) => (
                  <option key={bank.bin} value={bank.bin}>
                    {bank.shortName} · {bank.name}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
                {lang === 'vi' ? 'Số tài khoản' : 'Account number'}
              </label>
              <input
                value={form.bankAccountNo ?? ''}
                onChange={(e) => setForm({ ...form, bankAccountNo: e.target.value })}
                placeholder="0903128456"
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
            </div>
            <div>
              <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
                {lang === 'vi' ? 'Số bàn tại quán' : 'Cafe table count'}
              </label>
              <input
                type="number"
                min={2}
                max={40}
                value={form.tableCount ?? 12}
                onChange={(e) =>
                  setForm({
                    ...form,
                    tableCount: Math.max(2, Math.min(40, Number(e.target.value) || 12)),
                  })
                }
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
              />
            </div>
          </div>
          <div>
            <label className="block text-xs text-[#5F6662] dark:text-[#9AA39E] mb-1">
              {lang === 'vi' ? 'Tên chủ tài khoản (không dấu)' : 'Account holder name'}
            </label>
            <input
              value={form.bankAccountName ?? ''}
              onChange={(e) => setForm({ ...form, bankAccountName: e.target.value.toUpperCase() })}
              placeholder="HIEN XANH COFFEE"
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm uppercase text-[#141715] dark:text-[#EEF2F0]"
            />
          </div>
        </div>

        <div className="flex items-center gap-3 pt-1">
          <button
            type="submit"
            className="min-h-[44px] px-5 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-sm font-semibold cursor-pointer"
          >
            {t('saveChanges')}
          </button>
          {savedNotice && (
            <span className="text-xs font-medium text-emerald-700 dark:text-emerald-400">
              {lang === 'vi' ? 'Đã lưu cài đặt' : 'Settings saved'}
            </span>
          )}
        </div>
      </form>

      {/* CSV, Excel & JSON Backup / Restore */}
      <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-6 space-y-4">
        <div>
          <h2 className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
            {t('exportTitle')}
          </h2>
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
            {t('exportDesc')}
          </p>
        </div>

        <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
          <button
            type="button"
            onClick={() => exportFullExcelWorkbook(fullState)}
            className="min-h-[44px] px-4 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-xs font-semibold inline-flex items-center justify-center gap-2 cursor-pointer"
          >
            <FileSpreadsheet className="h-4 w-4" />
            {lang === 'vi' ? 'Xuất Excel tổng hợp (.xls)' : 'Export Excel Workbook (.xls)'}
          </button>
          <button
            type="button"
            onClick={() => exportFullJsonBackup(fullState)}
            className="min-h-[44px] px-4 rounded-xl bg-[#F2F3F0] hover:bg-[#E7E9E4] dark:bg-white/[0.08] text-[#141715] dark:text-[#EEF2F0] text-xs font-medium inline-flex items-center justify-center gap-2 cursor-pointer"
          >
            <Download className="h-4 w-4" />
            {lang === 'vi' ? 'Sao lưu toàn bộ (.json)' : 'Full backup (.json)'}
          </button>
        </div>

        <div className="grid grid-cols-3 gap-2">
          <button
            type="button"
            onClick={() => exportOrdersCsv(fullState)}
            className="min-h-[40px] px-2 rounded-xl bg-[#F6F6F4] hover:bg-[#ECEEE9] dark:bg-white/[0.05] text-[#141715] dark:text-[#EEF2F0] text-xs font-medium cursor-pointer"
          >
            CSV Đơn hàng
          </button>
          <button
            type="button"
            onClick={() => exportInventoryCsv(fullState)}
            className="min-h-[40px] px-2 rounded-xl bg-[#F6F6F4] hover:bg-[#ECEEE9] dark:bg-white/[0.05] text-[#141715] dark:text-[#EEF2F0] text-xs font-medium cursor-pointer"
          >
            CSV Nguyên liệu
          </button>
          <button
            type="button"
            onClick={() => exportManualSalesCsv(fullState)}
            className="min-h-[40px] px-2 rounded-xl bg-[#F6F6F4] hover:bg-[#ECEEE9] dark:bg-white/[0.05] text-[#141715] dark:text-[#EEF2F0] text-xs font-medium cursor-pointer"
          >
            CSV Sổ bán
          </button>
        </div>

        <div className="pt-2 border-t border-[#EAEBE8] dark:border-white/[0.07] flex flex-wrap items-center justify-between gap-2">
          <div>
            <input
              ref={fileRef}
              type="file"
              accept=".json,application/json"
              onChange={handleImportFile}
              className="hidden"
            />
            <button
              type="button"
              onClick={() => fileRef.current?.click()}
              className="min-h-[40px] px-4 rounded-xl bg-[#F2F3F0] hover:bg-[#E7E9E4] dark:bg-white/[0.08] text-[#141715] dark:text-[#EEF2F0] text-xs font-medium inline-flex items-center gap-1.5 cursor-pointer"
            >
              <Upload className="h-3.5 w-3.5" />
              {lang === 'vi' ? 'Khôi phục từ file JSON' : 'Restore from JSON'}
            </button>
          </div>
          <button
            type="button"
            onClick={onResetDemoData}
            className="min-h-[40px] px-4 rounded-xl bg-rose-50 hover:bg-rose-100 dark:bg-rose-500/10 text-rose-700 dark:text-rose-400 text-xs font-medium inline-flex items-center gap-1.5 cursor-pointer"
          >
            <RotateCcw className="h-3.5 w-3.5" />
            {lang === 'vi' ? 'Khôi phục mẫu' : 'Reset sample data'}
          </button>
        </div>

        {importError && (
          <p className="text-xs font-medium text-rose-700 dark:text-rose-400">
            {importError}
          </p>
        )}
      </section>
    </div>
  );
};
