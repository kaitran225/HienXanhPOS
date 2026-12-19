import React, { useState } from 'react';
import { Coffee } from 'lucide-react';
import { MenuItem } from '../types';

interface ProductThumbnailProps {
  item: MenuItem;
  className?: string;
  size?: 'sm' | 'md' | 'lg';
}

export const ProductThumbnail: React.FC<ProductThumbnailProps> = ({
  item,
  className = '',
  size = 'md',
}) => {
  const [imgError, setImgError] = useState(false);

  const showPhoto = Boolean(item.image) && !imgError;

  if (showPhoto) {
    return (
      <div
        className={`relative overflow-hidden bg-[#F4F4F2] dark:bg-[#1E2220] select-none ${className}`}
      >
        <img
          src={item.image}
          alt={item.name}
          referrerPolicy="no-referrer"
          onError={() => setImgError(true)}
          className="h-full w-full object-cover transition-transform duration-300 ease-out group-hover:scale-[1.03]"
          loading="lazy"
        />
        {!item.available && (
          <div className="absolute inset-0 flex items-center justify-center bg-black/45">
            <span className="text-xs font-medium tracking-wide text-white">
              Tạm hết
            </span>
          </div>
        )}
      </div>
    );
  }

  // Gallery monograph card for secondary menu items (minimalist tea/roaster tasting card aesthetic)
  const initials = item.code;
  return (
    <div
      className={`relative flex flex-col items-center justify-center overflow-hidden bg-[#F3F2EF] dark:bg-[#1C201D] select-none transition-colors ${className}`}
      style={{
        backgroundImage: `radial-gradient(circle at 50% 35%, ${item.toneAccent}14 0%, transparent 68%)`,
      }}
    >
      <div
        className="absolute inset-x-4 top-3 flex items-center justify-between text-[10px] font-mono tabular-nums tracking-wider opacity-60 text-[#141715] dark:text-[#EEF2F0]"
      >
        <span>{initials}</span>
        <span>{item.category === 'Bánh ngọt' ? 'BAKE' : 'BREW'}</span>
      </div>

      {size === 'sm' ? (
        <Coffee
          className="h-4 w-4 opacity-55"
          style={{ color: item.toneAccent }}
        />
      ) : (
        <div className="flex flex-col items-center text-center px-3">
          <div
            className="mb-2 h-8 w-8 rounded-full border flex items-center justify-center opacity-85"
            style={{
              borderColor: `${item.toneAccent}40`,
              backgroundColor: `${item.toneAccent}14`,
            }}
          >
            <Coffee className="h-3.5 w-3.5" style={{ color: item.toneAccent }} />
          </div>
          <span
            className={`font-editorial italic leading-tight text-[#141715]/80 dark:text-[#EEF2F0]/80 ${
              size === 'lg' ? 'text-xl' : 'text-[15px]'
            }`}
          >
            {item.englishName}
          </span>
        </div>
      )}

      {!item.available && (
        <div className="absolute inset-0 flex items-center justify-center bg-black/45">
          <span className="text-xs font-medium tracking-wide text-white">
            Tạm hết
          </span>
        </div>
      )}
    </div>
  );
};
