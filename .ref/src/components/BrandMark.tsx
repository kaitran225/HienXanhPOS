import React from 'react';

interface BrandMarkProps {
  compact?: boolean;
}

export const BrandMark: React.FC<BrandMarkProps> = ({ compact = false }) => {
  return (
    <div className="flex items-center gap-2.5 shrink-0 select-none">
      <div className="flex h-8 w-8 items-center justify-center rounded-[10px] bg-[#1C4B38] dark:bg-[#3D9A72] text-white shrink-0">
        <svg
          width="17"
          height="17"
          viewBox="0 0 24 24"
          fill="none"
          aria-hidden="true"
        >
          <path
            d="M5.5 10.5H15.5V15C15.5 17.7614 13.2614 20 10.5 20C7.73858 20 5.5 17.7614 5.5 15V10.5Z"
            stroke="currentColor"
            strokeWidth="1.9"
            strokeLinejoin="round"
          />
          <path
            d="M15.5 12H17C18.3807 12 19.5 13.1193 19.5 14.5C19.5 15.8807 18.3807 17 17 17H15.5"
            stroke="currentColor"
            strokeWidth="1.9"
            strokeLinecap="round"
          />
          <path
            d="M10.5 7.5C10.5 5 12.2 3.5 14.8 3.5C14.8 6 13.2 7.5 10.5 7.5Z"
            fill="currentColor"
          />
        </svg>
      </div>
      {!compact && (
        <span className="text-[17px] font-bold tracking-[-0.02em] text-[#141715] dark:text-[#EEF2F0] whitespace-nowrap shrink-0">
          Hiên Xanh
        </span>
      )}
    </div>
  );
};
