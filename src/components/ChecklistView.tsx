import { useState } from 'react';
import { Check, Copy, Terminal } from 'lucide-react';

interface ChecklistItem {
  id: string;
  title: string;
  detail: string;
}

const PHASE_9_CHECKS: ChecklistItem[] = [
  {
    id: 'trial-freemium',
    title: 'Zero-login 7-day trial + Freemium fallback on expiration',
    detail: 'Home Clock, Ethiopian Calendar, License sync, and Notes Export stay unlocked forever; Pro panels show upgrade prompt.',
  },
  {
    id: 'admin-sync',
    title: 'Admin Dashboard grants, revokes & 72h offline Grace window',
    detail: 'Admin tab controls Firestore subscriptions/{deviceId} while CloudSyncService syncs silently in DPAPI storage.',
  },
  {
    id: 'phone-remote',
    title: 'QR-code LAN Wi-Fi Phone Remote works with zero admin privileges',
    detail: 'PhoneRemoteServer binds user-space TCP port 48290 with QR pairing token, rotating 6-digit PIN, and 5-attempt lockout.',
  },
  {
    id: 'dev-power-pack',
    title: 'Developer Power-Pack: Ports, Dev Tools, Privacy Shield & Macros',
    detail: 'Localhost port watcher + PID killer, offline JWT/JSON/Base64/UUID/Timestamp tools, header privacy shield, and workspace macros.',
  },
  {
    id: 'tests',
    title: 'Unit tests pass TrialAndLicenseTests, DevToolsAndRemoteTests & core suites',
    detail: 'dotnet test verifies expiring P-256 keys, 72h grace, Freemium gating, QR matrix generation, JWT/JSON/Base64/UUID, and macros.',
  },
];

const DELIVERY_PHASES = [
  { phase: 'Phase 1', name: 'Skeleton (Solution, PerMonitorV2, Topmost Non-Activating Pill)', status: 'Approved' },
  { phase: 'Phase 2', name: 'Interaction (Spring animation, click-through, idle CPU, fullscreen step-aside)', status: 'Approved' },
  { phase: 'Phase 3', name: 'Localization + Ethiopian Calendar Service, Embedded Font & Unit Tests', status: 'Approved' },
  { phase: 'Phase 4', name: 'Panel Framework + Home + Timers (Pomodoro) + Notes', status: 'Approved' },
  { phase: 'Phase 5', name: 'Music (GSMTC + System Volume) + Power-Cut & Battery Alerts', status: 'Approved' },
  { phase: 'Phase 6', name: 'System Tray, Settings Window, Startup Registry, Global Hotkey & Onboarding', status: 'Approved' },
  { phase: 'Phase 7', name: '7-Day Trial, Offline ECDSA P-256 Licensing & Private Issuer Tool', status: 'Approved' },
  { phase: 'Phase 8', name: 'Standalone Single-File Nigat.exe & Universal PC Installer', status: 'Approved' },
  { phase: 'Phase 9', name: 'Cloud Subscription Admin, QR Phone Remote & Developer Power-Pack', status: 'Ready' },
];

export function ChecklistView() {
  const [checkedIds, setCheckedIds] = useState<Record<string, boolean>>({});
  const [copiedCmd, setCopiedCmd] = useState(false);
  const [copiedExeCmd, setCopiedExeCmd] = useState(false);

  const toggleCheck = (id: string) => {
    setCheckedIds((prev) => ({ ...prev, [id]: !prev[id] }));
  };

  const runCommand = 'cd nigat-wpf && dotnet test && dotnet run --project Nigat.App.csproj';
  const buildExeCommand = 'cd nigat-wpf && build-exe.cmd';

  const handleCopyCommand = async () => {
    try {
      await navigator.clipboard.writeText(runCommand);
      setCopiedCmd(true);
      setTimeout(() => setCopiedCmd(false), 1500);
    } catch {
      setCopiedCmd(false);
    }
  };

  const handleCopyExeCommand = async () => {
    try {
      await navigator.clipboard.writeText(buildExeCommand);
      setCopiedExeCmd(true);
      setTimeout(() => setCopiedExeCmd(false), 1500);
    } catch {
      setCopiedExeCmd(false);
    }
  };

  const completedCount = Object.values(checkedIds).filter(Boolean).length;

  return (
    <div className="space-y-6">
      <div className="border border-white/10 rounded-xl bg-[#111317] p-5 space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h2 className="text-sm font-semibold text-[#F5F5F7]">Build Standalone .exe for Any New Windows PC</h2>
            <p className="text-xs text-[#8E8E93] mt-1">
              Download <span className="text-[#F5F5F7]">nigat-setup.ps1</span> above, run it, then double-click or run <span className="font-mono text-[#FFB020]">build-exe.cmd</span> to output a self-contained <span className="font-mono text-[#F5F5F7]">dist\Nigat-Portable-win-x64\Nigat.exe</span>.
            </p>
          </div>
          <div className="flex flex-wrap items-center gap-2">
            <button
              type="button"
              onClick={handleCopyExeCommand}
              className="inline-flex items-center gap-2 px-3 py-2 rounded-lg border border-[#FFB020]/50 bg-[#16191E] text-xs font-mono text-[#FFB020] hover:border-[#FFB020] transition-colors whitespace-nowrap shrink-0 cursor-pointer"
            >
              <Terminal className="w-3.5 h-3.5" />
              <span>{buildExeCommand}</span>
              {copiedExeCmd ? <Check className="w-3.5 h-3.5 text-[#1FA45B]" /> : <Copy className="w-3.5 h-3.5" />}
            </button>
            <button
              type="button"
              onClick={handleCopyCommand}
              className="inline-flex items-center gap-2 px-3 py-2 rounded-lg border border-white/10 bg-[#16191E] text-xs font-mono text-[#F5F5F7] hover:border-white/25 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
            >
              <Terminal className="w-3.5 h-3.5 text-[#8E8E93]" />
              <span>{runCommand}</span>
              {copiedCmd ? <Check className="w-3.5 h-3.5 text-[#1FA45B]" /> : <Copy className="w-3.5 h-3.5 text-[#8E8E93]" />}
            </button>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
        <div className="lg:col-span-7 border border-white/10 rounded-xl bg-[#111317] p-5 space-y-4">
          <div className="flex items-center justify-between">
            <h2 className="text-sm font-semibold text-[#F5F5F7]">Phase 9 Verification Checklist</h2>
            <span className="text-xs font-mono tabular-nums text-[#8E8E93]">
              {completedCount}/{PHASE_9_CHECKS.length} verified
            </span>
          </div>

          <div className="divide-y divide-white/10">
            {PHASE_9_CHECKS.map((item) => {
              const checked = !!checkedIds[item.id];
              return (
                <button
                  key={item.id}
                  type="button"
                  onClick={() => toggleCheck(item.id)}
                  className="w-full py-3.5 flex items-start gap-3 text-left hover:bg-white/[0.02] transition-colors cursor-pointer"
                >
                  <span
                    className={`mt-0.5 w-4 h-4 rounded border flex items-center justify-center shrink-0 transition-colors ${
                      checked ? 'bg-[#1FA45B] border-[#1FA45B] text-white' : 'border-white/25 bg-transparent'
                    }`}
                  >
                    {checked && <Check className="w-3 h-3" />}
                  </span>
                  <div className="min-w-0">
                    <div className={`text-xs font-medium ${checked ? 'text-[#8E8E93] line-through' : 'text-[#F5F5F7]'}`}>
                      {item.title}
                    </div>
                    <div className="text-xs text-[#8E8E93] mt-0.5">{item.detail}</div>
                  </div>
                </button>
              );
            })}
          </div>
        </div>

        <div className="lg:col-span-5 border border-white/10 rounded-xl bg-[#111317] p-5 space-y-4">
          <div>
            <h2 className="text-sm font-semibold text-[#F5F5F7]">Delivery Roadmap</h2>
            <p className="text-xs text-[#8E8E93] mt-1">All Windows WPF &amp; Cloud Subscription phases ready for build.</p>
          </div>

          <div className="divide-y divide-white/10">
            {DELIVERY_PHASES.map((row) => (
              <div key={row.phase} className="py-2.5 flex items-baseline justify-between gap-4">
                <div className="min-w-0">
                  <span className="text-xs font-mono text-[#FFB020]">{row.phase}</span>
                  <span className="mx-2 text-xs text-[#8E8E93]">·</span>
                  <span className="text-xs text-[#F5F5F7]">{row.name}</span>
                </div>
                <span className="text-[11px] text-[#8E8E93] whitespace-nowrap shrink-0">{row.status}</span>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}
