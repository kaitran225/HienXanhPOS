import React, { useEffect, useMemo, useRef, useState } from 'react';
import { Check, CornerDownLeft, ScanBarcode, Volume2, VolumeX, X } from 'lucide-react';
import { MenuItem } from '../types';
import { formatVND } from '../utils/format';
import { isSoundEnabled, playScanBeep, setSoundEnabled } from '../utils/sound';
import { useI18n } from '../i18n';

interface BarcodeScannerModalProps {
  open: boolean;
  menu: MenuItem[];
  onClose: () => void;
  onScanItem: (item: MenuItem) => void;
}

type ScanStatus = 'idle' | 'matched' | 'notFound';

/** Generates deterministic bar widths from a barcode string for crisp CSS barcode rendering. */
function buildBarcodePattern(value: string): { w: number; dark: boolean }[] {
  const seed = value || '893850100101';
  const bars: { w: number; dark: boolean }[] = [
    { w: 2, dark: true },
    { w: 1, dark: false },
    { w: 2, dark: true },
    { w: 1, dark: false },
  ];
  for (let i = 0; i < seed.length; i += 1) {
    const code = seed.charCodeAt(i);
    bars.push({ w: (code % 3) + 1, dark: true });
    bars.push({ w: ((code >> 1) % 2) + 1, dark: false });
    bars.push({ w: ((code >> 2) % 2) + 1, dark: true });
    bars.push({ w: 1, dark: false });
  }
  bars.push({ w: 2, dark: true }, { w: 1, dark: false }, { w: 2, dark: true });
  return bars;
}

export const BarcodeScannerModal: React.FC<BarcodeScannerModalProps> = ({
  open,
  menu,
  onClose,
  onScanItem,
}) => {
  const { lang } = useI18n();
  const [codeInput, setCodeInput] = useState('');
  const [status, setStatus] = useState<ScanStatus>('idle');
  const [lastScanned, setLastScanned] = useState<MenuItem | null>(null);
  const [continuous, setContinuous] = useState(true);
  const [soundOn, setSoundOn] = useState<boolean>(() => isSoundEnabled());
  const [sessionCount, setSessionCount] = useState(0);
  const inputRef = useRef<HTMLInputElement>(null);
  const timerRef = useRef<number | null>(null);

  useEffect(() => {
    if (!open) return;
    setCodeInput('');
    setStatus('idle');
    setLastScanned(null);
    setSessionCount(0);
    setSoundOn(isSoundEnabled());
    const id = window.setTimeout(() => inputRef.current?.focus(), 60);
    return () => {
      window.clearTimeout(id);
      if (timerRef.current) window.clearTimeout(timerRef.current);
    };
  }, [open]);

  const barcodeItems = useMemo(
    () =>
      menu.filter((m) => m.available).map((item) => ({
        item,
        code: item.barcode ?? item.code,
      })),
    [menu]
  );

  if (!open) return null;

  const scheduleReset = (closeAfter: boolean) => {
    if (timerRef.current) window.clearTimeout(timerRef.current);
    timerRef.current = window.setTimeout(() => {
      if (closeAfter) {
        onClose();
      } else {
        setStatus('idle');
      }
    }, closeAfter ? 650 : 1400);
  };

  const triggerMatch = (item: MenuItem) => {
    setLastScanned(item);
    setStatus('matched');
    setSessionCount((c) => c + 1);
    setCodeInput('');
    playScanBeep(true, soundOn);
    onScanItem(item);
    scheduleReset(!continuous);
  };

  const handleLookup = (raw: string) => {
    const q = raw.trim().toLowerCase();
    if (!q) return;
    const matched = menu.find(
      (item) =>
        item.available &&
        ((item.barcode && item.barcode.toLowerCase() === q) ||
          item.code.toLowerCase() === q ||
          item.name.toLowerCase() === q)
    );
    if (matched) {
      triggerMatch(matched);
    } else {
      setLastScanned(null);
      setStatus('notFound');
      playScanBeep(false, soundOn);
      scheduleReset(false);
    }
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/50 backdrop-blur-[2px] p-0 sm:p-4 animate-backdrop-enter"
      onClick={onClose}
      role="dialog"
      aria-modal="true"
      aria-label={lang === 'vi' ? 'Mô phỏng quét mã vạch' : 'Barcode Scanner'}
    >
      <div
        className="w-full sm:max-w-[540px] max-h-[92vh] flex flex-col rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] overflow-hidden shadow-2xl animate-modal-enter"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="sm:hidden flex justify-center pt-3 pb-1 shrink-0">
          <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
        </div>

        {/* Header */}
        <div className="flex items-center justify-between px-5 py-4 border-b border-[#EAEBE8] dark:border-white/[0.07] shrink-0">
          <div className="flex items-center gap-2.5 min-w-0">
            <span className="h-9 w-9 rounded-xl bg-[#EEF3EF] dark:bg-[#1C4B38]/35 text-[#1C4B38] dark:text-[#6EE7B7] flex items-center justify-center shrink-0">
              <ScanBarcode className="h-4 w-4" />
            </span>
            <div className="min-w-0">
              <h2 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0] truncate">
                {lang === 'vi' ? 'Quét mã vạch sản phẩm' : 'Barcode Scanner'}
              </h2>
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
                {lang === 'vi'
                  ? 'Mô phỏng máy quét · Nhấn mã mẫu hoặc nhập EAN-13'
                  : 'Simulated scanner · Tap a sample barcode or enter code'}
              </p>
            </div>
          </div>

          <div className="flex items-center gap-1 shrink-0">
            <button
              type="button"
              onClick={() =>
                setSoundOn((v) => {
                  const next = !v;
                  setSoundEnabled(next);
                  return next;
                })
              }
              className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:text-[#9AA39E] dark:hover:bg-white/[0.08] cursor-pointer"
              aria-label={soundOn ? 'Mute beep' : 'Enable beep'}
              title={soundOn ? 'Beep on' : 'Beep off'}
            >
              {soundOn ? <Volume2 className="h-4 w-4" /> : <VolumeX className="h-4 w-4" />}
            </button>
            <button
              type="button"
              onClick={onClose}
              className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:text-[#9AA39E] dark:hover:bg-white/[0.08] cursor-pointer"
              aria-label={lang === 'vi' ? 'Đóng' : 'Close'}
            >
              <X className="h-4 w-4" />
            </button>
          </div>
        </div>

        <div className="flex-1 overflow-y-auto px-5 py-4 space-y-4">
          {/* Simulated Viewfinder */}
          <div className="relative h-36 rounded-2xl bg-[#0F1411] overflow-hidden flex items-center justify-center border border-black/15">
            {/* Subtle radial grid backdrop */}
            <div className="absolute inset-0 opacity-20 bg-[radial-gradient(#6EE7B7_1px,transparent_1px)] [background-size:16px_16px]" />

            {/* Reticle corner brackets */}
            <div className="relative w-56 h-24 flex items-center justify-center">
              <span className="absolute top-0 left-0 h-5 w-5 border-t-2 border-l-2 border-[#6EE7B7] rounded-tl-md" />
              <span className="absolute top-0 right-0 h-5 w-5 border-t-2 border-r-2 border-[#6EE7B7] rounded-tr-md" />
              <span className="absolute bottom-0 left-0 h-5 w-5 border-b-2 border-l-2 border-[#6EE7B7] rounded-bl-md" />
              <span className="absolute bottom-0 right-0 h-5 w-5 border-b-2 border-r-2 border-[#6EE7B7] rounded-br-md" />

              {/* Animated laser line */}
              {status !== 'matched' && (
                <div className="absolute inset-x-2 h-[2px] bg-gradient-to-r from-transparent via-emerald-400 to-transparent shadow-[0_0_12px_2px_rgba(52,211,153,0.75)] animate-scan-line" />
              )}

              {status === 'matched' && lastScanned ? (
                <div className="text-center px-3 animate-expand-enter">
                  <div className="mx-auto h-9 w-9 rounded-full bg-emerald-500 text-white flex items-center justify-center mb-1.5 shadow-lg shadow-emerald-500/30">
                    <Check className="h-5 w-5" />
                  </div>
                  <p className="text-xs font-semibold text-white truncate max-w-[200px]">
                    {lastScanned.name}
                  </p>
                  <p className="font-mono text-[11px] text-emerald-300 tabular-nums">
                    +1 · {formatVND(lastScanned.price)}
                  </p>
                </div>
              ) : status === 'notFound' ? (
                <div className="text-center px-3">
                  <p className="text-xs font-semibold text-rose-300">
                    {lang === 'vi' ? 'Không tìm thấy mã vạch' : 'Barcode not found'}
                  </p>
                  <p className="text-[11px] text-white/60 mt-0.5">
                    {lang === 'vi'
                      ? 'Thử nhập 893850100101 hoặc CF01'
                      : 'Try 893850100101 or CF01'}
                  </p>
                </div>
              ) : (
                <div className="text-center">
                  <p className="text-[11px] font-mono tracking-wider uppercase text-emerald-300/85">
                    {lang === 'vi' ? 'Sẵn sàng quét mã...' : 'Ready to scan...'}
                  </p>
                  {sessionCount > 0 && (
                    <p className="text-[10px] text-white/60 font-mono mt-1 tabular-nums">
                      {lang === 'vi'
                        ? `Đã thêm ${sessionCount} món trong phiên này`
                        : `${sessionCount} item(s) scanned`}
                    </p>
                  )}
                </div>
              )}
            </div>
          </div>

          {/* Manual input */}
          <form
            onSubmit={(e) => {
              e.preventDefault();
              handleLookup(codeInput);
            }}
            className="flex items-center gap-2"
          >
            <input
              ref={inputRef}
              type="text"
              value={codeInput}
              onChange={(e) => setCodeInput(e.target.value)}
              placeholder={
                lang === 'vi'
                  ? 'Nhập mã vạch / mã món (vd: 893850100101, CF01)...'
                  : 'Enter barcode / code (e.g. 893850100101, CF01)...'
              }
              className="flex-1 h-11 rounded-xl bg-[#F6F6F4] dark:bg-white/[0.06] border border-[#E2E4DF] dark:border-white/[0.09] px-3.5 font-mono text-xs sm:text-sm text-[#141715] dark:text-[#EEF2F0] focus:outline-none focus:border-[#1C4B38] dark:focus:border-[#3D9A72]"
            />
            <button
              type="submit"
              className="h-11 px-4 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-xs font-semibold inline-flex items-center gap-1.5 shrink-0 cursor-pointer active:scale-[0.98] transition-all"
            >
              <CornerDownLeft className="h-3.5 w-3.5" />
              <span>{lang === 'vi' ? 'Thêm' : 'Add'}</span>
            </button>
          </form>

          {/* Continuous mode toggle */}
          <div className="flex items-center justify-between text-xs px-1">
            <span className="text-[#5F6662] dark:text-[#9AA39E]">
              {lang === 'vi'
                ? 'Chế độ quét liên tục nhiều món'
                : 'Keep open for rapid multi-item scan'}
            </span>
            <button
              type="button"
              role="switch"
              aria-checked={continuous}
              onClick={() => setContinuous((v) => !v)}
              className={`relative h-6 w-10 rounded-full transition-colors cursor-pointer shrink-0 ${
                continuous ? 'bg-[#1C4B38] dark:bg-[#3D9A72]' : 'bg-[#D5D9D5] dark:bg-white/20'
              }`}
            >
              <span
                className={`absolute top-0.5 h-5 w-5 rounded-full bg-white shadow transition-transform ${
                  continuous ? 'translate-x-[18px]' : 'translate-x-0.5'
                }`}
              />
            </button>
          </div>

          {/* Quick-tap barcode cards */}
          <div className="space-y-2">
            <p className="text-[11px] font-semibold uppercase tracking-wide text-[#5F6662] dark:text-[#9AA39E]">
              {lang === 'vi'
                ? 'Chạm mã vạch để mô phỏng quét nhanh'
                : 'Tap a barcode card to simulate scan'}
            </p>
            <div className="grid grid-cols-2 sm:grid-cols-3 gap-2">
              {barcodeItems.map(({ item, code }) => {
                const bars = buildBarcodePattern(code);
                return (
                  <button
                    key={item.id}
                    type="button"
                    onClick={() => triggerMatch(item)}
                    className="group rounded-xl bg-[#FAFAF8] hover:bg-[#EEF3EF] dark:bg-white/[0.04] dark:hover:bg-[#1C4B38]/25 border border-[#EAEBE8] hover:border-[#1C4B38]/40 dark:border-white/[0.07] dark:hover:border-[#3D9A72]/50 p-2.5 text-left transition-all active:scale-[0.98] cursor-pointer flex flex-col justify-between gap-2"
                  >
                    <div className="min-w-0">
                      <div className="text-xs font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                        {item.name}
                      </div>
                      <div className="flex items-center justify-between text-[10px] font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
                        <span>{item.code}</span>
                        <span className="font-semibold text-[#1C4B38] dark:text-[#6EE7B7]">
                          {formatVND(item.price)}
                        </span>
                      </div>
                    </div>

                    <div className="rounded-lg bg-white px-2 py-1.5 border border-black/[0.06] flex flex-col items-center gap-1">
                      <div className="flex items-stretch h-6 w-full justify-center gap-[0.5px]">
                        {bars.map((b, i) => (
                          <span
                            key={i}
                            className={b.dark ? 'bg-[#141715]' : 'bg-transparent'}
                            style={{ width: `${b.w}px` }}
                          />
                        ))}
                      </div>
                      <span className="font-mono text-[9px] tracking-[0.06em] text-[#5F6662] leading-none">
                        {code}
                      </span>
                    </div>
                  </button>
                );
              })}
            </div>
          </div>
        </div>

        <div className="border-t border-[#EAEBE8] dark:border-white/[0.07] px-5 py-3 bg-[#FAFAF8] dark:bg-[#141816] flex items-center justify-between shrink-0">
          <span className="text-xs font-mono tabular-nums text-[#5F6662] dark:text-[#9AA39E]">
            {sessionCount > 0
              ? lang === 'vi'
                ? `Đã thêm ${sessionCount} món`
                : `${sessionCount} added`
              : lang === 'vi'
              ? `${barcodeItems.length} mã sẵn sàng`
              : `${barcodeItems.length} barcodes ready`}
          </span>
          <button
            type="button"
            onClick={onClose}
            className="min-h-[38px] px-4 rounded-xl bg-[#141715] dark:bg-[#EEF2F0] text-white dark:text-[#0E110F] text-xs font-semibold cursor-pointer"
          >
            {lang === 'vi' ? 'Hoàn tất' : 'Done'}
          </button>
        </div>
      </div>
    </div>
  );
};
