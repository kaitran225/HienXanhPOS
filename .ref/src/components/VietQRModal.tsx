import React, { useEffect, useState } from 'react';
import { Check, Copy, QrCode, WifiOff, X } from 'lucide-react';
import { StoreSettings } from '../types';
import { formatVND } from '../utils/format';
import { useI18n } from '../i18n';

export const VIET_BANKS: { bin: string; shortName: string; name: string }[] = [
  { bin: '970422', shortName: 'MB', name: 'MB Bank' },
  { bin: '970436', shortName: 'VCB', name: 'Vietcombank' },
  { bin: '970407', shortName: 'TCB', name: 'Techcombank' },
  { bin: '970416', shortName: 'ACB', name: 'ACB' },
  { bin: '970418', shortName: 'BIDV', name: 'BIDV' },
  { bin: '970415', shortName: 'ICB', name: 'VietinBank' },
  { bin: '970423', shortName: 'TPB', name: 'TPBank' },
  { bin: '970432', shortName: 'VPB', name: 'VPBank' },
  { bin: '970403', shortName: 'STB', name: 'Sacombank' },
];

interface VietQRModalProps {
  open: boolean;
  amount: number;
  memo: string;
  settings: StoreSettings;
  tableLabel?: string;
  itemCount: number;
  onCancel: () => void;
  onConfirmPaid: () => void;
}

export const VietQRModal: React.FC<VietQRModalProps> = ({
  open,
  amount,
  memo,
  settings,
  tableLabel,
  itemCount,
  onCancel,
  onConfirmPaid,
}) => {
  const { lang } = useI18n();
  const [imgError, setImgError] = useState(false);
  const [copiedKey, setCopiedKey] = useState<string | null>(null);

  useEffect(() => {
    if (open) {
      setImgError(false);
      setCopiedKey(null);
    }
  }, [open, amount, memo]);

  if (!open) return null;

  const bankBin = settings.bankBin?.trim() || '970422';
  const accountNo = settings.bankAccountNo?.trim() || '0903128456';
  const accountName = (settings.bankAccountName?.trim() || settings.shopName || 'HIEN XANH COFFEE').toUpperCase();
  const bankInfo = VIET_BANKS.find((b) => b.bin === bankBin);

  const qrUrl = `https://img.vietqr.io/image/${encodeURIComponent(bankBin)}-${encodeURIComponent(
    accountNo
  )}-compact2.png?amount=${Math.max(0, Math.round(amount))}&addInfo=${encodeURIComponent(
    memo
  )}&accountName=${encodeURIComponent(accountName)}`;

  const copyText = (key: string, value: string) => {
    navigator.clipboard?.writeText(value).catch(() => undefined);
    setCopiedKey(key);
    window.setTimeout(() => setCopiedKey(null), 1600);
  };

  return (
    <div
      className="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-black/55 backdrop-blur-[2px] p-0 sm:p-4 animate-backdrop-enter"
      onClick={onCancel}
      role="dialog"
      aria-modal="true"
      aria-label={lang === 'vi' ? 'Thanh toán VietQR' : 'VietQR Payment'}
    >
      <div
        className="w-full sm:max-w-[440px] max-h-[92vh] flex flex-col rounded-t-3xl sm:rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] overflow-hidden shadow-2xl animate-modal-enter"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="sm:hidden flex justify-center pt-3 pb-1 shrink-0">
          <div className="h-1 w-10 rounded-full bg-black/15 dark:bg-white/20" />
        </div>

        {/* Header */}
        <div className="flex items-center justify-between px-5 py-4 border-b border-[#EAEBE8] dark:border-white/[0.07] shrink-0">
          <div className="flex items-center gap-2.5 min-w-0">
            <span className="h-9 w-9 rounded-xl bg-[#EEF3EF] dark:bg-[#1C4B38]/35 text-[#1C4B38] dark:text-[#6EE7B7] flex items-center justify-center shrink-0">
              <QrCode className="h-4 w-4" />
            </span>
            <div className="min-w-0">
              <h2 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0] truncate">
                {lang === 'vi' ? 'Quét mã VietQR để thanh toán' : 'Scan VietQR to pay'}
              </h2>
              <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] truncate">
                {itemCount} {lang === 'vi' ? 'món' : 'items'}
                {tableLabel ? ` · ${tableLabel}` : ''}
              </p>
            </div>
          </div>

          <button
            type="button"
            onClick={onCancel}
            className="h-9 w-9 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:text-[#9AA39E] dark:hover:bg-white/[0.08] cursor-pointer"
            aria-label={lang === 'vi' ? 'Đóng' : 'Close'}
          >
            <X className="h-4 w-4" />
          </button>
        </div>

        {/* QR Body */}
        <div className="flex-1 overflow-y-auto px-5 py-5 space-y-4">
          <div className="text-center">
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E]">
              {lang === 'vi' ? 'Số tiền chính xác' : 'Exact amount due'}
            </p>
            <p className="font-mono text-3xl font-bold tabular-nums tracking-[-0.02em] text-[#1C4B38] dark:text-[#6EE7B7] mt-0.5">
              {formatVND(amount)}
            </p>
          </div>

          {/* QR Image Container */}
          <div className="mx-auto w-full max-w-[260px] rounded-2xl bg-white border border-[#E2E4DF] p-3 shadow-sm flex flex-col items-center justify-center min-h-[260px]">
            {!imgError ? (
              <img
                src={qrUrl}
                alt={`VietQR ${formatVND(amount)}`}
                onError={() => setImgError(true)}
                className="w-full h-auto rounded-xl object-contain"
              />
            ) : (
              <div className="text-center space-y-2 py-8 px-3">
                <WifiOff className="h-7 w-7 mx-auto text-amber-600" />
                <p className="text-xs font-semibold text-[#141715]">
                  {lang === 'vi'
                    ? 'Không tải được ảnh VietQR'
                    : 'VietQR image unavailable'}
                </p>
                <p className="text-[11px] text-[#5F6662] leading-relaxed">
                  {lang === 'vi'
                    ? 'Vui lòng chuyển khoản thủ công bằng thông tin ngân hàng bên dưới.'
                    : 'Please transfer using the bank details below.'}
                </p>
              </div>
            )}
          </div>

          {/* Copyable Transfer Details */}
          <div className="rounded-2xl bg-[#F6F6F4] dark:bg-white/[0.04] border border-[#EAEBE8] dark:border-white/[0.07] divide-y divide-[#EAEBE8] dark:divide-white/[0.06] text-xs">
            <div className="flex items-center justify-between px-3.5 py-2.5 gap-2">
              <span className="text-[#5F6662] dark:text-[#9AA39E]">
                {lang === 'vi' ? 'Ngân hàng' : 'Bank'}
              </span>
              <span className="font-semibold text-[#141715] dark:text-[#EEF2F0]">
                {bankInfo ? `${bankInfo.name} (${bankInfo.shortName})` : bankBin}
              </span>
            </div>

            <div className="flex items-center justify-between px-3.5 py-2.5 gap-2">
              <span className="text-[#5F6662] dark:text-[#9AA39E]">
                {lang === 'vi' ? 'Chủ tài khoản' : 'Account name'}
              </span>
              <span className="font-semibold text-[#141715] dark:text-[#EEF2F0] truncate">
                {accountName}
              </span>
            </div>

            <div className="flex items-center justify-between px-3.5 py-2.5 gap-2">
              <span className="text-[#5F6662] dark:text-[#9AA39E]">
                {lang === 'vi' ? 'Số tài khoản' : 'Account no.'}
              </span>
              <button
                type="button"
                onClick={() => copyText('acct', accountNo)}
                className="inline-flex items-center gap-1.5 font-mono font-semibold text-[#141715] dark:text-[#EEF2F0] hover:text-[#1C4B38] dark:hover:text-[#6EE7B7] cursor-pointer"
              >
                <span>{accountNo}</span>
                {copiedKey === 'acct' ? (
                  <Check className="h-3.5 w-3.5 text-emerald-600" />
                ) : (
                  <Copy className="h-3 w-3 opacity-60" />
                )}
              </button>
            </div>

            <div className="flex items-center justify-between px-3.5 py-2.5 gap-2">
              <span className="text-[#5F6662] dark:text-[#9AA39E]">
                {lang === 'vi' ? 'Nội dung CK' : 'Transfer memo'}
              </span>
              <button
                type="button"
                onClick={() => copyText('memo', memo)}
                className="inline-flex items-center gap-1.5 font-mono font-semibold text-[#1C4B38] dark:text-[#6EE7B7] cursor-pointer"
              >
                <span className="truncate max-w-[180px]">{memo}</span>
                {copiedKey === 'memo' ? (
                  <Check className="h-3.5 w-3.5 text-emerald-600" />
                ) : (
                  <Copy className="h-3 w-3 opacity-70" />
                )}
              </button>
            </div>
          </div>
        </div>

        {/* Actions */}
        <div className="border-t border-[#EAEBE8] dark:border-white/[0.07] bg-[#FAFAF8] dark:bg-[#141816] px-5 py-4 grid grid-cols-2 gap-2 shrink-0">
          <button
            type="button"
            onClick={onCancel}
            className="min-h-[46px] rounded-xl bg-[#ECEEE9] hover:bg-[#DFE3DC] dark:bg-white/[0.08] dark:hover:bg-white/[0.12] text-[#141715] dark:text-[#EEF2F0] text-xs font-semibold transition-colors cursor-pointer"
          >
            {lang === 'vi' ? 'Quay lại' : 'Back'}
          </button>
          <button
            type="button"
            onClick={onConfirmPaid}
            className="min-h-[46px] rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] dark:hover:bg-[#348562] text-white text-xs sm:text-sm font-semibold inline-flex items-center justify-center gap-1.5 transition-all active:scale-[0.98] cursor-pointer"
          >
            <Check className="h-4 w-4" />
            <span>{lang === 'vi' ? 'Đã nhận tiền' : 'Payment received'}</span>
          </button>
        </div>
      </div>
    </div>
  );
};
