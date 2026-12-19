import React, { useMemo, useState } from 'react';
import {
  LayoutGrid,
  List,
  Pencil,
  Plus,
  Trash2,
  X,
} from 'lucide-react';
import { DiscountRule, Ingredient, MenuItem } from '../types';
import { calculateEstimatedPortions, calculateRecipeCost } from '../data/seed';
import { formatVND } from '../utils/format';
import { ProductThumbnail } from '../components/ProductThumbnail';

type MenuSubTab = 'list' | 'import' | 'categories' | 'discounts';

interface MenuViewProps {
  menu: MenuItem[];
  categories: string[];
  discounts: DiscountRule[];
  ingredients: Ingredient[];
  onToggleAvailable: (itemId: string) => void;
  onAddMenuItem: (item: Omit<MenuItem, 'id' | 'soldToday' | 'recipe'>) => void;
  onUpdateMenuItem: (itemId: string, patch: Partial<MenuItem>) => void;
  onDeleteMenuItem: (itemId: string) => void;
  onAddCategory: (name: string) => void;
  onDeleteCategory: (name: string) => void;
  onAddDiscount: (rule: Omit<DiscountRule, 'id'>) => void;
  onToggleDiscount: (id: string) => void;
  onDeleteDiscount: (id: string) => void;
}

export const MenuView: React.FC<MenuViewProps> = ({
  menu,
  categories,
  discounts,
  ingredients,
  onToggleAvailable,
  onAddMenuItem,
  onUpdateMenuItem,
  onDeleteMenuItem,
  onAddCategory,
  onDeleteCategory,
  onAddDiscount,
  onToggleDiscount,
  onDeleteDiscount,
}) => {
  const [subTab, setSubTab] = useState<MenuSubTab>('list');
  const [viewMode, setViewMode] = useState<'list' | 'grid'>('list');
  const [categoryFilter, setCategoryFilter] = useState<string>('all');

  // Edit modal
  const [editing, setEditing] = useState<MenuItem | null>(null);
  const [editName, setEditName] = useState('');
  const [editPrice, setEditPrice] = useState('');
  const [editCat, setEditCat] = useState('');
  const [editDesc, setEditDesc] = useState('');

  // Quick import tab form
  const [impName, setImpName] = useState('');
  const [impEng, setImpEng] = useState('');
  const [impCat, setImpCat] = useState(categories[0] ?? 'cà phê');
  const [impPrice, setImpPrice] = useState('25000');
  const [impCost, setImpCost] = useState('9000');
  const [impDesc, setImpDesc] = useState('');

  // Categories tab
  const [newCatName, setNewCatName] = useState('');

  // Discounts tab
  const [discCode, setDiscCode] = useState('');
  const [discName, setDiscName] = useState('');
  const [discType, setDiscType] = useState<'percent' | 'fixed'>('percent');
  const [discVal, setDiscVal] = useState('10');
  const [discMin, setDiscMin] = useState('40000');

  const visible = useMemo(
    () =>
      menu.filter(
        (m) => categoryFilter === 'all' || m.category === categoryFilter
      ),
    [menu, categoryFilter]
  );

  const openEdit = (item: MenuItem) => {
    setEditing(item);
    setEditName(item.name);
    setEditPrice(String(item.price));
    setEditCat(item.category);
    setEditDesc(item.description);
  };

  const handleSaveEdit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!editing || !editName.trim()) return;
    onUpdateMenuItem(editing.id, {
      name: editName.trim(),
      price: Number(editPrice.replace(/[^0-9]/g, '')) || editing.price,
      category: editCat || editing.category,
      description: editDesc.trim(),
    });
    setEditing(null);
  };

  const handleImportSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!impName.trim()) return;
    onAddMenuItem({
      code: `HX${String(menu.length + 1).padStart(2, '0')}`,
      name: impName.trim(),
      englishName: impEng.trim() || 'Hiên Xanh Craft',
      category: impCat || categories[0] || 'cà phê',
      description: impDesc.trim() || 'Pha chế mới tại quầy Hiên Xanh.',
      price: Number(impPrice.replace(/[^0-9]/g, '')) || 25000,
      baseCostOverride: Number(impCost.replace(/[^0-9]/g, '')) || 0,
      toneBg: '#F1F2EE',
      toneBgDark: '#1C201D',
      toneAccent: '#1C4B38',
      available: true,
    });
    setImpName('');
    setImpEng('');
    setImpDesc('');
    setImpPrice('25000');
    setImpCost('9000');
    setSubTab('list');
  };

  const handleCreateCat = (e: React.FormEvent) => {
    e.preventDefault();
    const cleaned = newCatName.trim().toLowerCase();
    if (!cleaned || categories.includes(cleaned)) return;
    onAddCategory(cleaned);
    setNewCatName('');
  };

  const handleCreateDiscount = (e: React.FormEvent) => {
    e.preventDefault();
    if (!discCode.trim() || !discName.trim()) return;
    onAddDiscount({
      code: discCode.trim().toUpperCase(),
      name: discName.trim(),
      type: discType,
      value: Number(discVal.replace(/[^0-9]/g, '')) || 0,
      minOrder: Number(discMin.replace(/[^0-9]/g, '')) || 0,
      active: true,
    });
    setDiscCode('');
    setDiscName('');
    setDiscVal('10');
    setDiscMin('40000');
  };

  return (
    <div className="space-y-5 pb-6">
      {/* Sub-navigation segmented bar mirroring old app's 4 real tabs */}
      <div className="flex items-center gap-1 rounded-2xl bg-[#ECEDEA] dark:bg-white/[0.06] p-1 overflow-x-auto no-scrollbar">
        {(
          [
            ['list', 'Thực đơn'],
            ['import', 'Nhập thực đơn'],
            ['categories', 'Danh mục'],
            ['discounts', 'Giảm giá'],
          ] as [MenuSubTab, string][]
        ).map(([id, label]) => {
          const active = subTab === id;
          return (
            <button
              key={id}
              type="button"
              onClick={() => setSubTab(id)}
              className={`flex-1 min-w-[96px] min-h-[38px] px-3 rounded-xl text-xs font-medium whitespace-nowrap transition-colors cursor-pointer ${
                active
                  ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                  : 'text-[#5F6662] dark:text-[#9AA39E] hover:text-[#141715] dark:hover:text-[#EEF2F0]'
              }`}
            >
              {label}
            </button>
          );
        })}
      </div>

      {/* TAB 1: THỰC ĐƠN */}
      {subTab === 'list' && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-end justify-between gap-4">
            <div>
              <p className="text-xs font-medium text-[#5F6662] dark:text-[#9AA39E]">
                Danh sách món, giá bán, giá vốn &amp; ước tính phần từ kho nguyên liệu
              </p>
              <h1 className="mt-1 text-2xl font-bold tracking-[-0.025em] text-[#141715] dark:text-[#EEF2F0]">
                Sản phẩm ({menu.length})
              </h1>
            </div>

            <div className="flex items-center gap-2 self-start sm:self-auto">
              <div className="inline-flex items-center rounded-xl bg-[#ECEDEA] dark:bg-white/[0.06] p-1">
                <button
                  type="button"
                  onClick={() => setViewMode('list')}
                  className={`min-h-[34px] px-2.5 rounded-lg inline-flex items-center gap-1 text-xs font-medium cursor-pointer ${
                    viewMode === 'list'
                      ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                      : 'text-[#5F6662] dark:text-[#9AA39E]'
                  }`}
                >
                  <List className="h-3.5 w-3.5" />
                  Bảng
                </button>
                <button
                  type="button"
                  onClick={() => setViewMode('grid')}
                  className={`min-h-[34px] px-2.5 rounded-lg inline-flex items-center gap-1 text-xs font-medium cursor-pointer ${
                    viewMode === 'grid'
                      ? 'bg-white dark:bg-[#171B18] text-[#141715] dark:text-[#EEF2F0] shadow-xs'
                      : 'text-[#5F6662] dark:text-[#9AA39E]'
                  }`}
                >
                  <LayoutGrid className="h-3.5 w-3.5" />
                  Lưới
                </button>
              </div>
              <button
                type="button"
                onClick={() => setSubTab('import')}
                className="min-h-[42px] px-4 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-xs font-semibold inline-flex items-center gap-1.5 whitespace-nowrap cursor-pointer"
              >
                <Plus className="h-4 w-4" />
                Nhập thực đơn
              </button>
            </div>
          </div>

          {/* Category filter bar */}
          <div className="flex items-center gap-1.5 overflow-x-auto no-scrollbar pb-1">
            <button
              type="button"
              onClick={() => setCategoryFilter('all')}
              className={`min-h-[36px] px-3.5 rounded-xl text-xs font-medium whitespace-nowrap cursor-pointer ${
                categoryFilter === 'all'
                  ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                  : 'bg-white dark:bg-[#171B18] text-[#5F6662] dark:text-[#9AA39E] border border-black/[0.06] dark:border-white/[0.07]'
              }`}
            >
              Tất cả ({menu.length})
            </button>
            {categories.map((cat) => (
              <button
                key={cat}
                type="button"
                onClick={() => setCategoryFilter(cat)}
                className={`min-h-[36px] px-3.5 rounded-xl text-xs font-medium whitespace-nowrap capitalize cursor-pointer ${
                  categoryFilter === cat
                    ? 'bg-[#141715] text-white dark:bg-[#EEF2F0] dark:text-[#0E110F]'
                    : 'bg-white dark:bg-[#171B18] text-[#5F6662] dark:text-[#9AA39E] border border-black/[0.06] dark:border-white/[0.07]'
                }`}
              >
                {cat}
              </button>
            ))}
          </div>

          {viewMode === 'list' ? (
            <div className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
              {visible.map((item) => {
                const cogs = calculateRecipeCost(item, ingredients);
                const portions = calculateEstimatedPortions(item, ingredients);
                const marginPct = Math.round(
                  ((item.price - cogs) / Math.max(item.price, 1)) * 100
                );
                return (
                  <div
                    key={item.id}
                    className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 px-4 sm:px-6 py-3.5 hover:bg-[#F8F9F7] dark:hover:bg-white/[0.025] transition-colors"
                  >
                    <div className="flex items-center gap-3.5 min-w-0 flex-1">
                      <ProductThumbnail
                        item={item}
                        size="sm"
                        className="h-12 w-12 rounded-xl shrink-0"
                      />
                      <div className="min-w-0 flex-1">
                        <div className="flex flex-wrap items-center gap-x-2 gap-y-0.5">
                          <span className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
                            {item.name}
                          </span>
                          <span className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                            · {item.category}
                          </span>
                        </div>
                        <div className="mt-0.5 flex flex-wrap items-center gap-x-2.5 gap-y-0.5 text-xs font-mono tabular-nums">
                          <span className="text-[#141715] dark:text-[#EEF2F0] font-medium">
                            Bán {formatVND(item.price)}
                          </span>
                          <span className="text-[#5F6662] dark:text-[#9AA39E]">
                            Vốn {formatVND(cogs)} ({marginPct}%)
                          </span>
                          <span
                            className={`font-sans font-medium ${
                              portions > 0
                                ? 'text-emerald-700 dark:text-emerald-400'
                                : 'text-rose-700 dark:text-rose-400'
                            }`}
                          >
                            {portions > 0 ? `Còn ~${portions} phần` : 'Hết nguyên liệu'}
                          </span>
                        </div>
                      </div>
                    </div>

                    <div className="flex items-center justify-end gap-1.5 shrink-0">
                      <button
                        type="button"
                        onClick={() => openEdit(item)}
                        className="min-h-[36px] px-3 rounded-xl bg-[#F4F5F2] hover:bg-[#E7E9E4] dark:bg-white/[0.06] dark:hover:bg-white/[0.12] text-xs font-medium text-[#141715] dark:text-[#EEF2F0] inline-flex items-center gap-1.5 cursor-pointer"
                      >
                        <Pencil className="h-3.5 w-3.5" />
                        Sửa
                      </button>
                      <button
                        type="button"
                        onClick={() => onDeleteMenuItem(item.id)}
                        className="min-h-[36px] px-3 rounded-xl bg-[#F4F5F2] hover:bg-rose-50 hover:text-rose-700 dark:bg-white/[0.06] dark:hover:bg-rose-500/15 dark:hover:text-rose-400 text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] inline-flex items-center gap-1.5 cursor-pointer"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                        Xoá
                      </button>
                    </div>
                  </div>
                );
              })}
            </div>
          ) : (
            <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-4 gap-3.5">
              {visible.map((item) => {
                const cogs = calculateRecipeCost(item, ingredients);
                const portions = calculateEstimatedPortions(item, ingredients);
                return (
                  <div
                    key={item.id}
                    className="group rounded-2xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-3 flex flex-col gap-2"
                  >
                    <ProductThumbnail
                      item={item}
                      className="aspect-square w-full rounded-xl"
                    />
                    <div>
                      <h3 className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                        {item.name}
                      </h3>
                      <p className="text-[11px] font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                        Bán {formatVND(item.price)} · Vốn {formatVND(cogs)}
                      </p>
                    </div>
                    <div className="flex items-center justify-between pt-1 mt-auto text-xs">
                      <span
                        className={`font-medium ${
                          portions > 0
                            ? 'text-emerald-700 dark:text-emerald-400'
                            : 'text-rose-700 dark:text-rose-400'
                        }`}
                      >
                        {portions > 0 ? `Còn ~${portions}` : 'Hết NL'}
                      </span>
                      <button
                        type="button"
                        onClick={() => openEdit(item)}
                        className="font-medium text-[#141715] dark:text-[#EEF2F0] hover:underline cursor-pointer"
                      >
                        Sửa
                      </button>
                    </div>
                  </div>
                );
              })}
            </div>
          )}
        </div>
      )}

      {/* TAB 2: NHẬP THỰC ĐƠN */}
      {subTab === 'import' && (
        <form
          onSubmit={handleImportSubmit}
          className="max-w-xl rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 sm:p-6 space-y-4"
        >
          <div>
            <h2 className="text-lg font-bold text-[#141715] dark:text-[#EEF2F0]">
              Thêm món vào thực đơn
            </h2>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
              Nhập nhanh thông tin sản phẩm, giá bán và giá vốn ước tính.
            </p>
          </div>

          <div className="space-y-3.5">
            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Tên món *
              </label>
              <input
                required
                value={impName}
                onChange={(e) => setImpName(e.target.value)}
                placeholder="Vd: Trà sen vàng"
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Danh mục
                </label>
                <select
                  value={impCat}
                  onChange={(e) => setImpCat(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
                >
                  {categories.map((c) => (
                    <option key={c} value={c}>
                      {c}
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Tên tiếng Anh
                </label>
                <input
                  value={impEng}
                  onChange={(e) => setImpEng(e.target.value)}
                  placeholder="Lotus Cream Tea"
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Giá bán (đ)
                </label>
                <input
                  inputMode="numeric"
                  value={impPrice}
                  onChange={(e) => setImpPrice(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <div>
                <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                  Giá vốn tham chiếu (đ)
                </label>
                <input
                  inputMode="numeric"
                  value={impCost}
                  onChange={(e) => setImpCost(e.target.value)}
                  className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-medium text-[#5F6662] dark:text-[#9AA39E] mb-1">
                Mô tả ngắn
              </label>
              <input
                value={impDesc}
                onChange={(e) => setImpDesc(e.target.value)}
                placeholder="Vị thanh mát, ít ngọt..."
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
            </div>
          </div>

          <button
            type="submit"
            className="w-full min-h-[46px] rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-sm font-semibold cursor-pointer"
          >
            Lưu sản phẩm
          </button>
        </form>
      )}

      {/* TAB 3: DANH MỤC */}
      {subTab === 'categories' && (
        <div className="max-w-xl space-y-4">
          <form
            onSubmit={handleCreateCat}
            className="flex gap-2 rounded-2xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-3"
          >
            <input
              value={newCatName}
              onChange={(e) => setNewCatName(e.target.value)}
              placeholder="Thêm danh mục mới (vd: trà sữa, bánh ngọt)..."
              className="flex-1 h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
            <button
              type="submit"
              className="min-h-[44px] px-4 rounded-xl bg-[#1C4B38] text-white text-xs font-semibold cursor-pointer whitespace-nowrap"
            >
              Thêm
            </button>
          </form>

          <div className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
            {categories.map((cat) => {
              const count = menu.filter((m) => m.category === cat).length;
              return (
                <div
                  key={cat}
                  className="flex items-center justify-between gap-3 px-5 py-4"
                >
                  <div>
                    <div className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0] capitalize">
                      {cat}
                    </div>
                    <div className="text-xs text-[#5F6662] dark:text-[#9AA39E] tabular-nums">
                      {count} sản phẩm
                    </div>
                  </div>
                  {count === 0 && (
                    <button
                      type="button"
                      onClick={() => onDeleteCategory(cat)}
                      className="h-9 px-3 rounded-xl bg-[#F4F5F2] hover:bg-rose-50 hover:text-rose-700 dark:bg-white/[0.06] text-xs font-medium text-[#5F6662] cursor-pointer"
                    >
                      Xoá
                    </button>
                  )}
                </div>
              );
            })}
          </div>
        </div>
      )}

      {/* TAB 4: GIẢM GIÁ */}
      {subTab === 'discounts' && (
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
          <form
            onSubmit={handleCreateDiscount}
            className="lg:col-span-5 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 space-y-3.5"
          >
            <h2 className="text-[15px] font-semibold text-[#141715] dark:text-[#EEF2F0]">
              Tạo mã giảm giá
            </h2>
            <input
              required
              value={discCode}
              onChange={(e) => setDiscCode(e.target.value)}
              placeholder="Mã code (vd: SANGTHU15)"
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm uppercase text-[#141715] dark:text-[#EEF2F0]"
            />
            <input
              required
              value={discName}
              onChange={(e) => setDiscName(e.target.value)}
              placeholder="Tên chương trình..."
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
            />
            <div className="grid grid-cols-2 gap-2.5">
              <select
                value={discType}
                onChange={(e) => setDiscType(e.target.value as 'percent' | 'fixed')}
                className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              >
                <option value="percent">Giảm %</option>
                <option value="fixed">Giảm tiền (đ)</option>
              </select>
              <input
                inputMode="numeric"
                value={discVal}
                onChange={(e) => setDiscVal(e.target.value)}
                placeholder="Giá trị"
                className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
              />
            </div>
            <input
              inputMode="numeric"
              value={discMin}
              onChange={(e) => setDiscMin(e.target.value)}
              placeholder="Đơn tối thiểu (đ)"
              className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
            />
            <button
              type="submit"
              className="w-full min-h-[44px] rounded-xl bg-[#1C4B38] text-white text-sm font-semibold cursor-pointer"
            >
              Thêm mã giảm giá
            </button>
          </form>

          <div className="lg:col-span-7 rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] overflow-hidden divide-y divide-[#EAEBE8] dark:divide-white/[0.06]">
            {discounts.map((d) => (
              <div
                key={d.id}
                className="flex items-center justify-between gap-4 px-5 py-4"
              >
                <div>
                  <div className="flex items-center gap-2">
                    <span className="font-mono text-sm font-bold text-[#141715] dark:text-[#EEF2F0]">
                      {d.code}
                    </span>
                    <span
                      className={`text-xs font-medium ${
                        d.active
                          ? 'text-emerald-700 dark:text-emerald-400'
                          : 'text-[#5F6662]'
                      }`}
                    >
                      · {d.active ? 'Đang bật' : 'Tạm tắt'}
                    </span>
                  </div>
                  <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                    {d.name} ·{' '}
                    <span className="font-mono tabular-nums">
                      {d.type === 'percent' ? `-${d.value}%` : `-${formatVND(d.value)}`}
                    </span>{' '}
                    · Đơn từ {formatVND(d.minOrder)}
                  </p>
                </div>

                <div className="flex items-center gap-2 shrink-0">
                  <button
                    type="button"
                    onClick={() => onToggleDiscount(d.id)}
                    className={`relative h-6 w-11 rounded-full transition-colors cursor-pointer ${
                      d.active
                        ? 'bg-[#1C4B38] dark:bg-[#3D9A72]'
                        : 'bg-[#D6D9D5] dark:bg-white/20'
                    }`}
                    aria-label={`Bật tắt ${d.code}`}
                  >
                    <span
                      className={`absolute top-0.5 left-0.5 h-5 w-5 rounded-full bg-white shadow-xs transition-transform ${
                        d.active ? 'translate-x-5' : 'translate-x-0'
                      }`}
                    />
                  </button>
                  <button
                    type="button"
                    onClick={() => onDeleteDiscount(d.id)}
                    className="h-9 w-9 rounded-xl bg-[#F4F5F2] hover:bg-rose-50 hover:text-rose-700 dark:bg-white/[0.06] text-[#5F6662] flex items-center justify-center cursor-pointer"
                    aria-label={`Xoá ${d.code}`}
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </button>
                </div>
              </div>
            ))}
          </div>
        </div>
      )}

      {/* Edit Product Modal */}
      {editing && (
        <div
          className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/45 backdrop-blur-[2px] p-0 sm:p-4"
          onClick={() => setEditing(null)}
          role="dialog"
          aria-modal="true"
        >
          <form
            onSubmit={handleSaveEdit}
            onClick={(e) => e.stopPropagation()}
            className="w-full sm:max-w-[440px] rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] p-6 space-y-4 shadow-2xl"
          >
            <div className="flex items-center justify-between">
              <h2 className="text-lg font-bold text-[#141715] dark:text-[#EEF2F0]">
                Sửa món
              </h2>
              <button
                type="button"
                onClick={() => setEditing(null)}
                className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] cursor-pointer"
                aria-label="Đóng"
              >
                <X className="h-4 w-4" />
              </button>
            </div>
            <div className="space-y-3">
              <input
                required
                value={editName}
                onChange={(e) => setEditName(e.target.value)}
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
              <div className="grid grid-cols-2 gap-3">
                <select
                  value={editCat}
                  onChange={(e) => setEditCat(e.target.value)}
                  className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
                >
                  {categories.map((c) => (
                    <option key={c} value={c}>
                      {c}
                    </option>
                  ))}
                </select>
                <input
                  inputMode="numeric"
                  value={editPrice}
                  onChange={(e) => setEditPrice(e.target.value)}
                  className="h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 font-mono text-sm tabular-nums text-[#141715] dark:text-[#EEF2F0]"
                />
              </div>
              <input
                value={editDesc}
                onChange={(e) => setEditDesc(e.target.value)}
                placeholder="Mô tả..."
                className="w-full h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.08] px-3 text-sm text-[#141715] dark:text-[#EEF2F0]"
              />
            </div>

            <div className="flex items-center justify-between pt-1">
              <button
                type="button"
                onClick={() => {
                  onToggleAvailable(editing.id);
                  setEditing({ ...editing, available: !editing.available });
                }}
                className="text-xs font-medium text-[#1C4B38] dark:text-[#6EE7B7] hover:underline cursor-pointer"
              >
                {editing.available ? 'Tạm ngừng bán món này' : 'Mở bán lại món này'}
              </button>
              <button
                type="submit"
                className="min-h-[42px] px-5 rounded-xl bg-[#1C4B38] text-white text-sm font-semibold cursor-pointer"
              >
                Lưu thay đổi
              </button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
};
