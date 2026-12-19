import {
  AppState,
  ComboBundle,
  Ingredient,
  MenuItem,
  ModifierPreset,
  PlaylistTrack,
} from '../types';

export const IMG_CA_PHE_SUA_DA = '/src/assets/images/drink_ca_phe_sua_da_1797695602663.jpg';
export const IMG_CA_PHE_DEN = '/src/assets/images/drink_ca_phe_den_phin_1797695601729.jpg';
export const IMG_BAC_XIU = '/src/assets/images/drink_bac_xiu_1797695603654.jpg';
export const IMG_MATCHA_LATTE = '/src/assets/images/drink_matcha_latte_1797695600371.jpg';
export const IMG_TRA_DAO = '/src/assets/images/drink_tra_dao_cam_sa_1797695603816.jpg';
export const IMG_CROISSANT = '/src/assets/images/drink_banh_croissant_1797695602451.jpg';

export const TODAY_KEY = '2026-12-19';

export const PACKAGING_UNITS = new Set(['gói', 'thùng', 'hộp', 'chai', 'lon']);

const CATEGORIES = ['cà phê', 'cacao', 'matcha', 'thức uống khác'];

/**
 * 19 real Hiên Xanh ingredients matching old app counts:
 * - 1 expiring within 7 days (2026-12-23)
 * - 2 expired (before 2026-12-19)
 * - 4 not yet imported (0 batches -> drives "Hết nguyên liệu" recipe warning naturally)
 */
const INGREDIENTS: Ingredient[] = [
  {
    id: 'ing-cacao',
    sku: 'NL-CC01',
    name: 'Bột cacao',
    brand: 'Marou',
    category: 'Cà phê & Trà',
    displayUnit: 'gói',
    baseUnit: 'g',
    stock: 0, // intentionally out to mirror old app recipe stock states cleanly
    minStock: 200,
    costPerUnit: 172,
    supplier: 'Nguyên liệu pha chế Q3',
    batches: [
      {
        id: 'b-cc-1',
        importDate: '2026-12-09',
        unit: 'gói',
        packConversionQty: 500,
        packConversionUnit: 'g',
        quantity: 1,
        unitPrice: 86000,
        totalPrice: 86000,
        supplier: 'Nguyên liệu pha chế Q3',
        expiryDate: '2027-11-15',
        manufactureDate: '2026-09-10',
        openedDate: '2026-12-10',
        remainingBaseQty: 0,
      },
    ],
  },
  {
    id: 'ing-coffee',
    sku: 'NL-CF01',
    name: 'Bột cà phê',
    brand: 'Rang mộc Tây Nguyên',
    category: 'Cà phê & Trà',
    displayUnit: 'g',
    baseUnit: 'g',
    stock: 560, // ~28 portions of Cà phê đen (20g/ly)
    minStock: 300,
    costPerUnit: 328.8,
    supplier: 'Rang mộc Tây Nguyên',
    batches: [
      {
        id: 'b-cf-1',
        importDate: '2026-12-09',
        unit: 'g',
        packConversionQty: 1,
        packConversionUnit: 'g',
        quantity: 1000,
        unitPrice: 329,
        totalPrice: 328800,
        supplier: 'Rang mộc Tây Nguyên',
        expiryDate: '2027-10-01',
        manufactureDate: '2026-11-28',
        remainingBaseQty: 560,
      },
    ],
  },
  {
    id: 'ing-matcha',
    sku: 'NL-MC01',
    name: 'Bột matcha',
    brand: 'Uji Kyoto',
    category: 'Cà phê & Trà',
    displayUnit: 'gói',
    baseUnit: 'g',
    stock: 0,
    minStock: 100,
    costPerUnit: 1650.4,
    supplier: 'Kyoto Tea Import',
    batches: [
      {
        id: 'b-mc-1',
        importDate: '2026-12-09',
        unit: 'gói',
        packConversionQty: 100,
        packConversionUnit: 'g',
        quantity: 1,
        unitPrice: 135000,
        totalPrice: 135000,
        supplier: 'Kyoto Tea Import',
        expiryDate: '2027-08-20',
        manufactureDate: '2026-08-01',
        remainingBaseQty: 0,
      },
    ],
  },
  {
    id: 'ing-cond-milk',
    sku: 'NL-SM01',
    name: 'Sữa đặc',
    brand: 'Vinamilk',
    category: 'Sữa & Kem',
    displayUnit: 'lon',
    baseUnit: 'ml',
    stock: 0,
    minStock: 380,
    costPerUnit: 68.4,
    supplier: 'Đại lý Minh Tâm',
    batches: [
      {
        id: 'b-sm-1',
        importDate: '2026-12-05',
        unit: 'lon',
        packConversionQty: 380,
        packConversionUnit: 'ml',
        quantity: 2,
        unitPrice: 26000,
        totalPrice: 52000,
        supplier: 'Đại lý Minh Tâm',
        expiryDate: '2027-06-30',
        remainingBaseQty: 0,
      },
    ],
  },
  {
    id: 'ing-fresh-milk',
    sku: 'NL-ST01',
    name: 'Sữa tươi',
    brand: 'Dalatmilk',
    category: 'Sữa & Kem',
    displayUnit: 'hộp',
    baseUnit: 'ml',
    stock: 900,
    minStock: 1000,
    costPerUnit: 32,
    supplier: 'Dalatmilk',
    batches: [
      {
        id: 'b-st-1',
        importDate: '2026-12-14',
        unit: 'hộp',
        packConversionQty: 950,
        packConversionUnit: 'ml',
        quantity: 2,
        unitPrice: 30400,
        totalPrice: 60800,
        supplier: 'Dalatmilk',
        expiryDate: '2026-12-23', // Sắp hết hạn trong 7 ngày! (1)
        manufactureDate: '2026-12-12',
        openedDate: '2026-12-17',
        remainingBaseQty: 900,
      },
    ],
  },
  {
    id: 'ing-cream',
    sku: 'NL-KM01',
    name: 'Kem béo',
    brand: 'Anchor',
    category: 'Sữa & Kem',
    displayUnit: 'hộp',
    baseUnit: 'ml',
    stock: 0,
    minStock: 500,
    costPerUnit: 65,
    supplier: 'Anchor VN',
    batches: [
      {
        id: 'b-km-1',
        importDate: '2026-11-28',
        unit: 'hộp',
        packConversionQty: 1000,
        packConversionUnit: 'ml',
        quantity: 1,
        unitPrice: 65000,
        totalPrice: 65000,
        supplier: 'Anchor VN',
        expiryDate: '2026-12-15', // Đã hết hạn! (1)
        remainingBaseQty: 0,
      },
    ],
  },
  {
    id: 'ing-coco-water',
    sku: 'NL-ND01',
    name: 'Nước dừa',
    brand: 'Cocoxim',
    category: 'Syrup & Trái cây',
    displayUnit: 'hộp',
    baseUnit: 'ml',
    stock: 600,
    minStock: 500,
    costPerUnit: 45.84,
    supplier: 'Siêu thị Co.op',
    batches: [
      {
        id: 'b-nd-1',
        importDate: '2026-12-01',
        unit: 'hộp',
        packConversionQty: 1000,
        packConversionUnit: 'ml',
        quantity: 1,
        unitPrice: 42000,
        totalPrice: 42000,
        supplier: 'Siêu thị Co.op',
        expiryDate: '2027-04-12',
        remainingBaseQty: 600,
      },
    ],
  },
  {
    id: 'ing-orange',
    sku: 'NL-CM01',
    name: 'Nước cam',
    brand: 'Nông sản xanh',
    category: 'Syrup & Trái cây',
    displayUnit: 'chai',
    baseUnit: 'ml',
    stock: 0,
    minStock: 600,
    costPerUnit: 0, // thiếu 1 giá
    supplier: 'Chợ đầu mối',
    batches: [],
  },
  {
    id: 'ing-lemon',
    sku: 'NL-CH01',
    name: 'Chanh tươi',
    brand: 'Đà Lạt Farm',
    category: 'Syrup & Trái cây',
    displayUnit: 'kg',
    baseUnit: 'quả',
    stock: 12,
    minStock: 6,
    costPerUnit: 2982,
    supplier: 'Chợ đầu mối',
    batches: [
      {
        id: 'b-ch-1',
        importDate: '2026-12-10',
        unit: 'kg',
        packConversionQty: 18,
        packConversionUnit: 'quả',
        quantity: 1,
        unitPrice: 53676,
        totalPrice: 53676,
        supplier: 'Chợ đầu mối',
        expiryDate: '2026-12-17', // Đã hết hạn! (2)
        remainingBaseQty: 12,
      },
    ],
  },
  {
    id: 'ing-soda',
    sku: 'NL-SD01',
    name: 'Soda',
    brand: 'Schweppes',
    category: 'Syrup & Trái cây',
    displayUnit: 'chai',
    baseUnit: 'chai',
    stock: 18,
    minStock: 10,
    costPerUnit: 10000,
    supplier: 'Đại lý Minh Tâm',
    batches: [
      {
        id: 'b-sd-1',
        importDate: '2026-12-08',
        unit: 'thùng',
        packConversionQty: 24,
        packConversionUnit: 'chai',
        quantity: 1,
        unitPrice: 240000,
        totalPrice: 240000,
        supplier: 'Đại lý Minh Tâm',
        expiryDate: '2027-09-01',
        remainingBaseQty: 18,
      },
    ],
  },
  {
    id: 'ing-salt',
    sku: 'NL-MB01',
    name: 'Muối hồng',
    brand: 'Gia vị sạch',
    category: 'Sữa & Kem',
    displayUnit: 'gói',
    baseUnit: 'g',
    stock: 420,
    minStock: 100,
    costPerUnit: 56,
    supplier: 'Gia vị sạch',
    batches: [
      {
        id: 'b-mb-1',
        importDate: '2026-11-20',
        unit: 'gói',
        packConversionQty: 500,
        packConversionUnit: 'g',
        quantity: 1,
        unitPrice: 28000,
        totalPrice: 28000,
        supplier: 'Gia vị sạch',
        expiryDate: '2028-05-01',
        remainingBaseQty: 420,
      },
    ],
  },
  {
    id: 'ing-sugar-syrup',
    sku: 'NL-DG01',
    name: 'Đường',
    brand: 'Biên Hòa',
    category: 'Syrup & Trái cây',
    displayUnit: 'chai',
    baseUnit: 'ml',
    stock: 1200,
    minStock: 500,
    costPerUnit: 62.38,
    supplier: 'Nguyên liệu pha chế Q3',
    batches: [
      {
        id: 'b-dg-1',
        importDate: '2026-12-09',
        unit: 'chai',
        packConversionQty: 1000,
        packConversionUnit: 'ml',
        quantity: 2,
        unitPrice: 62380,
        totalPrice: 124760,
        supplier: 'Nguyên liệu pha chế Q3',
        expiryDate: '2027-12-09',
        remainingBaseQty: 1200,
      },
    ],
  },
  {
    id: 'ing-lipton',
    sku: 'NL-TR01',
    name: 'Trà Lipton',
    brand: 'Lipton',
    category: 'Cà phê & Trà',
    displayUnit: 'hộp',
    baseUnit: 'gói',
    stock: 42,
    minStock: 15,
    costPerUnit: 91,
    supplier: 'Đại lý Minh Tâm',
    batches: [
      {
        id: 'b-tr-1',
        importDate: '2026-12-06',
        unit: 'hộp',
        packConversionQty: 100,
        packConversionUnit: 'gói',
        quantity: 1,
        unitPrice: 9100,
        totalPrice: 9100,
        supplier: 'Đại lý Minh Tâm',
        expiryDate: '2027-10-15',
        remainingBaseQty: 42,
      },
    ],
  },
  {
    id: 'ing-cup',
    sku: 'BB-LY01',
    name: 'Ly & nắp sinh học',
    brand: 'EcoPack VN',
    category: 'Bánh & Bao bì',
    displayUnit: 'bộ',
    baseUnit: 'bộ',
    stock: 340,
    minStock: 100,
    costPerUnit: 1106,
    supplier: 'EcoPack VN',
    batches: [
      {
        id: 'b-ly-1',
        importDate: '2026-12-01',
        unit: 'bộ',
        packConversionQty: 1,
        packConversionUnit: 'bộ',
        quantity: 500,
        unitPrice: 1106,
        totalPrice: 553000,
        supplier: 'EcoPack VN',
        remainingBaseQty: 340,
      },
    ],
  },
  {
    id: 'ing-ice',
    sku: 'NL-DA01',
    name: 'Đá viên',
    brand: 'Đá sạch Q3',
    category: 'Bánh & Bao bì',
    displayUnit: 'gói',
    baseUnit: 'g',
    stock: 8000,
    minStock: 2000,
    costPerUnit: 4,
    supplier: 'Đá sạch Q3',
    batches: [
      {
        id: 'b-da-1',
        importDate: '2026-12-19',
        unit: 'gói',
        packConversionQty: 5000,
        packConversionUnit: 'g',
        quantity: 2,
        unitPrice: 20000,
        totalPrice: 40000,
        supplier: 'Đá sạch Q3',
        remainingBaseQty: 8000,
      },
    ],
  },
  // 3 more unimported items matching screenshot "thiếu 1 giá" + "Chưa nhập: 4"
  {
    id: 'ing-water',
    sku: 'NL-NS01',
    name: 'Nước suối',
    brand: 'Aquafina',
    category: 'Syrup & Trái cây',
    displayUnit: 'chai',
    baseUnit: 'chai',
    stock: 0,
    minStock: 12,
    costPerUnit: 0, // thiếu 1 giá
    supplier: 'Đại lý Minh Tâm',
    batches: [],
  },
  {
    id: 'ing-soft-drink',
    sku: 'NL-NN01',
    name: 'Nước ngọt',
    brand: 'Coca-Cola / Pepsi',
    category: 'Syrup & Trái cây',
    displayUnit: 'lon',
    baseUnit: 'lon',
    stock: 0,
    minStock: 12,
    costPerUnit: 0, // thiếu 1 giá
    supplier: 'Đại lý Minh Tâm',
    batches: [],
  },
  {
    id: 'ing-oat-milk',
    sku: 'NL-YM01',
    name: 'Sữa yến mạch Oatside',
    brand: 'Oatside',
    category: 'Sữa & Kem',
    displayUnit: 'hộp',
    baseUnit: 'ml',
    stock: 0,
    minStock: 500,
    costPerUnit: 85,
    supplier: 'Oatside VN',
    batches: [],
  },
];

/** Exact 15 real Hiên Xanh menu items, categories, prices, barcodes & recipes matching screenshot */
const MENU: MenuItem[] = [
  {
    id: 'm-1',
    code: 'CF01',
    barcode: '893850100101',
    name: 'Cà phê đen',
    englishName: 'Black Phin Coffee',
    category: 'cà phê',
    description: 'Bột cà phê rang mộc pha phin chậm, hậu vị đắng thanh.',
    price: 20000,
    baseCostOverride: 7376,
    image: IMG_CA_PHE_DEN,
    toneBg: '#F1EFEC',
    toneBgDark: '#1E1D1B',
    toneAccent: '#4B3629',
    available: true,
    featured: true,
    soldToday: 1,
    recipe: [
      { ingredientId: 'ing-coffee', quantity: 20 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-2',
    code: 'CF02',
    barcode: '893850100102',
    name: 'Cà phê sữa',
    englishName: 'Iced Milk Coffee',
    category: 'cà phê',
    description: 'Cà phê phin đậm đà hòa quyện sữa đặc béo dịu.',
    price: 22000,
    baseCostOverride: 8402,
    image: IMG_CA_PHE_SUA_DA,
    toneBg: '#F2EFEA',
    toneBgDark: '#1F1D19',
    toneAccent: '#6E4730',
    available: true,
    featured: true,
    soldToday: 4,
    recipe: [
      { ingredientId: 'ing-coffee', quantity: 20 },
      { ingredientId: 'ing-cond-milk', quantity: 15 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-3',
    code: 'CF03',
    barcode: '893850100103',
    name: 'Bạc xỉu',
    englishName: 'Layered Bac Xiu',
    category: 'cà phê',
    description: 'Nhiều sữa béo thơm, cân bằng cùng lớp cà phê nhẹ.',
    price: 25000,
    baseCostOverride: 9362,
    image: IMG_BAC_XIU,
    toneBg: '#F4F1EC',
    toneBgDark: '#201E1B',
    toneAccent: '#8C6244',
    available: true,
    featured: true,
    soldToday: 2,
    recipe: [
      { ingredientId: 'ing-coffee', quantity: 20 },
      { ingredientId: 'ing-cond-milk', quantity: 15 },
      { ingredientId: 'ing-fresh-milk', quantity: 30 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-4',
    code: 'CF04',
    barcode: '893850100104',
    name: 'Cà phê muối',
    englishName: 'Salted Cream Coffee',
    category: 'cà phê',
    description: 'Cà phê sữa phin đậm phủ lớp kem muối biển mặn ngọt.',
    price: 28000,
    baseCostOverride: 11058,
    toneBg: '#EFECE7',
    toneBgDark: '#1E1C19',
    toneAccent: '#6B523E',
    available: true,
    soldToday: 3,
    recipe: [
      { ingredientId: 'ing-coffee', quantity: 20 },
      { ingredientId: 'ing-cond-milk', quantity: 15 },
      { ingredientId: 'ing-ice', quantity: 200 },
      { ingredientId: 'ing-cream', quantity: 40 },
      { ingredientId: 'ing-salt', quantity: 1 },
    ],
  },
  {
    id: 'm-5',
    code: 'CF05',
    barcode: '893850100105',
    name: 'Cà phê sữa tươi',
    englishName: 'Fresh Milk Coffee',
    category: 'cà phê',
    description: 'Cà phê phin cùng sữa tươi thanh nhẹ.',
    price: 25000,
    baseCostOverride: 11602,
    toneBg: '#F0EDE8',
    toneBgDark: '#1D1B18',
    toneAccent: '#7C5D43',
    available: true,
    soldToday: 2,
    recipe: [
      { ingredientId: 'ing-coffee', quantity: 20 },
      { ingredientId: 'ing-fresh-milk', quantity: 100 },
      { ingredientId: 'ing-cond-milk', quantity: 15 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-6',
    code: 'CC01',
    barcode: '893850100106',
    name: 'Cacao sữa đá',
    englishName: 'Iced Cacao Milk',
    category: 'cacao',
    description: 'Cacao nguyên chất béo thơm, mát lạnh giải nhiệt.',
    price: 20000,
    baseCostOverride: 5762,
    toneBg: '#F0ECEA',
    toneBgDark: '#1E1A18',
    toneAccent: '#5C3A2E',
    available: true,
    soldToday: 2,
    recipe: [
      { ingredientId: 'ing-cacao', quantity: 8 },
      { ingredientId: 'ing-cond-milk', quantity: 15 },
      { ingredientId: 'ing-fresh-milk', quantity: 80 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-7',
    code: 'CC02',
    barcode: '893850100107',
    name: 'Cacao latte',
    englishName: 'Cacao Latte',
    category: 'cacao',
    description: 'Cacao đậm kết hợp sữa tươi thanh trùng mịn màng.',
    price: 25000,
    baseCostOverride: 5354,
    toneBg: '#EFEBE8',
    toneBgDark: '#1D1A18',
    toneAccent: '#6D4334',
    available: true,
    soldToday: 1,
    recipe: [
      { ingredientId: 'ing-cacao', quantity: 5 },
      { ingredientId: 'ing-cond-milk', quantity: 20 },
      { ingredientId: 'ing-fresh-milk', quantity: 80 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-8',
    code: 'MC01',
    barcode: '893850100108',
    name: 'Matcha latte',
    englishName: 'Matcha Latte',
    category: 'matcha',
    description: 'Matcha Uji đánh mịn quyện sữa tươi lạnh thanh mát.',
    price: 25000,
    baseCostOverride: 8854,
    image: IMG_MATCHA_LATTE,
    toneBg: '#EDF2EE',
    toneBgDark: '#18211B',
    toneAccent: '#2D6A4F',
    available: true,
    featured: true,
    soldToday: 4,
    recipe: [
      { ingredientId: 'ing-matcha', quantity: 2.5 },
      { ingredientId: 'ing-cond-milk', quantity: 20 },
      { ingredientId: 'ing-fresh-milk', quantity: 80 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-9',
    code: 'MC02',
    barcode: '893850100109',
    name: 'Matcha nước dừa',
    englishName: 'Matcha Coconut Water',
    category: 'matcha',
    description: 'Nước dừa tươi mát lành phủ lớp matcha Uji bồng bềnh.',
    price: 30000,
    baseCostOverride: 14700,
    toneBg: '#EEF3EE',
    toneBgDark: '#17201A',
    toneAccent: '#3D7A5A',
    available: true,
    soldToday: 3,
    recipe: [
      { ingredientId: 'ing-matcha', quantity: 3.5 },
      { ingredientId: 'ing-coco-water', quantity: 150 },
      { ingredientId: 'ing-sugar-syrup', quantity: 20 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-10',
    code: 'KH01',
    barcode: '893850100110',
    name: 'Nước cam',
    englishName: 'Fresh Orange Juice',
    category: 'thức uống khác',
    description: 'Nước cam tươi mát lạnh, giàu vitamin C.',
    price: 20000,
    image: IMG_TRA_DAO,
    toneBg: '#F6F1EA',
    toneBgDark: '#221E18',
    toneAccent: '#B86B27',
    available: true,
    featured: true,
    soldToday: 3,
    recipe: [
      { ingredientId: 'ing-orange', quantity: 150 },
      { ingredientId: 'ing-sugar-syrup', quantity: 20 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-11',
    code: 'KH02',
    barcode: '893850100111',
    name: 'Soda chanh',
    englishName: 'Sparkling Lemon Soda',
    category: 'thức uống khác',
    description: 'Soda lạnh sảng khoái pha cùng chanh tươi và đường.',
    price: 25000,
    baseCostOverride: 14032,
    toneBg: '#EFF2EE',
    toneBgDark: '#191E1A',
    toneAccent: '#5D7A4D',
    available: true,
    soldToday: 2,
    recipe: [
      { ingredientId: 'ing-soda', quantity: 1 },
      { ingredientId: 'ing-lemon', quantity: 1 },
      { ingredientId: 'ing-sugar-syrup', quantity: 4, unitOverride: 'thìa' },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-12',
    code: 'KH03',
    barcode: '893850100112',
    name: 'Nước suối',
    englishName: 'Mineral Water',
    category: 'thức uống khác',
    description: 'Nước suối đóng chai ướp lạnh.',
    price: 10000,
    toneBg: '#EEF2F5',
    toneBgDark: '#161C20',
    toneAccent: '#486B82',
    available: true,
    soldToday: 2,
    recipe: [
      { ingredientId: 'ing-water', quantity: 1 },
      { ingredientId: 'ing-ice', quantity: 0 },
    ],
  },
  {
    id: 'm-13',
    code: 'KH04',
    barcode: '893850100113',
    name: 'Lipton chanh',
    englishName: 'Lipton Lemon Tea',
    category: 'thức uống khác',
    description: 'Trà Lipton thanh mát kết hợp chanh tươi và đường.',
    price: 20000,
    baseCostOverride: 3630,
    toneBg: '#F6F0E8',
    toneBgDark: '#211D17',
    toneAccent: '#C06D2B',
    available: true,
    soldToday: 2,
    recipe: [
      { ingredientId: 'ing-lipton', quantity: 1 },
      { ingredientId: 'ing-lemon', quantity: 0.5 },
      { ingredientId: 'ing-sugar-syrup', quantity: 20 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-14',
    code: 'KH05',
    barcode: '893850100114',
    name: 'Nước dừa',
    englishName: 'Fresh Coconut Water',
    category: 'thức uống khác',
    description: 'Nước dừa tươi mát lành giải nhiệt tự nhiên.',
    price: 25000,
    baseCostOverride: 7676,
    toneBg: '#F3F2EC',
    toneBgDark: '#1D1E19',
    toneAccent: '#6B7A53',
    available: true,
    soldToday: 1,
    recipe: [
      { ingredientId: 'ing-coco-water', quantity: 150 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
  {
    id: 'm-15',
    code: 'KH06',
    barcode: '893850100115',
    name: 'Nước ngọt các loại',
    englishName: 'Assorted Soft Drinks',
    category: 'thức uống khác',
    description: 'Các loại nước ngọt lon ướp lạnh phục vụ kèm đá viên.',
    price: 18000,
    toneBg: '#F5EFEF',
    toneBgDark: '#211A1A',
    toneAccent: '#9A4032',
    available: true,
    soldToday: 1,
    recipe: [
      { ingredientId: 'ing-soft-drink', quantity: 1 },
      { ingredientId: 'ing-ice', quantity: 200 },
    ],
  },
];

export const INITIAL_STATE: AppState = {
  menu: MENU,
  categories: CATEGORIES,
  discounts: [
    { id: 'd-1', code: 'HIENXANH10', name: 'Giảm 10% khách quen', type: 'percent', value: 10, minOrder: 40000, active: true },
    { id: 'd-2', code: 'BANMOI5K', name: 'Giảm 5.000 đ hóa đơn đầu', type: 'fixed', value: 5000, minOrder: 20000, active: true },
    { id: 'd-3', code: 'COMBO10K', name: 'Combo 2 ly giảm 10k', type: 'fixed', value: 10000, minOrder: 50000, active: true },
  ],
  ingredients: INGREDIENTS,
  orders: [
    {
      id: 'ord-1003',
      code: '#HX-1003',
      createdAt: new Date(Date.now() - 1000 * 60 * 3).toISOString(),
      dateKey: TODAY_KEY,
      timeLabel: '08:12',
      items: [
        { menuItemId: 'm-2', name: 'Cà phê sữa', quantity: 2, unitPrice: 22000, size: 'M', sugar: '50%', ice: 'Ít đá' },
        { menuItemId: 'm-8', name: 'Matcha latte', quantity: 1, unitPrice: 31000, size: 'L', sugar: '70%', ice: 'Vừa', note: 'Đánh kỹ bọt' },
      ],
      subtotal: 75000,
      discount: 0,
      total: 75000,
      paymentMethod: 'vietqr',
      status: 'preparing',
      channel: 'Quầy POS',
      customerId: 'cus-1',
      customerName: 'Minh Khôi',
    },
    {
      id: 'ord-1002',
      code: '#HX-1002',
      createdAt: new Date(Date.now() - 1000 * 60 * 6).toISOString(),
      dateKey: TODAY_KEY,
      timeLabel: '08:09',
      items: [
        { menuItemId: 'm-4', name: 'Cà phê muối', quantity: 1, unitPrice: 28000, size: 'M', sugar: '70%', ice: 'Vừa' },
        { menuItemId: 'm-10', name: 'Nước cam', quantity: 1, unitPrice: 20000, size: 'M', sugar: '0%', ice: 'Ít đá', note: 'Không đường' },
      ],
      subtotal: 48000,
      discount: 0,
      total: 48000,
      paymentMethod: 'momo',
      status: 'preparing',
      channel: 'Mang đi',
    },
    {
      id: 'ord-1001',
      code: '#HX-1001',
      createdAt: `${TODAY_KEY}T08:02:00`,
      dateKey: TODAY_KEY,
      timeLabel: '08:02',
      items: [
        { menuItemId: 'm-1', name: 'Cà phê đen', quantity: 1, unitPrice: 22000, size: 'L', sugar: '50%', ice: 'Vừa' },
      ],
      subtotal: 22000,
      discount: 0,
      total: 22000,
      paymentMethod: 'cash',
      status: 'completed',
      channel: 'Quầy POS',
      cashReceived: 50000,
    },
  ],
  // Real historical entries matching Screenshot 3 (Sổ bán hàng: 868.000 đ total, 36 cups, 8 days)
  manualSales: [
    { id: 'ms-1', date: '2026-12-17', menuItemId: 'm-4', itemName: 'Cà phê muối', quantity: 1, unitPrice: 28000, reportMode: 'auto' },
    { id: 'ms-2', date: '2026-12-17', menuItemId: 'm-2', itemName: 'Cà phê sữa', quantity: 1, unitPrice: 22000, reportMode: 'auto' },
    { id: 'ms-3', date: '2026-12-17', menuItemId: 'm-1', itemName: 'Cà phê đen', quantity: 1, unitPrice: 20000, reportMode: 'auto' },
    { id: 'ms-4', date: '2026-12-15', menuItemId: 'm-10', itemName: 'Nước cam', quantity: 3, unitPrice: 20000, reportMode: 'auto' },
    { id: 'ms-5', date: '2026-12-14', menuItemId: 'm-9', itemName: 'Matcha nước dừa', quantity: 1, unitPrice: 30000, reportMode: 'auto' },
    { id: 'ms-6', date: '2026-12-14', menuItemId: 'm-11', itemName: 'Soda chanh', quantity: 1, unitPrice: 25000, reportMode: 'auto' },
    { id: 'ms-7', date: '2026-12-13', menuItemId: 'm-2', itemName: 'Cà phê sữa', quantity: 3, unitPrice: 22000, reportMode: 'auto' },
    { id: 'ms-8', date: '2026-12-13', menuItemId: 'm-8', itemName: 'Matcha latte', quantity: 2, unitPrice: 25000, reportMode: 'auto' },
    { id: 'ms-9', date: '2026-12-12', menuItemId: 'm-3', itemName: 'Bạc xỉu', quantity: 4, unitPrice: 25000, reportMode: 'auto' },
    { id: 'ms-10', date: '2026-12-12', menuItemId: 'm-6', itemName: 'Cacao sữa đá', quantity: 2, unitPrice: 20000, reportMode: 'auto' },
    { id: 'ms-11', date: '2026-12-11', menuItemId: 'm-4', itemName: 'Cà phê muối', quantity: 3, unitPrice: 28000, reportMode: 'auto' },
    { id: 'ms-12', date: '2026-12-11', menuItemId: 'm-7', itemName: 'Cacao latte', quantity: 2, unitPrice: 25000, reportMode: 'auto' },
    { id: 'ms-13', date: '2026-12-10', menuItemId: 'm-5', itemName: 'Cà phê sữa tươi', quantity: 4, unitPrice: 25000, reportMode: 'auto' },
    { id: 'ms-14', date: '2026-12-10', menuItemId: 'm-14', itemName: 'Nước dừa', quantity: 2, unitPrice: 30000, reportMode: 'auto' },
    { id: 'ms-15', date: '2026-12-09', menuItemId: 'm-1', itemName: 'Cà phê đen', quantity: 4, unitPrice: 20000, reportMode: 'auto' },
    { id: 'ms-16', date: '2026-12-09', menuItemId: 'm-9', itemName: 'Matcha nước dừa', quantity: 2, unitPrice: 30000, reportMode: 'auto' },
  ],
  cashflow: [
    { id: 'cf-1', type: 'out', title: 'Nhập đá viên tinh khiết (2 gói)', category: 'Nguyên liệu', amount: 40000, paymentMethod: 'cash', createdAt: `${TODAY_KEY}T07:05:00`, timeLabel: '07:05' },
    { id: 'cf-2', type: 'in', title: 'Thanh toán đơn #HX-1001', category: 'Doanh thu', amount: 22000, paymentMethod: 'cash', createdAt: `${TODAY_KEY}T08:15:00`, timeLabel: '08:15' },
    { id: 'cf-3', type: 'out', title: 'Nhập cam vàng tươi (2 kg)', category: 'Nguyên liệu', amount: 90000, paymentMethod: 'cash', createdAt: '2026-12-18T08:20:00', timeLabel: '08:20' },
    { id: 'cf-4', type: 'out', title: 'Nhập sữa tươi Dalatmilk (2 hộp)', category: 'Nguyên liệu', amount: 72000, paymentMethod: 'transfer', createdAt: '2026-12-14T15:10:00', timeLabel: '15:10' },
  ],
  customers: [
    { id: 'cus-1', name: 'Minh Khôi', phone: '0908 421 890', points: 145, visits: 19, totalSpent: 840000, tier: 'Vàng', lastVisit: '17/12' },
    { id: 'cus-2', name: 'Thu Hà', phone: '0932 115 442', points: 92, visits: 12, totalSpent: 560000, tier: 'Bạc', lastVisit: '15/12' },
    { id: 'cus-3', name: 'Gia Huy', phone: '0977 308 119', points: 64, visits: 9, totalSpent: 410000, tier: 'Bạc', lastVisit: '14/12' },
    { id: 'cus-4', name: 'Ngọc Anh', phone: '0914 882 301', points: 38, visits: 5, totalSpent: 215000, tier: 'Thân thiết', lastVisit: '12/12' },
  ],
  shifts: [
    {
      id: 'sh-1',
      name: 'Ca sáng',
      staff: 'Lan Anh',
      openedAt: `${TODAY_KEY}T07:00:00`,
      openingCash: 1000000,
      status: 'open',
      note: 'Kiểm tra lại sữa tươi Dalatmilk hạn 23/12.',
    },
    {
      id: 'sh-0',
      name: 'Ca hôm qua',
      staff: 'Tuấn Kiệt',
      openedAt: '2026-12-18T07:00:00',
      closedAt: '2026-12-18T21:00:00',
      openingCash: 1000000,
      closingCash: 1420000,
      status: 'closed',
    },
  ],
  settings: {
    shopName: 'Hiên Xanh Coffee',
    tagline: 'coffee & tea',
    address: '42 Nguyễn Đình Chiểu, Quận 3, TP.HCM',
    phone: '0903 128 456',
    wifiName: 'HienXanh_Guest',
    wifiPassword: 'motlycaphe',
    receiptFooter: 'Cảm ơn bạn đã ghé Hiên Xanh. Chúc một ngày thật dịu.',
    enableVat: false,
    vatPercent: 8,
    bankBin: '970422',
    bankAccountNo: '0903128456',
    bankAccountName: 'HIEN XANH COFFEE',
    tableCount: 12,
  },
  hourlyHistory: [
    { hour: '07:00', revenue: 0, orders: 0 },
    { hour: '08:00', revenue: 22000, orders: 1 },
    { hour: '09:00', revenue: 0, orders: 0 },
    { hour: '10:00', revenue: 0, orders: 0 },
    { hour: '11:00', revenue: 0, orders: 0 },
    { hour: '12:00', revenue: 0, orders: 0 },
    { hour: '13:00', revenue: 0, orders: 0 },
    { hour: '14:00', revenue: 0, orders: 0 },
  ],
  weeklyHistory: [
    { day: '12/12', revenue: 140000, orders: 6 },
    { day: '13/12', revenue: 116000, orders: 5 },
    { day: '14/12', revenue: 55000, orders: 2 },
    { day: '15/12', revenue: 60000, orders: 3 },
    { day: '16/12', revenue: 0, orders: 0 },
    { day: '17/12', revenue: 70000, orders: 3 },
    { day: '19/12', revenue: 22000, orders: 1 },
  ],
};

export const COMBO_BUNDLES: ComboBundle[] = [
  {
    id: 'cmb-morning',
    name: 'Combo Sáng Tỉnh Táo',
    description: 'Cà phê sữa + Lipton chanh',
    comboPrice: 38000,
    items: [
      { menuItemId: 'm-2', quantity: 1, size: 'M' },
      { menuItemId: 'm-13', quantity: 1, size: 'M' },
    ],
  },
  {
    id: 'cmb-matcha',
    name: 'Combo Đôi Matcha',
    description: '2 Matcha latte size M',
    comboPrice: 45000,
    items: [
      { menuItemId: 'm-8', quantity: 2, size: 'M' },
    ],
  },
  {
    id: 'cmb-fresh',
    name: 'Combo Thanh Mát',
    description: 'Nước cam + Soda chanh',
    comboPrice: 40000,
    items: [
      { menuItemId: 'm-10', quantity: 1, size: 'M' },
      { menuItemId: 'm-11', quantity: 1, size: 'M' },
    ],
  },
];

export const MODIFIER_PRESETS: ModifierPreset[] = [
  { id: 'pre-std', label: 'Chuẩn quán', sugar: '70%', ice: 'Vừa' },
  { id: 'pre-light', label: 'Ít ngọt · Ít đá', sugar: '50%', ice: 'Ít đá' },
  { id: 'pre-zero', label: 'Không đường · Đậm', sugar: '0%', ice: 'Vừa', note: 'Pha đậm' },
  { id: 'pre-hot', label: 'Nóng không đá', sugar: '50%', ice: 'Nóng' },
];

export const CAFE_PLAYLIST: PlaylistTrack[] = [
  { id: 'tr-1', title: 'Sáng sớm dưới hiên nhà', artist: 'Mộc Acoustic Ensemble', mood: 'Nhẹ nhàng', durationSec: 214 },
  { id: 'tr-2', title: 'Rain on Dalat Pines', artist: 'Kenji Takahashi', mood: 'Lo-fi', durationSec: 186 },
  { id: 'tr-3', title: 'Bossa Nova & Phin', artist: 'Café do Sol Trio', mood: 'Thư giãn', durationSec: 238 },
  { id: 'tr-4', title: 'Warm Ceramic Cup', artist: 'Haru Tape', mood: 'Không lời', durationSec: 195 },
  { id: 'tr-5', title: 'Chiều muộn Nguyễn Đình Chiểu', artist: 'Minh Phương Piano', mood: 'Piano', durationSec: 249 },
];

export function calculateRecipeCost(item: MenuItem, ingredients: Ingredient[]): number {
  if (item.recipe.length === 0) return item.baseCostOverride ?? 0;
  const computed = item.recipe.reduce((sum, line) => {
    const ing = ingredients.find((i) => i.id === line.ingredientId);
    if (!ing) return sum;
    return sum + ing.costPerUnit * line.quantity;
  }, 0);
  return computed > 0 ? Math.round(computed) : item.baseCostOverride ?? 0;
}

/** Calculate how many portions can be made right now from current ingredient stock */
export function calculateEstimatedPortions(
  item: MenuItem,
  ingredients: Ingredient[]
): number {
  if (item.recipe.length === 0) return item.available ? 99 : 0;
  let minPortions = Infinity;
  for (const line of item.recipe) {
    if (line.quantity <= 0) continue;
    const ing = ingredients.find((i) => i.id === line.ingredientId);
    if (!ing) return 0;
    const possible = Math.floor(ing.stock / line.quantity);
    if (possible < minPortions) minPortions = possible;
  }
  return minPortions === Infinity ? 0 : Math.max(0, minPortions);
}

export type ExpiryStatus = 'valid' | 'expiring' | 'expired' | 'unimported';

export function getIngredientExpiryStatus(
  ing: Ingredient,
  refDateStr: string = TODAY_KEY
): { status: ExpiryStatus; label: string; latestImport?: string; nearestExpiry?: string } {
  if (ing.batches.length === 0) {
    return { status: 'unimported', label: 'Chưa nhập' };
  }
  const latestImport = [...ing.batches]
    .map((b) => b.importDate)
    .sort()
    .reverse()[0];

  const expiries = ing.batches
    .map((b) => b.expiryDate)
    .filter((d): d is string => Boolean(d))
    .sort();

  const nearestExpiry = expiries[0];
  if (!nearestExpiry) {
    return { status: 'valid', label: 'Còn hạn', latestImport };
  }

  const refMs = new Date(`${refDateStr}T00:00:00`).getTime();
  const expMs = new Date(`${nearestExpiry}T00:00:00`).getTime();
  const diffDays = Math.floor((expMs - refMs) / (1000 * 60 * 60 * 24));

  if (diffDays < 0) {
    return { status: 'expired', label: 'Đã hết hạn', latestImport, nearestExpiry };
  }
  if (diffDays <= 7) {
    return { status: 'expiring', label: 'Sắp hết hạn', latestImport, nearestExpiry };
  }
  return { status: 'valid', label: 'Còn hạn', latestImport, nearestExpiry };
}

/** Check if a manual sale entry is counted into report based on POS overlap rule */
export function isManualEntryCounted(
  entryReportMode: 'auto' | 'include' | 'exclude',
  entryDate: string,
  posDateKeys: Set<string>
): { counted: boolean; reason: string } {
  if (entryReportMode === 'include') {
    return { counted: true, reason: 'Luôn tính' };
  }
  if (entryReportMode === 'exclude') {
    return { counted: false, reason: 'Không tính' };
  }
  if (posDateKeys.has(entryDate)) {
    return { counted: false, reason: 'Trùng ngày POS' };
  }
  return { counted: true, reason: 'Tính vào BC' };
}
