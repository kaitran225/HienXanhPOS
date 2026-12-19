import React, { useState } from 'react';
import { formatShortVND, formatVND } from '../utils/format';

export interface ChartDatum {
  label: string;
  value: number;
  orders: number;
}

interface RevenueChartProps {
  data: ChartDatum[];
  height?: number;
}

export const RevenueChart: React.FC<RevenueChartProps> = ({
  data,
  height = 176,
}) => {
  const [activeIndex, setActiveIndex] = useState<number>(
    Math.max(0, data.length - 1)
  );

  const maxVal = Math.max(...data.map((d) => d.value), 1);
  const current = data[activeIndex] ?? data[0];

  return (
    <div className="w-full">
      <div className="flex items-baseline justify-between gap-4 mb-3">
        <div className="flex items-center gap-2 text-xs text-[#5F6662] dark:text-[#9AA39E]">
          <span className="font-medium text-[#141715] dark:text-[#EEF2F0] font-mono tabular-nums">
            {current?.label}
          </span>
          <span aria-hidden="true">·</span>
          <span className="font-mono tabular-nums text-[#1C4B38] dark:text-[#6EE7B7] font-semibold">
            {current ? formatVND(current.value) : '0 đ'}
          </span>
          <span aria-hidden="true">·</span>
          <span className="tabular-nums">{current?.orders ?? 0} đơn</span>
        </div>
        <span className="text-[11px] text-[#5F6662] dark:text-[#9AA39E] hidden sm:inline">
          Chạm cột để xem chi tiết
        </span>
      </div>

      <div
        className="grid items-end gap-2 sm:gap-3 pt-2 border-b border-[#EAEBE8] dark:border-white/[0.08]"
        style={{
          gridTemplateColumns: `repeat(${data.length}, minmax(0, 1fr))`,
          height,
        }}
      >
        {data.map((point, index) => {
          const pct = Math.max(8, Math.round((point.value / maxVal) * 100));
          const isActive = index === activeIndex;
          return (
            <button
              key={point.label}
              type="button"
              onMouseEnter={() => setActiveIndex(index)}
              onFocus={() => setActiveIndex(index)}
              onClick={() => setActiveIndex(index)}
              className="group relative flex h-full flex-col items-center justify-end pb-0 focus:outline-none cursor-pointer"
              aria-label={`${point.label}: ${formatVND(point.value)}, ${point.orders} đơn`}
            >
              <span
                className={`mb-1.5 text-[10px] font-mono tabular-nums transition-opacity duration-150 ${
                  isActive
                    ? 'opacity-100 text-[#1C4B38] dark:text-[#6EE7B7] font-semibold'
                    : 'opacity-0 group-hover:opacity-100 text-[#5F6662] dark:text-[#9AA39E]'
                }`}
              >
                {formatShortVND(point.value)}
              </span>
              <div
                className={`w-full max-w-[38px] rounded-t-lg transition-all duration-200 ease-out ${
                  isActive
                    ? 'bg-[#1C4B38] dark:bg-[#3D9A72]'
                    : 'bg-[#E5E7E3] hover:bg-[#CFD4CE] dark:bg-white/[0.10] dark:hover:bg-white/[0.18]'
                }`}
                style={{ height: `${pct}%` }}
              />
            </button>
          );
        })}
      </div>

      <div
        className="grid gap-2 sm:gap-3 mt-2"
        style={{
          gridTemplateColumns: `repeat(${data.length}, minmax(0, 1fr))`,
        }}
      >
        {data.map((point, index) => (
          <div
            key={`${point.label}-lbl`}
            className={`text-center text-[11px] font-mono tabular-nums truncate ${
              index === activeIndex
                ? 'font-semibold text-[#141715] dark:text-[#EEF2F0]'
                : 'text-[#5F6662] dark:text-[#9AA39E]'
            }`}
          >
            {point.label}
          </div>
        ))}
      </div>
    </div>
  );
};
