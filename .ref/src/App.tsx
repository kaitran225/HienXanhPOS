import React, { useCallback, useEffect, useMemo, useState } from 'react';
import {
  BarChart3,
  BookOpen,
  ChefHat,
  ChevronLeft,
  Clock,
  Coffee,
  CupSoda,
  Home,
  Moon,
  Music2,
  Package,
  ReceiptText,
  Settings,
  ShoppingBag,
  Sun,
  Users,
  Wallet,
} from 'lucide-react';
import {
  AppState,
  CartItem,
  DiscountRule,
  IngredientBatch,
  ManualSaleEntry,
  MenuItem,
  OpenTab,
  Order,
  OrderEditLogEntry,
  OrderItemSummary,
  OrderStatus,
  PaymentMethod,
  RecipeLine,
  ShiftRecord,
  StoreSettings,
  ViewId,
} from './types';
import { INITIAL_STATE, TODAY_KEY } from './data/seed';
import { formatDateShort, formatTimeNow } from './utils/format';
import { useI18n } from './i18n';
import { BrandMark } from './components/BrandMark';
import { ReceiptModal } from './components/ReceiptModal';
import { EditOrderModal } from './components/EditOrderModal';
import { KitchenTicketModal } from './components/KitchenTicketModal';
import { OfflineIndicator, PWAInstallButton } from './components/PWAInstall';
import { HomeDashboard } from './views/HomeDashboard';
import { PosView } from './views/PosView';
import { OrdersView } from './views/OrdersView';
import { BaristaView } from './views/BaristaView';
import { MenuView } from './views/MenuView';
import { LedgerView } from './views/LedgerView';
import { InventoryView, RecipesView } from './views/InventoryAndRecipes';
import { CashflowView, ReportsView } from './views/FinanceAndReports';
import {
  CustomersView,
  MusicView,
  SettingsView,
  ShiftsView,
} from './views/OperationsViews';

const STORAGE_KEY = 'hien_xanh_pos_v3';
const THEME_KEY = 'hien_xanh_theme';

const MOBILE_TAB_IDS: { id: ViewId; shortVi: string; shortEn: string; icon: React.ReactNode }[] = [
  { id: 'home', shortVi: 'Trang chủ', shortEn: 'Home', icon: <Home className="h-[20px] w-[20px]" /> },
  { id: 'pos', shortVi: 'Bán hàng', shortEn: 'POS', icon: <ShoppingBag className="h-[20px] w-[20px]" /> },
  { id: 'orders', shortVi: 'Đơn hàng', shortEn: 'Orders', icon: <ReceiptText className="h-[20px] w-[20px]" /> },
  { id: 'barista', shortVi: 'Pha chế', shortEn: 'Barista', icon: <CupSoda className="h-[20px] w-[20px]" /> },
  { id: 'menu', shortVi: 'Thực đơn', shortEn: 'Menu', icon: <Coffee className="h-[20px] w-[20px]" /> },
];

const SIDEBAR_GROUPS: {
  titleKey: 'groupCounter' | 'groupFinance' | 'groupOps';
  items: { id: ViewId; icon: React.ReactNode }[];
}[] = [
  {
    titleKey: 'groupCounter',
    items: [
      { id: 'home', icon: <Home className="h-[18px] w-[18px]" /> },
      { id: 'pos', icon: <ShoppingBag className="h-[18px] w-[18px]" /> },
      { id: 'orders', icon: <ReceiptText className="h-[18px] w-[18px]" /> },
      { id: 'barista', icon: <CupSoda className="h-[18px] w-[18px]" /> },
      { id: 'menu', icon: <Coffee className="h-[18px] w-[18px]" /> },
      { id: 'ledger', icon: <BookOpen className="h-[18px] w-[18px]" /> },
    ],
  },
  {
    titleKey: 'groupFinance',
    items: [
      { id: 'inventory', icon: <Package className="h-[18px] w-[18px]" /> },
      { id: 'recipes', icon: <ChefHat className="h-[18px] w-[18px]" /> },
      { id: 'cashflow', icon: <Wallet className="h-[18px] w-[18px]" /> },
      { id: 'reports', icon: <BarChart3 className="h-[18px] w-[18px]" /> },
    ],
  },
  {
    titleKey: 'groupOps',
    items: [
      { id: 'customers', icon: <Users className="h-[18px] w-[18px]" /> },
      { id: 'shifts', icon: <Clock className="h-[18px] w-[18px]" /> },
      { id: 'music', icon: <Music2 className="h-[18px] w-[18px]" /> },
      { id: 'settings', icon: <Settings className="h-[18px] w-[18px]" /> },
    ],
  },
];

function computeTier(points: number): 'Vàng' | 'Bạc' | 'Thân thiết' {
  return points >= 120 ? 'Vàng' : points >= 60 ? 'Bạc' : 'Thân thiết';
}

function makeEditLogEntry(
  summary: string,
  previousTotal: number,
  newTotal: number,
  reason?: string
): OrderEditLogEntry {
  return {
    id: `log-${Date.now()}-${Math.floor(Math.random() * 1000)}`,
    at: `${formatTimeNow()} ${formatDateShort()}`,
    summary,
    reason,
    previousTotal,
    newTotal,
  };
}

function applyStockAndMenuReconciliation(
  prev: AppState,
  oldActiveItems: OrderItemSummary[],
  newActiveItems: OrderItemSummary[]
): { ingredients: AppState['ingredients']; menu: AppState['menu'] } {
  const ingDelta = new Map<string, number>();
  const addItemsDelta = (items: OrderItemSummary[], sign: 1 | -1) => {
    items.forEach((line) => {
      const menuItem = prev.menu.find((m) => m.id === line.menuItemId);
      if (!menuItem) return;
      const mult = line.size === 'L' ? 1.25 : 1;
      menuItem.recipe.forEach((rl) => {
        const cur = ingDelta.get(rl.ingredientId) ?? 0;
        ingDelta.set(rl.ingredientId, cur + sign * rl.quantity * line.quantity * mult);
      });
    });
  };
  // Restore old active items (+1), deduct new active items (-1)
  addItemsDelta(oldActiveItems, 1);
  addItemsDelta(newActiveItems, -1);

  const ingredients = prev.ingredients.map((ing) => {
    const delta = ingDelta.get(ing.id) ?? 0;
    if (delta === 0) return ing;
    return { ...ing, stock: Math.max(0, Math.round(ing.stock + delta)) };
  });

  const soldDelta = new Map<string, number>();
  oldActiveItems.forEach((l) =>
    soldDelta.set(l.menuItemId, (soldDelta.get(l.menuItemId) ?? 0) - l.quantity)
  );
  newActiveItems.forEach((l) =>
    soldDelta.set(l.menuItemId, (soldDelta.get(l.menuItemId) ?? 0) + l.quantity)
  );

  const menu = prev.menu.map((m) => {
    const delta = soldDelta.get(m.id) ?? 0;
    if (delta === 0) return m;
    return { ...m, soldToday: Math.max(0, m.soldToday + delta) };
  });

  return { ingredients, menu };
}

function applyCustomerReconciliation(
  customers: AppState['customers'],
  oldOrder: Order | undefined,
  newOrder: Order | undefined
): AppState['customers'] {
  const oldActive = oldOrder && oldOrder.status !== 'cancelled' && oldOrder.customerId;
  const newActive = newOrder && newOrder.status !== 'cancelled' && newOrder.customerId;
  if (!oldActive && !newActive) return customers;

  return customers.map((c) => {
    let points = c.points;
    let visits = c.visits;
    let totalSpent = c.totalSpent;

    if (oldActive && oldOrder.customerId === c.id) {
      points = Math.max(0, points - Math.floor(oldOrder.total / 10000));
      visits = Math.max(0, visits - 1);
      totalSpent = Math.max(0, totalSpent - oldOrder.total);
    }
    if (newActive && newOrder.customerId === c.id) {
      points += Math.floor(newOrder.total / 10000);
      visits += 1;
      totalSpent += newOrder.total;
    }

    if (points === c.points && visits === c.visits && totalSpent === c.totalSpent) {
      return c;
    }
    return {
      ...c,
      points,
      visits,
      totalSpent,
      tier: computeTier(points),
    };
  });
}

function describeOrderDiff(oldOrder: Order, nextOrder: Order, lang: 'vi' | 'en'): string {
  const parts: string[] = [];
  const oldItemsStr = oldOrder.items.map((i) => `${i.quantity}x${i.name}(${i.size})`).join(',');
  const newItemsStr = nextOrder.items.map((i) => `${i.quantity}x${i.name}(${i.size})`).join(',');
  if (oldItemsStr !== newItemsStr) {
    parts.push(lang === 'vi' ? 'Cập nhật món' : 'Items updated');
  }
  if (oldOrder.discount !== nextOrder.discount) {
    parts.push(lang === 'vi' ? 'Đổi giảm giá' : 'Discount changed');
  }
  if (oldOrder.paymentMethod !== nextOrder.paymentMethod) {
    parts.push(lang === 'vi' ? 'Đổi thanh toán' : 'Payment changed');
  }
  if (oldOrder.status !== nextOrder.status) {
    parts.push(
      lang === 'vi'
        ? `Trạng thái → ${nextOrder.status === 'completed' ? 'Hoàn thành' : nextOrder.status === 'cancelled' ? 'Đã hủy' : 'Đang pha'}`
        : `Status → ${nextOrder.status}`
    );
  }
  if (oldOrder.customerId !== nextOrder.customerId) {
    parts.push(lang === 'vi' ? 'Đổi khách hàng' : 'Customer changed');
  }
  if (parts.length === 0) {
    return lang === 'vi' ? 'Cập nhật ghi chú/thông tin' : 'Details updated';
  }
  return parts.join(' · ');
}

function loadInitialState(): AppState {
  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return INITIAL_STATE;
    const parsed = JSON.parse(raw) as AppState;
    if (parsed && Array.isArray(parsed.menu) && Array.isArray(parsed.orders)) {
      return parsed;
    }
  } catch {
    // ignore corrupted cache
  }
  return INITIAL_STATE;
}

export default function App() {
  const { lang, toggleLang, t, viewLabel } = useI18n();
  const [state, setState] = useState<AppState>(loadInitialState);
  const [view, setView] = useState<ViewId>('home');
  const [selectedOrder, setSelectedOrder] = useState<Order | null>(null);
  const [editingOrder, setEditingOrder] = useState<Order | null>(null);
  const [kitchenOrder, setKitchenOrder] = useState<Order | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [darkMode, setDarkMode] = useState<boolean>(() => {
    try {
      return window.localStorage.getItem(THEME_KEY) === 'dark';
    } catch {
      return false;
    }
  });

  useEffect(() => {
    const root = document.documentElement;
    if (darkMode) {
      root.classList.add('dark');
    } else {
      root.classList.remove('dark');
    }
    try {
      window.localStorage.setItem(THEME_KEY, darkMode ? 'dark' : 'light');
    } catch {
      // ignore
    }
  }, [darkMode]);

  useEffect(() => {
    try {
      window.localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
    } catch {
      // ignore quota errors
    }
  }, [state]);

  const showToast = useCallback((message: string) => {
    setToast(message);
    window.setTimeout(() => {
      setToast((curr) => (curr === message ? null : curr));
    }, 2400);
  }, []);

  const navigate = useCallback((next: ViewId) => {
    setView(next);
    window.scrollTo({ top: 0, behavior: 'auto' });
  }, []);

  const isPrimaryMobileTab = MOBILE_TAB_IDS.some((tab) => tab.id === view);

  const openShift = useMemo(
    () => state.shifts.find((s) => s.status === 'open'),
    [state.shifts]
  );

  const preparingCount = useMemo(
    () => state.orders.filter((o) => o.status === 'preparing').length,
    [state.orders]
  );

  const activeOrdersToday = useMemo(
    () => state.orders.filter((o) => o.status !== 'cancelled'),
    [state.orders]
  );

  const cashSalesToday = useMemo(
    () =>
      activeOrdersToday
        .filter((o) => o.paymentMethod === 'cash')
        .reduce((sum, o) => sum + o.total, 0),
    [activeOrdersToday]
  );

  const nonCashSalesToday = useMemo(
    () =>
      activeOrdersToday
        .filter((o) => o.paymentMethod !== 'cash')
        .reduce((sum, o) => sum + o.total, 0),
    [activeOrdersToday]
  );

  const cashExpensesToday = useMemo(() => {
    const nowKey = new Date().toISOString().slice(0, 10);
    return state.cashflow
      .filter(
        (tx) =>
          tx.type === 'out' &&
          tx.paymentMethod === 'cash' &&
          (tx.createdAt.startsWith(TODAY_KEY) || tx.createdAt.startsWith(nowKey))
      )
      .reduce((sum, tx) => sum + tx.amount, 0);
  }, [state.cashflow]);

  const orderCountToday = activeOrdersToday.length;

  /* ---------------- MUTATIONS ---------------- */
  const handleCheckout = useCallback(
    (payload: {
      items: CartItem[];
      discount: number;
      paymentMethod: PaymentMethod;
      customerId?: string;
      cashReceived?: number;
      note?: string;
      serviceType?: 'dine-in' | 'takeaway';
      tableLabel?: string;
      tabId?: string;
    }): Order => {
      const subtotal = payload.items.reduce(
        (sum, line) => sum + line.unitPrice * line.quantity,
        0
      );
      const total = Math.max(0, subtotal - payload.discount);
      const timeLabel = formatTimeNow();
      const customer = payload.customerId
        ? state.customers.find((c) => c.id === payload.customerId)
        : undefined;

      const newOrder: Order = {
        id: `ord-${Date.now()}`,
        code: `#HX-${1001 + state.orders.length}`,
        createdAt: new Date().toISOString(),
        dateKey: TODAY_KEY,
        timeLabel,
        items: payload.items.map((line) => ({
          menuItemId: line.menuItemId,
          name: line.name,
          quantity: line.quantity,
          unitPrice: line.unitPrice,
          size: line.size,
          sugar: line.sugar,
          ice: line.ice,
          note: line.note,
        })),
        subtotal,
        discount: payload.discount,
        total,
        paymentMethod: payload.paymentMethod,
        status: 'preparing',
        channel: payload.serviceType === 'dine-in' ? 'Quầy POS' : 'Mang đi',
        serviceType: payload.serviceType,
        tableLabel: payload.tableLabel,
        customerId: customer?.id,
        customerName: customer?.name,
        cashReceived: payload.cashReceived,
        note: payload.note,
      };

      setState((prev) => {
        // Deduct ingredients per recipe
        const updatedIngredients = prev.ingredients.map((ing) => {
          let deducted = 0;
          payload.items.forEach((line) => {
            const menuItem = prev.menu.find((m) => m.id === line.menuItemId);
            const r = menuItem?.recipe.find((rl) => rl.ingredientId === ing.id);
            if (r) {
              deducted += r.quantity * line.quantity * (line.size === 'L' ? 1.25 : 1);
            }
          });
          if (deducted === 0) return ing;
          return { ...ing, stock: Math.max(0, Math.round(ing.stock - deducted)) };
        });

        // Update soldToday counts
        const updatedMenu = prev.menu.map((m) => {
          const added = payload.items
            .filter((line) => line.menuItemId === m.id)
            .reduce((s, line) => s + line.quantity, 0);
          return added > 0 ? { ...m, soldToday: m.soldToday + added } : m;
        });

        // Update customer points
        const earned = Math.floor(total / 10000);
        const updatedCustomers = prev.customers.map((c) => {
          if (c.id !== payload.customerId) return c;
          const nextPoints = c.points + earned;
          const nextTier: 'Vàng' | 'Bạc' | 'Thân thiết' =
            nextPoints >= 120 ? 'Vàng' : nextPoints >= 60 ? 'Bạc' : 'Thân thiết';
          return {
            ...c,
            points: nextPoints,
            visits: c.visits + 1,
            totalSpent: c.totalSpent + total,
            lastVisit: 'Hôm nay',
            tier: nextTier,
          };
        });

        // Update latest hourly and weekly buckets
        const hourly = prev.hourlyHistory.map((h, i) =>
          i === prev.hourlyHistory.length - 1
            ? { ...h, revenue: h.revenue + total, orders: h.orders + 1 }
            : h
        );
        const weekly = prev.weeklyHistory.map((d, i) =>
          i === prev.weeklyHistory.length - 1
            ? { ...d, revenue: d.revenue + total, orders: d.orders + 1 }
            : d
        );

        return {
          ...prev,
          menu: updatedMenu,
          ingredients: updatedIngredients,
          customers: updatedCustomers,
          hourlyHistory: hourly,
          weeklyHistory: weekly,
          orders: [newOrder, ...prev.orders],
          openTabs: payload.tabId
            ? (prev.openTabs ?? []).filter((t) => t.id !== payload.tabId)
            : prev.openTabs ?? [],
          cashflow: [
            {
              id: `cf-${Date.now()}`,
              type: 'in',
              title: `Thanh toán đơn ${newOrder.code}`,
              category: 'Doanh thu',
              amount: total,
              paymentMethod: payload.paymentMethod,
              createdAt: newOrder.createdAt,
              timeLabel,
            },
            ...prev.cashflow,
          ],
        };
      });

      setSelectedOrder(newOrder);
      showToast(`Đã tạo đơn ${newOrder.code}`);
      return newOrder;
    },
    [state.customers, state.orders.length, showToast]
  );

  const handleUpdateOrderStatus = useCallback(
    (orderId: string, status: OrderStatus) => {
      let nextSelected: Order | null = null;
      setState((prev) => {
        const oldOrder = prev.orders.find((o) => o.id === orderId);
        if (!oldOrder || oldOrder.status === status) return prev;

        const wasCancelled = oldOrder.status === 'cancelled';
        const nowCancelled = status === 'cancelled';
        const logEntry = makeEditLogEntry(
          lang === 'vi'
            ? `Trạng thái → ${status === 'completed' ? 'Hoàn thành' : status === 'cancelled' ? 'Đã hủy' : 'Đang pha'}`
            : `Status → ${status}`,
          wasCancelled ? 0 : oldOrder.total,
          nowCancelled ? 0 : oldOrder.total
        );

        const updatedOrder: Order = {
          ...oldOrder,
          status,
          editLog: [logEntry, ...(oldOrder.editLog ?? [])],
        };
        nextSelected = updatedOrder;

        const oldEffective = wasCancelled ? 0 : oldOrder.total;
        const newEffective = nowCancelled ? 0 : updatedOrder.total;
        const revDelta = newEffective - oldEffective;

        const { ingredients, menu } =
          wasCancelled !== nowCancelled
            ? applyStockAndMenuReconciliation(
                prev,
                wasCancelled ? [] : oldOrder.items,
                nowCancelled ? [] : updatedOrder.items
              )
            : { ingredients: prev.ingredients, menu: prev.menu };

        const customers =
          wasCancelled !== nowCancelled
            ? applyCustomerReconciliation(prev.customers, oldOrder, updatedOrder)
            : prev.customers;

        const cashflow =
          revDelta !== 0
            ? prev.cashflow.map((tx) =>
                tx.title === `Thanh toán đơn ${updatedOrder.code}`
                  ? { ...tx, amount: newEffective }
                  : tx
              )
            : prev.cashflow;

        const nextHourly =
          revDelta !== 0
            ? prev.hourlyHistory.map((h) =>
                h.hour.slice(0, 2) === updatedOrder.timeLabel.slice(0, 2)
                  ? { ...h, revenue: Math.max(0, h.revenue + revDelta) }
                  : h
              )
            : prev.hourlyHistory;

        const nextWeekly =
          revDelta !== 0
            ? prev.weeklyHistory.map((d, i) =>
                i === prev.weeklyHistory.length - 1
                  ? { ...d, revenue: Math.max(0, d.revenue + revDelta) }
                  : d
              )
            : prev.weeklyHistory;

        return {
          ...prev,
          orders: prev.orders.map((o) => (o.id === orderId ? updatedOrder : o)),
          ingredients,
          menu,
          customers,
          cashflow,
          hourlyHistory: nextHourly,
          weeklyHistory: nextWeekly,
        };
      });

      if (nextSelected) {
        setSelectedOrder((curr) => (curr && curr.id === orderId ? nextSelected : curr));
      }
      showToast(
        status === 'completed'
          ? lang === 'vi'
            ? 'Đã hoàn thành đơn hàng'
            : 'Order completed'
          : status === 'cancelled'
          ? lang === 'vi'
            ? 'Đã hủy đơn & hoàn kho / điểm'
            : 'Order cancelled & stock/points restored'
          : lang === 'vi'
          ? 'Đã chuyển về đang pha chế'
          : 'Moved back to preparing'
      );
    },
    [lang, showToast]
  );

  const handleSaveEditedOrder = useCallback(
    (updated: Order, reason?: string) => {
      let finalizedOrder: Order = updated;
      setState((prev) => {
        const oldOrder = prev.orders.find((o) => o.id === updated.id);
        const oldEffective =
          oldOrder && oldOrder.status !== 'cancelled' ? oldOrder.total : 0;
        const newEffective = updated.status !== 'cancelled' ? updated.total : 0;
        const revDelta = newEffective - oldEffective;

        const logEntry = oldOrder
          ? makeEditLogEntry(
              describeOrderDiff(oldOrder, updated, lang),
              oldOrder.total,
              updated.total,
              reason
            )
          : makeEditLogEntry(
              lang === 'vi' ? 'Cập nhật đơn' : 'Order updated',
              updated.total,
              updated.total,
              reason
            );

        finalizedOrder = {
          ...updated,
          editLog: [logEntry, ...(oldOrder?.editLog ?? updated.editLog ?? [])],
        };

        const { ingredients, menu } = applyStockAndMenuReconciliation(
          prev,
          oldOrder && oldOrder.status !== 'cancelled' ? oldOrder.items : [],
          finalizedOrder.status !== 'cancelled' ? finalizedOrder.items : []
        );

        const customers = applyCustomerReconciliation(
          prev.customers,
          oldOrder,
          finalizedOrder
        );

        // Sync matching cashflow record if one exists
        const updatedCashflow = prev.cashflow.map((tx) => {
          if (tx.title === `Thanh toán đơn ${finalizedOrder.code}`) {
            return {
              ...tx,
              amount: newEffective,
              paymentMethod: finalizedOrder.paymentMethod,
            };
          }
          return tx;
        });

        // Sync hourlyHistory and weeklyHistory deltas if revenue changed
        const nextHourly =
          revDelta !== 0
            ? prev.hourlyHistory.map((h, i) => {
                const matchHour = h.hour.slice(0, 2) === finalizedOrder.timeLabel.slice(0, 2);
                if (
                  matchHour ||
                  (i === 0 &&
                    !prev.hourlyHistory.some(
                      (x) => x.hour.slice(0, 2) === finalizedOrder.timeLabel.slice(0, 2)
                    ))
                ) {
                  return { ...h, revenue: Math.max(0, h.revenue + revDelta) };
                }
                return h;
              })
            : prev.hourlyHistory;

        const nextWeekly =
          revDelta !== 0
            ? prev.weeklyHistory.map((d, i) =>
                i === prev.weeklyHistory.length - 1
                  ? { ...d, revenue: Math.max(0, d.revenue + revDelta) }
                  : d
              )
            : prev.weeklyHistory;

        return {
          ...prev,
          orders: prev.orders.map((o) => (o.id === finalizedOrder.id ? finalizedOrder : o)),
          ingredients,
          menu,
          customers,
          cashflow: updatedCashflow,
          hourlyHistory: nextHourly,
          weeklyHistory: nextWeekly,
        };
      });

      setSelectedOrder((curr) =>
        curr && curr.id === finalizedOrder.id ? finalizedOrder : curr
      );
      setEditingOrder(null);
      showToast(
        lang === 'vi'
          ? `Đã lưu & đối soát đơn ${updated.code}`
          : `Saved & reconciled ${updated.code}`
      );
    },
    [lang, showToast]
  );

  const handleDeleteOrder = useCallback(
    (orderId: string) => {
      const target = state.orders.find((o) => o.id === orderId);
      setState((prev) => {
        const oldOrder = prev.orders.find((o) => o.id === orderId);
        const revDelta =
          oldOrder && oldOrder.status !== 'cancelled' ? -oldOrder.total : 0;

        const { ingredients, menu } =
          oldOrder && oldOrder.status !== 'cancelled'
            ? applyStockAndMenuReconciliation(prev, oldOrder.items, [])
            : { ingredients: prev.ingredients, menu: prev.menu };

        const customers = oldOrder
          ? applyCustomerReconciliation(prev.customers, oldOrder, undefined)
          : prev.customers;

        return {
          ...prev,
          orders: prev.orders.filter((o) => o.id !== orderId),
          ingredients,
          menu,
          customers,
          cashflow: oldOrder
            ? prev.cashflow.filter((tx) => tx.title !== `Thanh toán đơn ${oldOrder.code}`)
            : prev.cashflow,
          hourlyHistory:
            oldOrder && revDelta !== 0
              ? prev.hourlyHistory.map((h) =>
                  h.hour.slice(0, 2) === oldOrder.timeLabel.slice(0, 2)
                    ? {
                        ...h,
                        revenue: Math.max(0, h.revenue + revDelta),
                        orders: Math.max(0, h.orders - 1),
                      }
                    : h
                )
              : prev.hourlyHistory,
          weeklyHistory:
            revDelta !== 0
              ? prev.weeklyHistory.map((d, i) =>
                  i === prev.weeklyHistory.length - 1
                    ? {
                        ...d,
                        revenue: Math.max(0, d.revenue + revDelta),
                        orders: Math.max(0, d.orders - 1),
                      }
                    : d
                )
              : prev.weeklyHistory,
        };
      });
      setSelectedOrder((curr) => (curr && curr.id === orderId ? null : curr));
      setEditingOrder(null);
      if (target) {
        showToast(
          lang === 'vi'
            ? `Đã xoá đơn ${target.code} & hoàn kho`
            : `Deleted ${target.code} & restored stock`
        );
      }
    },
    [state.orders, lang, showToast]
  );

  const handleToggleAvailable = useCallback((itemId: string) => {
    setState((prev) => ({
      ...prev,
      menu: prev.menu.map((m) =>
        m.id === itemId ? { ...m, available: !m.available } : m
      ),
    }));
  }, []);

  const handleAddMenuItem = useCallback(
    (item: Omit<MenuItem, 'id' | 'soldToday' | 'recipe'>) => {
      const created: MenuItem = {
        ...item,
        id: `m-${Date.now()}`,
        soldToday: 0,
        recipe: [],
      };
      setState((prev) => ({ ...prev, menu: [...prev.menu, created] }));
      showToast(`Đã thêm "${created.name}" vào thực đơn`);
    },
    [showToast]
  );

  const handleUpdateMenuItem = useCallback(
    (itemId: string, patch: Partial<MenuItem>) => {
      setState((prev) => ({
        ...prev,
        menu: prev.menu.map((m) => (m.id === itemId ? { ...m, ...patch } : m)),
      }));
      showToast('Đã cập nhật món');
    },
    [showToast]
  );

  const handleDeleteMenuItem = useCallback(
    (itemId: string) => {
      setState((prev) => ({
        ...prev,
        menu: prev.menu.filter((m) => m.id !== itemId),
      }));
      showToast('Đã xoá món khỏi thực đơn');
    },
    [showToast]
  );

  const handleAddCategory = useCallback(
    (name: string) => {
      setState((prev) => ({
        ...prev,
        categories: prev.categories.includes(name)
          ? prev.categories
          : [...prev.categories, name],
      }));
      showToast(`Đã thêm danh mục "${name}"`);
    },
    [showToast]
  );

  const handleDeleteCategory = useCallback((name: string) => {
    setState((prev) => ({
      ...prev,
      categories: prev.categories.filter((c) => c !== name),
    }));
  }, []);

  const handleAddDiscount = useCallback(
    (rule: Omit<DiscountRule, 'id'>) => {
      setState((prev) => ({
        ...prev,
        discounts: [{ ...rule, id: `d-${Date.now()}` }, ...prev.discounts],
      }));
      showToast(`Đã thêm mã ${rule.code}`);
    },
    [showToast]
  );

  const handleToggleDiscount = useCallback((id: string) => {
    setState((prev) => ({
      ...prev,
      discounts: prev.discounts.map((d) =>
        d.id === id ? { ...d, active: !d.active } : d
      ),
    }));
  }, []);

  const handleDeleteDiscount = useCallback((id: string) => {
    setState((prev) => ({
      ...prev,
      discounts: prev.discounts.filter((d) => d.id !== id),
    }));
  }, []);

  const handleAddManualSale = useCallback(
    (entry: Omit<ManualSaleEntry, 'id'>) => {
      setState((prev) => ({
        ...prev,
        manualSales: [{ ...entry, id: `ms-${Date.now()}` }, ...prev.manualSales],
      }));
      showToast(`Đã thêm "${entry.itemName}" vào sổ bán`);
    },
    [showToast]
  );

  const handleUpdateManualSale = useCallback(
    (id: string, patch: Partial<ManualSaleEntry>) => {
      setState((prev) => ({
        ...prev,
        manualSales: prev.manualSales.map((e) =>
          e.id === id ? { ...e, ...patch } : e
        ),
      }));
    },
    []
  );

  const handleDeleteManualSale = useCallback(
    (id: string) => {
      setState((prev) => ({
        ...prev,
        manualSales: prev.manualSales.filter((e) => e.id !== id),
      }));
      showToast('Đã xoá dòng sổ bán');
    },
    [showToast]
  );

  const handleImportBatch = useCallback(
    (payload: {
      ingredientName: string;
      existingId?: string;
      batch: Omit<IngredientBatch, 'id' | 'remainingBaseQty'>;
    }) => {
      const addedBaseQty = payload.batch.quantity * payload.batch.packConversionQty;
      const newCostPerBase =
        addedBaseQty > 0
          ? Math.round(payload.batch.totalPrice / addedBaseQty)
          : 0;
      const newBatch: IngredientBatch = {
        ...payload.batch,
        id: `b-${Date.now()}`,
        remainingBaseQty: addedBaseQty,
      };

      setState((prev) => {
        const exists = payload.existingId
          ? prev.ingredients.find((i) => i.id === payload.existingId)
          : undefined;

        const nextIngredients = exists
          ? prev.ingredients.map((i) =>
              i.id === exists.id
                ? {
                    ...i,
                    stock: Math.round(i.stock + addedBaseQty),
                    costPerUnit: newCostPerBase > 0 ? newCostPerBase : i.costPerUnit,
                    supplier: payload.batch.supplier || i.supplier,
                    batches: [newBatch, ...i.batches],
                  }
                : i
            )
          : [
              {
                id: `ing-${Date.now()}`,
                sku: `NL-${String(prev.ingredients.length + 1).padStart(2, '0')}`,
                name: payload.ingredientName,
                category: 'Syrup & Trái cây' as const,
                displayUnit: payload.batch.unit,
                baseUnit: payload.batch.packConversionUnit,
                stock: Math.round(addedBaseQty),
                minStock: Math.max(100, Math.round(addedBaseQty * 0.25)),
                costPerUnit: newCostPerBase,
                supplier: payload.batch.supplier,
                batches: [newBatch],
              },
              ...prev.ingredients,
            ];

        return {
          ...prev,
          ingredients: nextIngredients,
          cashflow:
            payload.batch.totalPrice > 0
              ? [
                  {
                    id: `cf-${Date.now()}`,
                    type: 'out',
                    title: `Nhập ${payload.ingredientName} (${payload.batch.quantity} ${payload.batch.unit})`,
                    category: 'Nguyên liệu',
                    amount: payload.batch.totalPrice,
                    paymentMethod: 'cash',
                    createdAt: new Date().toISOString(),
                    timeLabel: formatTimeNow(),
                  },
                  ...prev.cashflow,
                ]
              : prev.cashflow,
        };
      });

      showToast(`Đã nhập ${payload.ingredientName}`);
    },
    [showToast]
  );

  const handleAddCashflow = useCallback(
    (tx: {
      type: 'in' | 'out';
      title: string;
      category: string;
      amount: number;
      paymentMethod: PaymentMethod;
    }) => {
      setState((prev) => ({
        ...prev,
        cashflow: [
          {
            ...tx,
            id: `cf-${Date.now()}`,
            createdAt: new Date().toISOString(),
            timeLabel: formatTimeNow(),
          },
          ...prev.cashflow,
        ],
      }));
      showToast('Đã lưu giao dịch thu/chi');
    },
    [showToast]
  );

  const handleAddCustomer = useCallback(
    (name: string, phone: string) => {
      setState((prev) => ({
        ...prev,
        customers: [
          {
            id: `cus-${Date.now()}`,
            name,
            phone,
            points: 10,
            visits: 1,
            totalSpent: 0,
            tier: 'Thân thiết',
            lastVisit: 'Hôm nay',
          },
          ...prev.customers,
        ],
      }));
      showToast(`Đã thêm khách hàng ${name}`);
    },
    [showToast]
  );

  const handleMarkKitchenPrinted = useCallback(
    (orderId: string) => {
      const printedAt = formatTimeNow();
      setState((prev) => ({
        ...prev,
        orders: prev.orders.map((o) =>
          o.id === orderId
            ? {
                ...o,
                kitchenPrintedAt: printedAt,
                kitchenPrintCount: (o.kitchenPrintCount ?? 0) + 1,
              }
            : o
        ),
      }));
      setKitchenOrder((curr) =>
        curr && curr.id === orderId
          ? {
              ...curr,
              kitchenPrintedAt: printedAt,
              kitchenPrintCount: (curr.kitchenPrintCount ?? 0) + 1,
            }
          : curr
      );
      setSelectedOrder((curr) =>
        curr && curr.id === orderId
          ? {
              ...curr,
              kitchenPrintedAt: printedAt,
              kitchenPrintCount: (curr.kitchenPrintCount ?? 0) + 1,
            }
          : curr
      );
      showToast(
        lang === 'vi' ? 'Đã gửi lệnh in đến bếp' : 'Sent ticket to kitchen printer'
      );
    },
    [lang, showToast]
  );

  const handleSaveRecipe = useCallback(
    (menuItemId: string, recipe: RecipeLine[]) => {
      setState((prev) => ({
        ...prev,
        menu: prev.menu.map((m) => (m.id === menuItemId ? { ...m, recipe } : m)),
      }));
      showToast(lang === 'vi' ? 'Đã lưu công thức & giá vốn' : 'Recipe & COGS saved');
    },
    [lang, showToast]
  );

  const handleUpdateIngredientCost = useCallback(
    (ingredientId: string, costPerUnit: number) => {
      setState((prev) => ({
        ...prev,
        ingredients: prev.ingredients.map((ing) =>
          ing.id === ingredientId ? { ...ing, costPerUnit } : ing
        ),
      }));
      showToast(
        lang === 'vi' ? 'Đã cập nhật giá vốn nguyên liệu' : 'Ingredient unit cost updated'
      );
    },
    [lang, showToast]
  );

  const handleSaveOpenTab = useCallback((tab: OpenTab) => {
    setState((prev) => {
      const current = prev.openTabs ?? [];
      const idx = current.findIndex((t) => t.id === tab.id);
      const next =
        idx >= 0 ? current.map((t, i) => (i === idx ? tab : t)) : [tab, ...current];
      return { ...prev, openTabs: next };
    });
  }, []);

  const handleDeleteOpenTab = useCallback((tabId: string) => {
    setState((prev) => ({
      ...prev,
      openTabs: (prev.openTabs ?? []).filter((t) => t.id !== tabId),
    }));
  }, []);

  const handleCloseShift = useCallback(
    (summary: {
      closingCash: number;
      expectedCash: number;
      cashSales: number;
      nonCashSales: number;
      cashExpenses: number;
      orderCount: number;
      variance: number;
      note?: string;
    }): ShiftRecord | null => {
      const target = state.shifts.find((s) => s.status === 'open');
      if (!target) return null;
      const closedRecord: ShiftRecord = {
        ...target,
        status: 'closed',
        closedAt: new Date().toISOString(),
        closingCash: summary.closingCash,
        expectedCash: summary.expectedCash,
        cashSales: summary.cashSales,
        nonCashSales: summary.nonCashSales,
        cashExpenses: summary.cashExpenses,
        orderCount: summary.orderCount,
        variance: summary.variance,
        note: summary.note,
      };
      setState((prev) => ({
        ...prev,
        shifts: prev.shifts.map((s) => (s.id === target.id ? closedRecord : s)),
      }));
      showToast(lang === 'vi' ? 'Đã chốt ca làm việc' : 'Shift closed & reconciled');
      return closedRecord;
    },
    [state.shifts, lang, showToast]
  );

  const handleOpenShift = useCallback(
    (name: string, staff: string, openingCash: number) => {
      setState((prev) => ({
        ...prev,
        shifts: [
          {
            id: `sh-${Date.now()}`,
            name,
            staff,
            openedAt: new Date().toISOString(),
            openingCash,
            status: 'open',
          },
          ...prev.shifts,
        ],
      }));
      showToast(lang === 'vi' ? `Đã mở ${name}` : `Opened ${name}`);
    },
    [lang, showToast]
  );

  const handleSaveSettings = useCallback(
    (next: StoreSettings) => {
      setState((prev) => ({ ...prev, settings: next }));
      showToast(lang === 'vi' ? 'Đã lưu cài đặt quán' : 'Settings saved');
    },
    [lang, showToast]
  );

  const handleImportJsonBackup = useCallback(
    (nextState: AppState) => {
      setState(nextState);
      showToast(
        lang === 'vi' ? 'Đã khôi phục dữ liệu từ JSON' : 'Restored backup from JSON'
      );
    },
    [lang, showToast]
  );

  const handleResetDemo = useCallback(() => {
    setState(INITIAL_STATE);
    showToast(lang === 'vi' ? 'Đã khôi phục dữ liệu mẫu' : 'Demo data restored');
  }, [lang, showToast]);

  const renderMainView = () => {
    switch (view) {
      case 'home':
        return (
          <HomeDashboard
            state={state}
            onNavigate={navigate}
            onSelectOrder={setSelectedOrder}
          />
        );
      case 'pos':
        return (
          <PosView
            menu={state.menu}
            categories={state.categories}
            discounts={state.discounts}
            customers={state.customers}
            settings={state.settings}
            openTabs={state.openTabs ?? []}
            nextOrderNumber={1001 + state.orders.length}
            onSaveOpenTab={handleSaveOpenTab}
            onDeleteOpenTab={handleDeleteOpenTab}
            onCheckout={handleCheckout}
          />
        );
      case 'orders':
        return (
          <OrdersView
            orders={state.orders}
            onSelectOrder={setSelectedOrder}
            onEditOrder={(order) => setEditingOrder(order)}
            onUpdateStatus={handleUpdateOrderStatus}
            onOpenBarista={() => navigate('barista')}
            onPrintKitchen={setKitchenOrder}
          />
        );
      case 'barista':
        return (
          <BaristaView
            orders={state.orders}
            onUpdateStatus={handleUpdateOrderStatus}
            onSelectOrder={setSelectedOrder}
            onPrintKitchen={setKitchenOrder}
          />
        );
      case 'menu':
        return (
          <MenuView
            menu={state.menu}
            categories={state.categories}
            discounts={state.discounts}
            ingredients={state.ingredients}
            onToggleAvailable={handleToggleAvailable}
            onAddMenuItem={handleAddMenuItem}
            onUpdateMenuItem={handleUpdateMenuItem}
            onDeleteMenuItem={handleDeleteMenuItem}
            onAddCategory={handleAddCategory}
            onDeleteCategory={handleDeleteCategory}
            onAddDiscount={handleAddDiscount}
            onToggleDiscount={handleToggleDiscount}
            onDeleteDiscount={handleDeleteDiscount}
          />
        );
      case 'ledger':
        return (
          <LedgerView
            menu={state.menu}
            orders={state.orders}
            manualSales={state.manualSales}
            onAddManualSale={handleAddManualSale}
            onUpdateManualSale={handleUpdateManualSale}
            onDeleteManualSale={handleDeleteManualSale}
          />
        );
      case 'inventory':
        return (
          <InventoryView
            ingredients={state.ingredients}
            menu={state.menu}
            onImportBatch={handleImportBatch}
            onUpdateIngredientCost={handleUpdateIngredientCost}
          />
        );
      case 'recipes':
        return (
          <RecipesView
            menu={state.menu}
            ingredients={state.ingredients}
            onSaveRecipe={handleSaveRecipe}
            onUpdateIngredientCost={handleUpdateIngredientCost}
          />
        );
      case 'cashflow':
        return (
          <CashflowView
            cashflow={state.cashflow}
            onAddTransaction={handleAddCashflow}
          />
        );
      case 'reports':
        return <ReportsView state={state} darkMode={darkMode} />;
      case 'customers':
        return (
          <CustomersView
            customers={state.customers}
            onAddCustomer={handleAddCustomer}
          />
        );
      case 'shifts':
        return (
          <ShiftsView
            shifts={state.shifts}
            cashSalesToday={cashSalesToday}
            nonCashSalesToday={nonCashSalesToday}
            cashExpensesToday={cashExpensesToday}
            orderCountToday={orderCountToday}
            shopName={state.settings.shopName}
            onCloseShift={handleCloseShift}
            onOpenShift={handleOpenShift}
          />
        );
      case 'music':
        return <MusicView />;
      case 'settings':
        return (
          <SettingsView
            settings={state.settings}
            fullState={state}
            darkMode={darkMode}
            onToggleDark={() => setDarkMode((d) => !d)}
            onSaveSettings={handleSaveSettings}
            onImportJsonBackup={handleImportJsonBackup}
            onResetDemoData={handleResetDemo}
          />
        );
    }
  };

  return (
    <div className="min-h-screen bg-[#F6F6F4] dark:bg-[#0E110F] text-[#141715] dark:text-[#EEF2F0] flex">
      {/* Desktop Sidebar */}
      <aside className="hidden lg:flex lg:flex-col lg:w-[244px] lg:shrink-0 lg:fixed lg:inset-y-0 lg:left-0 bg-white dark:bg-[#141816] border-r border-black/[0.06] dark:border-white/[0.07] z-30">
        <div className="h-16 px-5 flex items-center border-b border-[#EAEBE8] dark:border-white/[0.07]">
          <button
            type="button"
            onClick={() => navigate('home')}
            className="cursor-pointer"
            aria-label="Về trang chủ Hiên Xanh"
          >
            <BrandMark />
          </button>
        </div>

        <nav className="flex-1 overflow-y-auto px-3 py-4 space-y-6">
          {SIDEBAR_GROUPS.map((group) => (
            <div key={group.titleKey}>
              <p className="px-3 mb-2 text-[11px] font-medium text-[#5F6662] dark:text-[#9AA39E]">
                {t(group.titleKey)}
              </p>
              <div className="space-y-0.5">
                {group.items.map((item) => {
                  const active = view === item.id;
                  return (
                    <button
                      key={item.id}
                      type="button"
                      onClick={() => navigate(item.id)}
                      className={`w-full min-h-[40px] flex items-center justify-between gap-2.5 px-3 rounded-xl text-[13px] font-medium transition-colors whitespace-nowrap cursor-pointer ${
                        active
                          ? 'bg-[#EEF3EF] text-[#1C4B38] dark:bg-[#1C4B38]/30 dark:text-[#6EE7B7]'
                          : 'text-[#4F5652] dark:text-[#A3ACA7] hover:bg-[#F4F5F2] dark:hover:bg-white/[0.05] hover:text-[#141715] dark:hover:text-[#EEF2F0]'
                      }`}
                    >
                      <span className="flex items-center gap-2.5 truncate">
                        {item.icon}
                        <span>{viewLabel(item.id)}</span>
                      </span>
                      {(item.id === 'orders' || item.id === 'barista') && preparingCount > 0 && (
                        <span className="font-mono text-[11px] tabular-nums font-semibold text-amber-700 dark:text-amber-400">
                          {preparingCount}
                        </span>
                      )}
                    </button>
                  );
                })}
              </div>
            </div>
          ))}
        </nav>

        <div className="p-3 border-t border-[#EAEBE8] dark:border-white/[0.07] space-y-2">
          <div className="px-3 py-2 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.04] text-xs">
            <div className="font-medium text-[#141715] dark:text-[#EEF2F0] truncate">
              {openShift ? `${openShift.name} · ${openShift.staff}` : t('noShift')}
            </div>
            <div className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5 truncate">
              {state.settings.shopName}
            </div>
          </div>
          <div className="flex items-center gap-1.5">
            <button
              type="button"
              onClick={toggleLang}
              className="min-h-[38px] px-3 rounded-xl text-xs font-semibold text-[#141715] dark:text-[#EEF2F0] bg-[#F4F5F2] hover:bg-[#EAECE7] dark:bg-white/[0.06] dark:hover:bg-white/[0.1] transition-colors cursor-pointer uppercase tracking-wide shrink-0"
              aria-label={t('language')}
            >
              {lang === 'vi' ? 'VI | EN' : 'EN | VI'}
            </button>
            <button
              type="button"
              onClick={() => setDarkMode((d) => !d)}
              className="flex-1 min-h-[38px] flex items-center justify-between px-3 rounded-xl text-xs font-medium text-[#4F5652] dark:text-[#A3ACA7] hover:bg-[#F4F5F2] dark:hover:bg-white/[0.05] transition-colors cursor-pointer"
            >
              <span className="truncate">{darkMode ? t('darkMode') : t('lightMode')}</span>
              {darkMode ? <Sun className="h-4 w-4 shrink-0" /> : <Moon className="h-4 w-4 shrink-0" />}
            </button>
          </div>
        </div>
      </aside>

      {/* Main Content Area */}
      <div className="flex-1 min-w-0 lg:pl-[244px] flex flex-col min-h-screen">
        {/* Top App Bar (compact 56px mobile to honor 15% sticky cap, 64px desktop) */}
        <header className="sticky top-0 z-30 h-14 lg:h-16 bg-[#F6F6F4]/90 dark:bg-[#0E110F]/90 backdrop-blur-md border-b border-black/[0.06] dark:border-white/[0.07] px-4 sm:px-6 lg:px-8 flex items-center justify-between gap-4">
          <div className="flex items-center gap-2.5 min-w-0">
            <div className="lg:hidden flex items-center gap-2 min-w-0">
              {!isPrimaryMobileTab ? (
                <button
                  type="button"
                  onClick={() => navigate('home')}
                  className="h-10 w-10 -ml-2 flex items-center justify-center rounded-xl text-[#141715] dark:text-[#EEF2F0] cursor-pointer"
                  aria-label="Back to Home"
                >
                  <ChevronLeft className="h-5 w-5" />
                </button>
              ) : (
                <button
                  type="button"
                  onClick={() => navigate('home')}
                  className="cursor-pointer"
                  aria-label="Hiên Xanh"
                >
                  <BrandMark compact />
                </button>
              )}
              <span className="text-[15px] font-bold tracking-[-0.02em] text-[#141715] dark:text-[#EEF2F0] truncate">
                {view === 'home' ? 'Hiên Xanh' : viewLabel(view)}
              </span>
            </div>

            <div className="hidden lg:flex items-center gap-2 text-sm">
              <span className="text-[#5F6662] dark:text-[#9AA39E]">Hiên Xanh</span>
              <span aria-hidden="true" className="text-[#C4C9C5] dark:text-white/20">
                /
              </span>
              <span className="font-semibold text-[#141715] dark:text-[#EEF2F0]">
                {viewLabel(view)}
              </span>
            </div>
          </div>

          <div className="flex items-center gap-1.5 sm:gap-2 shrink-0">
            <PWAInstallButton variant="header" />
            <button
              type="button"
              onClick={toggleLang}
              className="lg:hidden h-10 px-2.5 rounded-xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] text-[11px] font-semibold text-[#141715] dark:text-[#EEF2F0] cursor-pointer uppercase"
              aria-label={t('language')}
            >
              {lang}
            </button>
            <button
              type="button"
              onClick={() => setDarkMode((d) => !d)}
              className="lg:hidden h-10 w-10 flex items-center justify-center rounded-xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] text-[#141715] dark:text-[#EEF2F0] cursor-pointer"
              aria-label="Toggle theme"
            >
              {darkMode ? <Sun className="h-4 w-4" /> : <Moon className="h-4 w-4" />}
            </button>

            {view !== 'pos' && (
              <button
                type="button"
                onClick={() => navigate('pos')}
                className="h-10 px-3.5 sm:px-4 rounded-xl bg-[#141715] hover:bg-black dark:bg-[#EEF2F0] dark:hover:bg-white text-white dark:text-[#0E110F] text-xs font-semibold inline-flex items-center gap-1.5 whitespace-nowrap cursor-pointer transition-colors"
              >
                <ShoppingBag className="h-3.5 w-3.5" />
                <span>{t('sellNow')}</span>
              </button>
            )}
          </div>
        </header>

        {/* Scrollable Workspace */}
        <main className="flex-1 w-full max-w-[1380px] mx-auto px-4 sm:px-6 lg:px-8 pt-5 pb-24 lg:pb-10">
          <div key={view} className="animate-view-enter">
            {renderMainView()}
          </div>
        </main>
      </div>

      {/* Mobile Bottom Tab Bar (64px height -> 56+64 = 120px = 14.7% of 812px viewport) */}
      <nav
        aria-label="Primary navigation"
        className="lg:hidden fixed bottom-0 inset-x-0 z-40 h-16 bg-white/95 dark:bg-[#141816]/95 backdrop-blur-md border-t border-black/[0.07] dark:border-white/[0.08] grid grid-cols-5 items-center pb-[env(safe-area-inset-bottom)]"
      >
        {MOBILE_TAB_IDS.map((tab) => {
          const active = view === tab.id;
          return (
            <button
              key={tab.id}
              type="button"
              onClick={() => navigate(tab.id)}
              className={`relative flex flex-col items-center justify-center h-full gap-0.5 transition-colors cursor-pointer ${
                active
                  ? 'text-[#1C4B38] dark:text-[#6EE7B7]'
                  : 'text-[#5F6662] dark:text-[#9AA39E]'
              }`}
            >
              <span className="relative">
                {tab.icon}
                {tab.id === 'barista' && preparingCount > 0 && (
                  <span className="absolute -top-1 -right-2 min-w-[15px] h-[15px] px-1 rounded-full bg-amber-600 text-white font-mono text-[9px] font-bold tabular-nums flex items-center justify-center">
                    {preparingCount}
                  </span>
                )}
              </span>
              <span
                className={`text-[10px] leading-tight whitespace-nowrap ${
                  active ? 'font-semibold' : 'font-medium'
                }`}
              >
                {lang === 'vi' ? tab.shortVi : tab.shortEn}
              </span>
            </button>
          );
        })}
      </nav>

      {/* Thermal Receipt / Invoice Modal */}
      <ReceiptModal
        order={selectedOrder}
        settings={state.settings}
        onClose={() => setSelectedOrder(null)}
        onEdit={(order) => {
          setSelectedOrder(null);
          setEditingOrder(order);
        }}
        onUpdateStatus={handleUpdateOrderStatus}
        onPrintKitchen={(order) => {
          setSelectedOrder(null);
          setKitchenOrder(order);
        }}
      />

      {/* Kitchen / Barista Ticket Printer Modal */}
      <KitchenTicketModal
        order={kitchenOrder}
        settings={state.settings}
        onClose={() => setKitchenOrder(null)}
        onMarkPrinted={handleMarkKitchenPrinted}
      />

      {/* Order Editor Modal */}
      {editingOrder && (
        <EditOrderModal
          key={editingOrder.id}
          order={editingOrder}
          menu={state.menu}
          customers={state.customers}
          discounts={state.discounts}
          onClose={() => setEditingOrder(null)}
          onSave={handleSaveEditedOrder}
          onDelete={handleDeleteOrder}
        />
      )}

      {/* Offline status indicator */}
      <OfflineIndicator />

      {/* Quiet Toast Feedback */}
      {toast && (
        <div
          role="status"
          aria-live="polite"
          className="fixed top-16 left-1/2 -translate-x-1/2 lg:top-auto lg:bottom-6 lg:left-auto lg:right-6 lg:translate-x-0 z-50 rounded-xl bg-[#141715] dark:bg-[#EEF2F0] text-white dark:text-[#0E110F] px-4 py-2.5 text-xs font-medium shadow-lg whitespace-nowrap animate-toast-enter"
        >
          {toast}
        </div>
      )}
    </div>
  );
}
