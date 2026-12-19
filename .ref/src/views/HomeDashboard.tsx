import React, { useMemo, useState } from 'react';
import {
  ArrowRight,
  BarChart3,
  BookOpen,
  ChefHat,
  Clock,
  Coffee,
  CreditCard,
  CupSoda,
  Music2,
  Package,
  ReceiptText,
  Settings,
  ShoppingBag,
  Users,
  Wallet,
} from 'lucide-react';
import { AppState, Order, ViewId } from '../types';
import { getIngredientExpiryStatus } from '../data/seed';
import {
  formatDateShort,
  formatVND,
  ORDER_STATUS_META,
  PAYMENT_LABELS,
} from '../utils/format';
import { ProductThumbnail } from '../components/ProductThumbnail';
import { RevenueChart } from '../components/RevenueChart';
import { useI18n } from '../i18n';

interface HomeDashboardProps {
  state: AppState;
  onNavigate: (view: ViewId) => void;
  onSelectOrder: (order: Order) => void;
}

export const HomeDashboard: React.FC<HomeDashboardProps> = ({
  state,
  onNavigate,
  onSelectOrder,
}) => {
  const { lang, t, viewLabel } = useI18n();
  const [range, setRange] = useState<'today' | 'week'>('today');

  const completedOrders = useMemo(
    () => state.orders.filter((o) => o.status !== 'cancelled'),
    [state.orders]
  );

  const todayRevenue = useMemo(
    () => completedOrders.reduce((sum, o) => sum + o.total, 0),
    [completedOrders]
  );

  const preparingCount = useMemo(
    () => state.orders.filter((o) => o.status === 'preparing').length,
    [state.orders]
  );

  const avgOrder =
    completedOrders.length > 0 ? todayRevenue / completedOrders.length : 0;

  const expiryCounts = useMemo(() => {
    let expiring = 0;
    let expired = 0;
    state.ingredients.forEach((i) => {
      const s = getIngredientExpiryStatus(i).status;
      if (s === 'expiring') expiring += 1;
      if (s === 'expired') expired += 1;
    });
    return { expiring, expired };
  }, [state.ingredients]);

  const lowStockCount = expiryCounts.expiring + expiryCounts.expired;

  const openShift = useMemo(
    () => state.shifts.find((s) => s.status === 'open') ?? state.shifts[0],
    [state.shifts]
  );

  const cashSalesToday = useMemo(
    () =>
      completedOrders
        .filter((o) => o.paymentMethod === 'cash')
        .reduce((sum, o) => sum + o.total, 0),
    [completedOrders]
  );

  const weekRevenue = useMemo(
    () => state.weeklyHistory.reduce((sum, d) => sum + d.revenue, 0),
    [state.weeklyHistory]
  );

  const weekOrders = useMemo(
    () => state.weeklyHistory.reduce((sum, d) => sum + d.orders, 0),
    [state.weeklyHistory]
  );

  const chartData = useMemo(() => {
    if (range === 'week') {
      return state.weeklyHistory.map((d) => ({
        label: d.day,
        value: d.revenue,
        orders: d.orders,
      }));
    }
    return state.hourlyHistory.map((h) => ({
      label: h.hour.slice(0, 2) + 'h',
      value: h.revenue,
      orders: h.orders,
    }));
  }, [range, state.hourlyHistory, state.weeklyHistory]);

  const topDrinks = useMemo(() => {
    return [...state.menu]
      .sort((a, b) => b.soldToday - a.soldToday)
      .slice(0, 4);
  }, [state.menu]);

  const recentOrders = useMemo(() => state.orders.slice(0, 5), [state.orders]);

  const displayRevenue = range === 'today' ? todayRevenue : weekRevenue;
  const displayOrders = range === 'today' ? completedOrders.length : weekOrders;

  const modules: {
    id: ViewId;
    label: string;
    meta: string;
    icon: React.ReactNode;
    group: string;
  }[] = [
    {
      id: 'pos',
      label: viewLabel('pos'),
      meta: lang === 'vi' ? 'Tạo đơn & in bill' : 'Orders & receipts',
      icon: <ShoppingBag className="h-[18px] w-[18px]" />,
      group: 'Quầy',
    },
    {
      id: 'orders',
      label: viewLabel('orders'),
      meta:
        preparingCount > 0
          ? lang === 'vi'
            ? `${preparingCount} đơn đang pha`
            : `${preparingCount} preparing`
          : lang === 'vi'
          ? `${state.orders.length} đơn hôm nay`
          : `${state.orders.length} orders today`,
      icon: <ReceiptText className="h-[18px] w-[18px]" />,
      group: 'Quầy',
    },
    {
      id: 'barista',
      label: viewLabel('barista'),
      meta:
        preparingCount > 0
          ? lang === 'vi'
            ? `${preparingCount} phiếu chờ pha`
            : `${preparingCount} tickets waiting`
          : lang === 'vi'
          ? 'Hàng chờ trống'
          : 'Queue clear',
      icon: <CupSoda className="h-[18px] w-[18px]" />,
      group: 'Quầy',
    },
    {
      id: 'menu',
      label: viewLabel('menu'),
      meta:
        lang === 'vi'
          ? `${state.menu.length} món · ${state.menu.filter((m) => m.available).length} đang bán`
          : `${state.menu.length} items · ${state.menu.filter((m) => m.available).length} active`,
      icon: <Coffee className="h-[18px] w-[18px]" />,
      group: 'Quầy',
    },
    {
      id: 'ledger',
      label: viewLabel('ledger'),
      meta: lang === 'vi' ? 'Ghi nhanh thủ công' : 'Manual daily sales',
      icon: <BookOpen className="h-[18px] w-[18px]" />,
      group: 'Quầy',
    },
    {
      id: 'inventory',
      label: viewLabel('inventory'),
      meta:
        lowStockCount > 0
          ? lang === 'vi'
            ? `${expiryCounts.expired} hết hạn · ${expiryCounts.expiring} sắp hết`
            : `${expiryCounts.expired} expired · ${expiryCounts.expiring} soon`
          : lang === 'vi'
          ? `${state.ingredients.length} nguyên liệu`
          : `${state.ingredients.length} ingredients`,
      icon: <Package className="h-[18px] w-[18px]" />,
      group: 'Kho & Tài chính',
    },
    {
      id: 'recipes',
      label: viewLabel('recipes'),
      meta: lang === 'vi' ? 'Định lượng & giá vốn' : 'Editable COGS',
      icon: <ChefHat className="h-[18px] w-[18px]" />,
      group: 'Kho & Tài chính',
    },
    {
      id: 'cashflow',
      label: viewLabel('cashflow'),
      meta:
        lang === 'vi'
          ? `${state.cashflow.length} giao dịch gần đây`
          : `${state.cashflow.length} transactions`,
      icon: <Wallet className="h-[18px] w-[18px]" />,
      group: 'Kho & Tài chính',
    },
    {
      id: 'reports',
      label: viewLabel('reports'),
      meta: lang === 'vi' ? 'Doanh thu & biểu đồ' : 'Revenue & charts',
      icon: <BarChart3 className="h-[18px] w-[18px]" />,
      group: 'Kho & Tài chính',
    },
    {
      id: 'customers',
      label: viewLabel('customers'),
      meta:
        lang === 'vi'
          ? `${state.customers.length} thành viên tích điểm`
          : `${state.customers.length} loyalty members`,
      icon: <Users className="h-[18px] w-[18px]" />,
      group: 'Vận hành',
    },
    {
      id: 'shifts',
      label: viewLabel('shifts'),
      meta: openShift ? `${openShift.name} · ${openShift.staff}` : t('noShift'),
      icon: <Clock className="h-[18px] w-[18px]" />,
      group: 'Vận hành',
    },
    {
      id: 'music',
      label: viewLabel('music'),
      meta: 'Acoustic & Lo-fi',
      icon: <Music2 className="h-[18px] w-[18px]" />,
      group: 'Vận hành',
    },
    {
      id: 'settings',
      label: viewLabel('settings'),
      meta: lang === 'vi' ? 'Ngôn ngữ & sao lưu' : 'Language & backup',
      icon: <Settings className="h-[18px] w-[18px]" />,
      group: 'Vận hành',
    },
  ];

  return (
    <div className="space-y-6 lg:space-y-8 pb-6">
      {/* Greeting & period switcher */}
      <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-4">
        <div>
          <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
            {t('dashboardKicker')} · {formatDateShort()}
            {openShift ? ` · ${openShift.name} (${openShift.staff})` : ''}
          </p>
          <h1 className="mt-1 text-2xl sm:text-[28px] font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0] [text-wrap:balance]">
            {t('todayTitle')}
          </h1>
        </div>

        <div className="flex items-center gap-2 self-start sm:self-auto">
          <div className="inline-flex items-center rounded-xl bg-[#ECEDEA] dark:bg-white/[0.06] p-1">
            <button
              type="button"
              onClick={() => setRange('today')}
              className={`min-h-[34px] px-3.5 rounded-lg text-xs font-medium transition-colors whitespace-nowrap cursor-pointer ${
                range === 'today'
                  ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                  : 'text-[#5F6662] dark:text-[#9AA39E] hover:text-[#141715] dark:hover:text-[#EEF2F0]'
              }`}
            >
              {t('today')}
            </button>
            <button
              type="button"
              onClick={() => setRange('week')}
              className={`min-h-[34px] px-3.5 rounded-lg text-xs font-medium transition-colors whitespace-nowrap cursor-pointer ${
                range === 'week'
                  ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                  : 'text-[#5F6662] dark:text-[#9AA39E] hover:text-[#141715] dark:hover:text-[#EEF2F0]'
              }`}
            >
              {t('week7')}
            </button>
          </div>
        </div>
      </div>

      {/* Hero Split: Revenue Anchor + Top Sellers */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-stretch">
        <section className="lg:col-span-8 flex flex-col justify-between rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-7">
          <div className="flex flex-col sm:flex-row sm:items-start justify-between gap-4 pb-6 border-b border-[#EAEBE8] dark:border-white/[0.07]">
            <div>
              <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
                {range === 'today' ? t('todayRevenue') : t('weekRevenue')}
              </p>
              <div className="mt-1.5 font-mono text-[32px] sm:text-[40px] font-semibold leading-none tracking-[-0.03em] tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                {formatVND(displayRevenue)}
              </div>
              <p className="mt-2.5 text-xs text-[#5F6662] dark:text-[#9AA39E] flex flex-wrap items-center gap-x-2 gap-y-1">
                <span className="font-medium text-emerald-700 dark:text-emerald-400">
                  {range === 'today'
                    ? lang === 'vi'
                      ? '+14,2% so với hôm qua'
                      : '+14.2% vs yesterday'
                    : lang === 'vi'
                    ? '+8,6% so với tuần trước'
                    : '+8.6% vs last week'}
                </span>
                <span aria-hidden="true">·</span>
                <span className="tabular-nums">
                  {displayOrders} {lang === 'vi' ? 'đơn hợp lệ' : 'orders'}
                </span>
                <span aria-hidden="true">·</span>
                <span className="tabular-nums">
                  {lang === 'vi' ? 'TB' : 'Avg'}{' '}
                  {formatVND(range === 'today' ? avgOrder : weekRevenue / Math.max(weekOrders, 1))}
                </span>
              </p>
            </div>

            <button
              type="button"
              onClick={() => onNavigate('pos')}
              className="min-h-[44px] inline-flex items-center justify-center gap-2 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] px-5 py-2.5 text-sm font-medium text-white transition-colors whitespace-nowrap shrink-0 cursor-pointer"
            >
              <ShoppingBag className="h-4 w-4" />
              {t('openPos')}
            </button>
          </div>

          <div className="pt-6">
            <RevenueChart data={chartData} height={164} />
          </div>
        </section>

        <section className="lg:col-span-4 flex flex-col justify-between rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6">
          <div>
            <div className="flex items-center justify-between mb-4">
              <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
                {t('topDrinks')}
              </h2>
              <button
                type="button"
                onClick={() => onNavigate('menu')}
                className="text-xs font-medium text-[#1C4B38] dark:text-[#6EE7B7] hover:underline whitespace-nowrap cursor-pointer"
              >
                {t('viewMenu')}
              </button>
            </div>

            <div className="divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
              {topDrinks.map((drink, idx) => (
                <button
                  key={drink.id}
                  type="button"
                  onClick={() => onNavigate('pos')}
                  className="group w-full flex items-center gap-3 py-3 first:pt-1 last:pb-1 text-left transition-colors cursor-pointer"
                >
                  <span className="w-4 font-mono text-[11px] tabular-nums text-[#5F6662] dark:text-[#9AA39E] shrink-0">
                    {idx + 1}
                  </span>
                  <ProductThumbnail
                    item={drink}
                    size="sm"
                    className="h-12 w-12 rounded-xl shrink-0"
                  />
                  <div className="min-w-0 flex-1">
                    <div className="text-sm font-medium text-[#141715] dark:text-[#EEF2F0] truncate">
                      {drink.name}
                    </div>
                    <div className="text-xs text-[#5F6662] dark:text-[#9AA39E] tabular-nums mt-0.5">
                      {drink.soldToday} ly hôm nay
                    </div>
                  </div>
                  <div className="font-mono text-xs font-medium tabular-nums text-[#141715] dark:text-[#EEF2F0] shrink-0">
                    {formatVND(drink.price)}
                  </div>
                </button>
              ))}
            </div>
          </div>

          <button
            type="button"
            onClick={() => onNavigate('reports')}
            className="mt-5 w-full min-h-[42px] flex items-center justify-between rounded-xl bg-[#F4F5F2] hover:bg-[#EAECE7] dark:bg-white/[0.05] dark:hover:bg-white/[0.09] px-4 text-xs font-medium text-[#141715] dark:text-[#EEF2F0] transition-colors cursor-pointer"
          >
            <span>{t('viewReports')}</span>
            <ArrowRight className="h-3.5 w-3.5 text-[#5F6662] dark:text-[#9AA39E]" />
          </button>
        </section>
      </div>

      {/* 4-column unboxed hairline KPI strip */}
      <div className="grid grid-cols-2 lg:grid-cols-4 border-y border-[#E3E5E0] dark:border-white/[0.08] py-4 sm:py-5 gap-y-5 lg:gap-y-0">
        <button
          type="button"
          onClick={() => onNavigate('barista')}
          className="text-left pr-4 lg:border-r lg:border-[#E3E5E0] lg:dark:border-white/[0.08] cursor-pointer group"
        >
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">{t('preparingLabel')}</p>
          <p className="mt-1 font-mono text-xl sm:text-2xl font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0] group-hover:text-[#1C4B38] dark:group-hover:text-[#6EE7B7] transition-colors">
            {preparingCount}
          </p>
          <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
            {preparingCount > 0
              ? lang === 'vi'
                ? 'Mở hàng chờ pha chế'
                : 'Open barista queue'
              : lang === 'vi'
              ? 'Đã xong hết'
              : 'All caught up'}
          </p>
        </button>

        <button
          type="button"
          onClick={() => onNavigate('shifts')}
          className="text-left pl-4 lg:px-6 lg:border-r lg:border-[#E3E5E0] lg:dark:border-white/[0.08] border-l border-[#E3E5E0] dark:border-white/[0.08] lg:border-l-0 cursor-pointer group"
        >
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">{t('drawerCash')}</p>
          <p className="mt-1 font-mono text-xl sm:text-2xl font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0] group-hover:text-[#1C4B38] dark:group-hover:text-[#6EE7B7] transition-colors">
            {formatVND((openShift?.openingCash ?? 0) + cashSalesToday)}
          </p>
          <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
            {lang === 'vi' ? 'Đầu ca' : 'Opening'} {formatVND(openShift?.openingCash ?? 0)}
          </p>
        </button>

        <button
          type="button"
          onClick={() => onNavigate('inventory')}
          className="text-left pr-4 lg:px-6 lg:border-r lg:border-[#E3E5E0] lg:dark:border-white/[0.08] cursor-pointer group"
        >
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">{t('ingredientExpiry')}</p>
          <p
            className={`mt-1 font-mono text-xl sm:text-2xl font-semibold tabular-nums transition-colors ${
              expiryCounts.expired > 0
                ? 'text-rose-700 dark:text-rose-400'
                : expiryCounts.expiring > 0
                ? 'text-amber-700 dark:text-amber-400'
                : 'text-[#141715] dark:text-[#EEF2F0]'
            }`}
          >
            {lang === 'vi'
              ? `${expiryCounts.expired} hết · ${expiryCounts.expiring} sắp`
              : `${expiryCounts.expired} exp · ${expiryCounts.expiring} soon`}
          </p>
          <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
            {lang === 'vi'
              ? `Trên tổng ${state.ingredients.length} nguyên liệu`
              : `Of ${state.ingredients.length} ingredients`}
          </p>
        </button>

        <button
          type="button"
          onClick={() => onNavigate('customers')}
          className="text-left pl-4 lg:pl-6 border-l border-[#E3E5E0] dark:border-white/[0.08] lg:border-l-0 cursor-pointer group"
        >
          <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">{t('membersLabel')}</p>
          <p className="mt-1 font-mono text-xl sm:text-2xl font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0] group-hover:text-[#1C4B38] dark:group-hover:text-[#6EE7B7] transition-colors">
            {state.customers.length}
          </p>
          <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
            {lang === 'vi' ? 'Đang tích điểm' : 'Active loyalty'}
          </p>
        </button>
      </div>

      {/* Organized Modules Launcher */}
      <section className="space-y-3">
        <div className="flex items-center justify-between">
          <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
            {t('modulesTitle')}
          </h2>
          <span className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
            {modules.length} {lang === 'vi' ? 'phân hệ' : 'modules'}
          </span>
        </div>

        <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-x divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
          {modules.map((mod) => (
            <button
              key={mod.id}
              type="button"
              onClick={() => onNavigate(mod.id)}
              className="group flex flex-col justify-between gap-3 p-4 sm:p-5 text-left min-h-[104px] hover:bg-[#F8F9F7] dark:hover:bg-white/[0.03] transition-colors cursor-pointer"
            >
              <div className="flex items-center justify-between w-full">
                <span className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#F2F3F0] dark:bg-white/[0.07] text-[#1C4B38] dark:text-[#6EE7B7] group-hover:bg-[#1C4B38] group-hover:text-white dark:group-hover:bg-[#3D9A72] dark:group-hover:text-white transition-colors">
                  {mod.icon}
                </span>
                <ArrowRight className="h-3.5 w-3.5 text-[#9AA39E] opacity-0 -translate-x-1 group-hover:opacity-100 group-hover:translate-x-0 transition-all" />
              </div>
              <div className="min-w-0">
                <div className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                  {mod.label}
                </div>
                <div className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5 truncate">
                  {mod.meta}
                </div>
              </div>
            </button>
          ))}
        </div>
      </section>

      {/* Recent orders clean ledger */}
      <section className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden">
        <div className="flex items-center justify-between px-5 sm:px-6 py-4 border-b border-[#EAEBE8] dark:border-white/[0.07]">
          <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
            {t('recentOrders')}
          </h2>
          <button
            type="button"
            onClick={() => onNavigate('orders')}
            className="text-xs font-medium text-[#1C4B38] dark:text-[#6EE7B7] hover:underline whitespace-nowrap cursor-pointer"
          >
            {t('viewAll')}
          </button>
        </div>

        <div className="divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
          {recentOrders.map((order) => {
            const meta = ORDER_STATUS_META[order.status];
            const summary = order.items
              .map((i) => `${i.quantity} ${i.name}`)
              .join(', ');
            return (
              <button
                key={order.id}
                type="button"
                onClick={() => onSelectOrder(order)}
                className="w-full flex items-center justify-between gap-4 px-5 sm:px-6 py-3.5 text-left hover:bg-[#F8F9F7] dark:hover:bg-white/[0.03] transition-colors cursor-pointer"
              >
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5">
                    <span className="font-mono text-xs font-semibold text-[#141715] dark:text-[#EEF2F0]">
                      {order.code}
                    </span>
                    <span className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                      {order.timeLabel}
                    </span>
                    <span aria-hidden="true" className="text-[#C6CBC7] dark:text-white/20">
                      ·
                    </span>
                    <span className={`text-xs font-medium ${meta.colorClass}`}>
                      {meta.label}
                    </span>
                  </div>
                  <p className="text-sm text-[#3F4642] dark:text-[#C4CCC8] truncate mt-0.5">
                    {summary}
                  </p>
                </div>

                <div className="text-right shrink-0">
                  <div className="font-mono text-sm font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                    {formatVND(order.total)}
                  </div>
                  <div className="flex items-center justify-end gap-1 text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                    <CreditCard className="h-3 w-3" />
                    <span>{PAYMENT_LABELS[order.paymentMethod]}</span>
                  </div>
                </div>
              </button>
            );
          })}
        </div>
      </section>
    </div>
  );
};
