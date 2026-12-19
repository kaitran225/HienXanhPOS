import React, { useMemo, useState } from 'react';
import {
  AlertTriangle,
  ChevronDown,
  ChevronUp,
  Pencil,
  Plus,
  Search,
} from 'lucide-react';
import { Ingredient, IngredientBatch, IngredientUnit, MenuItem, RecipeLine } from '../types';
import {
  calculateRecipeCost,
  getIngredientExpiryStatus,
  PACKAGING_UNITS,
  TODAY_KEY,
} from '../data/seed';
import { formatNumber, formatVND } from '../utils/format';
import { ProductThumbnail } from '../components/ProductThumbnail';
import { useI18n } from '../i18n';

const UNIT_OPTIONS: IngredientUnit[] = [
  'gói',
  'thùng',
  'hộp',
  'chai',
  'lon',
  'kg',
  'g',
  'l',
  'ml',
  'quả',
  'cái',
  'bộ',
];

const SMALL_UNIT_OPTIONS: IngredientUnit[] = [
  'g',
  'ml',
  'kg',
  'l',
  'cái',
  'quả',
  'lon',
  'chai',
  'hộp',
  'bộ',
];

interface InventoryViewProps {
  ingredients: Ingredient[];
  menu: MenuItem[];
  onImportBatch: (payload: {
    ingredientName: string;
    existingId?: string;
    batch: Omit<IngredientBatch, 'id' | 'remainingBaseQty'>;
  }) => void;
  onUpdateIngredientCost?: (ingredientId: string, costPerUnit: number) => void;
}

export const InventoryView: React.FC<InventoryViewProps> = ({
  ingredients,
  menu,
  onImportBatch,
  onUpdateIngredientCost,
}) => {
  const { lang } = useI18n();
  const [costDrafts, setCostDrafts] = useState<Record<string, string>>({});
  const [subTab, setSubTab] = useState<'list' | 'import'>('list');
  const [query, setQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState<
    'all' | 'lowStock' | 'expiring' | 'expired' | 'unimported'
  >('all');
  const [expandedId, setExpandedId] = useState<string | null>(null);

  // Import batch form mirroring Screenshot 5 ("Thêm lần nhập")
  const [ingName, setIngName] = useState('');
  const [importDate, setImportDate] = useState(TODAY_KEY);
  const [unit, setUnit] = useState<IngredientUnit>('gói');
  const [packConvQty, setPackConvQty] = useState('500');
  const [packConvUnit, setPackConvUnit] = useState<IngredientUnit>('g');
  const [qty, setQty] = useState('1');
  const [unitPrice, setUnitPrice] = useState('0');
  const [totalPrice, setTotalPrice] = useState('0');
  const [supplier, setSupplier] = useState('');
  const [expiryDate, setExpiryDate] = useState('');
  const [manufactureDate, setManufactureDate] = useState('');
  const [openedDate, setOpenedDate] = useState('');

  const isPackaged = PACKAGING_UNITS.has(unit);

  // Map ingredient -> recipes using it
  const usedInMap = useMemo(() => {
    const map: Record<string, { item: MenuItem; qty: number }[]> = {};
    menu.forEach((m) => {
      m.recipe.forEach((line) => {
        if (!map[line.ingredientId]) map[line.ingredientId] = [];
        map[line.ingredientId].push({ item: m, qty: line.quantity });
      });
    });
    return map;
  }, [menu]);

  const counts = useMemo(() => {
    let expiring = 0;
    let expired = 0;
    let unimported = 0;
    let lowStock = 0;
    ingredients.forEach((ing) => {
      const s = getIngredientExpiryStatus(ing).status;
      if (s === 'expiring') expiring += 1;
      else if (s === 'expired') expired += 1;
      else if (s === 'unimported') unimported += 1;
      if (ing.stock < ing.minStock) lowStock += 1;
    });
    return { total: ingredients.length, expiring, expired, unimported, lowStock };
  }, [ingredients]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    return ingredients.filter((ing) => {
      const s = getIngredientExpiryStatus(ing).status;
      const matchFilter =
        statusFilter === 'all' ||
        (statusFilter === 'lowStock' ? ing.stock < ing.minStock : s === statusFilter);
      const recipeMatches = (usedInMap[ing.id] ?? []).some((u) =>
        u.item.name.toLowerCase().includes(q)
      );
      const matchQ =
        !q ||
        ing.name.toLowerCase().includes(q) ||
        ing.sku.toLowerCase().includes(q) ||
        (ing.brand ?? '').toLowerCase().includes(q) ||
        ing.category.toLowerCase().includes(q) ||
        recipeMatches;
      return matchFilter && matchQ;
    });
  }, [ingredients, query, statusFilter, usedInMap]);

  const openImportFor = (ing: Ingredient) => {
    setIngName(ing.name);
    setUnit(ing.displayUnit);
    setPackConvUnit(ing.baseUnit);
    setPackConvQty(ing.displayUnit === ing.baseUnit ? '1' : '500');
    setSupplier(ing.supplier);
    setQty('1');
    setUnitPrice('0');
    setTotalPrice('0');
    setSubTab('import');
  };

  const handleQtyChange = (val: string) => {
    setQty(val);
    const qn = Number(val) || 0;
    const up = Number(unitPrice.replace(/[^0-9]/g, '')) || 0;
    setTotalPrice(String(Math.round(qn * up)));
  };

  const handleUnitPriceChange = (val: string) => {
    setUnitPrice(val);
    const qn = Number(qty) || 0;
    const up = Number(val.replace(/[^0-9]/g, '')) || 0;
    setTotalPrice(String(Math.round(qn * up)));
  };

  const handleTotalChange = (val: string) => {
    setTotalPrice(val);
    const qn = Number(qty) || 0;
    const tp = Number(val.replace(/[^0-9]/g, '')) || 0;
    if (qn > 0) {
      setUnitPrice(String(Math.round(tp / qn)));
    }
  };

  const handleSubmitBatch = (e: React.FormEvent) => {
    e.preventDefault();
    if (!ingName.trim()) return;
    const qtyNum = Math.max(0.01, Number(qty) || 0);
    const priceNum = Number(unitPrice.replace(/[^0-9]/g, '')) || 0;
    const totalNum = Number(totalPrice.replace(/[^0-9]/g, '')) || Math.round(qtyNum * priceNum);
    const convNum = isPackaged ? Math.max(1, Number(packConvQty) || 1) : 1;
    const existing = ingredients.find(
      (i) => i.name.toLowerCase() === ingName.trim().toLowerCase()
    );

    onImportBatch({
      ingredientName: ingName.trim(),
      existingId: existing?.id,
      batch: {
        importDate,
        unit,
        packConversionQty: convNum,
        packConversionUnit: isPackaged ? packConvUnit : unit,
        quantity: qtyNum,
        unitPrice: priceNum,
        totalPrice: totalNum,
        supplier: supplier.trim() || existing?.supplier || 'Nhà cung cấp',
        expiryDate: expiryDate || undefined,
        manufactureDate: manufactureDate || undefined,
        openedDate: openedDate || undefined,
      },
    });

    setIngName('');
    setQty('1');
    setUnitPrice('0');
    setTotalPrice('0');
    setExpiryDate('');
    setManufactureDate('');
    setOpenedDate('');
    setSubTab('list');
  };

  return (
    <div className="space-y-5 pb-6">
      {/* 2 real sub-tabs */}
      <div className="grid grid-cols-2 gap-1 rounded-2xl bg-[#ECEDEA] dark:bg-white/[0.06] p-1">
        <button
          type="button"
          onClick={() => setSubTab('list')}
          className={`min-h-[38px] rounded-xl text-xs font-medium transition-colors cursor-pointer ${
            subTab === 'list'
              ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
              : 'text-[#5F6662] dark:text-[#9AA39E]'
          }`}
        >
          Nguyên liệu
        </button>
        <button
          type="button"
          onClick={() => setSubTab('import')}
          className={`min-h-[38px] rounded-xl text-xs font-medium transition-colors cursor-pointer ${
            subTab === 'import'
              ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
              : 'text-[#5F6662] dark:text-[#9AA39E]'
          }`}
        >
          Nhập nguyên liệu
        </button>
      </div>

      {subTab === 'list' ? (
        <div className="space-y-5">
          <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-4">
            <div>
              <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
                Phân loại trạng thái, hạn dùng và quy đổi đơn vị để tính giá vốn.
              </p>
              <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
                Theo dõi nguyên liệu
              </h1>
            </div>
            <button
              type="button"
              onClick={() => {
                setIngName('');
                setSubTab('import');
              }}
              className="min-h-[42px] px-4 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-xs font-semibold inline-flex items-center gap-1.5 whitespace-nowrap self-start sm:self-auto cursor-pointer"
            >
              <Plus className="h-4 w-4" />
              Nhập nguyên liệu
            </button>
          </div>

          {/* 4 real KPI filter figures matching Screenshot 4 */}
          <div className="grid grid-cols-2 lg:grid-cols-4 border-y border-[#E3E5E0] dark:border-white/[0.08] py-4 gap-y-4">
            <button
              type="button"
              onClick={() => setStatusFilter('all')}
              className={`text-left pr-4 lg:border-r lg:border-[#E3E5E0] lg:dark:border-white/[0.08] cursor-pointer ${
                statusFilter === 'all' ? 'opacity-100' : 'opacity-65 hover:opacity-100'
              }`}
            >
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Nguyên liệu</p>
              <p className="font-mono text-2xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
                {counts.total}
              </p>
              <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">Trong danh mục</p>
            </button>

            <button
              type="button"
              onClick={() => setStatusFilter('expiring')}
              className={`text-left pl-4 lg:px-6 border-l border-[#E3E5E0] dark:border-white/[0.08] lg:border-l-0 lg:border-r cursor-pointer ${
                statusFilter === 'expiring' ? 'opacity-100' : 'opacity-75 hover:opacity-100'
              }`}
            >
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Sắp hết hạn (7 ngày)</p>
              <p className="font-mono text-2xl font-bold tabular-nums text-amber-700 dark:text-amber-400 mt-1">
                {counts.expiring}
              </p>
              <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">Cần dùng sớm</p>
            </button>

            <button
              type="button"
              onClick={() => setStatusFilter('expired')}
              className={`text-left pr-4 lg:px-6 lg:border-r lg:border-[#E3E5E0] lg:dark:border-white/[0.08] cursor-pointer ${
                statusFilter === 'expired' ? 'opacity-100' : 'opacity-75 hover:opacity-100'
              }`}
            >
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Đã hết hạn</p>
              <p className="font-mono text-2xl font-bold tabular-nums text-rose-700 dark:text-rose-400 mt-1">
                {counts.expired}
              </p>
              <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">Cần kiểm tra lại</p>
            </button>

            <button
              type="button"
              onClick={() => setStatusFilter('unimported')}
              className={`text-left pl-4 lg:pl-6 border-l border-[#E3E5E0] dark:border-white/[0.08] lg:border-l-0 cursor-pointer ${
                statusFilter === 'unimported' ? 'opacity-100' : 'opacity-75 hover:opacity-100'
              }`}
            >
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">Chưa nhập</p>
              <p className="font-mono text-2xl font-bold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-1">
                {counts.unimported}
              </p>
              <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">Chưa có lần nhập</p>
            </button>
          </div>

          {/* Search matching old app */}
          <div className="relative">
            <Search className="pointer-events-none absolute left-3.5 top-1/2 -translate-y-1/2 h-4 w-4 text-[#5F6662] dark:text-[#9AA39E]" />
            <input
              type="text"
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              placeholder="Tìm tên, SKU, thương hiệu, nhóm hoặc công thức..."
              className="w-full h-11 rounded-2xl bg-white dark:bg-[#171B18] border border-black/[0.07] dark:border-white/[0.08] pl-10 pr-4 text-sm text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38]"
            />
          </div>

          {/* Ingredient List */}
          <div className="space-y-2">
            <div className="flex items-center justify-between gap-2">
              <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
                {lang === 'vi'
                  ? `Danh mục nguyên liệu (${filtered.length})`
                  : `Ingredients (${filtered.length})`}
              </h2>
              <div className="flex items-center gap-2">
                {counts.lowStock > 0 && (
                  <button
                    type="button"
                    onClick={() =>
                      setStatusFilter(statusFilter === 'lowStock' ? 'all' : 'lowStock')
                    }
                    className={`min-h-[32px] px-2.5 rounded-xl text-xs font-semibold inline-flex items-center gap-1.5 transition-all cursor-pointer ${
                      statusFilter === 'lowStock'
                        ? 'bg-amber-600 text-white'
                        : 'bg-amber-50 text-amber-800 hover:bg-amber-100 dark:bg-amber-500/15 dark:text-amber-300 dark:hover:bg-amber-500/25'
                    }`}
                  >
                    <AlertTriangle className="h-3.5 w-3.5" />
                    <span>
                      {lang === 'vi'
                        ? `Dưới định mức (${counts.lowStock})`
                        : `Low stock (${counts.lowStock})`}
                    </span>
                  </button>
                )}
                {statusFilter !== 'all' && statusFilter !== 'lowStock' && (
                  <button
                    type="button"
                    onClick={() => setStatusFilter('all')}
                    className="text-xs font-medium text-[#1C4B38] dark:text-[#6EE7B7] hover:underline cursor-pointer"
                  >
                    {lang === 'vi' ? 'Hiện tất cả' : 'Show all'}
                  </button>
                )}
              </div>
            </div>

            <div className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
              {filtered.map((ing) => {
                const exp = getIngredientExpiryStatus(ing);
                const recipes = usedInMap[ing.id] ?? [];
                const isExpanded = expandedId === ing.id;
                const statusColor =
                  exp.status === 'valid'
                    ? 'text-emerald-700 dark:text-emerald-400'
                    : exp.status === 'expiring'
                    ? 'text-amber-700 dark:text-amber-400'
                    : exp.status === 'expired'
                    ? 'text-rose-700 dark:text-rose-400'
                    : 'text-[#5F6662] dark:text-[#9AA39E]';

                const isOutOfStock = ing.stock <= 0;
                const isLowStock = ing.stock > 0 && ing.stock < ing.minStock;
                const stockPct =
                  ing.minStock > 0
                    ? Math.min(100, Math.round((ing.stock / ing.minStock) * 100))
                    : 100;

                return (
                  <div
                    key={ing.id}
                    className={`px-5 sm:px-6 py-4 space-y-2 transition-colors ${
                      isOutOfStock
                        ? 'bg-rose-50/40 dark:bg-rose-500/[0.04]'
                        : isLowStock
                        ? 'bg-amber-50/35 dark:bg-amber-500/[0.03]'
                        : ''
                    }`}
                  >
                    <div className="flex items-start justify-between gap-4">
                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
                          <span className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
                            {ing.name}
                          </span>
                          <span className={`text-xs font-medium ${statusColor}`}>
                            · {exp.label}
                          </span>
                          {(isOutOfStock || isLowStock) && (
                            <span
                              className={`inline-flex items-center gap-1 rounded-md px-2 py-0.5 text-[11px] font-semibold ${
                                isOutOfStock
                                  ? 'bg-rose-100 text-rose-800 dark:bg-rose-500/20 dark:text-rose-300'
                                  : 'bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-300'
                              }`}
                            >
                              <AlertTriangle className="h-3 w-3" />
                              {isOutOfStock
                                ? lang === 'vi'
                                  ? 'Hết hàng'
                                  : 'Out of stock'
                                : lang === 'vi'
                                ? 'Sắp hết hàng'
                                : 'Low stock'}
                            </span>
                          )}
                        </div>
                        <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-1">
                          Đơn vị:{' '}
                          <strong className="text-[#1C4B38] dark:text-[#6EE7B7]">
                            {ing.displayUnit}
                          </strong>{' '}
                          · Tồn{' '}
                          <span
                            className={`font-mono tabular-nums font-medium ${
                              isOutOfStock
                                ? 'text-rose-700 dark:text-rose-400'
                                : isLowStock
                                ? 'text-amber-700 dark:text-amber-400'
                                : ''
                            }`}
                          >
                            {formatNumber(ing.stock)} / {formatNumber(ing.minStock)}{' '}
                            {ing.baseUnit}
                          </span>{' '}
                          · {ing.batches.length} lần nhập
                        </p>
                        {(isOutOfStock || isLowStock) && (
                          <div className="mt-1.5 flex items-center gap-2 max-w-[260px]">
                            <div className="h-1.5 flex-1 rounded-full bg-black/[0.07] dark:bg-white/[0.1] overflow-hidden">
                              <div
                                className={`h-full rounded-full transition-all duration-300 ${
                                  isOutOfStock ? 'bg-rose-500' : 'bg-amber-500'
                                }`}
                                style={{ width: `${Math.max(stockPct, isOutOfStock ? 0 : 6)}%` }}
                              />
                            </div>
                            <span className="font-mono text-[10px] tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
                              {stockPct}%
                            </span>
                          </div>
                        )}
                        {exp.latestImport && (
                          <p className="text-xs font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                            Nhập gần nhất {exp.latestImport}
                            {exp.nearestExpiry ? ` · HSD gần nhất ${exp.nearestExpiry}` : ''}
                          </p>
                        )}
                        {ing.costPerUnit <= 0 && onUpdateIngredientCost && (
                          <div className="mt-2 flex flex-wrap items-center gap-2 rounded-xl bg-amber-50 dark:bg-amber-500/10 border border-amber-200/80 dark:border-amber-500/25 px-3 py-2 max-w-[360px]">
                            <span className="text-[11px] font-semibold text-amber-800 dark:text-amber-300">
                              {lang === 'vi' ? 'Thiếu giá vốn:' : 'Missing unit cost:'}
                            </span>
                            <input
                              type="number"
                              min={0}
                              step="any"
                              value={costDrafts[ing.id] ?? ''}
                              onChange={(e) =>
                                setCostDrafts((prev) => ({
                                  ...prev,
                                  [ing.id]: e.target.value,
                                }))
                              }
                              placeholder={`đ/${ing.baseUnit}`}
                              className="w-24 h-8 rounded-lg bg-white dark:bg-[#171B18] border border-amber-300/80 dark:border-amber-500/30 px-2 font-mono text-xs tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                            />
                            <button
                              type="button"
                              onClick={() => {
                                const num = Number(costDrafts[ing.id]);
                                if (num > 0) {
                                  onUpdateIngredientCost(ing.id, num);
                                  setCostDrafts((prev) => {
                                    const next = { ...prev };
                                    delete next[ing.id];
                                    return next;
                                  });
                                }
                              }}
                              className="h-8 px-2.5 rounded-lg bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-[11px] font-semibold cursor-pointer"
                            >
                              {lang === 'vi' ? 'Lưu giá' : 'Save'}
                            </button>
                          </div>
                        )}
                      </div>

                      <button
                        type="button"
                        onClick={() => openImportFor(ing)}
                        className="min-h-[36px] px-3 rounded-xl bg-[#F4F5F2] hover:bg-[#E7E9E4] dark:bg-white/[0.06] text-xs font-medium text-[#141715] dark:text-[#EEF2F0] inline-flex items-center gap-1.5 shrink-0 transition-all active:scale-[0.98] cursor-pointer"
                      >
                        <Pencil className="h-3.5 w-3.5" />
                        Nhập thêm
                      </button>
                    </div>

                    {recipes.length > 0 && (
                      <div>
                        <button
                          type="button"
                          onClick={() =>
                            setExpandedId(isExpanded ? null : ing.id)
                          }
                          className="inline-flex items-center gap-1 text-xs font-medium text-[#141715] dark:text-[#EEF2F0] hover:text-[#1C4B38] dark:hover:text-[#6EE7B7] cursor-pointer"
                        >
                          <span>Dùng trong {recipes.length} công thức</span>
                          {isExpanded ? (
                            <ChevronUp className="h-3.5 w-3.5" />
                          ) : (
                            <ChevronDown className="h-3.5 w-3.5" />
                          )}
                        </button>
                        {isExpanded && (
                          <div className="mt-2 pt-2 border-t border-dashed border-[#E3E5E0] dark:border-white/[0.08] flex flex-wrap gap-x-4 gap-y-1 text-xs text-[#5F6662] dark:text-[#9AA39E] animate-expand-enter">
                            {recipes.map((r) => (
                              <span key={r.item.id}>
                                <strong className="text-[#141715] dark:text-[#EEF2F0]">
                                  {r.item.name}
                                </strong>{' '}
                                <span className="font-mono tabular-nums">
                                  ({r.qty} {ing.baseUnit})
                                </span>
                              </span>
                            ))}
                          </div>
                        )}
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          </div>
        </div>
      ) : (
        /* TAB 2: THÊM LẦN NHẬP — full form from Screenshot 5 */
        <form
          onSubmit={handleSubmitBatch}
          className="max-w-xl rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6 space-y-4"
        >
          <h2 className="text-lg font-bold text-[#141715] dark:text-[#EEF2F0]">
            Thêm lần nhập
          </h2>

          <div className="space-y-3.5">
            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Tên nguyên liệu *
              </label>
              <input
                required
                list="hx-ingredients-list"
                value={ingName}
                onChange={(e) => {
                  setIngName(e.target.value);
                  const found = ingredients.find(
                    (i) => i.name.toLowerCase() === e.target.value.trim().toLowerCase()
                  );
                  if (found) {
                    setUnit(found.displayUnit);
                    setPackConvUnit(found.baseUnit);
                    setSupplier(found.supplier);
                  }
                }}
                placeholder="Chọn hoặc nhập tên mới"
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
              <datalist id="hx-ingredients-list">
                {ingredients.map((i) => (
                  <option key={i.id} value={i.name} />
                ))}
              </datalist>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Ngày nhập
                </label>
                <input
                  type="date"
                  required
                  value={importDate}
                  onChange={(e) => setImportDate(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>

              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Đơn vị
                </label>
                <select
                  value={unit}
                  onChange={(e) => setUnit(e.target.value as IngredientUnit)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
                >
                  {UNIT_OPTIONS.map((u) => (
                    <option key={u} value={u}>
                      {u}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            {/* Mandatory Packaging Unit Conversion box */}
            {isPackaged && (
              <div className="rounded-2xl bg-[#F6F6F4] dark:bg-white/[0.04] border border-[#E2E4DF] dark:border-white/[0.08] p-4 space-y-2">
                <p className="text-xs font-semibold text-[#141715] dark:text-[#EEF2F0]">
                  Quy đổi đơn vị đóng gói <span className="text-rose-600">*</span>
                </p>
                <div className="flex items-center gap-2">
                  <span className="text-xs font-mono text-[#5F6662] dark:text-[#9AA39E] shrink-0">
                    1 {unit} =
                  </span>
                  <input
                    required
                    type="number"
                    min={1}
                    value={packConvQty}
                    onChange={(e) => setPackConvQty(e.target.value)}
                    className="w-24 h-10 rounded-xl bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                  />
                  <select
                    value={packConvUnit}
                    onChange={(e) => setPackConvUnit(e.target.value as IngredientUnit)}
                    className="flex-1 h-10 rounded-xl bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.08] px-2.5 text-sm text-[#141715] dark:text-[#EEF2F0]"
                  >
                    {SMALL_UNIT_OPTIONS.map((u) => (
                      <option key={u} value={u}>
                        {u}
                      </option>
                    ))}
                  </select>
                </div>
                <p className="text-[11px] text-[#5F6662] dark:text-[#9AA39E]">
                  Đơn vị đóng gói bắt buộc quy đổi sang đơn vị nhỏ hơn (vd: gói → g, thùng → ml/chai).
                </p>
              </div>
            )}

            <div className="grid grid-cols-3 gap-2.5">
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Số lượng
                </label>
                <input
                  type="number"
                  min={0.1}
                  step="any"
                  value={qty}
                  onChange={(e) => handleQtyChange(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Đơn giá (đ)
                </label>
                <input
                  inputMode="numeric"
                  value={unitPrice}
                  onChange={(e) => handleUnitPriceChange(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Thành tiền (đ)
                </label>
                <input
                  inputMode="numeric"
                  value={totalPrice}
                  onChange={(e) => handleTotalChange(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums font-semibold text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Nhà cung cấp
              </label>
              <input
                value={supplier}
                onChange={(e) => setSupplier(e.target.value)}
                placeholder="Tên nhà cung cấp / đại lý"
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Hạn sử dụng
                </label>
                <input
                  type="date"
                  value={expiryDate}
                  onChange={(e) => setExpiryDate(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-2.5 font-mono text-xs text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Ngày sản xuất
                </label>
                <input
                  type="date"
                  value={manufactureDate}
                  onChange={(e) => setManufactureDate(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-2.5 font-mono text-xs text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Ngày mở bao bì
                </label>
                <input
                  type="date"
                  value={openedDate}
                  onChange={(e) => setOpenedDate(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-2.5 font-mono text-xs text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
            </div>
          </div>

          <button
            type="submit"
            className="w-full min-h-[48px] rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-sm font-semibold cursor-pointer"
          >
            Lưu lần nhập · Cộng kho tự động
          </button>
        </form>
      )}
    </div>
  );
};

/* ---------------- RECIPES & EDITABLE COGS ---------------- */
interface RecipesViewProps {
  menu: MenuItem[];
  ingredients: Ingredient[];
  onSaveRecipe: (menuItemId: string, recipe: RecipeLine[]) => void;
  onUpdateIngredientCost?: (ingredientId: string, costPerUnit: number) => void;
}

export const RecipesView: React.FC<RecipesViewProps> = ({
  menu,
  ingredients,
  onSaveRecipe,
  onUpdateIngredientCost,
}) => {
  const { lang } = useI18n();
  const [selectedId, setSelectedId] = useState(menu[0]?.id ?? '');
  const selected = menu.find((m) => m.id === selectedId) ?? menu[0];

  const [draftLines, setDraftLines] = useState<RecipeLine[]>(
    () => selected?.recipe ?? []
  );
  const [addIngId, setAddIngId] = useState(ingredients[0]?.id ?? '');
  const [savedFlag, setSavedFlag] = useState(false);
  const [costDrafts, setCostDrafts] = useState<Record<string, string>>({});
  const [editingCostId, setEditingCostId] = useState<string | null>(null);

  const unpricedIngredients = useMemo(
    () => ingredients.filter((i) => i.costPerUnit <= 0),
    [ingredients]
  );

  const saveQuickCost = (ingId: string) => {
    const val = Number(costDrafts[ingId]);
    if (!onUpdateIngredientCost || !val || val <= 0) return;
    onUpdateIngredientCost(ingId, val);
    setCostDrafts((prev) => {
      const next = { ...prev };
      delete next[ingId];
      return next;
    });
    setEditingCostId(null);
  };

  const selectDrink = (item: MenuItem) => {
    setSelectedId(item.id);
    setDraftLines(item.recipe.map((r) => ({ ...r })));
    setSavedFlag(false);
  };

  const liveCogs = useMemo(() => {
    if (draftLines.length === 0) return selected?.baseCostOverride ?? 0;
    return Math.round(
      draftLines.reduce((sum, line) => {
        const ing = ingredients.find((i) => i.id === line.ingredientId);
        return sum + (ing ? ing.costPerUnit * line.quantity : 0);
      }, 0)
    );
  }, [draftLines, ingredients, selected]);

  const draftMissingPriceCount = useMemo(() => {
    return draftLines.reduce((count, line) => {
      const ing = ingredients.find((i) => i.id === line.ingredientId);
      if (!ing || ing.costPerUnit <= 0) return count + 1;
      return count;
    }, 0);
  }, [draftLines, ingredients]);

  const livePortions = useMemo(() => {
    if (draftLines.length === 0) return 0;
    let minP = Infinity;
    for (const line of draftLines) {
      if (line.quantity <= 0) continue;
      const ing = ingredients.find((i) => i.id === line.ingredientId);
      if (!ing) return 0;
      const p = Math.floor(ing.stock / line.quantity);
      if (p < minP) minP = p;
    }
    return minP === Infinity ? 0 : Math.max(0, minP);
  }, [draftLines, ingredients]);

  const grossProfit = selected ? selected.price - liveCogs : 0;
  const marginPct =
    selected && selected.price > 0
      ? Math.round((grossProfit / selected.price) * 100)
      : 0;

  const isDirty = useMemo(() => {
    if (!selected) return false;
    return JSON.stringify(draftLines) !== JSON.stringify(selected.recipe);
  }, [draftLines, selected]);

  const handleAddLine = () => {
    if (!addIngId) return;
    setDraftLines((prev) => {
      if (prev.some((l) => l.ingredientId === addIngId)) return prev;
      return [...prev, { ingredientId: addIngId, quantity: 10 }];
    });
    setSavedFlag(false);
  };

  const handleSave = () => {
    if (!selected) return;
    const clean = draftLines.filter((l) => l.quantity > 0);
    onSaveRecipe(selected.id, clean);
    setDraftLines(clean);
    setSavedFlag(true);
    window.setTimeout(() => setSavedFlag(false), 2000);
  };

  return (
    <div className="space-y-5 pb-6">
      <div>
        <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
          Chỉnh sửa định lượng trực tiếp · Tự động tính giá vốn &amp; số phần còn lại
        </p>
        <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
          Công thức &amp; Giá vốn
        </h1>
      </div>

      {/* Inline Missing-Price Quick Fix Alert */}
      {unpricedIngredients.length > 0 && onUpdateIngredientCost && (
        <section className="rounded-2xl bg-amber-50/90 dark:bg-amber-500/10 border border-amber-200 dark:border-amber-500/30 p-4 space-y-3 animate-expand-enter">
          <div className="flex items-start gap-2.5">
            <AlertTriangle className="h-4 w-4 text-amber-700 dark:text-amber-400 mt-0.5 shrink-0" />
            <div className="min-w-0">
              <h2 className="text-xs sm:text-sm font-semibold text-amber-900 dark:text-amber-200">
                {lang === 'vi'
                  ? `Có ${unpricedIngredients.length} nguyên liệu chưa có giá vốn`
                  : `${unpricedIngredients.length} ingredients are missing unit costs`}
              </h2>
              <p className="text-[11px] text-amber-800/85 dark:text-amber-300/80 mt-0.5">
                {lang === 'vi'
                  ? 'Nhập nhanh đơn giá trực tiếp bên dưới để tự động cập nhật COGS và biên lợi nhuận.'
                  : 'Enter unit costs inline below to calculate live COGS and gross margin instantly.'}
              </p>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-2">
            {unpricedIngredients.map((ing) => (
              <form
                key={ing.id}
                onSubmit={(e) => {
                  e.preventDefault();
                  saveQuickCost(ing.id);
                }}
                className="flex items-center gap-1.5 rounded-xl bg-white dark:bg-[#171B18] border border-amber-200/80 dark:border-amber-500/25 px-3 py-2"
              >
                <div className="min-w-0 flex-1">
                  <div className="text-xs font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                    {ing.name}
                  </div>
                  <div className="text-[10px] font-mono text-[#5F6662] dark:text-[#9AA39E]">
                    đ / {ing.baseUnit}
                  </div>
                </div>
                <input
                  type="number"
                  min={0}
                  step="any"
                  value={costDrafts[ing.id] ?? ''}
                  onChange={(e) =>
                    setCostDrafts((prev) => ({
                      ...prev,
                      [ing.id]: e.target.value,
                    }))
                  }
                  placeholder="vd: 6000"
                  className="w-20 h-8 rounded-lg bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.09] px-2 text-right font-mono text-xs tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
                <button
                  type="submit"
                  className="h-8 px-2.5 rounded-lg bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-[11px] font-semibold shrink-0 cursor-pointer"
                >
                  {lang === 'vi' ? 'Lưu' : 'Save'}
                </button>
              </form>
            ))}
          </div>
        </section>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
        <div className="lg:col-span-5 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
          {menu.map((item) => {
            const cost = calculateRecipeCost(item, ingredients);
            const active = item.id === selected?.id;
            const missingCount = item.recipe.reduce((cnt, line) => {
              const ing = ingredients.find((i) => i.id === line.ingredientId);
              return !ing || ing.costPerUnit <= 0 ? cnt + 1 : cnt;
            }, 0);
            const summaryLine = item.recipe
              .map((line) => {
                const ing = ingredients.find((i) => i.id === line.ingredientId);
                if (!ing) return null;
                const unit = line.unitOverride ?? ing.baseUnit;
                return `${ing.name} ${line.quantity}${unit}`;
              })
              .filter(Boolean)
              .join(' · ');

            return (
              <button
                key={item.id}
                type="button"
                onClick={() => selectDrink(item)}
                className={`w-full flex items-center gap-3 px-4 py-3 text-left transition-colors cursor-pointer ${
                  active
                    ? 'bg-[#F1F5F2] dark:bg-[#1C4B38]/25'
                    : 'hover:bg-[#F8F9F7] dark:hover:bg-white/[0.03]'
                }`}
              >
                <ProductThumbnail
                  item={item}
                  size="sm"
                  className="h-11 w-11 rounded-xl shrink-0"
                />
                <div className="min-w-0 flex-1">
                  <div className="flex items-center gap-2 flex-wrap">
                    <span className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                      {item.name}
                    </span>
                    {missingCount > 0 ? (
                      <span className="inline-flex items-center px-2 py-0.5 rounded-full text-[11px] font-semibold bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-300 whitespace-nowrap shrink-0">
                        {lang === 'vi'
                          ? `thiếu ${missingCount} giá`
                          : `${missingCount} unpriced`}
                      </span>
                    ) : (
                      <span className="inline-flex items-center px-2 py-0.5 rounded-full font-mono text-[11px] font-semibold tabular-nums bg-emerald-100/90 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-300 whitespace-nowrap shrink-0">
                        {formatVND(cost)}
                      </span>
                    )}
                  </div>
                  <div className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5 line-clamp-2 leading-relaxed">
                    {summaryLine ||
                      (lang === 'vi' ? 'Chưa có công thức' : 'No recipe yet')}
                  </div>
                </div>
                {missingCount === 0 && (
                  <span className="font-mono text-xs font-semibold tabular-nums text-emerald-700 dark:text-emerald-400 shrink-0 hidden sm:inline">
                    {Math.round(((item.price - cost) / Math.max(item.price, 1)) * 100)}%
                  </span>
                )}
              </button>
            );
          })}
        </div>

        {selected && (
          <section className="lg:col-span-7 lg:sticky lg:top-20 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6 space-y-5">
            <div className="flex items-center gap-4">
              <ProductThumbnail
                item={selected}
                size="md"
                className="h-18 w-18 rounded-2xl shrink-0"
              />
              <div className="min-w-0">
                <p className="font-mono text-xs text-[#5F6662] dark:text-[#9AA39E] capitalize">
                  {selected.code} · {selected.category}
                </p>
                <h2 className="text-xl font-bold text-[#141715] dark:text-[#EEF2F0] mt-0.5 truncate">
                  {selected.name}
                </h2>
                <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                  Tồn kho đủ pha{' '}
                  <strong
                    className={
                      livePortions > 0
                        ? 'text-emerald-700 dark:text-emerald-400'
                        : 'text-rose-700 dark:text-rose-400'
                    }
                  >
                    ~{livePortions} phần
                  </strong>
                </p>
              </div>
            </div>

            <div className="grid grid-cols-3 border-y border-[#EAEBE8] dark:border-white/[0.08] py-4 gap-3">
              <div>
                <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                  {lang === 'vi' ? 'Giá vốn live' : 'Live COGS'}
                </p>
                <p className="font-mono text-lg font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-0.5">
                  {formatVND(liveCogs)}
                </p>
                {draftMissingPriceCount > 0 && (
                  <p className="text-[11px] font-medium text-amber-700 dark:text-amber-400 mt-0.5">
                    {lang === 'vi'
                      ? `Thiếu ${draftMissingPriceCount} giá NL`
                      : `${draftMissingPriceCount} unpriced`}
                  </p>
                )}
              </div>
              <div>
                <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                  {lang === 'vi' ? 'Lợi nhuận gộp' : 'Gross profit'}
                </p>
                <p className="font-mono text-lg font-semibold tabular-nums text-[#141715] dark:text-[#EEF2F0] mt-0.5">
                  {formatVND(grossProfit)}
                </p>
              </div>
              <div>
                <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                  {lang === 'vi' ? 'Biên LN gộp' : 'Gross margin'}
                </p>
                <p className="font-mono text-lg font-semibold tabular-nums text-emerald-700 dark:text-emerald-400 mt-0.5">
                  {marginPct}%
                </p>
              </div>
            </div>

            <div className="space-y-3">
              <div className="flex items-center justify-between">
                <h3 className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
                  Thành phần định lượng (1 ly size M)
                </h3>
              </div>

              <div className="divide-y divide-[#EAEBE8] dark:divide-white/[0.06] rounded-2xl border border-[#EAEBE8] dark:border-white/[0.07] overflow-hidden">
                {draftLines.map((line, idx) => {
                  const ing = ingredients.find((i) => i.id === line.ingredientId);
                  if (!ing) return null;
                  const unitLabel = line.unitOverride ?? ing.baseUnit;
                  const lineCost = Math.round(ing.costPerUnit * line.quantity);
                  const unpriced = ing.costPerUnit <= 0;
                  return (
                    <div
                      key={line.ingredientId}
                      className="flex flex-wrap sm:flex-nowrap items-center justify-between gap-3 px-4 py-3 text-sm bg-[#FAFAF8]/60 dark:bg-white/[0.02]"
                    >
                      <div className="min-w-0 flex-1">
                        <div className="flex items-center gap-2 flex-wrap">
                          <span className="font-medium text-[#141715] dark:text-[#EEF2F0] truncate">
                            {ing.name}
                          </span>
                          {unpriced && (
                            <span className="inline-flex items-center px-1.5 py-0.5 rounded-full text-[10px] font-semibold bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-300">
                              {lang === 'vi' ? 'Chưa có giá' : 'Unpriced'}
                            </span>
                          )}
                        </div>
                        <div className="text-[11px] font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] flex flex-wrap items-center gap-1.5 mt-0.5">
                          {editingCostId === ing.id || (unpriced && onUpdateIngredientCost) ? (
                            <span className="inline-flex items-center gap-1">
                              <input
                                type="number"
                                min={0}
                                step="any"
                                value={costDrafts[ing.id] ?? (ing.costPerUnit > 0 ? String(ing.costPerUnit) : '')}
                                onChange={(e) =>
                                  setCostDrafts((prev) => ({
                                    ...prev,
                                    [ing.id]: e.target.value,
                                  }))
                                }
                                placeholder={`đ/${ing.baseUnit}`}
                                className="w-20 h-7 rounded-md bg-white dark:bg-[#171B18] border border-amber-300 dark:border-amber-500/40 px-1.5 text-right font-mono text-[11px] tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                              />
                              <button
                                type="button"
                                onClick={() => saveQuickCost(ing.id)}
                                className="h-7 px-2 rounded-md bg-[#1C4B38] dark:bg-[#3D9A72] text-white text-[10px] font-semibold cursor-pointer"
                              >
                                {lang === 'vi' ? 'Lưu giá' : 'Save'}
                              </button>
                              {!unpriced && (
                                <button
                                  type="button"
                                  onClick={() => setEditingCostId(null)}
                                  className="h-7 px-1.5 rounded-md text-[10px] text-[#5F6662] hover:text-[#141715] cursor-pointer"
                                >
                                  {lang === 'vi' ? 'Hủy' : 'Cancel'}
                                </button>
                              )}
                            </span>
                          ) : (
                            <button
                              type="button"
                              onClick={() => {
                                if (!onUpdateIngredientCost) return;
                                setCostDrafts((prev) => ({
                                  ...prev,
                                  [ing.id]: String(ing.costPerUnit),
                                }));
                                setEditingCostId(ing.id);
                              }}
                              className="inline-flex items-center gap-1 hover:text-[#1C4B38] dark:hover:text-[#6EE7B7] cursor-pointer"
                              title={lang === 'vi' ? 'Chỉnh đơn giá vốn' : 'Edit unit cost'}
                            >
                              <span>{formatVND(ing.costPerUnit)}/{ing.baseUnit}</span>
                              {onUpdateIngredientCost && <Pencil className="h-2.5 w-2.5 opacity-60" />}
                            </button>
                          )}
                          <span>· Tồn {formatNumber(ing.stock)} {ing.baseUnit}</span>
                        </div>
                      </div>

                      <div className="flex items-center gap-2 shrink-0">
                        <div className="flex items-center gap-1">
                          <input
                            type="number"
                            min={0}
                            step="any"
                            value={line.quantity}
                            onChange={(e) => {
                              const nextQty = Math.max(0, Number(e.target.value) || 0);
                              setDraftLines((prev) =>
                                prev.map((l, i) =>
                                  i === idx ? { ...l, quantity: nextQty } : l
                                )
                              );
                            }}
                            className="w-20 h-9 rounded-lg bg-white dark:bg-[#171B18] border border-[#E2E4DF] dark:border-white/[0.09] px-2 text-right font-mono text-xs tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                            aria-label={`Định lượng ${ing.name}`}
                          />
                          <span className="text-xs font-mono text-[#5F6662] dark:text-[#9AA39E] w-9">
                            {unitLabel}
                          </span>
                        </div>

                        <span
                          className={`font-mono text-xs font-semibold tabular-nums w-16 text-right ${
                            unpriced
                              ? 'text-amber-700 dark:text-amber-400'
                              : 'text-[#141715] dark:text-[#EEF2F0]'
                          }`}
                        >
                          {unpriced ? '—' : formatVND(lineCost)}
                        </span>

                        <button
                          type="button"
                          onClick={() =>
                            setDraftLines((prev) => prev.filter((_, i) => i !== idx))
                          }
                          className="h-8 w-8 rounded-lg bg-[#EFEFEA] hover:bg-rose-50 hover:text-rose-700 dark:bg-white/[0.07] text-[#5F6662] text-xs font-bold flex items-center justify-center cursor-pointer"
                          aria-label={`Bỏ ${ing.name}`}
                        >
                          ×
                        </button>
                      </div>
                    </div>
                  );
                })}
                {draftLines.length === 0 && (
                  <p className="p-4 text-xs text-center text-[#5F6662] dark:text-[#9AA39E]">
                    Chưa có nguyên liệu nào. Thêm bên dưới để tự tính giá vốn.
                  </p>
                )}
              </div>

              {/* Add ingredient line */}
              <div className="flex items-center gap-2 pt-1">
                <select
                  value={addIngId}
                  onChange={(e) => setAddIngId(e.target.value)}
                  className="flex-1 h-10 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-xs text-[#141715] dark:text-[#EEF2F0]"
                >
                  {ingredients.map((i) => (
                    <option key={i.id} value={i.id}>
                      {i.name} ({formatVND(i.costPerUnit)}/{i.baseUnit})
                    </option>
                  ))}
                </select>
                <button
                  type="button"
                  onClick={handleAddLine}
                  className="h-10 px-4 rounded-xl bg-[#141715] hover:bg-black dark:bg-[#EEF2F0] dark:text-[#0E110F] text-white text-xs font-medium inline-flex items-center gap-1 whitespace-nowrap cursor-pointer"
                >
                  <Plus className="h-3.5 w-3.5" />
                  Thêm NL
                </button>
              </div>
            </div>

            <div className="flex items-center gap-3 pt-2 border-t border-[#EAEBE8] dark:border-white/[0.07]">
              <button
                type="button"
                onClick={handleSave}
                disabled={!isDirty && draftLines.length > 0}
                className="min-h-[44px] px-5 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] disabled:opacity-50 dark:bg-[#3D9A72] text-white text-sm font-semibold transition-colors cursor-pointer disabled:cursor-default"
              >
                Lưu công thức
              </button>
              {savedFlag && (
                <span className="text-xs font-medium text-emerald-700 dark:text-emerald-400">
                  Đã cập nhật công thức &amp; giá vốn
                </span>
              )}
            </div>
          </section>
        )}
      </div>
    </div>
  );
};
