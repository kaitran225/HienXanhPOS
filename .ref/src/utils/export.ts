import { AppState } from '../types';
import { calculateRecipeCost, getIngredientExpiryStatus } from '../data/seed';
import { PAYMENT_LABELS } from './format';

function escapeCsvCell(value: string | number | undefined | null): string {
  const str = String(value ?? '');
  if (/[",\n\r]/.test(str)) {
    return `"${str.replace(/"/g, '""')}"`;
  }
  return str;
}

function downloadBlob(content: string, filename: string, mimeType: string) {
  // Prepend UTF-8 BOM so Microsoft Excel renders Vietnamese diacritics accurately
  const bom = mimeType.includes('csv') || mimeType.includes('excel') ? '\uFEFF' : '';
  const blob = new Blob([bom + content], { type: mimeType });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = filename;
  a.click();
  URL.revokeObjectURL(url);
}

export function exportOrdersCsv(state: AppState) {
  const headers = [
    'Mã đơn',
    'Ngày',
    'Giờ',
    'Kênh',
    'Trạng thái',
    'Thanh toán',
    'Khách hàng',
    'Chi tiết món',
    'Tạm tính',
    'Giảm giá',
    'Tổng cộng',
    'Ghi chú',
  ];
  const rows = state.orders.map((o) => [
    o.code,
    o.dateKey,
    o.timeLabel,
    o.channel,
    o.status,
    PAYMENT_LABELS[o.paymentMethod],
    o.customerName ?? 'Khách lẻ',
    o.items.map((i) => `${i.quantity}x ${i.name} (${i.size}/${i.sugar}/${i.ice})`).join(' | '),
    o.subtotal,
    o.discount,
    o.total,
    o.note ?? '',
  ]);
  const csv = [headers, ...rows]
    .map((r) => r.map(escapeCsvCell).join(','))
    .join('\r\n');
  downloadBlob(csv, `hien-xanh-don-hang.csv`, 'text/csv;charset=utf-8;');
}

export function exportInventoryCsv(state: AppState) {
  const headers = [
    'SKU',
    'Tên nguyên liệu',
    'Nhóm',
    'Đơn vị nhập',
    'Đơn vị định lượng',
    'Tồn kho',
    'Đơn giá vốn/đv',
    'Trạng thái HSD',
    'Nhập gần nhất',
    'HSD gần nhất',
    'Số lần nhập',
    'Nhà cung cấp',
  ];
  const rows = state.ingredients.map((ing) => {
    const exp = getIngredientExpiryStatus(ing);
    return [
      ing.sku,
      ing.name,
      ing.category,
      ing.displayUnit,
      ing.baseUnit,
      ing.stock,
      ing.costPerUnit,
      exp.label,
      exp.latestImport ?? '',
      exp.nearestExpiry ?? '',
      ing.batches.length,
      ing.supplier,
    ];
  });
  const csv = [headers, ...rows]
    .map((r) => r.map(escapeCsvCell).join(','))
    .join('\r\n');
  downloadBlob(csv, `hien-xanh-nguyen-lieu.csv`, 'text/csv;charset=utf-8;');
}

export function exportManualSalesCsv(state: AppState) {
  const headers = [
    'Ngày',
    'Tên món',
    'Số lượng',
    'Đơn giá',
    'Thành tiền',
    'Chế độ BC',
    'Ghi chú',
  ];
  const rows = state.manualSales.map((m) => [
    m.date,
    m.itemName,
    m.quantity,
    m.unitPrice,
    m.quantity * m.unitPrice,
    m.reportMode,
    m.note ?? '',
  ]);
  const csv = [headers, ...rows]
    .map((r) => r.map(escapeCsvCell).join(','))
    .join('\r\n');
  downloadBlob(csv, `hien-xanh-so-ban-hang.csv`, 'text/csv;charset=utf-8;');
}

/** Multi-sheet Excel-compatible XML workbook (.xls) with Orders, Menu/COGS, Inventory, and Manual Sales */
export function exportFullExcelWorkbook(state: AppState) {
  const xmlEsc = (v: string | number | undefined | null) =>
    String(v ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;');

  const sheetXml = (name: string, rows: (string | number)[][]) => `
  <Worksheet ss:Name="${xmlEsc(name)}">
    <Table>
      ${rows
        .map(
          (row) => `<Row>${row
            .map((cell) => {
              const isNum = typeof cell === 'number' && Number.isFinite(cell);
              return `<Cell><Data ss:Type="${isNum ? 'Number' : 'String'}">${xmlEsc(cell)}</Data></Cell>`;
            })
            .join('')}</Row>`
        )
        .join('')}
    </Table>
  </Worksheet>`;

  const ordersRows: (string | number)[][] = [
    ['Mã đơn', 'Ngày', 'Giờ', 'Trạng thái', 'Thanh toán', 'Khách', 'Tạm tính', 'Giảm giá', 'Tổng'],
    ...state.orders.map((o) => [
      o.code,
      o.dateKey,
      o.timeLabel,
      o.status,
      PAYMENT_LABELS[o.paymentMethod],
      o.customerName ?? 'Khách lẻ',
      o.subtotal,
      o.discount,
      o.total,
    ]),
  ];

  const menuRows: (string | number)[][] = [
    ['Mã', 'Tên món', 'Danh mục', 'Giá bán', 'Giá vốn', 'Lợi nhuận gộp', 'Đang bán'],
    ...state.menu.map((m) => {
      const cogs = calculateRecipeCost(m, state.ingredients);
      return [m.code, m.name, m.category, m.price, cogs, m.price - cogs, m.available ? 'Có' : 'Tạm hết'];
    }),
  ];

  const invRows: (string | number)[][] = [
    ['SKU', 'Nguyên liệu', 'Tồn kho', 'Đơn vị', 'Giá vốn/đv', 'HSD gần nhất', 'Trạng thái'],
    ...state.ingredients.map((i) => {
      const exp = getIngredientExpiryStatus(i);
      return [i.sku, i.name, i.stock, i.baseUnit, i.costPerUnit, exp.nearestExpiry ?? '', exp.label];
    }),
  ];

  const ledgerRows: (string | number)[][] = [
    ['Ngày', 'Món', 'Số lượng', 'Đơn giá', 'Thành tiền', 'Chế độ BC'],
    ...state.manualSales.map((m) => [m.date, m.itemName, m.quantity, m.unitPrice, m.quantity * m.unitPrice, m.reportMode]),
  ];

  const workbook = `<?xml version="1.0" encoding="UTF-8"?>
<?mso-application progid="Excel.Sheet"?>
<Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet"
  xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet">
  ${sheetXml('Don hang', ordersRows)}
  ${sheetXml('Thuc don & COGS', menuRows)}
  ${sheetXml('Nguyen lieu', invRows)}
  ${sheetXml('So ban hang', ledgerRows)}
</Workbook>`;

  downloadBlob(
    workbook,
    'hien-xanh-pos-backup.xls',
    'application/vnd.ms-excel;charset=utf-8;'
  );
}

export function exportFullJsonBackup(state: AppState) {
  downloadBlob(
    JSON.stringify(state, null, 2),
    'hien-xanh-pos-backup.json',
    'application/json'
  );
}
