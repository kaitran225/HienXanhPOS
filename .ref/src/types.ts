export type ViewId =
  | 'home'
  | 'pos'
  | 'orders'
  | 'barista'
  | 'menu'
  | 'ledger'
  | 'inventory'
  | 'recipes'
  | 'cashflow'
  | 'reports'
  | 'customers'
  | 'shifts'
  | 'music'
  | 'settings';

export type MenuCategory = string;

export interface RecipeLine {
  ingredientId: string;
  quantity: number; // expressed in ingredient's baseUnit (g, ml, quả, cái, bộ...)
  unitOverride?: string; // optional display label e.g. "thìa"
}

export interface MenuItem {
  id: string;
  code: string;
  barcode?: string;
  name: string;
  englishName: string;
  category: MenuCategory;
  description: string;
  price: number;
  baseCostOverride?: number; // fallback reference COGS from old app if no batch
  image?: string;
  toneBg: string;
  toneBgDark: string;
  toneAccent: string;
  available: boolean;
  featured?: boolean;
  soldToday: number;
  recipe: RecipeLine[];
}

export interface DiscountRule {
  id: string;
  code: string;
  name: string;
  type: 'percent' | 'fixed';
  value: number;
  minOrder: number;
  active: boolean;
}

export interface CartItem {
  cartKey: string;
  menuItemId: string;
  name: string;
  unitPrice: number;
  quantity: number;
  size: 'M' | 'L';
  sugar: '0%' | '50%' | '70%' | '100%';
  ice: 'Ít đá' | 'Vừa' | 'Nóng';
  note?: string;
}

export type PaymentMethod = 'cash' | 'vietqr' | 'transfer' | 'momo';
export type OrderStatus = 'preparing' | 'completed' | 'cancelled';

export interface OrderItemSummary {
  menuItemId: string;
  name: string;
  quantity: number;
  unitPrice: number;
  size: 'M' | 'L';
  sugar: string;
  ice: string;
  note?: string;
}

export interface OrderEditLogEntry {
  id: string;
  at: string; // HH:mm DD/MM
  summary: string;
  reason?: string;
  previousTotal: number;
  newTotal: number;
}

export interface ComboBundle {
  id: string;
  name: string;
  description: string;
  comboPrice: number;
  items: {
    menuItemId: string;
    quantity: number;
    size: 'M' | 'L';
  }[];
}

export interface ModifierPreset {
  id: string;
  label: string;
  sugar: CartItem['sugar'];
  ice: CartItem['ice'];
  note?: string;
}

export interface Order {
  id: string;
  code: string;
  createdAt: string; // ISO string
  dateKey: string; // YYYY-MM-DD
  timeLabel: string; // HH:mm
  items: OrderItemSummary[];
  subtotal: number;
  discount: number;
  total: number;
  paymentMethod: PaymentMethod;
  status: OrderStatus;
  channel: 'Quầy POS' | 'Mang đi';
  serviceType?: 'dine-in' | 'takeaway';
  tableLabel?: string;
  customerId?: string;
  customerName?: string;
  cashReceived?: number;
  note?: string;
  editLog?: OrderEditLogEntry[];
  kitchenPrintedAt?: string;
  kitchenPrintCount?: number;
}

export interface OpenTab {
  id: string;
  label: string;
  tableNumber?: number;
  serviceType: 'dine-in' | 'takeaway';
  items: CartItem[];
  discountId?: string;
  customerId?: string;
  note?: string;
  createdAt: string;
  updatedAt: string;
}

export type ReportIncludeMode = 'auto' | 'include' | 'exclude';

/** Separate manual sales ledger ("Sổ bán hàng") — independent from POS orders */
export interface ManualSaleEntry {
  id: string;
  date: string; // YYYY-MM-DD
  menuItemId?: string;
  itemName: string;
  quantity: number;
  unitPrice: number;
  reportMode: ReportIncludeMode;
  note?: string;
}

export type IngredientUnit =
  | 'gói'
  | 'thùng'
  | 'hộp'
  | 'chai'
  | 'lon'
  | 'kg'
  | 'g'
  | 'l'
  | 'ml'
  | 'quả'
  | 'cái'
  | 'bộ';

export interface IngredientBatch {
  id: string;
  importDate: string; // YYYY-MM-DD
  unit: IngredientUnit;
  packConversionQty: number; // e.g. 500 when 1 gói = 500 g
  packConversionUnit: IngredientUnit; // smaller base unit
  quantity: number; // number of imported units (e.g. 2 gói)
  unitPrice: number; // price per imported unit
  totalPrice: number; // quantity * unitPrice
  supplier: string;
  expiryDate?: string; // HSD YYYY-MM-DD
  manufactureDate?: string; // NSX YYYY-MM-DD
  openedDate?: string; // Ngày mở bao bì YYYY-MM-DD
  remainingBaseQty: number; // tracked in base unit
}

export interface Ingredient {
  id: string;
  sku: string;
  name: string;
  brand?: string;
  category: 'Cà phê & Trà' | 'Sữa & Kem' | 'Syrup & Trái cây' | 'Bánh & Bao bì';
  displayUnit: IngredientUnit; // unit shown on card ("gói", "g", "hộp"...)
  baseUnit: IngredientUnit; // unit used in recipes ("g", "ml", "cái"...)
  stock: number; // total remaining stock in baseUnit
  minStock: number;
  costPerUnit: number; // VND per baseUnit
  supplier: string;
  batches: IngredientBatch[];
}

export interface CashTransaction {
  id: string;
  type: 'in' | 'out';
  title: string;
  category: string;
  amount: number;
  paymentMethod: PaymentMethod;
  createdAt: string;
  timeLabel: string;
  note?: string;
}

export interface Customer {
  id: string;
  name: string;
  phone: string;
  points: number;
  visits: number;
  totalSpent: number;
  tier: 'Thân thiết' | 'Bạc' | 'Vàng';
  lastVisit: string;
}

export interface ShiftRecord {
  id: string;
  name: string;
  staff: string;
  openedAt: string;
  closedAt?: string;
  openingCash: number;
  expectedCash?: number;
  closingCash?: number;
  cashSales?: number;
  nonCashSales?: number;
  cashExpenses?: number;
  orderCount?: number;
  variance?: number;
  status: 'open' | 'closed';
  note?: string;
}

export interface PlaylistTrack {
  id: string;
  title: string;
  artist: string;
  mood: string;
  durationSec: number;
}

export interface StoreSettings {
  shopName: string;
  tagline: string;
  address: string;
  phone: string;
  wifiName: string;
  wifiPassword: string;
  receiptFooter: string;
  enableVat: boolean;
  vatPercent: number;
  bankBin?: string;
  bankAccountNo?: string;
  bankAccountName?: string;
  tableCount?: number;
}

export interface AppState {
  menu: MenuItem[];
  categories: string[];
  discounts: DiscountRule[];
  orders: Order[];
  openTabs?: OpenTab[];
  manualSales: ManualSaleEntry[];
  ingredients: Ingredient[];
  cashflow: CashTransaction[];
  customers: Customer[];
  shifts: ShiftRecord[];
  settings: StoreSettings;
  hourlyHistory: { hour: string; revenue: number; orders: number }[];
  weeklyHistory: { day: string; revenue: number; orders: number }[];
}
