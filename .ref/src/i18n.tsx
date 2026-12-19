import React, { createContext, useContext, useEffect, useState } from 'react';
import { ViewId } from './types';

export type Lang = 'vi' | 'en';

const LANG_KEY = 'hien_xanh_lang';

const VIEW_LABELS: Record<Lang, Record<ViewId, string>> = {
  vi: {
    home: 'Trang chủ',
    pos: 'Bán hàng',
    orders: 'Đơn hàng',
    barista: 'Pha chế',
    menu: 'Thực đơn',
    ledger: 'Sổ bán hàng',
    inventory: 'Nguyên liệu',
    recipes: 'Công thức',
    cashflow: 'Thu chi',
    reports: 'Báo cáo',
    customers: 'Khách hàng',
    shifts: 'Ca làm việc',
    music: 'Nhạc quán',
    settings: 'Cài đặt',
  },
  en: {
    home: 'Home',
    pos: 'POS Counter',
    orders: 'Orders',
    barista: 'Barista Queue',
    menu: 'Menu',
    ledger: 'Sales Ledger',
    inventory: 'Inventory',
    recipes: 'Recipes',
    cashflow: 'Cashflow',
    reports: 'Reports',
    customers: 'Customers',
    shifts: 'Shifts',
    music: 'Music',
    settings: 'Settings',
  },
};

const DICT = {
  vi: {
    groupCounter: 'Quầy bán hàng',
    groupFinance: 'Kho & Tài chính',
    groupOps: 'Vận hành',
    sellNow: 'Bán hàng',
    openPos: 'Mở quầy bán',
    lightMode: 'Chế độ sáng',
    darkMode: 'Chế độ tối',
    noShift: 'Chưa mở ca',
    todayTitle: 'Hiên Xanh hôm nay',
    dashboardKicker: 'Bảng điều khiển',
    today: 'Hôm nay',
    week7: '7 ngày',
    todayRevenue: 'Doanh thu hôm nay',
    weekRevenue: 'Tổng doanh thu 7 ngày',
    topDrinks: 'Món bán chạy',
    viewMenu: 'Xem thực đơn',
    viewReports: 'Xem phân tích chi tiết',
    modulesTitle: 'Chức năng quản lý',
    recentOrders: 'Đơn hàng gần nhất',
    viewAll: 'Xem tất cả',
    preparingLabel: 'Đang pha chế',
    drawerCash: 'Tiền mặt két',
    ingredientExpiry: 'Hạn nguyên liệu',
    membersLabel: 'Khách thành viên',
    language: 'Ngôn ngữ',
    languageDesc: 'Chuyển đổi nhanh giữa Tiếng Việt và English',
    exportTitle: 'Sao lưu & Xuất báo cáo',
    exportDesc: 'Lưu cục bộ trên trình duyệt. Xuất CSV/Excel mở chuẩn tiếng Việt hoặc khôi phục từ JSON.',
    saveChanges: 'Lưu thay đổi',
    editOrder: 'Sửa đơn',
    edit: 'Sửa',
    delete: 'Xoá',
    printBill: 'In bill',
    complete: 'Hoàn thành',
    cancel: 'Hủy',
    done: 'Xong',
    search: 'Tìm kiếm',
    all: 'Tất cả',
    combosTitle: 'Combo bán nhanh',
    modifierPresets: 'Mẫu chọn nhanh',
    editLogTitle: 'Lịch sử chỉnh sửa',
    editReasonPlaceholder: 'Lý do chỉnh sửa (tùy chọn)...',
  },
  en: {
    groupCounter: 'Counter',
    groupFinance: 'Inventory & Finance',
    groupOps: 'Operations',
    sellNow: 'Sell',
    openPos: 'Open POS',
    lightMode: 'Light mode',
    darkMode: 'Dark mode',
    noShift: 'No open shift',
    todayTitle: 'Hiên Xanh today',
    dashboardKicker: 'Dashboard',
    today: 'Today',
    week7: '7 days',
    todayRevenue: 'Today revenue',
    weekRevenue: '7-day revenue',
    topDrinks: 'Best sellers',
    viewMenu: 'View menu',
    viewReports: 'Detailed analytics',
    modulesTitle: 'Modules',
    recentOrders: 'Recent orders',
    viewAll: 'View all',
    preparingLabel: 'In queue',
    drawerCash: 'Drawer cash',
    ingredientExpiry: 'Ingredient expiry',
    membersLabel: 'Members',
    language: 'Language',
    languageDesc: 'Switch instantaneously between Vietnamese and English',
    exportTitle: 'Backup & Export',
    exportDesc: 'Stored locally in your browser. Export Excel-friendly CSV or restore from a JSON backup.',
    saveChanges: 'Save changes',
    editOrder: 'Edit order',
    edit: 'Edit',
    delete: 'Delete',
    printBill: 'Print',
    complete: 'Complete',
    cancel: 'Cancel',
    done: 'Done',
    search: 'Search',
    all: 'All',
    combosTitle: 'Quick combos',
    modifierPresets: 'Quick presets',
    editLogTitle: 'Edit history',
    editReasonPlaceholder: 'Reason for edit (optional)...',
  },
} as const;

type DictKey = keyof (typeof DICT)['vi'];

interface I18nValue {
  lang: Lang;
  setLang: (l: Lang) => void;
  toggleLang: () => void;
  t: (key: DictKey) => string;
  viewLabel: (view: ViewId) => string;
}

const I18nContext = createContext<I18nValue | null>(null);

export const I18nProvider: React.FC<{ children: React.ReactNode }> = ({
  children,
}) => {
  const [lang, setLang] = useState<Lang>(() => {
    try {
      return window.localStorage.getItem(LANG_KEY) === 'en' ? 'en' : 'vi';
    } catch {
      return 'vi';
    }
  });

  useEffect(() => {
    try {
      window.localStorage.setItem(LANG_KEY, lang);
      document.documentElement.lang = lang;
    } catch {
      // ignore
    }
  }, [lang]);

  const value: I18nValue = {
    lang,
    setLang,
    toggleLang: () => setLang((l) => (l === 'vi' ? 'en' : 'vi')),
    t: (key) => DICT[lang][key],
    viewLabel: (view) => VIEW_LABELS[lang][view],
  };

  return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>;
};

export function useI18n(): I18nValue {
  const ctx = useContext(I18nContext);
  if (!ctx) {
    return {
      lang: 'vi',
      setLang: () => undefined,
      toggleLang: () => undefined,
      t: (k) => DICT.vi[k],
      viewLabel: (v) => VIEW_LABELS.vi[v],
    };
  }
  return ctx;
}
