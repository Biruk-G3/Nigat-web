import { useMemo, useRef, useState } from 'react';
import { ArrowRight, BatteryMedium, Clock, Copy, Check, Download, MonitorPlay } from 'lucide-react';
import { formatEthiopianDate, getUpcomingHoliday, toEthiopian } from '../utils/ethiopianCalendar';
import { HeroNotchPreview } from './HeroNotchPreview';
import { HeroParticles } from './HeroParticles';

export type AppRoute = '/' | '/simulator' | '/solution' | '/checklist' | '/admin' | '/privacy' | '/terms';

export interface ReleaseInfo {
  version: string;
  downloadUrl: string;
  fileName: string;
  fileSizeLabel?: string;
}

interface NigatLandingPageProps {
  onNavigate: (route: AppRoute, hash?: string) => void;
  onDownloadWindowsZip: () => void;
  releaseInfo: ReleaseInfo | null;
  downloadNotice: string | null;
  onDismissDownloadNotice: () => void;
  theme: 'dark' | 'light';
}

type ToolTabKey = 0 | 1 | 2 | 3;
type PlanKey = 'm' | 'y' | 'l';
type PaymentMethodKey = 't' | 'c';

interface DevPortRow {
  port: string;
  processName: string;
}

const TOOL_TABS: Array<{
  key: ToolTabKey;
  number: string;
  label: string;
  windowTitle: string;
  description: string;
}> = [
  {
    key: 0,
    number: '01',
    label: 'Ethiopian clock, calendar, countdowns',
    windowTitle: 'nigat · clock',
    description:
      'Live Ethiopian and Gregorian dates, Pagume conversions, 12h, 24h, and Ethiopian time, with countdowns to Genna, Timkat, Enkutatash, and Meskel.',
  },
  {
    key: 1,
    number: '02',
    label: 'Port watcher and offline DevTools',
    windowTitle: 'nigat · ports',
    description:
      'Inspect listening ports and stop hung dev servers safely. Offline JWT, JSON, Base64, UUID v4, and Unix timestamp tools.',
  },
  {
    key: 2,
    number: '03',
    label: 'QR phone remote and Privacy Shield',
    windowTitle: 'nigat · remote',
    description:
      'Scan a LAN QR code to control volume, skip tracks, start Pomodoro timers, or trigger macros. Privacy Shield masks notes and clipboard history before you share your screen.',
  },
  {
    key: 3,
    number: '04',
    label: 'Power-cut alerts and 27-tool dock',
    windowTitle: 'nigat · power',
    description:
      'Detects AC-to-battery transitions and swells the notch with live battery warnings. Drag and drop to reorder all 27 panels.',
  },
];

const DEMO_PORTS: DevPortRow[] = [
  { port: ':3000', processName: 'node' },
  { port: ':5173', processName: 'vite' },
  { port: ':5432', processName: 'postgres' },
];

const QR_MATRIX_CELLS = Array.from({ length: 49 }, (_, idx) => Boolean((idx * 7 + (idx % 5)) % 3));

const PLANS: Array<{
  key: PlanKey;
  title: string;
  price: string;
  unit: string;
  amountText: string;
  sublabel: string;
  badge?: string;
}> = [
  {
    key: 'm',
    title: 'Monthly',
    price: '299',
    unit: 'ETB/mo',
    amountText: '299 ETB',
    sublabel: 'Renew when you like',
  },
  {
    key: 'y',
    title: 'Yearly',
    price: '2,999',
    unit: 'ETB/yr',
    amountText: '2,999 ETB',
    sublabel: 'Save 589 ETB vs monthly',
    badge: 'Best value',
  },
  {
    key: 'l',
    title: 'Lifetime',
    price: '4,999',
    unit: 'ETB',
    amountText: '4,999 ETB',
    sublabel: 'Pay once, keep forever',
  },
];

const PAYMENT_METHODS: Record<
  PaymentMethodKey,
  { name: string; fieldLabel: string; value: string }
> = {
  t: { name: 'Telebirr', fieldLabel: 'Phone number', value: '0921926998' },
  c: { name: 'CBE', fieldLabel: 'Account number', value: '1000367098426' },
};

export function NigatLandingPage({
  onNavigate,
  onDownloadWindowsZip,
  releaseInfo,
  downloadNotice,
  onDismissDownloadNotice,
  theme,
}: NigatLandingPageProps) {
  const heroRef = useRef<HTMLElement>(null);
  const [activeTool, setActiveTool] = useState<ToolTabKey>(0);
  const [stoppedPorts, setStoppedPorts] = useState<Record<string, boolean>>({});
  const [selectedPlan, setSelectedPlan] = useState<PlanKey>('y');
  const [paymentMethod, setPaymentMethod] = useState<PaymentMethodKey>('t');
  const [showPaymentDetails, setShowPaymentDetails] = useState(false);
  const [copyState, setCopyState] = useState<'idle' | 'copied' | 'fallback'>('idle');

  const releaseLabel = releaseInfo
    ? `${releaseInfo.fileName}${releaseInfo.version ? ` · ${releaseInfo.version}` : ''}${releaseInfo.fileSizeLabel ? ` · ${releaseInfo.fileSizeLabel}` : ''}`
    : 'Windows 10 & 11 (x64) · Portable ZIP';

  const { todayEthLabel, nextHolidays } = useMemo(() => {
    const now = new Date();
    const todayStart = new Date(now.getFullYear(), now.getMonth(), now.getDate());
    const ethLabel = formatEthiopianDate(toEthiopian(now), 'en');

    const upcoming: Array<{ name: string; daysAway: number }> = [];
    const first = getUpcomingHoliday(todayStart);
    if (first) {
      const diffDays = Math.max(
        0,
        Math.round((first.gregorianDate.getTime() - todayStart.getTime()) / 86_400_000)
      );
      upcoming.push({ name: first.nameEn, daysAway: diffDays });

      const afterFirst = new Date(first.gregorianDate.getTime() + 86_400_000);
      const second = getUpcomingHoliday(afterFirst);
      if (second) {
        const diffDays2 = Math.max(
          0,
          Math.round((second.gregorianDate.getTime() - todayStart.getTime()) / 86_400_000)
        );
        upcoming.push({ name: second.nameEn, daysAway: diffDays2 });
      }
    }

    return { todayEthLabel: ethLabel, nextHolidays: upcoming };
  }, []);

  const currentTool = TOOL_TABS[activeTool];
  const currentPlan = PLANS.find((p) => p.key === selectedPlan) ?? PLANS[1];
  const currentMethod = PAYMENT_METHODS[paymentMethod];

  const handleTogglePort = (port: string) => {
    setStoppedPorts((prev) => ({ ...prev, [port]: !prev[port] }));
  };

  const handleCopyPaymentValue = async () => {
    try {
      await navigator.clipboard.writeText(currentMethod.value);
      setCopyState('copied');
    } catch {
      setCopyState('fallback');
    }
    window.setTimeout(() => setCopyState('idle'), 1500);
  };

  return (
    <div className="space-y-16 pb-8">
      {/* Hero Section with Mouse-Reactive Particle Canvas (Hero Only) */}
      <section ref={heroRef} className="relative overflow-hidden -mx-6 px-6 pt-3 pb-4">
        <HeroParticles containerRef={heroRef} theme={theme} />

        <div className="relative z-10 space-y-8">
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-8 lg:gap-10 items-stretch">
            <div className="lg:col-span-6 flex flex-col justify-between gap-7 py-1">
              <div className="space-y-4">
                <div className="text-xs font-medium text-[var(--mu)] tracking-wide">
                  Windows 10 and 11 · English and አማርኛ · Portable ZIP
                </div>
                <h1
                  style={{ fontSize: 'clamp(2.125rem, 4vw, 3.35rem)' }}
                  className="font-bold tracking-tight leading-[1.08] text-[var(--tx)] text-balance max-w-2xl"
                >
                  The notch your Windows desktop was missing
                </h1>
                <p className="text-[15px] leading-relaxed text-[var(--mu)] max-w-xl">
                  Nigat (ንጋት) tucks an interactive command pill at the top of your Windows display.
                  Check Ethiopian and Gregorian dates at a glance, watch local dev ports, inspect
                  JWTs offline, and control your PC from your phone over Wi-Fi.
                </p>
              </div>

              <div className="space-y-3">
                <div className="flex flex-wrap items-center gap-3">
                  <button
                    type="button"
                    onClick={onDownloadWindowsZip}
                    className="inline-flex items-center gap-2 px-5 py-3 rounded-lg bg-[#FFB020] text-[#1A1100] text-sm font-semibold hover:bg-[#FFB020]/90 transition-colors whitespace-nowrap shrink-0 cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020]"
                  >
                    <Download className="w-4 h-4" />
                    <span>
                      {releaseInfo ? `Download Nigat (${releaseInfo.version})` : 'Download Windows ZIP'}
                    </span>
                  </button>
                  <button
                    type="button"
                    onClick={() => onNavigate('/simulator')}
                    className="inline-flex items-center gap-2 px-5 py-3 rounded-lg border border-[var(--bd)] bg-[var(--cd)] text-[var(--tx)] text-sm font-medium hover:border-[#FFB020]/60 transition-colors whitespace-nowrap shrink-0 cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020]"
                  >
                    <MonitorPlay className="w-4 h-4 text-[var(--at)]" />
                    <span>Try Interactive Simulator</span>
                  </button>
                </div>
                <div className="text-xs text-[var(--mu)] font-mono">7-day full trial · {releaseLabel}</div>
              </div>
            </div>

            <div className="lg:col-span-6">
              <HeroNotchPreview />
            </div>
          </div>

          {/* Full-Width 4-Column Hairline Spec Strip */}
          <div className="grid grid-cols-2 lg:grid-cols-4 gap-px bg-[var(--bd)] border border-[var(--bd)] rounded-xl overflow-hidden">
            <div className="bg-[var(--cd)] p-5 space-y-1">
              <div className="text-2xl font-bold font-mono tabular-nums text-[var(--tx)]">27</div>
              <div className="text-xs text-[var(--mu)]">Notch panels and developer tools</div>
            </div>
            <div className="bg-[var(--cd)] p-5 space-y-1">
              <div className="text-2xl font-bold font-mono tabular-nums text-[var(--tx)]">7 days</div>
              <div className="text-xs text-[var(--mu)]">Full Pro trial, no account needed</div>
            </div>
            <div className="bg-[var(--cd)] p-5 space-y-1">
              <div className="text-2xl font-bold font-mono tabular-nums text-[var(--tx)]">Free clock</div>
              <div className="text-xs text-[var(--mu)]">Ethiopian Clock and Calendar, free forever</div>
            </div>
            <div className="bg-[var(--cd)] p-5 space-y-1">
              <div className="text-2xl font-bold font-mono tabular-nums text-[var(--tx)]">Wi-Fi remote</div>
              <div className="text-xs text-[var(--mu)]">Control your PC from your phone, no cloud</div>
            </div>
          </div>
        </div>
      </section>

      {/* Interactive Tool Explorer */}
      <section id="features" className="border-t border-[var(--bd)] pt-12 space-y-6 scroll-mt-20">
        <div className="space-y-1.5 max-w-2xl">
          <h2 className="text-2xl sm:text-3xl font-bold tracking-tight text-[var(--tx)] text-balance">
            Built for daily workflows, power cuts, and local engineering
          </h2>
          <p className="text-sm sm:text-[15px] text-[var(--mu)]">
            Every tool lives one hover or hotkey away at the top edge of your screen. Pick one and watch it run.
          </p>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 items-start">
          <div role="tablist" aria-label="Nigat tools" className="lg:col-span-5 grid gap-2.5 content-start">
            {TOOL_TABS.map((tab) => {
              const selected = activeTool === tab.key;
              return (
                <button
                  key={tab.key}
                  type="button"
                  role="tab"
                  aria-selected={selected}
                  onClick={() => setActiveTool(tab.key)}
                  className={`w-full text-left px-4 py-3 rounded-[10px] border border-[var(--bd)] bg-[var(--cd)] text-sm text-[var(--tx)] transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020] ${
                    selected ? 'outline-2 outline-[#FFB020] -outline-offset-1' : 'hover:border-[#FFB020]/50'
                  }`}
                >
                  <span className="font-mono tabular-nums text-[var(--at)] mr-2.5">{tab.number}</span>
                  <span>{tab.label}</span>
                </button>
              );
            })}
          </div>

          <div className="lg:col-span-7 space-y-3" role="tabpanel" aria-label={currentTool.label}>
            <div className="rounded-[10px] border border-[var(--bd)] bg-[var(--cb)] overflow-hidden min-h-[180px] flex flex-col">
              <div className="flex items-center justify-between gap-2 px-3 py-2 border-b border-[var(--bd)]">
                <div className="flex items-center gap-1.5">
                  <span className="w-2 h-2 rounded-full bg-[#E5484D]" aria-hidden="true" />
                  <span className="w-2 h-2 rounded-full bg-[#FFB020]" aria-hidden="true" />
                  <span className="w-2 h-2 rounded-full bg-[#1FA45B]" aria-hidden="true" />
                  <span className="font-mono text-xs text-[var(--mu)] ml-1.5">{currentTool.windowTitle}</span>
                </div>
                {activeTool === 1 && Object.values(stoppedPorts).some(Boolean) && (
                  <button
                    type="button"
                    onClick={() => setStoppedPorts({})}
                    className="text-[11px] font-mono text-[var(--at)] hover:underline cursor-pointer"
                  >
                    Restart all
                  </button>
                )}
              </div>

              <div className="p-4 font-mono text-[13px] leading-[1.7] text-[var(--tx)] flex-1">
                {activeTool === 0 && (
                  <div className="space-y-0.5">
                    <div className="text-[var(--mu)]">$ nigat date</div>
                    <div>{todayEthLabel}</div>
                    <div className="text-[var(--mu)] pt-1">$ nigat next</div>
                    {nextHolidays.map((h) => (
                      <div key={h.name}>
                        <span className="text-[var(--at)]">{h.name}</span> in {h.daysAway}{' '}
                        {h.daysAway === 1 ? 'day' : 'days'}
                      </div>
                    ))}
                  </div>
                )}

                {activeTool === 1 && (
                  <div className="space-y-1.5">
                    <div className="text-[var(--mu)]">$ nigat ports</div>
                    {DEMO_PORTS.map((row) => {
                      const stopped = Boolean(stoppedPorts[row.port]);
                      return (
                        <div
                          key={row.port}
                          className={`flex items-center justify-between gap-3 transition-opacity ${
                            stopped ? 'opacity-45' : ''
                          }`}
                        >
                          <span className="tabular-nums">
                            {row.port} {row.processName}
                          </span>
                          <button
                            type="button"
                            onClick={() => handleTogglePort(row.port)}
                            className="px-2.5 py-0.5 rounded-md border border-[var(--bd)] bg-[var(--cd)] text-[11px] text-[var(--tx)] hover:border-[#FFB020]/60 transition-colors cursor-pointer"
                          >
                            {stopped ? 'stopped' : 'Kill'}
                          </button>
                        </div>
                      );
                    })}
                    <div className="text-[var(--mu)] pt-1">jwt · json · base64 · uuid · unix</div>
                  </div>
                )}

                {activeTool === 2 && (
                  <div className="flex flex-wrap items-center gap-4">
                    <div
                      className="grid grid-cols-7 gap-[2px] p-1.5 border border-[var(--bd)] rounded-md shrink-0"
                      aria-label="LAN QR pairing code matrix"
                    >
                      {QR_MATRIX_CELLS.map((filled, idx) => (
                        <span
                          key={idx}
                          className={`w-2 h-2 block ${filled ? 'bg-[var(--tx)]' : 'bg-transparent'}`}
                        />
                      ))}
                    </div>
                    <div className="space-y-0.5">
                      <div className="text-[var(--mu)]">scan on your Wi-Fi</div>
                      <div className="tabular-nums">192.168.1.14:48290</div>
                      <div className="text-[var(--gr)]">connected</div>
                    </div>
                  </div>
                )}

                {activeTool === 3 && (
                  <div className="space-y-2.5">
                    <div className="rounded-[14px] bg-[#000000] px-3.5 py-2.5 text-[#F5F5F7] flex items-center gap-3 font-sans">
                      <BatteryMedium className="w-[18px] h-[18px] text-[#FFB020] shrink-0" aria-hidden="true" />
                      <div>
                        <div className="text-xs font-medium">Power cut detected</div>
                        <div className="text-[11px] text-[#A1A1A8]">On battery · 82%</div>
                      </div>
                    </div>
                    <div className="text-[var(--mu)] text-xs">The notch swells the moment AC drops.</div>
                  </div>
                )}
              </div>
            </div>

            <p className="text-[13px] leading-relaxed text-[var(--mu)]">{currentTool.description}</p>
          </div>
        </div>
      </section>

      {/* Interactive Pricing & Payment Section */}
      <section id="pricing" className="border-t border-[var(--bd)] pt-12 space-y-5 scroll-mt-20">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div className="space-y-1.5 max-w-2xl">
            <h2 className="text-2xl sm:text-3xl font-bold tracking-tight text-[var(--tx)] text-balance">
              Try free for 7 days, then pick a plan
            </h2>
            <p className="text-sm sm:text-[15px] text-[var(--mu)]">
              No account or credit card required to install. Ethiopian Clock and Calendar stay free after the trial.
            </p>
          </div>
          <button
            type="button"
            onClick={() => onNavigate('/simulator')}
            className="inline-flex items-center gap-1.5 text-sm font-medium text-[var(--at)] hover:underline whitespace-nowrap shrink-0 cursor-pointer"
          >
            <span>Test Free vs. Pro states in Simulator</span>
            <ArrowRight className="w-4 h-4" />
          </button>
        </div>

        <div className="flex items-center gap-2.5 rounded-[10px] border border-[#FFB020] px-3.5 py-2.5 text-[13px] text-[var(--tx)]">
          <Clock className="w-[18px] h-[18px] text-[var(--at)] shrink-0" aria-hidden="true" />
          <span>Every new PC starts with a 7-day full Pro trial. No account, no card.</span>
        </div>

        {/* Plan Selector */}
        <div role="radiogroup" aria-label="Plan" className="grid grid-cols-1 sm:grid-cols-3 gap-3">
          {PLANS.map((plan) => {
            const active = selectedPlan === plan.key;
            return (
              <button
                key={plan.key}
                type="button"
                role="radio"
                aria-checked={active}
                onClick={() => setSelectedPlan(plan.key)}
                className={`text-left rounded-[10px] border border-[var(--bd)] bg-[var(--cd)] p-4 transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020] ${
                  active ? 'outline-2 outline-[#FFB020] -outline-offset-1' : 'hover:border-[#FFB020]/50'
                }`}
              >
                <div className="flex items-center justify-between gap-2">
                  <span className="text-[13px] text-[var(--mu)]">{plan.title}</span>
                  {plan.badge && (
                    <span className="text-[11px] font-medium px-2 py-0.5 rounded-lg bg-[#FFB020] text-[#1A1100]">
                      {plan.badge}
                    </span>
                  )}
                </div>
                <div className="font-mono text-2xl font-semibold tabular-nums text-[var(--tx)] mt-2 mb-0.5">
                  {plan.price}
                  <span className="text-xs font-normal text-[var(--mu)]"> {plan.unit}</span>
                </div>
                <div className={`text-xs ${plan.key === 'y' ? 'text-[var(--at)]' : 'text-[var(--mu)]'}`}>
                  {plan.sublabel}
                </div>
              </button>
            );
          })}
        </div>

        <p className="text-xs text-[var(--mu)]">
          All plans unlock all 27 panels, DevTools, phone remote, and themes. Lifetime pays for itself after about 17 months of monthly.
        </p>

        {/* Payment Methods & Details */}
        <div className="space-y-3">
          <div role="radiogroup" aria-label="Payment method" className="flex flex-wrap gap-2">
            {(['t', 'c'] as PaymentMethodKey[]).map((key) => {
              const active = paymentMethod === key;
              return (
                <button
                  key={key}
                  type="button"
                  role="radio"
                  aria-checked={active}
                  onClick={() => {
                    setPaymentMethod(key);
                    setCopyState('idle');
                  }}
                  className={`px-3.5 py-2 rounded-[10px] border border-[var(--bd)] bg-[var(--cd)] text-[13px] text-[var(--tx)] transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020] ${
                    active ? 'outline-2 outline-[#FFB020] -outline-offset-1' : 'hover:border-[#FFB020]/50'
                  }`}
                >
                  {PAYMENT_METHODS[key].name}
                </button>
              );
            })}
            <div
              aria-disabled="true"
              className="px-3.5 py-2 rounded-[10px] border border-dashed border-[var(--bd)] text-[13px] text-[var(--mu)]"
            >
              Chapa <span className="text-xs">· coming soon</span>
            </div>
          </div>

          <div className="rounded-[10px] border border-[var(--bd)] bg-[var(--cd)] p-4 text-[var(--tx)] space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-3">
              <div className="text-[13px]">
                Send <span className="font-mono font-semibold text-[var(--at)]">{currentPlan.amountText}</span> by{' '}
                <span>{currentMethod.name}</span>
              </div>
              <button
                type="button"
                onClick={() => setShowPaymentDetails((prev) => !prev)}
                aria-expanded={showPaymentDetails}
                className="px-3 py-1.5 rounded-[10px] border border-[var(--bd)] bg-[var(--cb)] text-xs text-[var(--tx)] hover:border-[#FFB020]/60 transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020]"
              >
                {showPaymentDetails ? 'Hide payment details' : 'Show payment details'}
              </button>
            </div>

            {showPaymentDetails && (
              <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-[var(--bd)] bg-[var(--cb)] px-3 py-2">
                <span className="text-xs text-[var(--mu)]">{currentMethod.fieldLabel}</span>
                <div className="flex items-center gap-2.5">
                  <span className="font-mono text-sm tabular-nums text-[var(--tx)]">{currentMethod.value}</span>
                  <button
                    type="button"
                    onClick={handleCopyPaymentValue}
                    className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md border border-[var(--bd)] bg-[var(--cd)] text-xs text-[var(--tx)] hover:border-[#FFB020]/60 transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020]"
                  >
                    {copyState === 'copied' ? (
                      <>
                        <Check className="w-3 h-3 text-[var(--gr)]" />
                        <span>Copied</span>
                      </>
                    ) : copyState === 'fallback' ? (
                      <span>Select to copy</span>
                    ) : (
                      <>
                        <Copy className="w-3 h-3" />
                        <span>Copy</span>
                      </>
                    )}
                  </button>
                </div>
              </div>
            )}

            <ol className="text-xs text-[var(--mu)] pl-4 list-decimal space-y-1 leading-relaxed">
              <li>Send the amount above.</li>
              <li>
                Send your receipt screenshot and Device ID to{' '}
                <span className="text-[var(--at)] font-medium">@BirukGII</span> on Telegram.
              </li>
              <li>Pro activates on your device.</li>
            </ol>
          </div>
        </div>
      </section>

      {/* User Download & Install Guide (Preserved) */}
      <section
        id="download"
        className="rounded-xl border border-[var(--bd)] bg-[var(--cd)] p-7 sm:p-9 space-y-6 scroll-mt-20"
      >
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="space-y-1.5 max-w-xl">
            <h2 className="text-xl sm:text-2xl font-bold tracking-tight text-[var(--tx)]">
              Install Nigat on Windows 10 or 11
            </h2>
            <p className="text-sm text-[var(--mu)]">
              Self-contained portable release—runs directly without requiring .NET SDK or administrator privileges.
            </p>
          </div>
          <button
            type="button"
            onClick={onDownloadWindowsZip}
            className="inline-flex items-center gap-2 px-4 py-2.5 rounded-lg bg-[#FFB020] text-[#1A1100] text-xs font-semibold hover:bg-[#FFB020]/90 whitespace-nowrap shrink-0 cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020]"
          >
            <Download className="w-3.5 h-3.5" />
            <span>{releaseInfo ? `Download ${releaseInfo.fileName}` : 'Download Windows ZIP'}</span>
          </button>
        </div>

        {downloadNotice && (
          <div className="rounded-lg border border-[#FFB020]/50 bg-[#FFB020]/10 px-4 py-3 text-xs text-[var(--tx)] flex flex-wrap items-center justify-between gap-3">
            <span>{downloadNotice}</span>
            <div className="flex items-center gap-3 shrink-0">
              <button
                type="button"
                onClick={() => onNavigate('/admin')}
                className="font-semibold text-[var(--at)] hover:underline cursor-pointer"
              >
                Open /admin
              </button>
              <button
                type="button"
                onClick={onDismissDownloadNotice}
                className="text-[var(--mu)] hover:text-[var(--tx)] cursor-pointer"
              >
                Dismiss
              </button>
            </div>
          </div>
        )}

        <div className="grid grid-cols-1 md:grid-cols-3 gap-6 pt-2 border-t border-[var(--bd)]">
          <div className="space-y-1.5">
            <div className="text-xs font-mono text-[var(--at)]">01. Download ZIP</div>
            <div className="text-sm font-semibold text-[var(--tx)]">Nigat-Portable-win-x64.zip</div>
            <p className="text-xs text-[var(--mu)] leading-relaxed">
              Save the packaged release ZIP containing the standalone Nigat application and optional installer helper.
            </p>
          </div>
          <div className="space-y-1.5">
            <div className="text-xs font-mono text-[var(--at)]">02. Extract Folder</div>
            <div className="text-sm font-semibold text-[var(--tx)]">Right-click → Extract All</div>
            <p className="text-xs text-[var(--mu)] leading-relaxed">
              Unzip to any folder such as <span className="font-mono text-[var(--tx)]">C:\Apps\Nigat</span> or run{' '}
              <span className="font-mono text-[var(--tx)]">Install-Nigat.bat</span> to create a Start Menu shortcut.
            </p>
          </div>
          <div className="space-y-1.5">
            <div className="text-xs font-mono text-[var(--at)]">03. Double-Click Nigat.exe</div>
            <div className="text-sm font-semibold text-[var(--tx)]">7-day Pro trial starts automatically</div>
            <p className="text-xs text-[var(--mu)] leading-relaxed">
              Choose English or አማርኛ in the 3-step setup wizard. If Windows SmartScreen warns on first run, click More info → Run anyway.
            </p>
          </div>
        </div>

        <div className="pt-2 border-t border-[var(--bd)] flex flex-wrap items-center justify-between gap-3 text-xs text-[var(--mu)]">
          <span>Want to test the notch, Ethiopian calendar, and 27 panels in your browser first?</span>
          <button
            type="button"
            onClick={() => onNavigate('/simulator')}
            className="inline-flex items-center gap-1.5 text-[var(--tx)] hover:text-[var(--at)] font-medium whitespace-nowrap cursor-pointer"
          >
            <span>Open Interactive Simulator</span>
            <ArrowRight className="w-3.5 h-3.5" />
          </button>
        </div>
      </section>
    </div>
  );
}
