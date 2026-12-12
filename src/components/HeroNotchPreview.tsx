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
      className="h-full min-h-[300px] rounded-2xl border border-white/10 bg-[#111317] flex flex-col overflow-hidden select-none"
      aria-label="Preview of the Nigat expanded desktop notch above a code editor"
    >
      {/* Top Window Chrome + Centered Expanded #000000 Notch */}
      <div className="px-4 sm:px-6 flex justify-center border-b border-white/10 pb-5 bg-[#111317]">
        <div className="w-full max-w-[520px] rounded-b-2xl border border-t-0 border-white/10 bg-[#000000] px-4 py-3 space-y-2.5">
          <div className="flex flex-wrap items-center justify-between gap-2 text-xs">
            <span className="font-semibold text-[#F5F5F7] truncate">{ethiopianLabel}</span>
            <span className="font-mono text-[#8E8E93] tabular-nums">{gregorianLabel}</span>
          </div>
          <div className="flex items-center justify-between gap-3 pt-2 border-t border-white/10 text-xs font-mono">
            <div className="inline-flex items-center gap-2 text-[#F5F5F7] tabular-nums">
              <span className="w-2 h-2 rounded-full bg-[#1FA45B] shrink-0" aria-hidden="true" />
              <span>:3000</span>
            </div>
            <span className="text-[#FFB020] font-semibold tabular-nums">Ctrl+Alt+N</span>
          </div>
        </div>
      </div>

      {/* Dimmed Flat Code Editor Placeholder Below Notch */}
      <div className="flex-1 p-5 sm:p-6 flex flex-col justify-between gap-4 bg-[#111317]" aria-hidden="true">
        <div className="flex items-center gap-2 pb-3 border-b border-white/10">
          <div className="h-2.5 w-20 rounded bg-white/10" />
          <div className="h-2.5 w-14 rounded bg-white/[0.04]" />
          <div className="h-2.5 w-16 rounded bg-white/[0.04]" />
        </div>

        <div className="space-y-3 font-mono">
          <div className="flex items-center gap-3">
            <div className="h-2 w-4 rounded bg-white/[0.06]" />
            <div className="h-2.5 w-24 rounded bg-[#FFB020]/20" />
            <div className="h-2.5 w-32 rounded bg-white/[0.07]" />
          </div>
          <div className="flex items-center gap-3">
            <div className="h-2 w-4 rounded bg-white/[0.06]" />
            <div className="h-2.5 w-8 rounded bg-transparent" />
            <div className="h-2.5 w-44 rounded bg-white/[0.06]" />
          </div>
          <div className="flex items-center gap-3">
            <div className="h-2 w-4 rounded bg-white/[0.06]" />
            <div className="h-2.5 w-8 rounded bg-transparent" />
            <div className="h-2.5 w-28 rounded bg-[#1FA45B]/20" />
            <div className="h-2.5 w-20 rounded bg-white/[0.05]" />
          </div>
          <div className="flex items-center gap-3">
            <div className="h-2 w-4 rounded bg-white/[0.06]" />
            <div className="h-2.5 w-8 rounded bg-transparent" />
            <div className="h-2.5 w-52 rounded bg-white/[0.05]" />
          </div>
          <div className="flex items-center gap-3">
            <div className="h-2 w-4 rounded bg-white/[0.06]" />
            <div className="h-2.5 w-16 rounded bg-white/[0.07]" />
          </div>
        </div>

        <div className="flex items-center justify-between pt-3 border-t border-white/10">
          <div className="h-2 w-24 rounded bg-white/[0.05]" />
          <div className="h-2 w-16 rounded bg-white/[0.05]" />
        </div>
      </div>
    </div>
  );
}
