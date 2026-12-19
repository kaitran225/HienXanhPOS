export function createCart() {
  const lines = [];
  return {
    lines,
    add(item) {
      const existing = lines.find((l) => l.menuItemId === item.id && (l.options || []).length === 0);
      if (existing) existing.quantity += 1;
      else lines.push({ menuItemId: item.id, name: item.name, price: Number(item.sellPrice) || 0, quantity: 1, options: [] });
    },
    remove(index) {
      lines.splice(index, 1);
    },
    clear() {
      lines.length = 0;
    }
  };
}
