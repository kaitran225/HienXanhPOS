import React, { useMemo, useState } from 'react';
import {
  Banknote,
  Check,
  Clock,
  LayoutGrid,
  Minus,
  PauseCircle,
  Plus,
  QrCode,
  ScanBarcode,
  Search,
  ShoppingBag,
  Smartphone,
  Split,
  Trash2,
  UserCheck,
  X,
} from 'lucide-react';
import {
  CartItem,
  ComboBundle,
  Customer,
  DiscountRule,
  MenuItem,
  OpenTab,
  Order,
  PaymentMethod,
  StoreSettings,
} from '../types';
import { COMBO_BUNDLES, MODIFIER_PRESETS } from '../data/seed';
import { formatVND, PAYMENT_LABELS } from '../utils/format';
import { playCheckoutChime, playScanBeep } from '../utils/sound';
import { ProductThumbnail } from '../components/ProductThumbnail';
import { BarcodeScannerModal } from '../components/BarcodeScannerModal';
import { VietQRModal } from '../components/VietQRModal';
import { useI18n } from '../i18n';

interface PosViewProps {
  menu: MenuItem[];
  categories: string[];
  discounts: DiscountRule[];
  customers: Customer[];
  settings: StoreSettings;
  openTabs: OpenTab[];
  nextOrderNumber: number;
  onSaveOpenTab: (tab: OpenTab) => void;
  onDeleteOpenTab: (tabId: string) => void;
  onCheckout: (payload: {
    items: CartItem[];
    discount: number;
    paymentMethod: PaymentMethod;
    customerId?: string;
    cashReceived?: number;
    note?: string;
    serviceType?: 'dine-in' | 'takeaway';
    tableLabel?: string;
    tabId?: string;
  }) => Order;
}

const PAYMENT_OPTIONS: {
  id: PaymentMethod;
  label: string;
  icon: React.ReactNode;
}[] = [
  { id: 'vietqr', label: 'VietQR', icon: <QrCode className="h-4 w-4" /> },
  { id: 'cash', label: 'Tiền mặt', icon: <Banknote className="h-4 w-4" /> },
  { id: 'momo', label: 'MoMo', icon: <Smartphone className="h-4 w-4" /> },
];

export const PosView: React.FC<PosViewProps> = ({
  menu,
  categories,
  discounts,
  customers,
  settings,
  openTabs,
  nextOrderNumber,
  onSaveOpenTab,
  onDeleteOpenTab,
  onCheckout,
}) => {
  const { lang, t } = useI18n();
  const [category, setCategory] = useState<string>('Tất cả');
  const [query, setQuery] = useState('');
  const [cart, setCart] = useState<CartItem[]>([]);
  const [discountId, setDiscountId] = useState<string>('');
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethod>('vietqr');
  const [customerId, setCustomerId] = useState<string>('');
  const [cashInput, setCashInput] = useState<string>('');
  const [orderNote, setOrderNote] = useState('');
  const [mobileCartOpen, setMobileCartOpen] = useState(false);

  // Table & Open Tab state
  const [serviceType, setServiceType] = useState<'takeaway' | 'dine-in'>('takeaway');
  const [selectedTable, setSelectedTable] = useState<number | null>(null);
  const [activeTabId, setActiveTabId] = useState<string | null>(null);
  const [tableMapOpen, setTableMapOpen] = useState(false);

  // VietQR checkout confirmation modal state
  const [qrOpen, setQrOpen] = useState(false);
  const [pendingNoteOverride, setPendingNoteOverride] = useState<string | null>(null);

  // Split bill state
  const [splitOpen, setSplitOpen] = useState(false);
  const [splitMode, setSplitMode] = useState<'equal' | 'item'>('equal');
  const [splitCount, setSplitCount] = useState(2);
  const [itemAssignments, setItemAssignments] = useState<Record<string, number>>({});

  // Customize sheet state
  const [customItem, setCustomItem] = useState<MenuItem | null>(null);
  const [selSize, setSelSize] = useState<'M' | 'L'>('M');
  const [selSugar, setSelSugar] = useState<CartItem['sugar']>('70%');
  const [selIce, setSelIce] = useState<CartItem['ice']>('Vừa');
  const [selNote, setSelNote] = useState('');

  // Barcode scanner simulation state
  const [scannerOpen, setScannerOpen] = useState(false);
  const [scanBanner, setScanBanner] = useState<string | null>(null);

  const tableCount = Math.max(2, Math.min(40, settings.tableCount ?? 12));
  const currentTableLabel =
    serviceType === 'dine-in' && selectedTable
      ? lang === 'vi'
        ? `Bàn ${selectedTable}`
        : `Table ${selectedTable}`
      : lang === 'vi'
      ? 'Mang đi'
      : 'Takeaway';

  const allCategories = useMemo(() => ['Tất cả', ...categories], [categories]);
  const activeDiscounts = useMemo(() => discounts.filter((d) => d.active), [discounts]);

  const filteredMenu = useMemo(() => {
    const q = query.trim().toLowerCase();
    return menu.filter((item) => {
      const matchCat = category === 'Tất cả' || item.category === category;
      const matchQuery =
        !q ||
        item.name.toLowerCase().includes(q) ||
        item.englishName.toLowerCase().includes(q) ||
        item.code.toLowerCase().includes(q) ||
        (item.barcode ? item.barcode.toLowerCase().includes(q) : false);
      return matchCat && matchQuery;
    });
  }, [menu, category, query]);

  const subtotal = useMemo(
    () => cart.reduce((sum, line) => sum + line.unitPrice * line.quantity, 0),
    [cart]
  );

  const discount = useMemo(() => {
    const rule = activeDiscounts.find((d) => d.id === discountId);
    if (!rule || subtotal < rule.minOrder) return 0;
    if (rule.type === 'percent') {
      return Math.round((subtotal * (rule.value / 100)) / 1000) * 1000;
    }
    return Math.min(subtotal, rule.value);
  }, [activeDiscounts, discountId, subtotal]);

  const total = Math.max(0, subtotal - discount);
  const totalCount = cart.reduce((sum, line) => sum + line.quantity, 0);
  const bonusPoints = Math.floor(total / 10000);

  const cashReceivedNum = Number(cashInput.replace(/[^0-9]/g, '')) || 0;
  const changeAmount =
    paymentMethod === 'cash' && cashReceivedNum > total
      ? cashReceivedNum - total
      : 0;

  // Expanded per-unit lines for split-by-item
  const expandedUnits = useMemo(() => {
    const units: {
      unitKey: string;
      name: string;
      size: 'M' | 'L';
      unitPrice: number;
    }[] = [];
    cart.forEach((line) => {
      for (let i = 0; i < line.quantity; i += 1) {
        units.push({
          unitKey: `${line.cartKey}#${i}`,
          name: line.name,
          size: line.size,
          unitPrice: line.unitPrice,
        });
      }
    });
    return units;
  }, [cart]);

  const equalShares = useMemo(() => {
    const count = Math.max(2, splitCount);
    const base = Math.floor(total / count / 1000) * 1000;
    const remainder = total - base * count;
    return Array.from({ length: count }, (_, idx) => {
      const bonus = idx === 0 ? remainder : 0;
      return {
        guest: idx + 1,
        amount: base + bonus,
      };
    });
  }, [total, splitCount]);

  const itemShares = useMemo(() => {
    const count = Math.max(2, splitCount);
    const rawTotals = Array.from({ length: count }, () => 0);
    const rawCounts = Array.from({ length: count }, () => 0);
    expandedUnits.forEach((u, idx) => {
      const assigned = itemAssignments[u.unitKey] ?? (idx % count) + 1;
      const clamped = Math.min(count, Math.max(1, assigned));
      rawTotals[clamped - 1] += u.unitPrice;
      rawCounts[clamped - 1] += 1;
    });
    const rawSum = rawTotals.reduce((a, b) => a + b, 0);
    const ratio = rawSum > 0 ? total / rawSum : 0;
    const computed = rawTotals.map((amt, i) => ({
      guest: i + 1,
      itemsCount: rawCounts[i],
      amount: Math.round((amt * ratio) / 1000) * 1000,
    }));
    // Fix rounding drift on the first non-zero guest
    const sumAfter = computed.reduce((s, g) => s + g.amount, 0);
    const diff = total - sumAfter;
    const targetIdx = computed.findIndex((g) => g.itemsCount > 0);
    if (targetIdx >= 0 && diff !== 0) {
      computed[targetIdx].amount = Math.max(0, computed[targetIdx].amount + diff);
    }
    return computed;
  }, [expandedUnits, itemAssignments, splitCount, total]);

  const buildSplitSummaryText = () => {
    if (splitMode === 'equal') {
      const each = equalShares[0]?.amount ?? total;
      return lang === 'vi'
        ? `[Chia đều ${splitCount} người: ${equalShares.map((g) => `K${g.guest} ${formatVND(g.amount)}`).join(', ')}]`
        : `[Split equally ×${splitCount}: ~${formatVND(each)} each]`;
    }
    const activeShares = itemShares.filter((g) => g.itemsCount > 0);
    return lang === 'vi'
      ? `[Chia theo món: ${activeShares.map((g) => `K${g.guest} ${formatVND(g.amount)}`).join(', ')}]`
      : `[Split by item: ${activeShares.map((g) => `G${g.guest} ${formatVND(g.amount)}`).join(', ')}]`;
  };

  const applySplitToNote = () => {
    const cleanBase = orderNote.replace(/\s*\[(?:Chia|Split)[^\]]*\]/g, '').trim();
    const summary = buildSplitSummaryText();
    setOrderNote(cleanBase ? `${cleanBase} ${summary}` : summary);
    setSplitOpen(false);
  };

  const resetCartAndTab = () => {
    setCart([]);
    setDiscountId('');
    setCustomerId('');
    setCashInput('');
    setOrderNote('');
    setItemAssignments({});
    setActiveTabId(null);
    setSelectedTable(null);
    setServiceType('takeaway');
    setMobileCartOpen(false);
    setPendingNoteOverride(null);
  };

  const finalizeCheckout = (noteOverride?: string) => {
    if (cart.length === 0) return;
    onCheckout({
      items: cart,
      discount,
      paymentMethod,
      customerId: customerId || undefined,
      cashReceived: paymentMethod === 'cash' ? cashReceivedNum || total : undefined,
      note: (noteOverride ?? orderNote).trim() || undefined,
      serviceType,
      tableLabel: currentTableLabel,
      tabId: activeTabId ?? undefined,
    });
    playCheckoutChime();
    setQrOpen(false);
    setSplitOpen(false);
    resetCartAndTab();
  };

  const handleHoldCurrentTab = (overrideTable?: number | null) => {
    if (cart.length === 0) return;
    const targetTable = overrideTable !== undefined ? overrideTable : selectedTable;
    const targetService: 'dine-in' | 'takeaway' = targetTable ? 'dine-in' : serviceType;
    const label =
      targetService === 'dine-in' && targetTable
        ? lang === 'vi'
          ? `Bàn ${targetTable}`
          : `Table ${targetTable}`
        : `${lang === 'vi' ? 'Mang đi' : 'Takeaway'} #${openTabs.length + 1}`;
    const existingForTable = targetTable
      ? openTabs.find((t) => t.tableNumber === targetTable)
      : undefined;
    const tabId = activeTabId ?? existingForTable?.id ?? `tab-${Date.now()}`;
    const nowIso = new Date().toISOString();

    onSaveOpenTab({
      id: tabId,
      label,
      tableNumber: targetTable ?? undefined,
      serviceType: targetService,
      items: cart,
      discountId: discountId || undefined,
      customerId: customerId || undefined,
      note: orderNote.trim() || undefined,
      createdAt: existingForTable?.createdAt ?? nowIso,
      updatedAt: nowIso,
    });
    setScanBanner(
      lang === 'vi'
        ? `Đã giữ đơn tạm: ${label} (${totalCount} món)`
        : `Order held: ${label} (${totalCount} items)`
    );
    window.setTimeout(() => setScanBanner(null), 2400);
    resetCartAndTab();
  };

  const resumeOpenTab = (tab: OpenTab) => {
    setCart(tab.items);
    setDiscountId(tab.discountId ?? '');
    setCustomerId(tab.customerId ?? '');
    setOrderNote(tab.note ?? '');
    setServiceType(tab.serviceType);
    setSelectedTable(tab.tableNumber ?? null);
    setActiveTabId(tab.id);
    setTableMapOpen(false);
  };

  const checkoutWithSplit = () => {
    const cleanBase = orderNote.replace(/\s*\[(?:Chia|Split)[^\]]*\]/g, '').trim();
    const summary = buildSplitSummaryText();
    const finalNote = cleanBase ? `${cleanBase} ${summary}` : summary;
    setSplitOpen(false);
    if (paymentMethod === 'vietqr') {
      setPendingNoteOverride(finalNote);
      setQrOpen(true);
      return;
    }
    finalizeCheckout(finalNote);
  };

  const quickAdd = (item: MenuItem) => {
    if (!item.available) return;
    const cartKey = `${item.id}-M-70%-Vừa-`;
    setCart((prev) => {
      const existing = prev.find((c) => c.cartKey === cartKey);
      if (existing) {
        return prev.map((c) =>
          c.cartKey === cartKey ? { ...c, quantity: c.quantity + 1 } : c
        );
      }
      return [
        ...prev,
        {
          cartKey,
          menuItemId: item.id,
          name: item.name,
          unitPrice: item.price,
          quantity: 1,
          size: 'M',
          sugar: '70%',
          ice: 'Vừa',
        },
      ];
    });
  };

  const handleBarcodeAdded = (item: MenuItem) => {
    quickAdd(item);
    setScanBanner(
      lang === 'vi'
        ? `Đã quét +1 ${item.name} (${item.barcode ?? item.code})`
        : `Scanned +1 ${item.name} (${item.barcode ?? item.code})`
    );
    window.setTimeout(() => setScanBanner(null), 2400);
  };

  const handleSearchKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key !== 'Enter') return;
    const q = query.trim().toLowerCase();
    if (!q) return;
    const exactMatch = menu.find(
      (item) =>
        item.available &&
        ((item.barcode && item.barcode.toLowerCase() === q) ||
          item.code.toLowerCase() === q)
    );
    if (exactMatch) {
      e.preventDefault();
      playScanBeep(true);
      handleBarcodeAdded(exactMatch);
      setQuery('');
    }
  };

  const openCustomize = (item: MenuItem) => {
    if (!item.available) return;
    setCustomItem(item);
    setSelSize('M');
    setSelSugar('70%');
    setSelIce('Vừa');
    setSelNote('');
  };

  const confirmCustomAdd = () => {
    if (!customItem) return;
    const extra = selSize === 'L' ? 6000 : 0;
    const unitPrice = customItem.price + extra;
    const noteClean = selNote.trim();
    const cartKey = `${customItem.id}-${selSize}-${selSugar}-${selIce}-${noteClean}`;
    setCart((prev) => {
      const existing = prev.find((c) => c.cartKey === cartKey);
      if (existing) {
        return prev.map((c) =>
          c.cartKey === cartKey ? { ...c, quantity: c.quantity + 1 } : c
        );
      }
      return [
        ...prev,
        {
          cartKey,
          menuItemId: customItem.id,
          name: customItem.name,
          unitPrice,
          quantity: 1,
          size: selSize,
          sugar: selSugar,
          ice: selIce,
          note: noteClean || undefined,
        },
      ];
    });
    setCustomItem(null);
  };

  const addCombo = (bundle: ComboBundle) => {
    const resolved = bundle.items
      .map((entry) => ({ entry, item: menu.find((m) => m.id === entry.menuItemId) }))
      .filter((r): r is { entry: ComboBundle['items'][number]; item: MenuItem } => Boolean(r.item));
    if (resolved.length === 0) return;

    const regularTotal = resolved.reduce(
      (sum, r) => sum + (r.item.price + (r.entry.size === 'L' ? 6000 : 0)) * r.entry.quantity,
      0
    );
    const ratio = regularTotal > 0 ? bundle.comboPrice / regularTotal : 1;

    setCart((prev) => {
      const next = [...prev];
      resolved.forEach(({ entry, item }) => {
        const base = item.price + (entry.size === 'L' ? 6000 : 0);
        const unitPrice = Math.round((base * ratio) / 1000) * 1000;
        const note = bundle.name;
        const cartKey = `${item.id}-${entry.size}-70%-Vừa-${note}`;
        const existingIdx = next.findIndex((c) => c.cartKey === cartKey);
        if (existingIdx >= 0) {
          next[existingIdx] = {
            ...next[existingIdx],
            quantity: next[existingIdx].quantity + entry.quantity,
          };
        } else {
          next.push({
            cartKey,
            menuItemId: item.id,
            name: item.name,
            unitPrice,
            quantity: entry.quantity,
            size: entry.size,
            sugar: '70%',
            ice: 'Vừa',
            note,
          });
        }
      });
      return next;
    });
  };

  const updateQty = (cartKey: string, delta: number) => {
    setCart((prev) =>
      prev
        .map((c) =>
          c.cartKey === cartKey ? { ...c, quantity: c.quantity + delta } : c
        )
        .filter((c) => c.quantity > 0)
    );
  };

  const handleCompleteOrder = () => {
    if (cart.length === 0) return;
    if (paymentMethod === 'vietqr') {
      setPendingNoteOverride(null);
      setQrOpen(true);
      return;
    }
    finalizeCheckout();
  };

  const renderCartBody = () => (
    <div className="flex h-full flex-col">
      <div className="px-5 py-3.5 border-b border-[#EAEBE8] dark:border-white/[0.07] space-y-2.5">
        <div className="flex items-center justify-between gap-2">
          <div>
            <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
              {activeTabId
                ? `${lang === 'vi' ? 'Đơn mở' : 'Open tab'}: ${currentTableLabel}`
                : lang === 'vi'
                ? 'Hóa đơn hiện tại'
                : 'Current order'}
            </h2>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] tabular-nums">
              {totalCount} {lang === 'vi' ? 'món' : 'items'} · {currentTableLabel} · {PAYMENT_LABELS[paymentMethod]}
            </p>
          </div>
          {cart.length > 0 && (
            <button
              type="button"
              onClick={resetCartAndTab}
              className="flex h-9 w-9 items-center justify-center rounded-xl text-[#5F6662] hover:text-rose-600 hover:bg-rose-50 dark:text-[#9AA39E] dark:hover:text-rose-400 dark:hover:bg-rose-500/10 transition-colors cursor-pointer"
              aria-label={lang === 'vi' ? 'Xóa giỏ hàng' : 'Clear cart'}
            >
              <Trash2 className="h-4 w-4" />
            </button>
          )}
        </div>

        {/* Service mode & Table picker trigger */}
        <div className="flex items-center gap-1.5">
          <div className="grid grid-cols-2 gap-1 rounded-xl bg-[#F2F3F0] dark:bg-white/[0.06] p-0.5 flex-1">
            <button
              type="button"
              onClick={() => {
                setServiceType('takeaway');
                setSelectedTable(null);
              }}
              className={`h-8 rounded-lg text-[11px] font-semibold transition-colors cursor-pointer ${
                serviceType === 'takeaway'
                  ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                  : 'text-[#5F6662] dark:text-[#9AA39E]'
              }`}
            >
              {lang === 'vi' ? 'Mang đi' : 'Takeaway'}
            </button>
            <button
              type="button"
              onClick={() => {
                setServiceType('dine-in');
                if (!selectedTable) setTableMapOpen(true);
              }}
              className={`h-8 rounded-lg text-[11px] font-semibold transition-colors cursor-pointer ${
                serviceType === 'dine-in'
                  ? 'bg-[#1C4B38] text-white dark:bg-[#3D9A72]'
                  : 'text-[#5F6662] dark:text-[#9AA39E]'
              }`}
            >
              {selectedTable
                ? lang === 'vi'
                  ? `Bàn ${selectedTable}`
                  : `Table ${selectedTable}`
                : lang === 'vi'
                ? 'Tại bàn'
                : 'Dine-in'}
            </button>
          </div>
          <button
            type="button"
            onClick={() => setTableMapOpen(true)}
            className="h-9 px-2.5 rounded-xl bg-[#F2F3F0] hover:bg-[#E5E8E2] dark:bg-white/[0.07] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0] text-[11px] font-semibold inline-flex items-center gap-1 shrink-0 cursor-pointer"
            aria-label={lang === 'vi' ? 'Sơ đồ bàn' : 'Table map'}
          >
            <LayoutGrid className="h-3.5 w-3.5" />
            <span className="font-mono tabular-nums">{openTabs.length}</span>
          </button>
        </div>
      </div>
      {/* Items list */}
      <div className="flex-1 overflow-y-auto px-5 py-4 space-y-3 min-h-[180px] max-h-[38vh] lg:max-h-none">
        {cart.length === 0 ? (
          <div className="h-full flex flex-col items-center justify-center text-center py-10 px-4">
            <div className="h-12 w-12 rounded-2xl bg-[#F2F3F0] dark:bg-white/[0.06] flex items-center justify-center text-[#5F6662] dark:text-[#9AA39E] mb-3">
              <ShoppingBag className="h-5 w-5" />
            </div>
            <p className="text-sm font-medium text-[#141715] dark:text-[#EEF2F0]">
              Chưa có món nào
            </p>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-1">
              Chạm nút + để thêm nhanh hoặc chạm vào món để chọn size, đường, đá.
            </p>
          </div>
        ) : (
          cart.map((line) => (
            <div
              key={line.cartKey}
              className="flex items-start justify-between gap-3 pb-3 border-b border-[#EAEBE8] dark:border-white/[0.06] last:border-b-0"
            >
              <div className="min-w-0 flex-1">
                <div className="text-sm font-medium text-[#141715] dark:text-[#EEF2F0] truncate">
                  {line.name}
                </div>
                <div className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                  Size {line.size} · Đường {line.sugar} · {line.ice}
                  {line.note ? ` · ${line.note}` : ''}
                </div>
                <div className="font-mono text-xs font-medium tabular-nums text-[#1C4B38] dark:text-[#6EE7B7] mt-1">
                  {formatVND(line.unitPrice * line.quantity)}
                </div>
              </div>

              <div className="flex items-center gap-1.5 shrink-0 bg-[#F4F5F2] dark:bg-white/[0.06] rounded-xl p-1">
                <button
                  type="button"
                  onClick={() => updateQty(line.cartKey, -1)}
                  className="h-8 w-8 flex items-center justify-center rounded-lg bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] hover:bg-[#EAECE7] dark:hover:bg-white/[0.12] transition-colors cursor-pointer"
                  aria-label={`Giảm ${line.name}`}
                >
                  <Minus className="h-3.5 w-3.5" />
                </button>
                <span className="w-6 text-center font-mono text-xs font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                  {line.quantity}
                </span>
                <button
                  type="button"
                  onClick={() => updateQty(line.cartKey, 1)}
                  className="h-8 w-8 flex items-center justify-center rounded-lg bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] hover:bg-[#EAECE7] dark:hover:bg-white/[0.12] transition-colors cursor-pointer"
                  aria-label={`Tăng ${line.name}`}
                >
                  <Plus className="h-3.5 w-3.5" />
                </button>
              </div>
            </div>
          ))
        )}
      </div>

      {/* Checkout Footer */}
      <div className="border-t border-[#EAEBE8] dark:border-white/[0.07] px-5 py-4 space-y-3.5 bg-[#FAFAF8] dark:bg-[#141816]">
        {/* Loyalty member picker */}
        <div className="flex items-center gap-2">
          <UserCheck className="h-4 w-4 text-[#5F6662] dark:text-[#9AA39E] shrink-0" />
          <select
            value={customerId}
            onChange={(e) => setCustomerId(e.target.value)}
            className="flex-1 h-9 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] px-2.5 text-xs text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38] dark:focus:border-[#3D9A72]"
            aria-label="Chọn khách thành viên"
          >
            <option value="">Khách lẻ (không tích điểm)</option>
            {customers.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name} · {c.points} điểm
              </option>
            ))}
          </select>
        </div>

        {/* Discount rule picker */}
        <div className="flex items-center justify-between gap-2">
          <span className="text-xs text-[#5F6662] dark:text-[#9AA39E] shrink-0">
            Giảm giá
          </span>
          <select
            value={discountId}
            onChange={(e) => setDiscountId(e.target.value)}
            className="flex-1 h-9 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] px-2 text-xs text-[#141715] dark:text-[#EEF2F0] focus:outline-none"
            aria-label="Chọn mã giảm giá"
          >
            <option value="">Không áp dụng</option>
            {activeDiscounts.map((d) => (
              <option key={d.id} value={d.id}>
                {d.code} · {d.type === 'percent' ? `-${d.value}%` : `-${formatVND(d.value)}`}
              </option>
            ))}
          </select>
        </div>

        {/* Payment method segmented buttons */}
        <div className="grid grid-cols-3 gap-1.5">
          {PAYMENT_OPTIONS.map((opt) => {
            const active = paymentMethod === opt.id;
            return (
              <button
                key={opt.id}
                type="button"
                onClick={() => setPaymentMethod(opt.id)}
                className={`min-h-[40px] flex items-center justify-center gap-1.5 rounded-xl border text-xs font-medium transition-colors cursor-pointer whitespace-nowrap ${
                  active
                    ? 'bg-[#1C4B38] border-[#1C4B38] text-white dark:bg-[#3D9A72] dark:border-[#3D9A72]'
                    : 'bg-white dark:bg-[#171B18] border-[#E2E4DF] dark:border-white/[0.08] text-[#141715] dark:text-[#EEF2F0] hover:bg-[#F2F3F0] dark:hover:bg-white/[0.06]'
                }`}
              >
                {opt.icon}
                <span>{opt.label}</span>
              </button>
            );
          })}
        </div>

        {/* Cash received helper */}
        {paymentMethod === 'cash' && cart.length > 0 && (
          <div className="flex items-center justify-between gap-2 text-xs">
            <input
              type="text"
              inputMode="numeric"
              value={cashInput}
              onChange={(e) => setCashInput(e.target.value)}
              placeholder={`Khách đưa (${formatVND(total)})`}
              className="w-1/2 h-9 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] px-2.5 font-mono text-xs tabular-nums text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38]"
            />
            <span className="font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
              Thối: <strong className="text-[#141715] dark:text-[#EEF2F0]">{formatVND(changeAmount)}</strong>
            </span>
          </div>
        )}

        <input
          type="text"
          value={orderNote}
          onChange={(e) => setOrderNote(e.target.value)}
          placeholder="Ghi chú đơn (tùy chọn)..."
          className="w-full h-9 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] px-3 text-xs text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38] dark:focus:border-[#3D9A72]"
        />

        {/* Summary */}
        <div className="pt-1 space-y-1 text-xs">
          {discount > 0 && (
            <div className="flex justify-between text-emerald-700 dark:text-emerald-400">
              <span>Giảm giá</span>
              <span className="font-mono tabular-nums">-{formatVND(discount)}</span>
            </div>
          )}
          <div className="flex items-baseline justify-between">
            <span className="text-sm font-medium text-[#141715] dark:text-[#EEF2F0]">
              Tổng thanh toán
            </span>
            <span className="font-mono text-2xl font-bold tabular-nums tracking-[-0.02em] text-[#141715] dark:text-[#EEF2F0]">
              {formatVND(total)}
            </span>
          </div>
          {customerId && bonusPoints > 0 && (
            <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">
              Cộng +{bonusPoints} điểm thưởng sau khi thanh toán
            </p>
          )}
        </div>

        <div className="grid grid-cols-3 gap-2">
          <button
            type="button"
            disabled={cart.length === 0}
            onClick={() => handleHoldCurrentTab()}
            className="min-h-[46px] rounded-xl bg-amber-50 hover:bg-amber-100 disabled:opacity-40 disabled:cursor-not-allowed dark:bg-amber-500/15 dark:hover:bg-amber-500/25 border border-amber-200/80 dark:border-amber-500/30 text-amber-900 dark:text-amber-300 text-xs font-semibold inline-flex items-center justify-center gap-1 transition-all active:scale-[0.98] cursor-pointer px-2"
            title={lang === 'vi' ? 'Giữ đơn tạm để phục vụ khách khác' : 'Hold order for later'}
          >
            <PauseCircle className="h-3.5 w-3.5 shrink-0" />
            <span className="truncate">{lang === 'vi' ? 'Giữ đơn' : 'Hold'}</span>
          </button>

          <button
            type="button"
            disabled={cart.length === 0}
            onClick={() => setSplitOpen(true)}
            className="min-h-[46px] rounded-xl bg-[#F2F3F0] hover:bg-[#E5E8E2] disabled:opacity-40 disabled:cursor-not-allowed dark:bg-white/[0.08] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0] text-xs font-semibold inline-flex items-center justify-center gap-1 transition-all active:scale-[0.98] cursor-pointer px-2"
          >
            <Split className="h-3.5 w-3.5 shrink-0" />
            <span className="truncate">{lang === 'vi' ? 'Chia bill' : 'Split'}</span>
          </button>

          <button
            type="button"
            disabled={cart.length === 0}
            onClick={handleCompleteOrder}
            className="min-h-[46px] rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] disabled:bg-[#D5D9D5] dark:bg-[#3D9A72] dark:hover:bg-[#348562] dark:disabled:bg-white/[0.1] disabled:text-[#7B827E] disabled:cursor-not-allowed text-white text-xs sm:text-sm font-semibold transition-all active:scale-[0.98] cursor-pointer px-2"
          >
            {paymentMethod === 'vietqr'
              ? 'VietQR'
              : lang === 'vi'
              ? 'Thu tiền'
              : 'Pay'}
          </button>
        </div>
      </div>
    </div>
  );

  return (
    <div className="md:grid md:grid-cols-[1fr_316px] lg:grid-cols-[1fr_360px] xl:grid-cols-[1fr_390px] md:gap-5 lg:gap-6 pb-20 md:pb-6 items-start">
      {/* Left: Catalog Menu */}
      <div className="space-y-4">
        <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-3">
          <div>
            <h1 className="text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
              Quầy bán hàng
            </h1>
            <p className="font-editorial italic text-[17px] text-[#5F6662] dark:text-[#9AA39E] leading-tight">
              Hiên Xanh menu &amp; quick order
            </p>
          </div>

          <div className="flex items-center gap-2 w-full sm:w-auto">
            <div className="relative flex-1 sm:w-64">
              <Search className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-[#5F6662] dark:text-[#9AA39E]" />
              <input
                type="text"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                onKeyDown={handleSearchKeyDown}
                placeholder={
                  lang === 'vi'
                    ? 'Tìm món, mã hoặc quét barcode...'
                    : 'Search item, code, barcode...'
                }
                className="w-full h-11 rounded-xl bg-white dark:bg-[#171B18] border border-black/[0.07] dark:border-white/[0.08] pl-9 pr-3 text-sm text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38] dark:focus:border-[#3D9A72]"
              />
            </div>
            <button
              type="button"
              onClick={() => setScannerOpen(true)}
              className="h-11 px-3.5 rounded-xl bg-[#141715] hover:bg-black dark:bg-[#EEF2F0] dark:text-[#0E110F] text-white text-xs font-semibold inline-flex items-center gap-1.5 shrink-0 cursor-pointer active:scale-[0.98] transition-all whitespace-nowrap"
              aria-label={lang === 'vi' ? 'Quét mã vạch' : 'Scan barcode'}
            >
              <ScanBarcode className="h-4 w-4" />
              <span className="hidden xs:inline sm:inline">
                {lang === 'vi' ? 'Quét mã' : 'Scan'}
              </span>
            </button>
          </div>
        </div>

        {scanBanner && (
          <div className="flex items-center gap-2 rounded-xl bg-emerald-50 dark:bg-emerald-500/15 border border-emerald-200 dark:border-emerald-500/30 px-3.5 py-2 text-xs font-medium text-emerald-800 dark:text-emerald-300 animate-expand-enter">
            <Check className="h-3.5 w-3.5 shrink-0" />
            <span className="truncate">{scanBanner}</span>
          </div>
        )}

        {/* Held / Open Tabs Strip */}
        {openTabs.length > 0 && (
          <div className="space-y-1.5">
            <div className="flex items-center justify-between">
              <p className="text-[11px] font-semibold text-amber-800 dark:text-amber-300 flex items-center gap-1.5">
                <Clock className="h-3.5 w-3.5" />
                <span>
                  {lang === 'vi'
                    ? `Đơn đang giữ / bàn mở (${openTabs.length})`
                    : `Open tabs (${openTabs.length})`}
                </span>
              </p>
              <button
                type="button"
                onClick={() => setTableMapOpen(true)}
                className="text-[11px] font-medium text-[#1C4B38] dark:text-[#6EE7B7] hover:underline cursor-pointer"
              >
                {lang === 'vi' ? 'Xem sơ đồ bàn' : 'Floor map'}
              </button>
            </div>
            <div className="flex items-center gap-2 overflow-x-auto no-scrollbar pb-1">
              {openTabs.map((tab) => {
                const qty = tab.items.reduce((s, l) => s + l.quantity, 0);
                const sum = tab.items.reduce((s, l) => s + l.unitPrice * l.quantity, 0);
                const isActive = activeTabId === tab.id;
                return (
                  <div
                    key={tab.id}
                    className={`shrink-0 flex items-center gap-1.5 rounded-xl border px-3 py-2 text-xs transition-colors ${
                      isActive
                        ? 'bg-[#EEF3EF] border-[#1C4B38] text-[#1C4B38] dark:bg-[#1C4B38]/35 dark:border-[#3D9A72] dark:text-[#6EE7B7]'
                        : 'bg-white dark:bg-[#171B18] border-amber-200 dark:border-amber-500/30 text-[#141715] dark:text-[#EEF2F0]'
                    }`}
                  >
                    <button
                      type="button"
                      onClick={() => resumeOpenTab(tab)}
                      className="text-left cursor-pointer"
                    >
                      <div className="font-semibold leading-tight">{tab.label}</div>
                      <div className="font-mono text-[10px] tabular-nums opacity-75">
                        {qty} {lang === 'vi' ? 'món' : 'items'} · {formatVND(sum)}
                      </div>
                    </button>
                    <button
                      type="button"
                      onClick={() => {
                        onDeleteOpenTab(tab.id);
                        if (activeTabId === tab.id) resetCartAndTab();
                      }}
                      className="h-6 w-6 rounded-md hover:bg-rose-50 hover:text-rose-700 dark:hover:bg-rose-500/15 flex items-center justify-center opacity-60 hover:opacity-100 cursor-pointer"
                      aria-label={lang === 'vi' ? `Xóa ${tab.label}` : `Remove ${tab.label}`}
                    >
                      <X className="h-3 w-3" />
                    </button>
                  </div>
                );
              })}
            </div>
          </div>
        )}

        {/* Quick Combo Bundles Strip */}
        <div className="space-y-1.5">
          <p className="text-[11px] font-medium text-[#5F6662] dark:text-[#9AA39E]">
            {t('combosTitle')}
          </p>
          <div className="flex items-stretch gap-2 overflow-x-auto no-scrollbar pb-1">
            {COMBO_BUNDLES.map((combo) => (
              <button
                key={combo.id}
                type="button"
                onClick={() => addCombo(combo)}
                className="min-w-[196px] shrink-0 rounded-2xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] hover:border-[#1C4B38] dark:hover:border-[#3D9A72] px-3.5 py-2.5 text-left transition-colors cursor-pointer flex items-center justify-between gap-2"
              >
                <div className="min-w-0">
                  <div className="text-xs font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                    {combo.name}
                  </div>
                  <div className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] truncate">
                    {combo.description}
                  </div>
                </div>
                <span className="font-mono text-xs font-bold tabular-nums text-[#1C4B38] dark:text-[#6EE7B7] shrink-0">
                  {formatVND(combo.comboPrice)}
                </span>
              </button>
            ))}
          </div>
        </div>

        {/* Category segmented controls */}
        <div className="flex items-center gap-1.5 overflow-x-auto no-scrollbar pb-1">
          {allCategories.map((cat) => {
            const active = category === cat;
            return (
              <button
                key={cat}
                type="button"
                onClick={() => setCategory(cat)}
                className={`min-h-[38px] px-4 rounded-xl text-xs font-medium capitalize whitespace-nowrap shrink-0 transition-colors cursor-pointer ${
                  active
                    ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                    : 'bg-white dark:bg-[#171B18] text-[#5F6662] dark:text-[#9AA39E] border border-black/[0.06] dark:border-white/[0.07] hover:text-[#141715] dark:hover:text-[#EEF2F0]'
                }`}
              >
                {cat}
              </button>
            );
          })}
        </div>

        {/* Hiddenfolk-inspired crisp studio product grid */}
        {filteredMenu.length === 0 ? (
          <div className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-12 text-center">
            <p className="text-sm font-medium text-[#141715] dark:text-[#EEF2F0]">
              Không tìm thấy món phù hợp
            </p>
            <button
              type="button"
              onClick={() => {
                setQuery('');
                setCategory('Tất cả');
              }}
              className="mt-3 text-xs font-medium text-[#1C4B38] dark:text-[#6EE7B7] hover:underline cursor-pointer"
            >
              Xóa bộ lọc
            </button>
          </div>
        ) : (
          <div className="grid grid-cols-2 md:grid-cols-3 xl:grid-cols-4 gap-3.5 sm:gap-4">
            {filteredMenu.map((item) => {
              const inCartQty = cart
                .filter((c) => c.menuItemId === item.id)
                .reduce((s, c) => s + c.quantity, 0);
              return (
                <article
                  key={item.id}
                  className={`group flex flex-col rounded-2xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-2.5 sm:p-3 transition-shadow ${
                    item.available
                      ? 'hover:shadow-md hover:shadow-black/[0.04]'
                      : 'opacity-65'
                  }`}
                >
                  <button
                    type="button"
                    disabled={!item.available}
                    onClick={() => openCustomize(item)}
                    className="relative block w-full text-left cursor-pointer disabled:cursor-not-allowed"
                  >
                    <ProductThumbnail
                      item={item}
                      className="aspect-square w-full rounded-xl"
                    />
                    {inCartQty > 0 && (
                      <span className="absolute top-2 right-2 min-w-[22px] h-[22px] px-1.5 rounded-full bg-[#1C4B38] dark:bg-[#3D9A72] text-white font-mono text-[11px] font-semibold tabular-nums flex items-center justify-center shadow-sm">
                        {inCartQty}
                      </span>
                    )}
                  </button>

                  <div className="pt-2.5 flex-1 flex flex-col justify-between gap-2">
                    <button
                      type="button"
                      disabled={!item.available}
                      onClick={() => openCustomize(item)}
                      className="text-left cursor-pointer disabled:cursor-not-allowed"
                    >
                      <h3 className="text-[13px] sm:text-sm font-semibold leading-snug text-[#141715] dark:text-[#EEF2F0] line-clamp-1">
                        {item.name}
                      </h3>
                      <p className="text-[11px] leading-relaxed text-[#5F6662] dark:text-[#9AA39E] line-clamp-2 mt-0.5">
                        {item.description}
                      </p>
                    </button>

                    <div className="flex items-center justify-between gap-2 pt-1">
                      <span className="font-mono text-xs sm:text-[13px] font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                        {formatVND(item.price)}
                      </span>
                      <button
                        type="button"
                        disabled={!item.available}
                        onClick={() => quickAdd(item)}
                        className="h-9 w-9 flex items-center justify-center rounded-xl bg-[#F2F3F0] hover:bg-[#1C4B38] hover:text-white dark:bg-white/[0.08] dark:hover:bg-[#3D9A72] text-[#141715] dark:text-[#EEF2F0] disabled:opacity-40 disabled:cursor-not-allowed transition-colors cursor-pointer shrink-0"
                        aria-label={`Thêm ${item.name}`}
                      >
                        <Plus className="h-4 w-4" />
                      </button>
                    </div>
                  </div>
                </article>
              );
            })}
          </div>
        )}
      </div>

      {/* Tablet & Desktop sticky split-pane receipt/invoice panel */}
      <aside className="hidden md:block sticky top-20 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden max-h-[calc(100vh-100px)]">
        {renderCartBody()}
      </aside>

      {/* Mobile floating compact cart trigger bar */}
      {totalCount > 0 && !mobileCartOpen && (
        <div className="md:hidden fixed inset-x-3 bottom-[76px] z-30">
          <button
            type="button"
            onClick={() => setMobileCartOpen(true)}
            className="w-full min-h-[52px] flex items-center justify-between rounded-2xl bg-[#1C4B38] dark:bg-[#3D9A72] text-white px-4 shadow-xl shadow-black/15 active:scale-[0.99] transition-transform cursor-pointer"
          >
            <div className="flex items-center gap-2.5 text-sm font-medium">
              <span className="h-6 min-w-[24px] px-1.5 rounded-lg bg-white/20 font-mono text-xs tabular-nums flex items-center justify-center">
                {totalCount}
              </span>
              <span>
                {lang === 'vi' ? 'Xem hóa đơn' : 'View order'} · {currentTableLabel}
              </span>
            </div>
            <span className="font-mono text-sm font-semibold tabular-nums">
              {formatVND(total)}
            </span>
          </button>
        </div>
      )}

      {/* Mobile bottom sheet cart */}
      {mobileCartOpen && (
        <div
          className="md:hidden fixed inset-0 z-50 flex items-end bg-black/45 backdrop-blur-[2px] animate-backdrop-enter"
          onClick={() => setMobileCartOpen(false)}
          role="dialog"
          aria-modal="true"
        >
          <div
            className="w-full max-h-[88vh] overflow-y-auto rounded-t-3xl bg-white dark:bg-[#171B18] animate-sheet-enter"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex justify-center pt-3 pb-1">
              <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
            </div>
            {renderCartBody()}
          </div>
        </div>
      )}

      {/* Customize Drink Modal / Sheet */}
      {customItem && (
        <div
          className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 backdrop-blur-[2px] p-0 sm:p-4 animate-backdrop-enter"
          onClick={() => setCustomItem(null)}
          role="dialog"
          aria-modal="true"
        >
          <div
            className="w-full sm:max-w-[420px] rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] overflow-hidden shadow-2xl animate-modal-enter"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="sm:hidden flex justify-center pt-3 pb-1">
              <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
            </div>

            <div className="flex items-start justify-between gap-3 p-5 border-b border-[#EAEBE8] dark:border-white/[0.07]">
              <div className="flex items-center gap-3 min-w-0">
                <ProductThumbnail
                  item={customItem}
                  size="sm"
                  className="h-14 w-14 rounded-xl shrink-0"
                />
                <div className="min-w-0">
                  <h3 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0] truncate">
                    {customItem.name}
                  </h3>
                  <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                    {customItem.englishName} · {formatVND(customItem.price)}
                  </p>
                </div>
              </div>
              <button
                type="button"
                onClick={() => setCustomItem(null)}
                className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:text-[#9AA39E] dark:hover:bg-white/[0.08] cursor-pointer"
                aria-label="Đóng"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <div className="p-5 space-y-4">
              {/* 1-tap Modifier Presets */}
              <div>
                <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-2">
                  {t('modifierPresets')}
                </p>
                <div className="flex flex-wrap gap-1.5">
                  {MODIFIER_PRESETS.map((preset) => (
                    <button
                      key={preset.id}
                      type="button"
                      onClick={() => {
                        setSelSugar(preset.sugar);
                        setSelIce(preset.ice);
                        setSelNote(preset.note ?? '');
                      }}
                      className={`px-3 py-1.5 rounded-lg border text-xs font-medium transition-colors cursor-pointer ${
                        selSugar === preset.sugar &&
                        selIce === preset.ice &&
                        selNote === (preset.note ?? '')
                          ? 'bg-[#EEF3EF] border-[#1C4B38] text-[#1C4B38] dark:bg-[#1C4B38]/30 dark:border-[#3D9A72] dark:text-[#6EE7B7]'
                          : 'bg-white dark:bg-[#171B18] border-[#E2E4DF] dark:border-white/[0.08] text-[#5F6662] dark:text-[#9AA39E]'
                      }`}
                    >
                      {preset.label}
                    </button>
                  ))}
                </div>
              </div>

              <div>
                <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-2">
                  Kích cỡ
                </p>
                <div className="grid grid-cols-2 gap-2">
                  {(
                    [
                      ['M', 'Size M · Tiêu chuẩn'],
                      ['L', 'Size L · +6.000 đ'],
                    ] as const
                  ).map(([val, label]) => (
                    <button
                      key={val}
                      type="button"
                      onClick={() => setSelSize(val)}
                      className={`min-h-[42px] rounded-xl border text-xs font-medium transition-colors cursor-pointer ${
                        selSize === val
                          ? 'bg-[#1C4B38] border-[#1C4B38] text-white dark:bg-[#3D9A72] dark:border-[#3D9A72]'
                          : 'bg-white dark:bg-[#171B18] border-[#E2E4DF] dark:border-white/[0.08] text-[#141715] dark:text-[#EEF2F0]'
                      }`}
                    >
                      {label}
                    </button>
                  ))}
                </div>
              </div>

              <div>
                <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-2">
                  Mức đường
                </p>
                <div className="grid grid-cols-4 gap-2">
                  {(['0%', '50%', '70%', '100%'] as const).map((val) => (
                    <button
                      key={val}
                      type="button"
                      onClick={() => setSelSugar(val)}
                      className={`min-h-[40px] rounded-xl border font-mono text-xs font-medium transition-colors cursor-pointer ${
                        selSugar === val
                          ? 'bg-[#141715] border-[#141715] text-white dark:bg-[#EEF2F0] dark:border-[#EEF2F0] dark:text-[#0E110F]'
                          : 'bg-white dark:bg-[#171B18] border-[#E2E4DF] dark:border-white/[0.08] text-[#141715] dark:text-[#EEF2F0]'
                      }`}
                    >
                      {val}
                    </button>
                  ))}
                </div>
              </div>

              <div>
                <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-2">
                  Đá / Nhiệt độ
                </p>
                <div className="grid grid-cols-3 gap-2">
                  {(['Ít đá', 'Vừa', 'Nóng'] as const).map((val) => (
                    <button
                      key={val}
                      type="button"
                      onClick={() => setSelIce(val)}
                      className={`min-h-[40px] rounded-xl border text-xs font-medium transition-colors cursor-pointer ${
                        selIce === val
                          ? 'bg-[#141715] border-[#141715] text-white dark:bg-[#EEF2F0] dark:border-[#EEF2F0] dark:text-[#0E110F]'
                          : 'bg-white dark:bg-[#171B18] border-[#E2E4DF] dark:border-white/[0.08] text-[#141715] dark:text-[#EEF2F0]'
                      }`}
                    >
                      {val}
                    </button>
                  ))}
                </div>
              </div>

              <input
                type="text"
                value={selNote}
                onChange={(e) => setSelNote(e.target.value)}
                placeholder="Ghi chú riêng (vd: ít sữa đặc, để riêng đá)..."
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38]"
              />

              <button
                type="button"
                onClick={confirmCustomAdd}
                className="w-full min-h-[48px] flex items-center justify-between px-5 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-sm font-semibold transition-colors cursor-pointer"
              >
                <span>Thêm vào hóa đơn</span>
                <span className="font-mono tabular-nums">
                  {formatVND(customItem.price + (selSize === 'L' ? 6000 : 0))}
                </span>
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Split Bill Modal */}
      {splitOpen && (
        <div
          className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 backdrop-blur-[2px] p-0 sm:p-4 animate-backdrop-enter"
          onClick={() => setSplitOpen(false)}
          role="dialog"
          aria-modal="true"
          aria-label={lang === 'vi' ? 'Chia hóa đơn' : 'Split bill'}
        >
          <div
            className="w-full sm:max-w-[480px] max-h-[90vh] flex flex-col rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] overflow-hidden shadow-2xl animate-modal-enter"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="sm:hidden flex justify-center pt-3 pb-1 shrink-0">
              <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
            </div>

            <div className="flex items-center justify-between px-5 py-4 border-b border-[#EAEBE8] dark:border-white/[0.07] shrink-0">
              <div>
                <h2 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0] flex items-center gap-2">
                  <Split className="h-4 w-4 text-[#1C4B38] dark:text-[#6EE7B7]" />
                  <span>{lang === 'vi' ? 'Chia hóa đơn' : 'Split bill'}</span>
                </h2>
                <p className="text-xs font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                  {lang === 'vi' ? 'Tổng cần chia:' : 'Total:'} {formatVND(total)} · {totalCount}{' '}
                  {lang === 'vi' ? 'món' : 'items'}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setSplitOpen(false)}
                className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:text-[#9AA39E] dark:hover:bg-white/[0.08] cursor-pointer"
                aria-label="Close"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            {/* Mode switcher */}
            <div className="px-5 pt-4 shrink-0">
              <div className="grid grid-cols-2 gap-1 rounded-xl bg-[#F2F3F0] dark:bg-white/[0.06] p-1">
                {(
                  [
                    ['equal', lang === 'vi' ? 'Chia đều tổng tiền' : 'Split equally'],
                    ['item', lang === 'vi' ? 'Chia theo từng món' : 'Split by item'],
                  ] as const
                ).map(([mode, label]) => (
                  <button
                    key={mode}
                    type="button"
                    onClick={() => setSplitMode(mode)}
                    className={`min-h-[38px] rounded-lg text-xs font-semibold transition-all cursor-pointer ${
                      splitMode === mode
                        ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                        : 'text-[#5F6662] dark:text-[#9AA39E]'
                    }`}
                  >
                    {label}
                  </button>
                ))}
              </div>
            </div>

            <div className="flex-1 overflow-y-auto px-5 py-4 space-y-4">
              {/* Guest count selector */}
              <div className="flex items-center justify-between">
                <span className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
                  {lang === 'vi' ? 'Số người / nhóm' : 'Number of guests'}
                </span>
                <div className="flex items-center gap-1.5">
                  {[2, 3, 4, 5, 6].map((n) => (
                    <button
                      key={n}
                      type="button"
                      onClick={() => setSplitCount(n)}
                      className={`h-8 w-8 rounded-lg font-mono text-xs font-semibold transition-all cursor-pointer ${
                        splitCount === n
                          ? 'bg-[#1C4B38] text-white dark:bg-[#3D9A72]'
                          : 'bg-[#F2F3F0] dark:bg-white/[0.06] text-[#141715] dark:text-[#EEF2F0]'
                      }`}
                    >
                      {n}
                    </button>
                  ))}
                </div>
              </div>

              {splitMode === 'equal' ? (
                <div className="rounded-2xl border border-[#EAEBE8] dark:border-white/[0.07] divide-y divide-[#EAEBE8] dark:divide-white/[0.06] overflow-hidden animate-expand-enter">
                  {equalShares.map((g) => (
                    <div
                      key={g.guest}
                      className="flex items-center justify-between px-4 py-3 text-sm"
                    >
                      <span className="font-medium text-[#141715] dark:text-[#EEF2F0]">
                        {lang === 'vi' ? `Khách ${g.guest}` : `Guest ${g.guest}`}
                      </span>
                      <span className="font-mono font-bold tabular-nums text-[#1C4B38] dark:text-[#6EE7B7]">
                        {formatVND(g.amount)}
                      </span>
                    </div>
                  ))}
                </div>
              ) : (
                <div className="space-y-4 animate-expand-enter">
                  <div className="rounded-2xl border border-[#EAEBE8] dark:border-white/[0.07] divide-y divide-[#EAEBE8] dark:divide-white/[0.06] overflow-hidden">
                    {expandedUnits.map((unit, idx) => {
                      const assigned = Math.min(
                        splitCount,
                        Math.max(1, itemAssignments[unit.unitKey] ?? (idx % splitCount) + 1)
                      );
                      return (
                        <div
                          key={unit.unitKey}
                          className="p-3 flex flex-col sm:flex-row sm:items-center justify-between gap-2"
                        >
                          <div className="min-w-0">
                            <div className="text-xs font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                              {unit.name}{' '}
                              <span className="font-mono text-[11px] font-normal text-[#5F6662] dark:text-[#9AA39E]">
                                ({unit.size})
                              </span>
                            </div>
                            <div className="font-mono text-[11px] tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                              {formatVND(unit.unitPrice)}
                            </div>
                          </div>

                          <div className="flex items-center gap-1 shrink-0">
                            {Array.from({ length: splitCount }, (_, i) => i + 1).map((g) => (
                              <button
                                key={g}
                                type="button"
                                onClick={() =>
                                  setItemAssignments((prev) => ({
                                    ...prev,
                                    [unit.unitKey]: g,
                                  }))
                                }
                                className={`h-7 px-2 rounded-md font-mono text-[11px] font-semibold transition-all cursor-pointer ${
                                  assigned === g
                                    ? 'bg-[#1C4B38] text-white dark:bg-[#3D9A72]'
                                    : 'bg-[#F2F3F0] dark:bg-white/[0.06] text-[#5F6662] dark:text-[#9AA39E]'
                                }`}
                              >
                                {lang === 'vi' ? `K${g}` : `G${g}`}
                              </button>
                            ))}
                          </div>
                        </div>
                      );
                    })}
                  </div>

                  {/* Per-guest subtotal summary */}
                  <div className="rounded-2xl bg-[#F6F6F4] dark:bg-white/[0.04] p-3.5 space-y-2">
                    <p className="text-[11px] font-semibold text-[#5F6662] dark:text-[#9AA39E]">
                      {lang === 'vi'
                        ? 'Tổng tiền từng người (đã phân bổ giảm giá)'
                        : 'Per-guest total (discount prorated)'}
                    </p>
                    <div className="grid grid-cols-2 gap-2">
                      {itemShares.map((g) => (
                        <div
                          key={g.guest}
                          className="flex items-center justify-between rounded-xl bg-white dark:bg-[#171B18] px-3 py-2 text-xs"
                        >
                          <span className="text-[#5F6662] dark:text-[#9AA39E]">
                            {lang === 'vi' ? `K${g.guest}` : `G${g.guest}`} ({g.itemsCount})
                          </span>
                          <span className="font-mono font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0]">
                            {formatVND(g.amount)}
                          </span>
                        </div>
                      ))}
                    </div>
                  </div>
                </div>
              )}
            </div>

            <div className="border-t border-[#EAEBE8] dark:border-white/[0.07] bg-[#FAFAF8] dark:bg-[#141816] px-5 py-4 grid grid-cols-2 gap-2 shrink-0">
              <button
                type="button"
                onClick={applySplitToNote}
                className="min-h-[44px] rounded-xl bg-[#ECEEE9] hover:bg-[#DFE3DC] dark:bg-white/[0.08] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0] text-xs font-semibold transition-all active:scale-[0.98] cursor-pointer px-3"
              >
                {lang === 'vi' ? 'Ghi chú chia bill' : 'Save to note'}
              </button>
              <button
                type="button"
                onClick={checkoutWithSplit}
                className="min-h-[44px] rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-xs font-semibold transition-all active:scale-[0.98] cursor-pointer px-3"
              >
                {lang === 'vi' ? 'Thanh toán ngay' : 'Checkout now'}
              </button>
            </div>
          </div>
        </div>
      )}

      <BarcodeScannerModal
        open={scannerOpen}
        menu={menu}
        onClose={() => setScannerOpen(false)}
        onScanItem={handleBarcodeAdded}
      />

      {/* Floor Table Map Modal */}
      {tableMapOpen && (
        <div
          className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/50 backdrop-blur-[2px] p-0 sm:p-4 animate-backdrop-enter"
          onClick={() => setTableMapOpen(false)}
          role="dialog"
          aria-modal="true"
          aria-label={lang === 'vi' ? 'Sơ đồ bàn' : 'Floor table map'}
        >
          <div
            className="w-full sm:max-w-[520px] max-h-[88vh] flex flex-col rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] overflow-hidden shadow-2xl animate-modal-enter"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="sm:hidden flex justify-center pt-3 pb-1 shrink-0">
              <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
            </div>

            <div className="flex items-center justify-between px-5 py-4 border-b border-[#EAEBE8] dark:border-white/[0.07]">
              <div>
                <h2 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0] flex items-center gap-2">
                  <LayoutGrid className="h-4 w-4 text-[#1C4B38] dark:text-[#6EE7B7]" />
                  <span>{lang === 'vi' ? 'Chọn bàn phục vụ' : 'Select table'}</span>
                </h2>
                <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                  {lang === 'vi'
                    ? `${openTabs.filter((t) => t.tableNumber).length}/${tableCount} bàn đang có khách`
                    : `${openTabs.filter((t) => t.tableNumber).length}/${tableCount} tables occupied`}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setTableMapOpen(false)}
                className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:hover:bg-white/[0.08] cursor-pointer"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            <div className="flex-1 overflow-y-auto p-5 space-y-4">
              <div className="grid grid-cols-3 sm:grid-cols-4 gap-2.5">
                {Array.from({ length: tableCount }, (_, idx) => idx + 1).map((num) => {
                  const tab = openTabs.find((t) => t.tableNumber === num);
                  const isSelected = serviceType === 'dine-in' && selectedTable === num;
                  const tabTotal = tab
                    ? tab.items.reduce((s, l) => s + l.unitPrice * l.quantity, 0)
                    : 0;
                  const tabCount = tab
                    ? tab.items.reduce((s, l) => s + l.quantity, 0)
                    : 0;
                  return (
                    <button
                      key={num}
                      type="button"
                      onClick={() => {
                        if (tab) {
                          resumeOpenTab(tab);
                        } else {
                          setServiceType('dine-in');
                          setSelectedTable(num);
                          setTableMapOpen(false);
                        }
                      }}
                      className={`min-h-[76px] rounded-2xl border p-2.5 text-left transition-all active:scale-[0.98] cursor-pointer flex flex-col justify-between ${
                        isSelected
                          ? 'bg-[#1C4B38] border-[#1C4B38] text-white dark:bg-[#3D9A72] dark:border-[#3D9A72]'
                          : tab
                          ? 'bg-amber-50 border-amber-300 text-amber-950 dark:bg-amber-500/15 dark:border-amber-500/40 dark:text-amber-200'
                          : 'bg-[#FAFAF8] hover:bg-[#EEF3EF] border-[#E2E4DF] text-[#141715] dark:bg-white/[0.04] dark:border-white/[0.08] dark:text-[#EEF2F0]'
                      }`}
                    >
                      <div className="flex items-center justify-between gap-1">
                        <span className="font-mono text-sm font-bold">
                          {lang === 'vi' ? `B${num}` : `T${num}`}
                        </span>
                        {tab && (
                          <span className="h-2 w-2 rounded-full bg-amber-500 shrink-0" />
                        )}
                      </div>
                      {tab ? (
                        <div className="text-[10px] font-mono tabular-nums leading-tight">
                          <div>
                            {tabCount} {lang === 'vi' ? 'món' : 'items'}
                          </div>
                          <div className="font-semibold">{formatVND(tabTotal)}</div>
                        </div>
                      ) : (
                        <span className={`text-[10px] ${isSelected ? 'text-white/80' : 'text-[#5F6662] dark:text-[#9AA39E]'}`}>
                          {lang === 'vi' ? 'Trống' : 'Free'}
                        </span>
                      )}
                    </button>
                  );
                })}
              </div>

              {cart.length > 0 && (
                <div className="rounded-2xl bg-[#F6F6F4] dark:bg-white/[0.04] p-3.5 flex items-center justify-between gap-2 text-xs">
                  <span className="text-[#5F6662] dark:text-[#9AA39E]">
                    {lang === 'vi'
                      ? `Giỏ hiện tại có ${totalCount} món (${formatVND(total)})`
                      : `Current cart: ${totalCount} items (${formatVND(total)})`}
                  </span>
                  <button
                    type="button"
                    onClick={() => {
                      handleHoldCurrentTab();
                      setTableMapOpen(false);
                    }}
                    className="px-3 py-1.5 rounded-lg bg-amber-600 text-white font-semibold cursor-pointer shrink-0"
                  >
                    {lang === 'vi' ? 'Giữ đơn' : 'Hold tab'}
                  </button>
                </div>
              )}
            </div>
          </div>
        </div>
      )}

      {/* Scannable VietQR Checkout Modal */}
      <VietQRModal
        open={qrOpen}
        amount={total}
        memo={`HX${nextOrderNumber}${selectedTable ? ` B${selectedTable}` : ''}`}
        settings={settings}
        tableLabel={currentTableLabel}
        itemCount={totalCount}
        onCancel={() => setQrOpen(false)}
        onConfirmPaid={() => finalizeCheckout(pendingNoteOverride ?? undefined)}
      />
    </div>
  );
};
