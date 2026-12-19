import React, { useState } from 'react';
import { Download, Share, WifiOff, X } from 'lucide-react';
import { useOnlineStatus, usePWAInstall } from '../hooks/usePWAInstall';
import { useI18n } from '../i18n';

interface PWAInstallButtonProps {
  variant?: 'header' | 'card';
}

export const PWAInstallButton: React.FC<PWAInstallButtonProps> = ({ variant = 'header' }) => {
  const { lang } = useI18n();
  const { isInstallable, isInstalled, isIOS, install } = usePWAInstall();
  const [showIOSGuide, setShowIOSGuide] = useState(false);

  if (isInstalled) {
    if (variant === 'card') {
      return (
        <div className="rounded-3xl bg-emerald-50/70 dark:bg-emerald-500/10 border border-emerald-200/80 dark:border-emerald-500/25 p-5 flex items-center justify-between gap-3">
          <div>
            <h2 className="text-sm font-semibold text-emerald-900 dark:text-emerald-200">
              {lang === 'vi' ? 'Đã cài đặt ứng dụng' : 'App installed'}
            </h2>
            <p className="text-xs text-emerald-800/80 dark:text-emerald-300/80 mt-0.5">
              {lang === 'vi'
                ? 'Hiên Xanh POS đang chạy ở chế độ ứng dụng độc lập.'
                : 'Hiên Xanh POS is running in standalone app mode.'}
            </p>
          </div>
        </div>
      );
    }
    return null;
  }

  const handleClick = () => {
    if (isInstallable) {
      install().catch(() => undefined);
    } else if (isIOS) {
      setShowIOSGuide(true);
    } else if (variant === 'card') {
      setShowIOSGuide(true);
    }
  };

  if (!isInstallable && !isIOS && variant === 'header') {
    return null;
  }

  return (
    <>
      {variant === 'card' ? (
        <div className="rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.07] p-5 flex items-center justify-between gap-3">
          <div className="min-w-0">
            <h2 className="text-sm font-semibold text-[#141715] dark:text-[#EEF2F0]">
              {lang === 'vi' ? 'Cài đặt ứng dụng POS' : 'Install POS App'}
            </h2>
            <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-0.5">
              {lang === 'vi'
                ? 'Thêm vào màn hình chính iPad / điện thoại để dùng toàn màn hình và ngoại tuyến.'
                : 'Add to your iPad or phone home screen for full-screen offline use.'}
            </p>
          </div>
          <button
            type="button"
            onClick={handleClick}
            className="min-h-[40px] px-4 rounded-xl bg-[#1C4B38] hover:bg-[#153A2B] dark:bg-[#3D9A72] text-white text-xs font-semibold inline-flex items-center gap-1.5 whitespace-nowrap shrink-0 cursor-pointer"
          >
            <Download className="h-3.5 w-3.5" />
            <span>{lang === 'vi' ? 'Cài đặt' : 'Install'}</span>
          </button>
        </div>
      ) : (
        <button
          type="button"
          onClick={handleClick}
          className="h-10 px-3 rounded-xl bg-[#EEF3EF] hover:bg-[#E1EAE3] dark:bg-[#1C4B38]/35 dark:hover:bg-[#1C4B38]/50 border border-[#1C4B38]/20 dark:border-[#3D9A72]/30 text-[#1C4B38] dark:text-[#6EE7B7] text-xs font-semibold inline-flex items-center gap-1.5 whitespace-nowrap cursor-pointer transition-colors"
          aria-label={lang === 'vi' ? 'Cài đặt ứng dụng' : 'Install app'}
        >
          <Download className="h-3.5 w-3.5" />
          <span className="hidden sm:inline">{lang === 'vi' ? 'Cài App' : 'Install'}</span>
        </button>
      )}

      {showIOSGuide && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-[2px] p-4 animate-backdrop-enter"
          onClick={() => setShowIOSGuide(false)}
          role="dialog"
          aria-modal="true"
        >
          <div
            className="w-full max-w-sm rounded-3xl bg-white dark:bg-[#171B18] border border-black/[0.06] dark:border-white/[0.08] p-6 shadow-2xl space-y-4 animate-modal-enter"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="flex items-start justify-between gap-3">
              <div>
                <h3 className="text-base font-bold text-[#141715] dark:text-[#EEF2F0]">
                  {lang === 'vi'
                    ? 'Cài Hiên Xanh lên màn hình chính'
                    : 'Install Hiên Xanh on Home Screen'}
                </h3>
                <p className="text-xs text-[#5F6662] dark:text-[#9AA39E] mt-1">
                  {isIOS
                    ? lang === 'vi'
                      ? 'Hướng dẫn cho iPad / iPhone (Safari):'
                      : 'Safari instructions for iPad / iPhone:'
                    : lang === 'vi'
                    ? 'Dùng menu trình duyệt để cài đặt ứng dụng:'
                    : 'Use your browser menu to install:'}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setShowIOSGuide(false)}
                className="h-8 w-8 flex items-center justify-center rounded-full text-[#5F6662] hover:bg-black/[0.05] dark:hover:bg-white/[0.08] cursor-pointer"
              >
                <X className="h-4 w-4" />
              </button>
            </div>

            {isIOS ? (
              <ol className="space-y-2.5 text-sm text-[#141715] dark:text-[#EEF2F0]">
                <li className="flex items-center gap-2.5">
                  <span className="h-6 w-6 rounded-full bg-[#EEF3EF] dark:bg-[#1C4B38]/35 text-[#1C4B38] dark:text-[#6EE7B7] font-mono text-xs font-bold flex items-center justify-center shrink-0">
                    1
                  </span>
                  <span className="flex items-center gap-1.5 flex-wrap">
                    {lang === 'vi' ? 'Chạm nút Chia sẻ' : 'Tap the Share button'}
                    <Share className="h-3.5 w-3.5 text-[#1C4B38] dark:text-[#6EE7B7]" />
                  </span>
                </li>
                <li className="flex items-center gap-2.5">
                  <span className="h-6 w-6 rounded-full bg-[#EEF3EF] dark:bg-[#1C4B38]/35 text-[#1C4B38] dark:text-[#6EE7B7] font-mono text-xs font-bold flex items-center justify-center shrink-0">
                    2
                  </span>
                  <span>
                    {lang === 'vi'
                      ? 'Chọn "Thêm vào Màn hình chính"'
                      : 'Choose "Add to Home Screen"'}
                  </span>
                </li>
              </ol>
            ) : (
              <p className="text-sm text-[#141715] dark:text-[#EEF2F0]">
                {lang === 'vi'
                  ? 'Mở Chrome hoặc Edge, chạm biểu tượng cài đặt trên thanh địa chỉ hoặc menu ⋮ → "Cài đặt Hiên Xanh POS".'
                  : 'Open Chrome or Edge and tap the install icon in the address bar or menu ⋮ → "Install Hiên Xanh POS".'}
              </p>
            )}

            <button
              type="button"
              onClick={() => setShowIOSGuide(false)}
              className="w-full min-h-[42px] rounded-xl bg-[#141715] dark:bg-[#EEF2F0] text-white dark:text-[#0E110F] text-xs font-semibold cursor-pointer"
            >
              {lang === 'vi' ? 'Đã hiểu' : 'Got it'}
            </button>
          </div>
        </div>
      )}
    </>
  );
};

export const OfflineIndicator: React.FC = () => {
  const { lang } = useI18n();
  const isOnline = useOnlineStatus();

  if (isOnline) return null;

  return (
    <div className="fixed bottom-20 lg:bottom-5 left-4 z-50 flex items-center gap-2 rounded-xl bg-amber-600 px-3.5 py-2 text-xs font-semibold text-white shadow-lg animate-toast-enter">
      <WifiOff className="h-3.5 w-3.5 shrink-0" />
      <span>
        {lang === 'vi'
          ? 'Ngoại tuyến — đang dùng dữ liệu lưu cục bộ'
          : 'Offline — using locally cached data'}
      </span>
    </div>
  );
};
