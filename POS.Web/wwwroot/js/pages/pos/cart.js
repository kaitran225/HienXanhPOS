let uidCounter = 0;

export function createCart() {
  const lines = [];
  return {
    lines,
    add(item, options = [], note = null) {
      const optionKey = options.map((o) => o.id).sort((a, b) => a - b).join(',');
      const existing = lines.find((l) => l.menuItemId === item.id && l.optionKey === optionKey && (l.note || '') === (note || ''));
      if (existing) {
        existing.qty += 1;
        return existing;
      }
      const optionsPrice = options.reduce((sum, o) => sum + Number(o.extraPrice || 0), 0);
      const line = {
        uid: `l${++uidCounter}`,
        menuItemId: item.id,
        name: item.name,
        imageUrl: item.imageUrl || null,
        basePrice: Number(item.sellPrice) || 0,
        options,
        optionKey,
        note: note || null,
        unitPrice: (Number(item.sellPrice) || 0) + optionsPrice,
        qty: 1
      };
      lines.push(line);
      return line;
    },
    inc(uid) {
      const line = lines.find((l) => l.uid === uid);
      if (line) line.qty += 1;
    },
    dec(uid) {
      const idx = lines.findIndex((l) => l.uid === uid);
      if (idx === -1) return;
      if (lines[idx].qty <= 1) lines.splice(idx, 1);
      else lines[idx].qty -= 1;
    },
    remove(uid) {
      const idx = lines.findIndex((l) => l.uid === uid);
      if (idx !== -1) lines.splice(idx, 1);
    },
    clear() {
      lines.length = 0;
    }
  };
}
