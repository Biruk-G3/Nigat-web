import { useState } from 'react';

interface BrandMarkProps {
  size?: number;
  className?: string;
}

/**
 * Nigat (ንጋት) Dawn Emblem:
 * Displays the high-resolution dawn application icon with glowing sun over the notch horizon.
 */
export function BrandMark({ size = 24, className = '' }: BrandMarkProps) {
  const [loadError, setLoadError] = useState(false);

  if (!loadError) {
    return (
      <img
        src="/app.png"
        alt="Nigat (Dawn) Icon"
        width={size}
        height={size}
        onError={() => setLoadError(true)}
        className={`rounded-md object-cover shadow-sm ring-1 ring-white/10 shrink-0 ${className}`}
      />
    );
  }

  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      className={className}
      aria-label="Nigat Dawn emblem"
    >
      <rect width="24" height="24" rx="5" fill="#1C1C1E" />
      <path d="M7 13.5A5 5 0 0 1 17 13.5H7Z" fill="#FFB020" />
      <rect x="3" y="13.5" width="18" height="4.5" rx="2.25" fill="#000000" />
      <rect
        x="3.5"
        y="14"
        width="17"
        height="3.5"
        rx="1.75"
        stroke="#F5F5F7"
        strokeOpacity="0.18"
        strokeWidth="0.75"
      />
    </svg>
  );
}
