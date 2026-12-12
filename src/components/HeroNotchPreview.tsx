import { useEffect, useState } from 'react';
import { formatEthiopianDate, toEthiopian } from '../utils/ethiopianCalendar';

export function HeroNotchPreview() {
  const [now, setNow] = useState(() => new Date());

  useEffect(() => {
    const timer = window.setInterval(() => {
      setNow(new Date());
    }, 60_000);
    return () => window.clearInterval(timer);
  }, []);

  const ethDate = toEthiopian(now);
  const ethiopianLabel = formatEthiopianDate(ethDate, 'en');
  const gregorianLabel = now.toLocaleDateString('en-US', {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  });

  return (
    <div
      className="h-full min-h-[260px] rounded-[14px] border border-[var(--bd)] bg-[var(--cd)] flex flex-col justify-between overflow-hidden select-none"
      aria-label="Preview of the Nigat expanded desktop notch above a code editor"
    >
      {/* Top Inset Expanded #000000 Notch */}
      <div className="px-3 pt-2.5">
        <div className="rounded-xl bg-[#000000] px-3.5 py-2.5 text-[#F5F5F7]">
          <div className="flex flex-wrap items-center justify-between gap-2 pb-2 border-b border-[#2A2A2E] text-xs">
            <span className="font-medium truncate">{ethiopianLabel}</span>
            <span className="font-mono text-[10px] text-[#8E8E93] tabular-nums">{gregorianLabel}</span>
          </div>
          <div className="flex items-center justify-between gap-3 pt-2 text-[11px] font-mono">
            <div className="inline-flex items-center gap-1.5 text-[#F5F5F7] tabular-nums">
              <span className="w-1.5 h-1.5 rounded-full bg-[#1FA45B] shrink-0" aria-hidden="true" />
              <span>:3000</span>
            </div>
            <span className="text-[#FFB020] font-medium tabular-nums">Ctrl+Alt+N</span>
          </div>
        </div>
      </div>

      {/* Dimmed Flat Code Editor Placeholder Below Notch */}
      <div className="px-3.5 py-4 flex-1 flex flex-col justify-center gap-2.5" aria-hidden="true">
        <div className="flex items-center gap-1.5">
          <div className="h-1.5 w-[70px] rounded-full bg-[var(--bd)]" />
          <div className="h-1.5 w-[44px] rounded-full bg-[var(--bd)]" />
        </div>
        <div className="h-1.5 w-[46%] rounded-full bg-[#FFB020]/45" />
        <div className="h-1.5 w-[64%] rounded-full bg-[var(--bd)]" />
        <div className="h-1.5 w-[40%] rounded-full bg-[var(--gr)]/50" />
        <div className="h-1.5 w-[58%] rounded-full bg-[var(--bd)]" />
        <div className="flex items-center gap-1.5 pt-1">
          <div className="h-1.5 w-[52px] rounded-full bg-[var(--bd)]" />
          <div className="h-1.5 w-[28%] rounded-full bg-[var(--bd)]" />
        </div>
      </div>
    </div>
  );
}
