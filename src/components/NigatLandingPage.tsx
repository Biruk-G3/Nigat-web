import { useState } from 'react';
import { ArrowRight, Download, MonitorPlay } from 'lucide-react';
import { BrandMark } from './BrandMark';

export type AppRoute = '/' | '/simulator' | '/solution' | '/checklist' | '/admin';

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
}

const CAPABILITIES = [
  {
    number: '01.',
    title: 'Ethiopian Clock, Calendar & Holiday Countdowns',
    span: 'lg:col-span-7',
    summary:
      'Displays live Ethiopian and Gregorian dates side by side, including Pagume conversions, 12-hour, 24-hour, and Ethiopian time formats, and upcoming holiday countdowns for Genna, Timkat, Enkutatash, and Meskel.',
    detail: 'Instant Amharic (አማርኛ) and English toggle across the notch pill and expanded home view.',
  },
  {
    number: '02.',
    title: 'Localhost Port Watcher & Offline DevTools',
    span: 'lg:col-span-5',
    summary:
      'Inspect listening local ports such as :3000, :5173, :5000, and :5432 and terminate hung dev servers safely.',
    detail: 'Includes offline JWT header/payload inspection, JSON formatting, Base64, UUID v4 generation, and Unix timestamps.',
  },
  {
    number: '03.',
    title: 'QR Phone Remote & Screen-Share Privacy Shield',
    span: 'lg:col-span-5',
    summary:
      'Scan a local LAN QR code from your phone over Wi-Fi to control system volume, skip tracks, start Pomodoro timers, or trigger macros.',
    detail: 'Enable Privacy Shield before screen sharing to mask private notes and clipboard history in one click.',
  },
  {
    number: '04.',
    title: 'Power-Cut Alerts & Drag-and-Drop 27-Tool Dock',
    span: 'lg:col-span-7',
    summary:
      'Detects AC-to-battery transitions the moment power drops and swells the notch pill with live battery warnings before shutdown.',
    detail: 'Drag and drop to reorder all 27 panels across Setup and Settings so your Home screen launcher and bottom dock stay in sync.',
  },
] as const;

export function NigatLandingPage({
  onNavigate,
  onDownloadWindowsZip,
  releaseInfo,
  downloadNotice,
  onDismissDownloadNotice,
}: NigatLandingPageProps) {
  const [heroImgFailed, setHeroImgFailed] = useState(false);

  const releaseLabel = releaseInfo
    ? `${releaseInfo.fileName}${releaseInfo.version ? ` · ${releaseInfo.version}` : ''}${releaseInfo.fileSizeLabel ? ` · ${releaseInfo.fileSizeLabel}` : ''}`
    : 'Windows 10 & 11 (x64) · Portable ZIP';

  return (
    <div className="space-y-20 pb-8">
      {/* Hero Section */}
      <section className="space-y-8 pt-2">
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-10 items-stretch">
          <div className="lg:col-span-6 flex flex-col justify-between gap-8 py-2">
            <div className="space-y-5">
              <div className="text-xs font-medium text-[#8E8E93] tracking-wide">
                Windows 10 &amp; 11 · English &amp; አማርኛ · Portable ZIP
              </div>
              <h1
                style={{ fontSize: 'clamp(2.25rem, 4vw, 3.5rem)' }}
                className="font-bold tracking-tight leading-[1.08] text-[#F5F5F7] text-balance max-w-2xl"
              >
                The top-screen notch built for Ethiopian time and developer speed.
              </h1>
              <p className="text-[15px] leading-relaxed text-[#8E8E93] max-w-xl">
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
                  className="inline-flex items-center gap-2 px-5 py-3 rounded-lg bg-[#FFB020] text-[#0B0C0E] text-sm font-semibold hover:bg-[#FFB020]/90 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
                >
                  <Download className="w-4 h-4" />
                  <span>
                    {releaseInfo ? `Download Nigat (${releaseInfo.version})` : 'Download Windows ZIP'}
                  </span>
                </button>
                <button
                  type="button"
                  onClick={() => onNavigate('/simulator')}
                  className="inline-flex items-center gap-2 px-5 py-3 rounded-lg border border-white/15 bg-[#111317] text-[#F5F5F7] text-sm font-medium hover:border-white/35 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
                >
                  <MonitorPlay className="w-4 h-4 text-[#FFB020]" />
                  <span>Try Interactive Simulator</span>
                </button>
              </div>
              <div className="text-xs text-[#8E8E93] font-mono">{releaseLabel}</div>
            </div>
          </div>

          <div className="lg:col-span-6">
            <div className="relative h-full min-h-[280px] rounded-2xl border border-white/10 bg-[#111317] overflow-hidden">
              {!heroImgFailed ? (
                <img
                  src="/src/assets/images/hero_nigat_desktop_1796987052211.jpg"
                  alt="Nigat Windows desktop workspace featuring a top-edge amber notch bar on a dark monitor"
                  referrerPolicy="no-referrer"
                  onError={() => setHeroImgFailed(true)}
                  className="w-full h-full object-cover"
                />
              ) : (
                <div className="w-full h-full min-h-[280px] bg-gradient-to-br from-[#16191E] via-[#111317] to-[#0B0C0E] flex flex-col items-center justify-center gap-3 p-8 text-center">
                  <BrandMark size={40} />
                  <div className="text-sm font-semibold text-[#F5F5F7]">Nigat · ንጋት Desktop Workspace</div>
                  <div className="text-xs text-[#8E8E93] max-w-xs">
                    Hardware-inspired top notch for Ethiopian calendars, timers, port watching, and phone remote control.
                  </div>
                </div>
              )}
              <div className="pointer-events-none absolute inset-0 bg-gradient-to-t from-[#0B0C0E]/75 via-transparent to-transparent" />
              <div className="absolute bottom-4 left-5 right-5 flex items-center justify-between text-xs text-[#F5F5F7]/90">
                <span>Spring-animated notch pill · Ctrl+Alt+N</span>
                <span className="font-mono tabular-nums text-[#FFB020]">660 × 370 px</span>
              </div>
            </div>
          </div>
        </div>

        {/* Full-Width 4-Column Concrete Spec Strip */}
        <div className="grid grid-cols-2 lg:grid-cols-4 border border-white/10 rounded-xl bg-[#111317] divide-y lg:divide-y-0 lg:divide-x divide-white/10">
          <div className="p-5 space-y-1">
            <div className="text-2xl font-bold font-mono tabular-nums text-[#F5F5F7]">27</div>
            <div className="text-xs text-[#8E8E93]">Integrated notch panels &amp; developer tools</div>
          </div>
          <div className="p-5 space-y-1">
            <div className="text-2xl font-bold font-mono tabular-nums text-[#FFB020]">7 Days</div>
            <div className="text-xs text-[#8E8E93]">Zero-login full trial on first launch</div>
          </div>
          <div className="p-5 space-y-1">
            <div className="text-2xl font-bold font-mono tabular-nums text-[#1FA45B]">Free</div>
            <div className="text-xs text-[#8E8E93]">Ethiopian Clock &amp; Calendar remain free forever</div>
          </div>
          <div className="p-5 space-y-1">
            <div className="text-2xl font-bold font-mono tabular-nums text-[#F5F5F7]">LAN :48290</div>
            <div className="text-xs text-[#8E8E93]">Offline Wi-Fi QR phone remote with zero cloud lag</div>
          </div>
        </div>
      </section>

      {/* Capabilities Asymmetric Grid */}
      <section id="features" className="space-y-8 scroll-mt-20">
        <div className="space-y-2 max-w-2xl">
          <h2 className="text-2xl sm:text-3xl font-bold tracking-tight text-[#F5F5F7] text-balance">
            Built for daily workflows, power cuts, and local engineering
          </h2>
          <p className="text-[15px] text-[#8E8E93]">
            Every tool lives one hover or hotkey away at the top edge of your screen—never buried behind taskbar clutter.
          </p>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
          {CAPABILITIES.map((cap) => (
            <article
              key={cap.number}
              className={`${cap.span} rounded-xl border border-white/10 bg-[#111317] p-7 flex flex-col justify-between gap-5`}
            >
              <div className="space-y-3">
                <h3 className="text-lg font-semibold text-[#F5F5F7]">
                  <span className="font-mono tabular-nums text-[#FFB020] mr-2">{cap.number}</span>
                  {cap.title}
                </h3>
                <p className="text-sm leading-relaxed text-[#F5F5F7]/85">{cap.summary}</p>
              </div>
              <p className="text-xs leading-relaxed text-[#8E8E93] border-t border-white/10 pt-4">
                {cap.detail}
              </p>
            </article>
          ))}
        </div>
      </section>

      {/* Free Forever vs Pro Pricing & Trial */}
      <section id="pricing" className="space-y-8 scroll-mt-20">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <div className="space-y-2 max-w-2xl">
            <h2 className="text-2xl sm:text-3xl font-bold tracking-tight text-[#F5F5F7] text-balance">
              Start immediately, keep Ethiopian Clock &amp; Calendar free forever
            </h2>
            <p className="text-[15px] text-[#8E8E93]">
              No account or credit card required to install. Every new PC starts with a 7-day full Pro trial automatically.
            </p>
          </div>
          <button
            type="button"
            onClick={() => onNavigate('/simulator')}
            className="inline-flex items-center gap-1.5 text-sm font-medium text-[#FFB020] hover:underline whitespace-nowrap shrink-0 cursor-pointer"
          >
            <span>Test Free vs. Pro states in Simulator</span>
            <ArrowRight className="w-4 h-4" />
          </button>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-6 items-stretch">
          <div className="rounded-xl border border-white/10 bg-[#111317] p-7 flex flex-col justify-between gap-6">
            <div className="space-y-4">
              <div className="space-y-1">
                <div className="text-xs font-medium text-[#8E8E93]">Freemium Tier</div>
                <h3 className="text-xl font-bold text-[#F5F5F7]">Free Forever</h3>
              </div>
              <p className="text-sm text-[#8E8E93]">
                After your 7-day Pro trial finishes, Nigat cleanly stays useful with core Ethiopian timekeeping unlocked indefinitely.
              </p>
              <ul className="space-y-2.5 text-sm text-[#F5F5F7]/90 pt-2 border-t border-white/10">
                <li>Live collapsed notch clock (12h / 24h / Ethiopian Time)</li>
                <li>Dual Ethiopian &amp; Gregorian calendar with Pagume support</li>
                <li>Upcoming Ethiopian public &amp; cultural holiday countdowns</li>
                <li>Amharic (አማርኛ) and English bilingual interface</li>
              </ul>
            </div>
            <button
              type="button"
              onClick={onDownloadWindowsZip}
              className="w-full py-2.5 px-4 rounded-lg border border-white/15 bg-[#16191E] text-sm font-medium text-[#F5F5F7] hover:border-white/35 transition-colors whitespace-nowrap cursor-pointer"
            >
              Download Free Trial ZIP
            </button>
          </div>

          <div className="rounded-xl border border-[#FFB020]/50 bg-[#111317] p-7 flex flex-col justify-between gap-6">
            <div className="space-y-4">
              <div className="space-y-1">
                <div className="text-xs font-medium text-[#FFB020]">7 Days Free · Instant Cloud or Offline Key</div>
                <h3 className="text-xl font-bold text-[#F5F5F7]">Nigat Pro</h3>
              </div>
              <p className="text-sm text-[#8E8E93]">
                Full access to all 27 desktop panels, developer tools, phone remote control, and custom appearance themes.
              </p>
              <ul className="space-y-2.5 text-sm text-[#F5F5F7]/90 pt-2 border-t border-white/10">
                <li>QR Phone Remote over local Wi-Fi (works even if PC is on Ethernet)</li>
                <li>Localhost Port Watcher, Offline JWT/JSON/Base64/UUID tools &amp; Dev Macros</li>
                <li>Screen-Share Privacy Shield, Power-Cut Outage Alerts &amp; Focus Timers</li>
                <li>Instant activation by Device ID (@BirukGII) or offline signed key</li>
              </ul>
            </div>
            <button
              type="button"
              onClick={() => onNavigate('/simulator')}
              className="w-full py-2.5 px-4 rounded-lg bg-[#FFB020] text-[#0B0C0E] text-sm font-semibold hover:bg-[#FFB020]/90 transition-colors whitespace-nowrap cursor-pointer"
            >
              Preview All 27 Pro Panels
            </button>
          </div>
        </div>
      </section>

      {/* User Download & Install Guide */}
      <section id="download" className="rounded-xl border border-white/10 bg-[#111317] p-7 sm:p-9 space-y-6 scroll-mt-20">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="space-y-1.5 max-w-xl">
            <h2 className="text-xl sm:text-2xl font-bold tracking-tight text-[#F5F5F7]">
              Install Nigat on Windows 10 or 11
            </h2>
            <p className="text-sm text-[#8E8E93]">
              Self-contained portable release—runs directly without requiring .NET SDK or administrator privileges.
            </p>
          </div>
          <button
            type="button"
            onClick={onDownloadWindowsZip}
            className="inline-flex items-center gap-2 px-4 py-2.5 rounded-lg bg-[#FFB020] text-[#0B0C0E] text-xs font-semibold hover:bg-[#FFB020]/90 whitespace-nowrap shrink-0 cursor-pointer"
          >
            <Download className="w-3.5 h-3.5" />
            <span>{releaseInfo ? `Download ${releaseInfo.fileName}` : 'Download Windows ZIP'}</span>
          </button>
        </div>

        {downloadNotice && (
          <div className="rounded-lg border border-[#FFB020]/40 bg-[#FFB020]/10 px-4 py-3 text-xs text-[#F5F5F7] flex flex-wrap items-center justify-between gap-3">
            <span>{downloadNotice}</span>
            <div className="flex items-center gap-3 shrink-0">
              <button
                type="button"
                onClick={() => onNavigate('/admin')}
                className="font-semibold text-[#FFB020] hover:underline cursor-pointer"
              >
                Open /admin
              </button>
              <button
                type="button"
                onClick={onDismissDownloadNotice}
                className="text-[#8E8E93] hover:text-[#F5F5F7] cursor-pointer"
              >
                Dismiss
              </button>
            </div>
          </div>
        )}

        <div className="grid grid-cols-1 md:grid-cols-3 gap-6 pt-2 border-t border-white/10">
          <div className="space-y-1.5">
            <div className="text-xs font-mono text-[#FFB020]">01. Download ZIP</div>
            <div className="text-sm font-semibold text-[#F5F5F7]">Nigat-Portable-win-x64.zip</div>
            <p className="text-xs text-[#8E8E93] leading-relaxed">
              Save the packaged release ZIP containing the standalone Nigat application and optional installer helper.
            </p>
          </div>
          <div className="space-y-1.5">
            <div className="text-xs font-mono text-[#FFB020]">02. Extract Folder</div>
            <div className="text-sm font-semibold text-[#F5F5F7]">Right-click → Extract All</div>
            <p className="text-xs text-[#8E8E93] leading-relaxed">
              Unzip to any folder such as <span className="font-mono text-[#F5F5F7]">C:\Apps\Nigat</span> or run{' '}
              <span className="font-mono text-[#F5F5F7]">Install-Nigat.bat</span> to create a Start Menu shortcut.
            </p>
          </div>
          <div className="space-y-1.5">
            <div className="text-xs font-mono text-[#FFB020]">03. Double-Click Nigat.exe</div>
            <div className="text-sm font-semibold text-[#F5F5F7]">7-day Pro trial starts automatically</div>
            <p className="text-xs text-[#8E8E93] leading-relaxed">
              Choose English or አማርኛ in the 3-step setup wizard. If Windows SmartScreen warns on first run, click More info → Run anyway.
            </p>
          </div>
        </div>

        <div className="pt-2 border-t border-white/10 flex flex-wrap items-center justify-between gap-3 text-xs text-[#8E8E93]">
          <span>Looking for the C# / WPF source code or developer build script?</span>
          <button
            type="button"
            onClick={() => onNavigate('/solution')}
            className="inline-flex items-center gap-1.5 text-[#F5F5F7] hover:text-[#FFB020] font-medium whitespace-nowrap cursor-pointer"
          >
            <span>Open Developer Source &amp; Setup Script</span>
            <ArrowRight className="w-3.5 h-3.5" />
          </button>
        </div>
      </section>
    </div>
  );
}
