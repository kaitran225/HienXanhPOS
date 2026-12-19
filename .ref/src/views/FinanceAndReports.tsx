import React, { useMemo, useState } from 'react';
import { Plus } from 'lucide-react';
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import {
  AppState,
  CashTransaction,
  PaymentMethod,
} from '../types';
import { isManualEntryCounted } from '../data/seed';
import { formatShortVND, formatVND, PAYMENT_LABELS } from '../utils/format';

/* ---------------- CASHFLOW ---------------- */
interface CashflowViewProps {
  cashflow: CashTransaction[];
  onAddTransaction: (tx: {
    type: 'in' | 'out';
    title: string;
    category: string;
    amount: number;
    paymentMethod: PaymentMethod;
  }) => void;
}

export const CashflowView: React.FC<CashflowViewProps> = ({
  cashflow,
  onAddTransaction,
}) => {
  const [type, setType] = useState<'in' | 'out'>('out');
  const [title, setTitle] = useState('');
  const [category, setCategory] = useState('Nguyên liệu');
  const [amount, setAmount] = useState('');
  const [payment, setPayment] = useState<PaymentMethod>('cash');

  const totalIn = useMemo(
    () => cashflow.filter((c) => c.type === 'in').reduce((s, c) => s + c.amount, 0),
    [cashflow]
  );
  const totalOut = useMemo(
    () => cashflow.filter((c) => c.type === 'out').reduce((s, c) => s + c.amount, 0),
    [cashflow]
  );
  const balance = totalIn - totalOut;

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    const numeric = Number(amount.replace(/[^0-9]/g, '')) || 0;
    if (!title.trim() || numeric <= 0) return;
    onAddTransaction({
      type,
      title: title.trim(),
      category,
      amount: numeric,
      paymentMethod: payment,
    });
    setTitle('');
    setAmount('');
  };

  return (
    <div className="space-y-6 pb-6">
      <div>
        <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
          Sổ quỹ thu / chi quán
        </p>
        <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
          Thu chi
        </h1>
      </div>

      {/* Summary strip */}
      <div className="grid grid-cols-3 border-y border-[#E3E5E0] dark:border-white/[0.08] py-4 gap-3">
        <div>
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Tổng thu</p>
          <p className="font-mono text-lg sm:text-xl font-semibold tabular-nums text-emerald-700 dark:text-emerald-400 mt-1">
            +{formatVND(totalIn)}
          </p>
        </div>
        <div className="border-x border-[#E3E5E0] dark:border-white/[0.08] px-3 sm:px-6">
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Tổng chi</p>
          <p className="font-mono text-lg sm:text-xl font-semibold tabular-nums text-rose-700 dark:text-rose-400 mt-1">
            -{formatVND(totalOut)}
          </p>
        </div>
        <div className="pl-2 sm:pl-4">
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Chênh lệch</p>
          <p className="font-mono text-lg sm:text-xl font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
            {formatVND(balance)}
          </p>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
        <form
          onSubmit={handleSubmit}
          className="lg:col-span-5 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6 space-y-4"
        >
          <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
            Ghi phiếu thu / chi
          </h2>

          <div className="grid grid-cols-2 gap-1.5 rounded-xl bg-[#ECEDEA] dark:bg-white/[0.06] p-1">
            <button
              type="button"
              onClick={() => setType('in')}
              className={`min-h-[38px] rounded-lg text-xs font-medium transition-colors cursor-pointer ${
                type === 'in'
                  ? 'bg-white dark:bg-[#171B18] text-emerald-700 dark:text-emerald-400 shadow-xs'
                  : 'text-[#5F6662] dark:text-[#9AA39E]'
              }`}
            >
              Phiếu thu
            </button>
            <button
              type="button"
              onClick={() => setType('out')}
              className={`min-h-[38px] rounded-lg text-xs font-medium transition-colors cursor-pointer ${
                type === 'out'
                  ? 'bg-white dark:bg-[#171B18] text-rose-700 dark:text-rose-400 shadow-xs'
                  : 'text-[#5F6662] dark:text-[#9AA39E]'
              }`}
            >
              Phiếu chi
            </button>
          </div>

          <input
            required
            value={title}
            onChange={(e) => setTitle(e.target.value)}
            placeholder="Nội dung (vd: Mua sữa tươi, trả tiền điện...)"
            className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38]"
          />

          <div className="grid grid-cols-2 gap-3">
            <select
              value={category}
              onChange={(e) => setCategory(e.target.value)}
              className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
            >
              <option value="Nguyên liệu">Nguyên liệu</option>
              <option value="Bao bì">Bao bì</option>
              <option value="Vận hành">Vận hành</option>
              <option value="Doanh thu">Doanh thu</option>
              <option value="Khác">Khác</option>
            </select>
            <input
              required
              inputMode="numeric"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              placeholder="Số tiền (đ)"
              className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38]"
            />
          </div>

          <div className="grid grid-cols-3 gap-2">
            {(['cash', 'vietqr', 'transfer'] as PaymentMethod[]).map((m) => (
              <button
                key={m}
                type="button"
                onClick={() => setPayment(m)}
                className={`min-h-[38px] rounded-xl border text-xs font-medium cursor-pointer ${
                  payment === m
                    ? 'bg-[#141715] border-[#141715] text-white dark:bg-[#EEF2F0] dark:border-[#EEF2F0] dark:text-[#0E110F]'
                    : 'bg-white dark:bg-[#171B18] border-[#E2E4DF] dark:border-white/[0.08] text-[#141715] dark:text-[#EEF2F0]'
                }`}
              >
                {PAYMENT_LABELS[m]}
              </button>
            ))}
          </div>

          <button
            type="submit"
            className="w-full min-h-[46px] rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-sm font-semibold inline-flex items-center justify-center gap-2 cursor-pointer"
          >
            <Plus className="h-4 w-4" />
            Lưu giao dịch
          </button>
        </form>

        <section className="lg:col-span-7 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
          {cashflow.map((tx) => (
            <div
              key={tx.id}
              className="flex items-center justify-between gap-4 px-5 sm:px-6 py-4"
            >
              <div className="min-w-0">
                <div className="text-sm font-medium text-[#141715] dark:text-[#EEF2F0] truncate">
                  {tx.title}
                </div>
                <div className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5 font-mono tabular-nums">
                  {tx.timeLabel} · {tx.category} · {PAYMENT_LABELS[tx.paymentMethod]}
                </div>
              </div>
              <div
                className={`font-mono text-sm font-semibold tabular-nums shrink-0 ${
                  tx.type === 'in'
                    ? 'text-emerald-700 dark:text-emerald-400'
                    : 'text-rose-700 dark:text-rose-400'
                }`}
              >
                {tx.type === 'in' ? '+' : '-'}
                {formatVND(tx.amount)}
              </div>
            </div>
          ))}
        </section>
      </div>
    </div>
  );
};

/* ---------------- REPORTS (RECHARTS) ---------------- */
interface ReportsViewProps {
  state: AppState;
  darkMode: boolean;
}

interface CustomTooltipPayloadItem {
  value?: number;
  payload?: {
    label: string;
    revenue: number;
    orders: number;
    sourceLabel?: string;
  };
}

const RevenueTooltip: React.FC<{
  active?: boolean;
  payload?: CustomTooltipPayloadItem[];
}> = ({ active, payload }) => {
  if (!active || !payload || payload.length === 0 || !payload[0].payload) {
    return null;
  }
  const d = payload[0].payload;
  return (
    <div className="rounded-xl bg-[#141715] dark:bg-[#EEF2F0] text-white dark:text-[#0E110F] px-3.5 py-2.5 shadow-lg text-xs space-y-0.5">
      <div className="font-mono font-semibold">{d.label}</div>
      <div className="font-mono tabular-nums text-emerald-300 dark:text-[#1C4B38] font-bold text-[13px]">
        {formatVND(d.revenue)}
      </div>
      <div className="opacity-80 tabular-nums">
        {d.orders} {d.sourceLabel ?? 'đơn'}
      </div>
    </div>
  );
};

const PieTooltip: React.FC<{
  active?: boolean;
  payload?: { name?: string; value?: number; payload?: { pct?: number } }[];
}> = ({ active, payload }) => {
  if (!active || !payload || payload.length === 0) return null;
  const item = payload[0];
  return (
    <div className="rounded-xl bg-[#141715] dark:bg-[#EEF2F0] text-white dark:text-[#0E110F] px-3 py-2 shadow-lg text-xs">
      <div className="font-medium capitalize">{item.name}</div>
      <div className="font-mono tabular-nums font-semibold mt-0.5">
        {formatVND(Number(item.value ?? 0))} · {item.payload?.pct ?? 0}%
      </div>
    </div>
  );
};

const CATEGORY_COLORS_LIGHT = ['#1C4B38', '#4A7C64', '#86A396', '#C2CEC8'];
const CATEGORY_COLORS_DARK = ['#3D9A72', '#64B591', '#8DCAB0', '#3F5249'];

export const ReportsView: React.FC<ReportsViewProps> = ({ state, darkMode }) => {
  const [chartTab, setChartTab] = useState<'daily' | 'hourly'>('daily');
  const [dailyStyle, setDailyStyle] = useState<'bar' | 'area'>('bar');

  const accentColor = darkMode ? '#3D9A72' : '#1C4B38';
  const gridColor = darkMode ? 'rgba(255,255,255,0.07)' : 'rgba(20,23,21,0.07)';
  const axisTextColor = darkMode ? '#9AA39E' : '#5F6662';
  const categoryColors = darkMode ? CATEGORY_COLORS_DARK : CATEGORY_COLORS_LIGHT;

  const validOrders = useMemo(
    () => state.orders.filter((o) => o.status !== 'cancelled'),
    [state.orders]
  );

  const posDateKeys = useMemo(
    () => new Set(validOrders.map((o) => o.dateKey)),
    [validOrders]
  );

  const posRevenue = useMemo(
    () => validOrders.reduce((s, o) => s + o.total, 0),
    [validOrders]
  );

  const countedManualRevenue = useMemo(
    () =>
      state.manualSales.reduce((sum, entry) => {
        const { counted } = isManualEntryCounted(
          entry.reportMode,
          entry.date,
          posDateKeys
        );
        return counted ? sum + entry.quantity * entry.unitPrice : sum;
      }, 0),
    [state.manualSales, posDateKeys]
  );

  const totalReportRevenue = posRevenue + countedManualRevenue;

  // Build daily revenue series combining POS + counted manualSales chronologically
  const dailyData = useMemo(() => {
    const map: Record<string, { revenue: number; orders: number }> = {};

    validOrders.forEach((o) => {
      if (!map[o.dateKey]) map[o.dateKey] = { revenue: 0, orders: 0 };
      map[o.dateKey].revenue += o.total;
      map[o.dateKey].orders += 1;
    });

    state.manualSales.forEach((entry) => {
      if (!isManualEntryCounted(entry.reportMode, entry.date, posDateKeys).counted) {
        return;
      }
      if (!map[entry.date]) map[entry.date] = { revenue: 0, orders: 0 };
      map[entry.date].revenue += entry.quantity * entry.unitPrice;
      map[entry.date].orders += entry.quantity;
    });

    return Object.keys(map)
      .sort()
      .map((dateKey) => {
        const [, mm, dd] = dateKey.split('-');
        return {
          label: dd && mm ? `${dd}/${mm}` : dateKey,
          fullDate: dateKey,
          revenue: map[dateKey].revenue,
          orders: map[dateKey].orders,
          sourceLabel: 'ly/đơn',
        };
      });
  }, [validOrders, state.manualSales, posDateKeys]);

  // Build hourly revenue series from today's POS orders + baseline hourlyHistory
  const hourlyData = useMemo(() => {
    return state.hourlyHistory.map((h) => ({
      label: h.hour.slice(0, 2) + 'h',
      revenue: h.revenue,
      orders: h.orders,
      sourceLabel: 'đơn POS',
    }));
  }, [state.hourlyHistory]);

  const peakDay = useMemo(() => {
    if (dailyData.length === 0) return null;
    return dailyData.reduce((best, curr) =>
      curr.revenue > best.revenue ? curr : best
    );
  }, [dailyData]);

  const peakHour = useMemo(() => {
    if (hourlyData.length === 0) return null;
    return hourlyData.reduce((best, curr) =>
      curr.revenue > best.revenue ? curr : best
    );
  }, [hourlyData]);

  const byPayment = useMemo(() => {
    const total = posRevenue || 1;
    return (['vietqr', 'cash', 'transfer', 'momo'] as PaymentMethod[]).map((m) => {
      const value = validOrders
        .filter((o) => o.paymentMethod === m)
        .reduce((s, o) => s + o.total, 0);
      return {
        label: PAYMENT_LABELS[m],
        revenue: value,
        pct: posRevenue > 0 ? Math.round((value / total) * 100) : 0,
      };
    });
  }, [validOrders, posRevenue]);

  const byCategory = useMemo(() => {
    const map: Record<string, number> = {};
    state.menu.forEach((m) => {
      map[m.category] = (map[m.category] ?? 0) + m.soldToday * m.price;
    });
    const total = Object.values(map).reduce((a, b) => a + b, 0) || 1;
    return Object.entries(map)
      .sort((a, b) => b[1] - a[1])
      .map(([name, value]) => ({
        name,
        value,
        pct: Math.round((value / total) * 100),
      }));
  }, [state.menu]);

  const activeSeries = chartTab === 'daily' ? dailyData : hourlyData;

  return (
    <div className="space-y-6 pb-6">
      <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-4">
        <div>
          <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
            Tổng hợp doanh thu POS &amp; sổ bán hàng (tự động loại trùng ngày)
          </p>
          <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
            Báo cáo
          </h1>
        </div>

        <div className="inline-flex items-center rounded-xl bg-[#ECEDEA] dark:bg-white/[0.06] p-1 self-start sm:self-auto">
          <button
            type="button"
            onClick={() => setChartTab('daily')}
            className={`min-h-[36px] px-4 rounded-lg text-xs font-medium transition-colors cursor-pointer whitespace-nowrap ${
              chartTab === 'daily'
                ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                : 'text-[#5F6662] dark:text-[#9AA39E]'
            }`}
          >
            Theo ngày
          </button>
          <button
            type="button"
            onClick={() => setChartTab('hourly')}
            className={`min-h-[36px] px-4 rounded-lg text-xs font-medium transition-colors cursor-pointer whitespace-nowrap ${
              chartTab === 'hourly'
                ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                : 'text-[#5F6662] dark:text-[#9AA39E]'
            }`}
          >
            Theo giờ
          </button>
        </div>
      </div>

      {/* 4-column unboxed hairline KPI strip */}
      <div className="grid grid-cols-2 lg:grid-cols-4 border-y border-[#E3E5E0] dark:border-white/[0.08] py-4 gap-y-4">
        <div className="pr-4 lg:border-r lg:border-[#E3E5E0] lg:dark:border-white/[0.08]">
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Tổng doanh thu BC</p>
          <p className="font-mono text-xl sm:text-2xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
            {formatVND(totalReportRevenue)}
          </p>
          <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
            {dailyData.length} ngày có dữ liệu
          </p>
        </div>

        <div className="pl-4 lg:px-6 border-l border-[#E3E5E0] dark:border-white/[0.08] lg:border-l-0 lg:border-r">
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Đơn từ POS</p>
          <p className="font-mono text-xl sm:text-2xl font-bold tabular-nums text-[#1C4B38] dark:text-[#6EE7B7] mt-1">
            {formatVND(posRevenue)}
          </p>
          <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5 tabular-nums">
            {validOrders.length} đơn hợp lệ
          </p>
        </div>

        <div className="pr-4 lg:px-6 lg:border-r lg:border-[#E3E5E0] lg:dark:border-white/[0.08]">
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Sổ bán tính BC</p>
          <p className="font-mono text-xl sm:text-2xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
            {formatVND(countedManualRevenue)}
          </p>
          <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
            Không trùng ngày POS
          </p>
        </div>

        <div className="pl-4 lg:pl-6 border-l border-[#E3E5E0] dark:border-white/[0.08] lg:border-l-0">
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
            {chartTab === 'daily' ? 'Ngày cao nhất' : 'Giờ cao điểm'}
          </p>
          <p className="font-mono text-xl sm:text-2xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
            {chartTab === 'daily' ? peakDay?.label ?? '—' : peakHour?.label ?? '—'}
          </p>
          <p className="text-[11px] font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
            {chartTab === 'daily'
              ? formatVND(peakDay?.revenue ?? 0)
              : formatVND(peakHour?.revenue ?? 0)}
          </p>
        </div>
      </div>

      {/* Main Recharts Revenue Card */}
      <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6">
        <div className="flex flex-wrap items-center justify-between gap-3 pb-5 border-b border-[#EAEBE8] dark:border-white/[0.07]">
          <div>
            <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
              {chartTab === 'daily'
                ? 'Biểu đồ doanh thu theo ngày'
                : 'Biểu đồ doanh thu theo giờ hôm nay'}
            </h2>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
              Chạm hoặc di chuột lên điểm dữ liệu để xem chi tiết doanh thu &amp; số đơn
            </p>
          </div>

          {chartTab === 'daily' && (
            <div className="inline-flex items-center rounded-lg bg-[#F2F3F0] dark:bg-white/[0.06] p-0.5">
              <button
                type="button"
                onClick={() => setDailyStyle('bar')}
                className={`px-3 py-1.5 rounded-md text-xs font-medium cursor-pointer ${
                  dailyStyle === 'bar'
                    ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                    : 'text-[#5F6662] dark:text-[#9AA39E]'
                }`}
              >
                Cột
              </button>
              <button
                type="button"
                onClick={() => setDailyStyle('area')}
                className={`px-3 py-1.5 rounded-md text-xs font-medium cursor-pointer ${
                  dailyStyle === 'area'
                    ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                    : 'text-[#5F6662] dark:text-[#9AA39E]'
                }`}
              >
                Đường
              </button>
            </div>
          )}
        </div>

        <div className="pt-6 h-[270px] sm:h-[310px] w-full">
          <ResponsiveContainer width="100%" height="100%">
            {chartTab === 'daily' && dailyStyle === 'bar' ? (
              <BarChart
                data={activeSeries}
                margin={{ top: 8, right: 8, left: -10, bottom: 0 }}
              >
                <CartesianGrid
                  strokeDasharray="3 3"
                  vertical={false}
                  stroke={gridColor}
                />
                <XAxis
                  dataKey="label"
                  axisLine={false}
                  tickLine={false}
                  tick={{ fill: axisTextColor, fontSize: 12, fontFamily: 'JetBrains Mono, monospace' }}
                  dy={8}
                />
                <YAxis
                  axisLine={false}
                  tickLine={false}
                  tickFormatter={(v: number) => formatShortVND(v)}
                  tick={{ fill: axisTextColor, fontSize: 11, fontFamily: 'JetBrains Mono, monospace' }}
                />
                <Tooltip
                  cursor={{
                    fill: darkMode ? 'rgba(255,255,255,0.04)' : 'rgba(28,75,56,0.05)',
                  }}
                  content={<RevenueTooltip />}
                />
                <Bar
                  dataKey="revenue"
                  fill={accentColor}
                  radius={[8, 8, 2, 2]}
                  maxBarSize={44}
                />
              </BarChart>
            ) : (
              <AreaChart
                data={activeSeries}
                margin={{ top: 8, right: 12, left: -10, bottom: 0 }}
              >
                <defs>
                  <linearGradient id="hxRevenueFill" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="5%" stopColor={accentColor} stopOpacity={0.28} />
                    <stop offset="95%" stopColor={accentColor} stopOpacity={0.01} />
                  </linearGradient>
                </defs>
                <CartesianGrid
                  strokeDasharray="3 3"
                  vertical={false}
                  stroke={gridColor}
                />
                <XAxis
                  dataKey="label"
                  axisLine={false}
                  tickLine={false}
                  tick={{ fill: axisTextColor, fontSize: 12, fontFamily: 'JetBrains Mono, monospace' }}
                  dy={8}
                />
                <YAxis
                  axisLine={false}
                  tickLine={false}
                  tickFormatter={(v: number) => formatShortVND(v)}
                  tick={{ fill: axisTextColor, fontSize: 11, fontFamily: 'JetBrains Mono, monospace' }}
                />
                <Tooltip content={<RevenueTooltip />} />
                <Area
                  type="monotone"
                  dataKey="revenue"
                  stroke={accentColor}
                  strokeWidth={2.5}
                  fill="url(#hxRevenueFill)"
                  activeDot={{ r: 5, fill: accentColor, strokeWidth: 0 }}
                />
              </AreaChart>
            )}
          </ResponsiveContainer>
        </div>
      </section>

      {/* Secondary Recharts Breakdown Grid */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
        {/* Category Donut Chart */}
        <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6">
          <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
            Cơ cấu theo danh mục
          </h2>
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5 mb-4">
            Tính theo sản lượng món bán hôm nay
          </p>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 items-center">
            <div className="h-[200px] w-full">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie
                    data={byCategory}
                    dataKey="value"
                    nameKey="name"
                    cx="50%"
                    cy="50%"
                    innerRadius={54}
                    outerRadius={82}
                    paddingAngle={2}
                    stroke="none"
                  >
                    {byCategory.map((entry, idx) => (
                      <Cell
                        key={entry.name}
                        fill={categoryColors[idx % categoryColors.length]}
                      />
                    ))}
                  </Pie>
                  <Tooltip content={<PieTooltip />} />
                </PieChart>
              </ResponsiveContainer>
            </div>

            <div className="space-y-3">
              {byCategory.map((cat, idx) => (
                <div
                  key={cat.name}
                  className="flex items-center justify-between gap-2 text-xs"
                >
                  <div className="flex items-center gap-2 min-w-0">
                    <span
                      className="h-2.5 w-2.5 rounded-sm shrink-0"
                      style={{
                        backgroundColor: categoryColors[idx % categoryColors.length],
                      }}
                    />
                    <span className="capitalize font-medium text-[#141715] dark:text-[#EEF2F0] truncate">
                      {cat.name}
                    </span>
                  </div>
                  <div className="font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] shrink-0">
                    {formatShortVND(cat.value)} · {cat.pct}%
                  </div>
                </div>
              ))}
            </div>
          </div>
        </section>

        {/* Payment Method Horizontal Bar Chart */}
        <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6">
          <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
            Theo phương thức thanh toán
          </h2>
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5 mb-4">
            Đơn bán qua quầy POS hôm nay
          </p>

          <div className="h-[200px] w-full">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart
                data={byPayment}
                layout="vertical"
                margin={{ top: 4, right: 18, left: 6, bottom: 4 }}
              >
                <CartesianGrid
                  strokeDasharray="3 3"
                  horizontal={false}
                  stroke={gridColor}
                />
                <XAxis
                  type="number"
                  axisLine={false}
                  tickLine={false}
                  tickFormatter={(v: number) => formatShortVND(v)}
                  tick={{ fill: axisTextColor, fontSize: 11, fontFamily: 'JetBrains Mono, monospace' }}
                />
                <YAxis
                  type="category"
                  dataKey="label"
                  width={90}
                  axisLine={false}
                  tickLine={false}
                  tick={{ fill: axisTextColor, fontSize: 12 }}
                />
                <Tooltip
                  cursor={{
                    fill: darkMode ? 'rgba(255,255,255,0.04)' : 'rgba(28,75,56,0.05)',
                  }}
                  formatter={(value: unknown) => [formatVND(Number(value ?? 0)), 'Doanh thu']}
                  contentStyle={{
                    borderRadius: 12,
                    border: 'none',
                    backgroundColor: darkMode ? '#EEF2F0' : '#141715',
                    color: darkMode ? '#0E110F' : '#FFFFFF',
                    fontSize: 12,
                    fontFamily: 'JetBrains Mono, monospace',
                  }}
                  itemStyle={{
                    color: darkMode ? '#1C4B38' : '#6EE7B7',
                  }}
                />
                <Bar
                  dataKey="revenue"
                  fill={accentColor}
                  radius={[0, 8, 8, 0]}
                  barSize={20}
                />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </section>
      </div>
    </div>
  );
};
