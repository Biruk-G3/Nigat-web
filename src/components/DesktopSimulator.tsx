import { useEffect, useMemo, useRef, useState } from 'react';
import {
  Activity,
  ArrowDown,
  ArrowUp,
  BarChart3,
  Calendar,
  Check,
  Clipboard as ClipboardIcon,
  Clock,
  CloudSun,
  Code2,
  Copy,
  Download,
  FileImage,
  FileText,
  FolderOpen,
  Globe,
  GripVertical,
  Headphones,
  Home,
  KeyRound,
  Keyboard,
  Layers,
  Link2,
  Lock,
  Maximize2,
  MessageSquare,
  Minimize2,
  Monitor,
  Music2,
  Network,
  NotebookPen,
  Palette,
  Pause,
  Play,
  RefreshCw,
  Scissors,
  Settings,
  Shield,
  Sliders,
  Smartphone,
  Smile,
  Terminal,
  Trash2,
  Volume2,
  X,
  Zap,
} from 'lucide-react';
import QRCode from 'qrcode';
import {
  AppLanguage,
  EthiopianTimeMode,
  formatEthiopianDate,
  formatTime,
  getUpcomingHoliday,
  toEthiopian,
} from '../utils/ethiopianCalendar';
import { BrandMark } from './BrandMark';
import { PhoneRemotePreview, type SimMacro } from './PhoneRemotePreview';

type PanelId =
  | 'home'
  | 'music'
  | 'volume'
  | 'calendar'
  | 'clipboard'
  | 'downloads'
  | 'controls'
  | 'shelf'
  | 'converter'
  | 'timers'
  | 'stats'
  | 'screentime'
  | 'weather'
  | 'links'
  | 'emoji'
  | 'color'
  | 'message'
  | 'sounds'
  | 'snippets'
  | 'scratchpad'
  | 'notes'
  | 'power'
  | 'remote'
  | 'ports'
  | 'devtools'
  | 'macros'
  | 'license';

type AmbientSoundId =
  | 'none'
  | 'rain'
  | 'forest'
  | 'coffee'
  | 'office'
  | 'lofi'
  | 'fireworks'
  | 'whispers'
  | 'waves';
type PomodoroPhase = 'focus' | 'shortBreak' | 'longBreak';
type TrialSimMode = 'trial_day1' | 'trial_day6' | 'expired' | 'licensed';
type DownloadsViewMode = 'list' | 'compact' | 'grid';
type DownloadsSortMode = 'newest' | 'name';
type NigatThemeId = 'obsidian-gold' | 'emerald' | 'sapphire' | 'crimson' | 'mocha';

interface NigatTheme {
  id: NigatThemeId;
  name: string;
  pillBg: string;
  panelBg: string;
  cardBg: string;
  dockBg: string;
  accent: string;
  textPrimary: string;
  textMuted: string;
}

const NIGAT_THEMES: NigatTheme[] = [
  { id: 'obsidian-gold', name: 'Obsidian Gold', pillBg: '#0A0B0E', panelBg: '#1C1C1E', cardBg: '#14161B', dockBg: '#121418', accent: '#FFB020', textPrimary: '#F5F5F7', textMuted: '#8E8E93' },
  { id: 'emerald', name: 'Abyssinian Emerald', pillBg: '#060D0A', panelBg: '#13211B', cardBg: '#0D1914', dockBg: '#0A1410', accent: '#22C55E', textPrimary: '#ECFDF5', textMuted: '#7DA694' },
  { id: 'sapphire', name: 'Midnight Sapphire', pillBg: '#070A12', panelBg: '#161E2E', cardBg: '#0F1522', dockBg: '#0C111C', accent: '#38BDF8', textPrimary: '#F0F9FF', textMuted: '#8496B0' },
  { id: 'crimson', name: 'Axum Crimson', pillBg: '#0E0709', panelBg: '#231519', cardBg: '#180F12', dockBg: '#140B0E', accent: '#FB7185', textPrimary: '#FFF1F2', textMuted: '#A68890' },
  { id: 'mocha', name: 'Teff Mocha', pillBg: '#0E0A08', panelBg: '#241C17', cardBg: '#19130F', dockBg: '#140F0C', accent: '#F59E0B', textPrimary: '#FEF3C7', textMuted: '#A89588' },
];

const DEMO_SAMPLE_KEY = 'NIGAT-ABEB-E202-6PRO-K9X4-CRC1';

const ALL_PANEL_IDS: PanelId[] = [
  'home',
  'music',
  'volume',
  'calendar',
  'clipboard',
  'downloads',
  'controls',
  'shelf',
  'converter',
  'timers',
  'stats',
  'screentime',
  'weather',
  'links',
  'emoji',
  'color',
  'message',
  'sounds',
  'snippets',
  'scratchpad',
  'notes',
  'power',
  'remote',
  'ports',
  'devtools',
  'macros',
  'license',
];

const FREE_PANEL_IDS = new Set<PanelId>(['home', 'calendar', 'license']);

const PANEL_META: Record<
  PanelId,
  { label: string; labelAm: string; tileBg: string; tileFg: string; Icon: typeof Home }
> = {
  home: { label: 'Home', labelAm: 'መነሻ', tileBg: 'bg-amber-500/20', tileFg: 'text-[#FFB020]', Icon: Home },
  music: { label: 'Now Playing', labelAm: 'ሙዚቃ', tileBg: 'bg-rose-500/20', tileFg: 'text-rose-400', Icon: Music2 },
  volume: { label: 'Volume', labelAm: 'ድምጽ', tileBg: 'bg-emerald-500/20', tileFg: 'text-emerald-400', Icon: Volume2 },
  calendar: { label: 'Calendar', labelAm: 'ቀን መቁጠሪያ', tileBg: 'bg-red-500/20', tileFg: 'text-red-400', Icon: Calendar },
  clipboard: { label: 'Clipboard', labelAm: 'ቅንጥብ ሰሌዳ', tileBg: 'bg-sky-500/20', tileFg: 'text-sky-400', Icon: ClipboardIcon },
  downloads: { label: 'Downloads', labelAm: 'የወረዱ', tileBg: 'bg-blue-500/20', tileFg: 'text-blue-400', Icon: Download },
  controls: { label: 'Controls', labelAm: 'መቆጣጠሪያ', tileBg: 'bg-slate-400/20', tileFg: 'text-slate-300', Icon: Sliders },
  shelf: { label: 'Shelf', labelAm: 'መደርደሪያ', tileBg: 'bg-indigo-500/20', tileFg: 'text-indigo-400', Icon: FolderOpen },
  converter: { label: 'Converter', labelAm: 'ቀያሪ', tileBg: 'bg-purple-500/20', tileFg: 'text-purple-400', Icon: FileImage },
  timers: { label: 'Timers', labelAm: 'ሰዓት', tileBg: 'bg-orange-500/20', tileFg: 'text-orange-400', Icon: Clock },
  stats: { label: 'Telemetry', labelAm: 'ስርዓት', tileBg: 'bg-cyan-500/20', tileFg: 'text-cyan-400', Icon: BarChart3 },
  screentime: { label: 'Screen Time', labelAm: 'የማያ ሰዓት', tileBg: 'bg-violet-500/20', tileFg: 'text-violet-400', Icon: Activity },
  weather: { label: 'Weather', labelAm: 'አየር', tileBg: 'bg-sky-400/20', tileFg: 'text-sky-300', Icon: CloudSun },
  links: { label: 'Links', labelAm: 'አገናኞች', tileBg: 'bg-teal-500/20', tileFg: 'text-teal-400', Icon: Link2 },
  emoji: { label: 'Emoji', labelAm: 'ኢሞጂ', tileBg: 'bg-yellow-500/20', tileFg: 'text-yellow-400', Icon: Smile },
  color: { label: 'Color', labelAm: 'ቀለም', tileBg: 'bg-fuchsia-500/20', tileFg: 'text-fuchsia-400', Icon: Palette },
  message: { label: 'Message', labelAm: 'መልዕክት', tileBg: 'bg-amber-400/20', tileFg: 'text-amber-300', Icon: MessageSquare },
  sounds: { label: 'Sounds', labelAm: 'ድምፆች', tileBg: 'bg-green-500/20', tileFg: 'text-green-400', Icon: Headphones },
  snippets: { label: 'Snippets', labelAm: 'ቅንጭብ', tileBg: 'bg-lime-500/20', tileFg: 'text-lime-400', Icon: Scissors },
  scratchpad: { label: 'Scratchpad', labelAm: 'መሞከሪያ', tileBg: 'bg-pink-500/20', tileFg: 'text-pink-400', Icon: NotebookPen },
  notes: { label: 'Notes', labelAm: 'ማስታወሻ', tileBg: 'bg-yellow-500/20', tileFg: 'text-yellow-300', Icon: FileText },
  power: { label: 'Power', labelAm: 'ኃይል', tileBg: 'bg-emerald-500/20', tileFg: 'text-emerald-400', Icon: Zap },
  remote: { label: 'Remote', labelAm: 'ስልክ ሪሞት', tileBg: 'bg-emerald-500/20', tileFg: 'text-emerald-400', Icon: Smartphone },
  ports: { label: 'Ports', labelAm: 'ፖርቶች', tileBg: 'bg-cyan-500/20', tileFg: 'text-cyan-400', Icon: Network },
  devtools: { label: 'Dev Tools', labelAm: 'መሳሪያዎች', tileBg: 'bg-violet-500/20', tileFg: 'text-violet-400', Icon: Code2 },
  macros: { label: 'Macros', labelAm: 'ማክሮዎች', tileBg: 'bg-amber-500/20', tileFg: 'text-[#FFB020]', Icon: Terminal },
  license: { label: 'License', labelAm: 'ፈቃድ', tileBg: 'bg-yellow-500/20', tileFg: 'text-yellow-400', Icon: KeyRound },
};

const CORE_PANEL_IDS: PanelId[] = [
  'home',
  'calendar',
  'timers',
  'music',
  'notes',
  'power',
  'remote',
  'ports',
  'devtools',
  'macros',
  'license',
];

interface SimTrack {
  title: string;
  artist: string;
  album: string;
  durationSec: number;
}

const SIM_PLAYLIST: SimTrack[] = [
  { title: 'Tezeta (Memories)', artist: 'Mulatu Astatke', album: 'Ethio Jazz', durationSec: 254 },
  { title: 'Tizita', artist: 'Aster Aweke', album: 'Aster', durationSec: 298 },
  { title: 'Addis Dawn Lo-Fi', artist: 'Nigat Studio Sessions', album: 'Focus Beats', durationSec: 185 },
];

interface DisplayProfile {
  id: string;
  label: string;
  widthPx: number;
  heightPx: number;
  scalePercent: number;
}

const DISPLAY_PROFILES: DisplayProfile[] = [
  { id: '1080p', label: '1920×1080 · 100%', widthPx: 1920, heightPx: 1080, scalePercent: 100 },
  { id: '1440p', label: '2560×1440 · 125%', widthPx: 2560, heightPx: 1440, scalePercent: 125 },
  { id: '4k', label: '3840×2160 · 150%', widthPx: 3840, heightPx: 2160, scalePercent: 150 },
  { id: '768p', label: '1366×768 · 100%', widthPx: 1366, heightPx: 768, scalePercent: 100 },
];

const EXPANDED_W = 660;
const EXPANDED_H = 370;
const COLLAPSED_W = 128;
const COLLAPSED_H = 28;
const COLLAPSED_R = 14;
const EXPANDED_R = 22;
const HOST_W = 700;
const HOST_H = 420;

interface SpringChannel {
  current: number;
  target: number;
  velocity: number;
  stiffness: number;
  damping: number;
  epsilon: number;
  settled: boolean;
}

function stepChannel(ch: SpringChannel, elapsed: number): boolean {
  if (ch.settled) return false;
  let remaining = Math.min(elapsed, 0.05);
  const maxDt = 1 / 120;
  while (remaining > 1e-6) {
    const dt = Math.min(remaining, maxDt);
    const accel = -ch.stiffness * (ch.current - ch.target) - ch.damping * ch.velocity;
    ch.velocity += accel * dt;
    ch.current += ch.velocity * dt;
    remaining -= dt;
  }
  if (Math.abs(ch.target - ch.current) <= ch.epsilon && Math.abs(ch.velocity) <= ch.epsilon) {
    ch.current = ch.target;
    ch.velocity = 0;
    ch.settled = true;
    return false;
  }
  return true;
}

function formatTimerSeconds(totalSec: number): string {
  const clamped = Math.max(0, Math.floor(totalSec));
  const hrs = Math.floor(clamped / 3600);
  const mins = Math.floor((clamped % 3600) / 60);
  const secs = clamped % 60;
  return hrs > 0
    ? `${hrs}:${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`
    : `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
}

export function DesktopSimulator() {
  const [selectedProfile, setSelectedProfile] = useState<DisplayProfile>(DISPLAY_PROFILES[0]);
  const [showAltTab, setShowAltTab] = useState(false);
  const [isFullscreenApp, setIsFullscreenApp] = useState(false);
  const [terminalCommand, setTerminalCommand] = useState('dotnet test; dotnet run --project Nigat.App.csproj');
  const [terminalFocused, setTerminalFocused] = useState(true);
  const [isExpanded, setIsExpanded] = useState(false);
  const [isRenderLoopActive, setIsRenderLoopActive] = useState(false);
  const [activePanel, setActivePanel] = useState<PanelId>('home');
  const [pillVisual, setPillVisual] = useState({
    width: COLLAPSED_W,
    height: COLLAPSED_H,
    radius: COLLAPSED_R,
    reveal: 0,
  });

  // Localization & clock
  const [language, setLanguage] = useState<AppLanguage>('en');
  const [showEthiopianDatePrimary, setShowEthiopianDatePrimary] = useState(true);
  const [timeMode, setTimeMode] = useState<EthiopianTimeMode>('EthiopianTime');
  const [nowTick, setNowTick] = useState<Date>(() => new Date());

  // Settings & Licensing
  const [panelOrder, setPanelOrder] = useState<PanelId[]>(ALL_PANEL_IDS);
  const [enabledPanels, setEnabledPanels] = useState<PanelId[]>(ALL_PANEL_IDS);
  const [hoverDelayMs, setHoverDelayMs] = useState(250);
  const [targetMonitor, setTargetMonitor] = useState<'auto' | 'DISPLAY1' | 'DISPLAY2'>('auto');
  const [globalHotkey, setGlobalHotkey] = useState('Ctrl+Alt+N');
  const [startupWithWindows, setStartupWithWindows] = useState(false);
  const [licenseKeyStub, setLicenseKeyStub] = useState('');
  const [trialMode, setTrialMode] = useState<TrialSimMode>('trial_day1');
  const [licensedBuyer, setLicensedBuyer] = useState<string>('Abebe Bikila');
  const [licenseFeedback, setLicenseFeedback] = useState<string>('');
  const [isNotchPaused, setIsNotchPaused] = useState(false);
  const [trayMenuOpen, setTrayMenuOpen] = useState(false);
  const [settingsOpen, setSettingsOpen] = useState(false);
  const [settingsTab, setSettingsTab] = useState<'general' | 'panels' | 'behavior' | 'license'>('general');
  const [settingsSavedFlash, setSettingsSavedFlash] = useState(false);
  const [firstLaunchOpen, setFirstLaunchOpen] = useState(false);
  const [setupStep, setSetupStep] = useState<1 | 2 | 3>(1);
  const [themeId, setThemeId] = useState<NigatThemeId>('obsidian-gold');
  const [themeBarOpen, setThemeBarOpen] = useState(false);
  const [draggedPanelId, setDraggedPanelId] = useState<PanelId | null>(null);
  const [dropTarget, setDropTarget] = useState<{ id: PanelId; pos: 'before' | 'after' } | null>(null);

  // Simultaneous Timers (Pomodoro + Countdown + Stopwatch run independently)
  const [pomoPhase, setPomoPhase] = useState<PomodoroPhase>('focus');
  const [taskName, setTaskName] = useState('');
  const [pomoSec, setPomoSec] = useState(25 * 60);
  const [pomoRunning, setPomoRunning] = useState(false);
  const [countdownMinutes, setCountdownMinutes] = useState(10);
  const [countdownSec, setCountdownSec] = useState(10 * 60);
  const [countdownRunning, setCountdownRunning] = useState(false);
  const [stopwatchSeconds, setStopwatchSeconds] = useState(0);
  const [stopwatchRunning, setStopwatchRunning] = useState(false);
  const [alertBanner, setAlertBanner] = useState<{ text: string; color: string } | null>(null);

  // Music & Volume Mixer
  const [trackIdx, setTrackIdx] = useState(0);
  const [isMusicPlaying, setIsMusicPlaying] = useState(true);
  const [trackPosSec, setTrackPosSec] = useState(68);
  const [eqFrame, setEqFrame] = useState(0);
  const [volumePercent, setVolumePercent] = useState(75);
  const [isMuted, setIsMuted] = useState(false);
  const [micMuted, setMicMuted] = useState(false);
  const [appVolumes, setAppVolumes] = useState([
    { id: 'spotify', name: 'Spotify', vol: 82, muted: false },
    { id: 'chrome', name: 'Google Chrome', vol: 65, muted: false },
    { id: 'teams', name: 'Microsoft Teams', vol: 90, muted: false },
  ]);

  // Power & Telemetry
  const [isOnAc, setIsOnAc] = useState(true);
  const [batteryPercent, setBatteryPercent] = useState(86);
  const [powerCutAlertEnabled, setPowerCutAlertEnabled] = useState(true);
  const [lowThreshold, setLowThreshold] = useState(20);
  const [criticalThreshold, setCriticalThreshold] = useState(10);
  const lowAlertLatchedRef = useRef(false);
  const critAlertLatchedRef = useRef(false);
  const [cpuPercent, setCpuPercent] = useState(18);
  const [ramUsedGb, setRamUsedGb] = useState(9);
  const [netDownKbps, setNetDownKbps] = useState(412.5);
  const [netUpKbps, setNetUpKbps] = useState(48.2);

  // Sounds + Sleep Fade Timer
  const [activeSound, setActiveSound] = useState<AmbientSoundId>('none');
  const [soundVolume, setSoundVolume] = useState(60);
  const [fadeMinutes, setFadeMinutes] = useState(0);
  const audioCtxRef = useRef<AudioContext | null>(null);
  const audioGainRef = useRef<GainNode | null>(null);
  const audioStopRef = useRef<(() => void) | null>(null);

  // Interactive Numa workspace state in simulator
  const [reminders, setReminders] = useState<Array<{ id: string; title: string; due: string; done: boolean }>>([
    { id: 'r1', title: 'Standup with Addis engineering team', due: '10:30', done: false },
    { id: 'r2', title: 'Review PR & publish build', due: '14:00', done: false },
  ]);
  const [reminderInput, setReminderInput] = useState('');
  const [reminderDueMin, setReminderDueMin] = useState(15);
  const [downloadsView, setDownloadsView] = useState<DownloadsViewMode>('list');
  const [downloadsSort, setDownloadsSort] = useState<DownloadsSortMode>('newest');
  const [clipFilter, setClipFilter] = useState<'all' | 'text' | 'links'>('all');
  const [clipSearch, setClipSearch] = useState('');
  const [clipEntries, setClipEntries] = useState([
    { id: 'c1', text: 'https://api.open-meteo.com/v1/forecast', isLink: true, pinned: true, age: '2m ago' },
    { id: 'c2', text: 'dotnet test; dotnet run --project Nigat.App.csproj', isLink: false, pinned: false, age: '8m ago' },
    { id: 'c3', text: 'NIGAT-ABEB-E202-6PRO-K9X4-CRC1', isLink: false, pinned: false, age: '14m ago' },
  ]);
  const [keepAwakeMode, setKeepAwakeMode] = useState<'Off' | '15m' | '1h' | 'Always'>('Off');
  const [winDarkMode, setWinDarkMode] = useState(true);
  const [showHiddenFiles, setShowHiddenFiles] = useState(false);
  const [shelfFiles, setShelfFiles] = useState<Array<{ name: string; size: string }>>([
    { name: 'nigat-setup.ps1', size: '342 KB' },
    { name: 'release-notes.md', size: '12 KB' },
  ]);
  const [weatherCityInput, setWeatherCityInput] = useState('Addis Ababa');
  const [weatherData, setWeatherData] = useState({ city: 'Addis Ababa, Ethiopia', temp: 20, cond: 'Partly cloudy', icon: '⛅', wind: 11, hum: 52 });
  const [linksList, setLinksList] = useState([
    { id: 'l1', title: 'GitHub', url: 'https://github.com' },
    { id: 'l2', title: 'Gmail', url: 'https://mail.google.com' },
    { id: 'l3', title: 'YouTube', url: 'https://youtube.com' },
    { id: 'l4', title: 'Hacker News', url: 'https://news.ycombinator.com' },
  ]);
  const [emojiSearch, setEmojiSearch] = useState('');
  const [pickedHex, setPickedHex] = useState('#FFB020');
  const [bannerText, setBannerText] = useState('SHIP WITH PURPOSE 🚀');
  const [bannerPinned, setBannerPinned] = useState(false);
  const [snippets, setSnippets] = useState([
    { id: 's1', trigger: '/build', content: 'dotnet test; dotnet run --project Nigat.App.csproj' },
    { id: 's2', trigger: '/greet', content: 'ሰላም! እንደምን አለህ?' },
  ]);
  const [scratchText, setScratchText] = useState('Quick scratchpad — type calculations or thoughts here.');

  // Notes (2-pane library)
  const [simNotes, setSimNotes] = useState<Array<{ id: string; title: string; body: string }>>(() => {
    let initial = 'Welcome to Nigat Notes\nType in English or አማርኛ — everything saves locally.';
    try {
      const saved = localStorage.getItem('nigat_sim_notes');
      if (saved) initial = saved;
    } catch {
      // Ignore
    }
    return [{ id: 'n1', title: initial.split('\n')[0].slice(0, 28) || 'Quick Note', body: initial }];
  });
  const [selectedNoteId, setSelectedNoteId] = useState('n1');
  const [noteSearch, setNoteSearch] = useState('');
  const [isInputFocused, setIsInputFocused] = useState(false);
  const [copiedNote, setCopiedNote] = useState(false);

  // Phase 9: Privacy Shield, QR Phone Remote, Port Watcher, Dev Tools, Dev Macros & Freemium Sync
  const [isPrivacyShieldActive, setIsPrivacyShieldActive] = useState(false);
  const [remoteRunning, setRemoteRunning] = useState(true);
  const [remotePin, setRemotePin] = useState('482910');
  const [remoteToken, setRemoteToken] = useState('9f3a8c12d04e');
  const [remoteQrSvg, setRemoteQrSvg] = useState('');
  const [remoteRequestsCount, setRemoteRequestsCount] = useState(2);
  const [remoteLastAction, setRemoteLastAction] = useState('Paired LAN phone ready');
  const [showPhoneMockup, setShowPhoneMockup] = useState(false);

  const [simPorts, setSimPorts] = useState([
    { port: 3000, process: 'node', pid: 18420, dev: true },
    { port: 5173, process: 'vite', pid: 22190, dev: true },
    { port: 5000, process: 'dotnet', pid: 14912, dev: true },
    { port: 5432, process: 'postgres', pid: 6120, dev: true },
    { port: 6379, process: 'redis-server', pid: 9440, dev: true },
    { port: 135, process: 'svchost', pid: 980, dev: false },
  ]);
  const [portsDevOnly, setPortsDevOnly] = useState(true);
  const [portsFilter, setPortsFilter] = useState('');
  const [armedKillPid, setArmedKillPid] = useState<number | null>(null);

  const [devToolTab, setDevToolTab] = useState<'jwt' | 'json' | 'base64' | 'uuid' | 'timestamp'>('jwt');
  const [devInput, setDevInput] = useState(
    'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJuaWdhdC1kZXYiLCJwbGFuIjoicHJvIiwiZXhwIjoyMDAwMDAwMDAwfQ.demo'
  );
  const [devOutput, setDevOutput] = useState('');
  const [devStatus, setDevStatus] = useState('Offline JWT header & payload inspector (never leaves PC).');

  const [simMacros, setSimMacros] = useState<SimMacro[]>([
    { id: 'mac-ps', label: 'Open PowerShell', category: 'Shell', command: 'powershell.exe -NoExit' },
    { id: 'mac-code', label: 'Launch VS Code', category: 'IDE', command: 'code .' },
    { id: 'mac-3000', label: 'Open :3000', category: 'Browser', command: 'http://localhost:3000' },
    { id: 'mac-dns', label: 'Flush DNS Cache', category: 'Net', command: 'ipconfig /flushdns' },
  ]);
  const [addMacroOpen, setAddMacroOpen] = useState(false);
  const [newMacroLabel, setNewMacroLabel] = useState('');
  const [newMacroCmd, setNewMacroCmd] = useState('');
  const simDeviceId = 'nigat-demo-7a4b9c21';

  const [lastProbeMessage, setLastProbeMessage] = useState<string>(
    '27 Nigat + Dev Power-Pack panels ready (660×370).'
  );

  const terminalInputRef = useRef<HTMLInputElement>(null);
  const noteTitleInputRef = useRef<HTMLInputElement>(null);
  const noteBodyRef = useRef<HTMLTextAreaElement>(null);
  const leaveTimerRef = useRef<number | null>(null);
  const alertTimerRef = useRef<number | null>(null);
  const rafIdRef = useRef<number | null>(null);
  const lastTimeRef = useRef<number>(0);
  const isInputFocusedRef = useRef(false);
  isInputFocusedRef.current = isInputFocused;

  const springStateRef = useRef({
    expanding: false,
    contentTriggered: true,
    expandElapsed: 0,
    width: { current: COLLAPSED_W, target: COLLAPSED_W, velocity: 0, stiffness: 340, damping: 30, epsilon: 0.05, settled: true },
    height: { current: COLLAPSED_H, target: COLLAPSED_H, velocity: 0, stiffness: 340, damping: 30, epsilon: 0.05, settled: true },
    radius: { current: COLLAPSED_R, target: COLLAPSED_R, velocity: 0, stiffness: 340, damping: 30, epsilon: 0.02, settled: true },
    reveal: { current: 0, target: 0, velocity: 0, stiffness: 300, damping: 28, epsilon: 0.005, settled: true },
  });

  useEffect(() => {
    const id = window.setInterval(() => setNowTick(new Date()), 1000);
    return () => window.clearInterval(id);
  }, []);

  const remotePairingUrl = `http://192.168.1.42:48290/?t=${remoteToken}`;
  useEffect(() => {
    let active = true;
    void QRCode.toString(remotePairingUrl, { type: 'svg', margin: 1, width: 150 })
      .then((svg) => {
        if (active) setRemoteQrSvg(svg);
      })
      .catch(() => {
        if (active) setRemoteQrSvg('');
      });
    return () => {
      active = false;
    };
  }, [remotePairingUrl]);

  const runDevTool = (mode: 'primary' | 'secondary', overrideTab?: typeof devToolTab) => {
    const tool = overrideTab ?? devToolTab;
    if (tool === 'jwt') {
      const parts = devInput.trim().split('.');
      if (parts.length < 2) {
        setDevOutput('');
        setDevStatus('Expected header.payload[.signature] JWT format.');
        return;
      }
      try {
        const decodeB64Url = (s: string) => {
          const pad = s.replace(/-/g, '+').replace(/_/g, '/');
          return decodeURIComponent(escape(atob(pad + '='.repeat((4 - (pad.length % 4)) % 4))));
        };
        const h = JSON.stringify(JSON.parse(decodeB64Url(parts[0])), null, 2);
        const pObj = JSON.parse(decodeB64Url(parts[1])) as { exp?: number };
        const p = JSON.stringify(pObj, null, 2);
        const expText = typeof pObj.exp === 'number'
          ? pObj.exp * 1000 > Date.now()
            ? `Valid · expires ${new Date(pObj.exp * 1000).toISOString().slice(0, 16)}`
            : `Expired (${new Date(pObj.exp * 1000).toISOString().slice(0, 16)})`
          : 'No exp claim';
        setDevOutput(`// HEADER\n${h}\n\n// PAYLOAD\n${p}`);
        setDevStatus(expText);
      } catch {
        setDevOutput('');
        setDevStatus('Unable to decode JWT Base64Url JSON.');
      }
      return;
    }

    if (tool === 'json') {
      try {
        const parsed = JSON.parse(devInput);
        setDevOutput(JSON.stringify(parsed, null, mode === 'secondary' ? 0 : 2));
        setDevStatus(mode === 'secondary' ? 'Minified valid JSON.' : 'Formatted valid JSON.');
      } catch (err) {
        setDevStatus(`Invalid JSON: ${err instanceof Error ? err.message : 'Syntax error'}`);
      }
      return;
    }

    if (tool === 'base64') {
      try {
        if (mode === 'primary') {
          setDevOutput(btoa(unescape(encodeURIComponent(devInput))));
          setDevStatus('Encoded UTF-8 text to Base64.');
        } else {
          const norm = devInput.trim().replace(/-/g, '+').replace(/_/g, '/');
          setDevOutput(decodeURIComponent(escape(atob(norm))));
          setDevStatus('Decoded Base64 to UTF-8 text.');
        }
      } catch {
        setDevStatus('Invalid Base64 input.');
      }
      return;
    }

    if (tool === 'uuid') {
      const upper = mode === 'secondary';
      const list = Array.from({ length: 5 }, () => {
        const u = crypto.randomUUID();
        return upper ? u.toUpperCase() : u;
      });
      setDevOutput(list.join('\n'));
      setDevStatus(`Generated 5 ${upper ? 'uppercase' : 'lowercase'} UUID v4 values.`);
      return;
    }

    const raw = mode === 'secondary' ? 'now' : devInput.trim() || 'now';
    const d = raw.toLowerCase() === 'now'
      ? new Date()
      : /^-?\d+$/.test(raw)
        ? new Date(Math.abs(Number(raw)) > 99999999999 ? Number(raw) : Number(raw) * 1000)
        : new Date(raw);
    if (Number.isNaN(d.getTime())) {
      setDevStatus("Unrecognized timestamp. Try Unix seconds, ISO date, or 'now'.");
      return;
    }
    const eth = toEthiopian(d);
    setDevOutput(
      `Unix (s):   ${Math.floor(d.getTime() / 1000)}\n` +
      `Unix (ms):  ${d.getTime()}\n` +
      `UTC ISO:    ${d.toISOString()}\n` +
      `Ethiopian:  ${formatEthiopianDate(eth, language)} · ${formatTime(d, 'EthiopianTime', language)}`
    );
    setDevStatus('Converted Unix, UTC, and Ethiopian Calendar.');
  };

  // Telemetry jitter on Stats panel
  useEffect(() => {
    if (!isExpanded || activePanel !== 'stats') return;
    const id = window.setInterval(() => {
      setCpuPercent((c) => Math.max(4, Math.min(92, c + Math.round((Math.random() - 0.48) * 9))));
      setRamUsedGb((r) => Math.max(5, Math.min(14, r + (Math.random() > 0.78 ? (Math.random() > 0.5 ? 1 : -1) : 0))));
      setNetDownKbps(Math.round((80 + Math.random() * 620) * 10) / 10);
      setNetUpKbps(Math.round((15 + Math.random() * 140) * 10) / 10);
    }, 1500);
    return () => window.clearInterval(id);
  }, [isExpanded, activePanel]);

  // Web Audio ambient preview synthesizer
  useEffect(() => {
    audioStopRef.current?.();
    audioStopRef.current = null;
    if (activeSound === 'none') return;

    try {
      const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
      if (!AudioCtx) return;
      const ctx = audioCtxRef.current ?? new AudioCtx();
      audioCtxRef.current = ctx;
      if (ctx.state === 'suspended') void ctx.resume();

      const masterGain = ctx.createGain();
      masterGain.gain.value = (soundVolume / 100) * 0.14;
      masterGain.connect(ctx.destination);
      audioGainRef.current = masterGain;

      const cleanups: Array<() => void> = [];
      if (activeSound === 'lofi') {
        [220, 261.63, 329.63].forEach((freq) => {
          const osc = ctx.createOscillator();
          const noteGain = ctx.createGain();
          osc.type = 'sine';
          osc.frequency.value = freq;
          noteGain.gain.value = 0.25;
          osc.connect(noteGain);
          noteGain.connect(masterGain);
          osc.start();
          cleanups.push(() => { osc.stop(); osc.disconnect(); noteGain.disconnect(); });
        });
      } else {
        const bufferSize = ctx.sampleRate * 2;
        const buffer = ctx.createBuffer(1, bufferSize, ctx.sampleRate);
        const data = buffer.getChannelData(0);
        let lastOut = 0;
        for (let i = 0; i < bufferSize; i++) {
          const white = Math.random() * 2 - 1;
          lastOut = (lastOut + 0.05 * white) / 1.05;
          data[i] = lastOut * 3.0;
        }
        const noise = ctx.createBufferSource();
        noise.buffer = buffer;
        noise.loop = true;
        const filter = ctx.createBiquadFilter();
        filter.type = 'lowpass';
        filter.frequency.value = activeSound === 'rain' ? 1400 : activeSound === 'forest' ? 680 : activeSound === 'waves' ? 520 : 950;
        noise.connect(filter);
        filter.connect(masterGain);
        noise.start();
        cleanups.push(() => { noise.stop(); noise.disconnect(); filter.disconnect(); });
      }

      audioStopRef.current = () => {
        cleanups.forEach((fn) => { try { fn(); } catch { /* ignore */ } });
        try { masterGain.disconnect(); } catch { /* ignore */ }
      };
    } catch {
      // Ignore autoplay blocks
    }
    return () => { audioStopRef.current?.(); audioStopRef.current = null; };
  }, [activeSound]);

  useEffect(() => {
    if (audioGainRef.current) {
      audioGainRef.current.gain.value = (soundVolume / 100) * 0.14;
    }
  }, [soundVolume]);

  const activeNote = simNotes.find((n) => n.id === selectedNoteId) ?? simNotes[0];

  useEffect(() => {
    try {
      localStorage.setItem('nigat_sim_notes', activeNote?.body ?? '');
    } catch {
      // Ignore
    }
  }, [activeNote]);

  const ensureRafRunning = () => {
    if (rafIdRef.current !== null) return;
    lastTimeRef.current = performance.now();
    setIsRenderLoopActive(true);

    const tick = (now: number) => {
      const elapsed = Math.max(0, (now - lastTimeRef.current) / 1000);
      lastTimeRef.current = now;
      const st = springStateRef.current;

      if (st.expanding && !st.contentTriggered) {
        st.expandElapsed += Math.min(elapsed, 0.05);
        if (st.expandElapsed >= 0.06) {
          st.contentTriggered = true;
          st.reveal.target = 1;
          st.reveal.settled = false;
        }
      }

      const wActive = stepChannel(st.width, elapsed);
      const hActive = stepChannel(st.height, elapsed);
      const rActive = stepChannel(st.radius, elapsed);
      const cActive = stepChannel(st.reveal, elapsed);

      setPillVisual({
        width: st.width.current,
        height: st.height.current,
        radius: st.radius.current,
        reveal: st.reveal.current,
      });

      if (wActive || hActive || rActive || cActive || (st.expanding && !st.contentTriggered)) {
        rafIdRef.current = requestAnimationFrame(tick);
      } else {
        rafIdRef.current = null;
        setIsRenderLoopActive(false);
      }
    };

    rafIdRef.current = requestAnimationFrame(tick);
  };

  const triggerPillSwell = (text: string, color: string, width: number, durationMs: number) => {
    setAlertBanner({ text, color });
    if (!isExpanded && !isFullscreenApp) {
      const st = springStateRef.current;
      st.width.target = width;
      st.width.settled = false;
      st.height.target = 36;
      st.height.settled = false;
      st.radius.target = 18;
      st.radius.settled = false;
      ensureRafRunning();
    }
    if (alertTimerRef.current !== null) window.clearTimeout(alertTimerRef.current);
    alertTimerRef.current = window.setTimeout(() => {
      setAlertBanner(null);
      if (!isExpanded) {
        const st = springStateRef.current;
        st.width.target = COLLAPSED_W;
        st.width.settled = false;
        st.height.target = COLLAPSED_H;
        st.height.settled = false;
        st.radius.target = COLLAPSED_R;
        st.radius.settled = false;
        ensureRafRunning();
      }
    }, durationMs);
  };

  // Simultaneous Timers tick (Pomodoro, Countdown, and Stopwatch advance independently)
  const anyTimerRunning = pomoRunning || countdownRunning || stopwatchRunning;
  useEffect(() => {
    if (!anyTimerRunning) return;
    const id = window.setInterval(() => {
      if (pomoRunning) {
        setPomoSec((prev) => {
          if (prev <= 1) {
            setPomoRunning(false);
            const doneText = language === 'am' ? 'ሰዓቱ አልቋል' : 'Pomodoro done';
            const msg = taskName.trim() ? `${doneText} · ${taskName.trim()}` : doneText;
            triggerPillSwell(msg, '#FFB020', 260, 4000);
            return 0;
          }
          return prev - 1;
        });
      }
      if (countdownRunning) {
        setCountdownSec((prev) => {
          if (prev <= 1) {
            setCountdownRunning(false);
            const doneText = language === 'am' ? 'ሰዓቱ አልቋል' : 'Countdown finished';
            triggerPillSwell(doneText, '#38BDF8', 250, 4000);
            return 0;
          }
          return prev - 1;
        });
      }
      if (stopwatchRunning) {
        setStopwatchSeconds((s) => s + 1);
      }
    }, 1000);
    return () => window.clearInterval(id);
  }, [anyTimerRunning, pomoRunning, countdownRunning, stopwatchRunning, language, taskName, isExpanded, isFullscreenApp]);

  const currentTrack = SIM_PLAYLIST[trackIdx];
  useEffect(() => {
    if (!isMusicPlaying) return;
    const posId = window.setInterval(() => {
      setTrackPosSec((p) => {
        if (p + 1 >= SIM_PLAYLIST[trackIdx].durationSec) {
          setTrackIdx((i) => (i + 1) % SIM_PLAYLIST.length);
          return 0;
        }
        return p + 1;
      });
    }, 1000);
    const eqId = window.setInterval(() => setEqFrame((f) => (f + 1) % 4), 180);
    return () => { window.clearInterval(posId); window.clearInterval(eqId); };
  }, [isMusicPlaying, trackIdx]);

  const applySimulatedPower = (nextAc: boolean, nextPct: number) => {
    const prevAc = isOnAc;
    setIsOnAc(nextAc);
    setBatteryPercent(nextPct);

    if (nextAc) {
      lowAlertLatchedRef.current = false;
      critAlertLatchedRef.current = false;
      return;
    }

    if (powerCutAlertEnabled && prevAc && !nextAc) {
      const msg = language === 'am' ? `መብራት ጠፍቷል (${nextPct}%)` : `Power cut · On battery (${nextPct}%)`;
      triggerPillSwell(msg, '#FFB020', 280, 5000);
      return;
    }

    if (nextPct <= criticalThreshold && !critAlertLatchedRef.current) {
      critAlertLatchedRef.current = true;
      lowAlertLatchedRef.current = true;
      triggerPillSwell(`Critical battery (${nextPct}%)`, '#E5484D', 280, 5000);
    } else if (nextPct <= lowThreshold && !lowAlertLatchedRef.current) {
      lowAlertLatchedRef.current = true;
      triggerPillSwell(`Low battery (${nextPct}%)`, '#FFB020', 280, 5000);
    }
  };

  useEffect(() => {
    return () => {
      if (leaveTimerRef.current !== null) window.clearTimeout(leaveTimerRef.current);
      if (alertTimerRef.current !== null) window.clearTimeout(alertTimerRef.current);
      if (rafIdRef.current !== null) cancelAnimationFrame(rafIdRef.current);
    };
  }, []);

  const expandToPanel = (panel: PanelId) => {
    if (leaveTimerRef.current !== null) {
      window.clearTimeout(leaveTimerRef.current);
      leaveTimerRef.current = null;
    }
    setActivePanel(panel);
    setIsExpanded(true);
    const st = springStateRef.current;
    st.expanding = true;
    st.contentTriggered = st.reveal.current > 0.5;
    st.expandElapsed = 0;
    st.width.target = EXPANDED_W;
    st.width.settled = false;
    st.height.target = EXPANDED_H;
    st.height.settled = false;
    st.radius.target = EXPANDED_R;
    st.radius.settled = false;
    if (st.contentTriggered) {
      st.reveal.target = 1;
      st.reveal.settled = false;
    }
    ensureRafRunning();
  };

  const collapseImmediately = () => {
    if (leaveTimerRef.current !== null) {
      window.clearTimeout(leaveTimerRef.current);
      leaveTimerRef.current = null;
    }
    setIsExpanded(false);
    const st = springStateRef.current;
    st.expanding = false;
    st.contentTriggered = true;
    st.reveal.target = 0;
    st.reveal.settled = false;
    st.width.target = COLLAPSED_W;
    st.width.settled = false;
    st.height.target = COLLAPSED_H;
    st.height.settled = false;
    st.radius.target = COLLAPSED_R;
    st.radius.settled = false;
    ensureRafRunning();
  };

  const scheduleCollapse = () => {
    if (isInputFocusedRef.current) return;
    if (leaveTimerRef.current !== null) window.clearTimeout(leaveTimerRef.current);
    leaveTimerRef.current = window.setTimeout(() => {
      if (isInputFocusedRef.current) return;
      collapseImmediately();
    }, hoverDelayMs);
  };

  const toggleNotchByHotkey = () => {
    if (isFullscreenApp) return;
    if (isNotchPaused) setIsNotchPaused(false);
    if (isExpanded) {
      collapseImmediately();
      setLastProbeMessage(`${globalHotkey} collapsed NotchWindow.`);
    } else {
      expandToPanel(activePanel);
      setLastProbeMessage(`${globalHotkey} expanded & pinned NotchWindow.`);
    }
  };

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.ctrlKey && e.altKey && e.key.toLowerCase() === 'n') {
        e.preventDefault();
        toggleNotchByHotkey();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  });

  const visibleOrderedPanels = useMemo(() => {
    const filtered = panelOrder.filter((id) => enabledPanels.includes(id));
    return filtered.length > 0 ? filtered : (['home'] as PanelId[]);
  }, [panelOrder, enabledPanels]);

  const switchPanel = (panel: PanelId) => {
    setActivePanel(panel);
    setIsInputFocused(false);
    if (isExpanded) expandToPanel(panel);
  };

  const simDaysRemaining = trialMode === 'trial_day1' ? 6 : trialMode === 'trial_day6' ? 2 : 0;

  const activateSimulatedKey = (rawInput: string) => {
    const cleaned = rawInput.trim().toUpperCase();
    if (!cleaned.startsWith('NIGAT-') || cleaned.replace(/[^A-Z2-7]/g, '').length < 16) {
      setLicenseFeedback('Invalid format or checksum (try "Issue Sample Key").');
      return false;
    }
    setLicenseKeyStub(cleaned);
    setLicensedBuyer('Abebe Bikila');
    setTrialMode('licensed');
    setLicenseFeedback('Activated for Abebe Bikila (Pro)!');
    return true;
  };

  const exportNotesToTxt = () => {
    const body = simNotes.map((n) => `# ${n.title}\n${n.body}`).join('\n\n---\n\n');
    const blob = new Blob(['\uFEFF' + body], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = 'Nigat-Data-Export.txt';
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
    setLicenseFeedback('Exported notes to Nigat-Data-Export.txt');
  };

  const refreshLiveWeather = async () => {
    try {
      const q = encodeURIComponent(weatherCityInput || 'Addis Ababa');
      const geoRes = await fetch(`https://geocoding-api.open-meteo.com/v1/search?name=${q}&count=1`);
      const geoJson = await geoRes.json();
      const first = geoJson.results?.[0];
      if (!first) return;
      const wRes = await fetch(
        `https://api.open-meteo.com/v1/forecast?latitude=${first.latitude}&longitude=${first.longitude}&current=temperature_2m,relative_humidity_2m,wind_speed_10m`
      );
      const wJson = await wRes.json();
      setWeatherData({
        city: `${first.name}${first.country ? `, ${first.country}` : ''}`,
        temp: Math.round(wJson.current?.temperature_2m ?? 20),
        cond: 'Live Open-Meteo',
        icon: '🌤',
        wind: Math.round(wJson.current?.wind_speed_10m ?? 10),
        hum: Math.round(wJson.current?.relative_humidity_2m ?? 50),
      });
      setLastProbeMessage(`Weather synced for ${first.name} via Open-Meteo.`);
    } catch {
      setLastProbeMessage('Weather API offline fallback kept.');
    }
  };

  const ethDate = useMemo(() => toEthiopian(nowTick), [nowTick]);
  const formattedTime = useMemo(() => formatTime(nowTick, timeMode, language), [nowTick, timeMode, language]);
  const formattedEthDate = useMemo(() => formatEthiopianDate(ethDate, language), [ethDate, language]);
  const nextHoliday = useMemo(() => getUpcomingHoliday(nowTick), [nowTick]);

  const activeTheme = NIGAT_THEMES.find((t) => t.id === themeId) ?? NIGAT_THEMES[0];

  const reorderPanel = (dragId: PanelId, targetId: PanelId, pos: 'before' | 'after') => {
    if (dragId === targetId) return;
    setPanelOrder((prev) => {
      const fromIdx = prev.indexOf(dragId);
      const targetIdx = prev.indexOf(targetId);
      if (fromIdx < 0 || targetIdx < 0) return prev;
      const next = [...prev];
      const [moved] = next.splice(fromIdx, 1);
      let insertIdx = next.indexOf(targetId);
      if (insertIdx < 0) return prev;
      if (pos === 'after') insertIdx += 1;
      next.splice(insertIdx, 0, moved);
      return next;
    });
  };

  const renderDraggablePanelsEditor = (scrollHeightClass: string) => (
    <div style={{ backgroundColor: activeTheme.cardBg }} className="rounded-xl border border-white/10 p-4 space-y-2.5">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <div className="font-semibold text-[#F5F5F7]">Panels &amp; Dock Order (27 Tools)</div>
          <div className="text-[11px] text-[#8E8E93]">
            {enabledPanels.length} of {panelOrder.length} enabled · Drag ⋮⋮ up or down to reorder dock &amp; Home screen
          </div>
        </div>
        <div className="flex items-center gap-1.5">
          <button
            type="button"
            onClick={() => setEnabledPanels(CORE_PANEL_IDS)}
            className="px-2.5 py-1 rounded-lg bg-white/5 border border-white/15 text-[11px] text-[#F5F5F7] hover:border-white/30 cursor-pointer"
          >
            Core Only
          </button>
          <button
            type="button"
            onClick={() => setEnabledPanels(ALL_PANEL_IDS)}
            className="px-2.5 py-1 rounded-lg bg-white/5 border border-white/15 text-[11px] text-[#F5F5F7] hover:border-white/30 cursor-pointer"
          >
            Enable All
          </button>
        </div>
      </div>
      <div className={`space-y-1.5 ${scrollHeightClass} overflow-y-auto pr-1`}>
        {panelOrder.map((id, idx) => {
          const checked = enabledPanels.includes(id);
          const isDragging = draggedPanelId === id;
          const isDropBefore = dropTarget?.id === id && dropTarget.pos === 'before' && draggedPanelId !== id;
          const isDropAfter = dropTarget?.id === id && dropTarget.pos === 'after' && draggedPanelId !== id;
          const meta = PANEL_META[id];
          return (
            <div
              key={id}
              draggable
              onDragStart={(e) => {
                setDraggedPanelId(id);
                e.dataTransfer.effectAllowed = 'move';
                e.dataTransfer.setData('text/plain', id);
              }}
              onDragOver={(e) => {
                e.preventDefault();
                e.dataTransfer.dropEffect = 'move';
                const rect = e.currentTarget.getBoundingClientRect();
                const pos: 'before' | 'after' = e.clientY - rect.top < rect.height / 2 ? 'before' : 'after';
                setDropTarget((prev) => (prev?.id === id && prev.pos === pos ? prev : { id, pos }));
              }}
              onDragLeave={() => {
                setDropTarget((prev) => (prev?.id === id ? null : prev));
              }}
              onDrop={(e) => {
                e.preventDefault();
                const sourceId = (draggedPanelId ?? (e.dataTransfer.getData('text/plain') as PanelId)) || null;
                if (sourceId && sourceId !== id) {
                  const rect = e.currentTarget.getBoundingClientRect();
                  const pos: 'before' | 'after' = e.clientY - rect.top < rect.height / 2 ? 'before' : 'after';
                  reorderPanel(sourceId, id, pos);
                }
                setDraggedPanelId(null);
                setDropTarget(null);
              }}
              onDragEnd={() => {
                setDraggedPanelId(null);
                setDropTarget(null);
              }}
              style={{
                borderTopColor: isDropBefore ? activeTheme.accent : undefined,
                borderBottomColor: isDropAfter ? activeTheme.accent : undefined,
              }}
              className={`flex items-center justify-between px-2.5 py-1.5 rounded-lg bg-[#16181D] border transition-colors select-none cursor-grab active:cursor-grabbing ${
                isDragging ? 'opacity-45 border-white/25' : 'border-white/10'
              } ${isDropBefore ? 'border-t-2' : ''} ${isDropAfter ? 'border-b-2' : ''}`}
            >
              <div className="flex items-center gap-2 min-w-0">
                <GripVertical className="w-3.5 h-3.5 text-[#8E8E93] shrink-0" />
                <input
                  type="checkbox"
                  checked={checked}
                  className="accent-[#FFB020] cursor-pointer shrink-0"
                  onChange={() => {
                    if (checked && enabledPanels.length <= 1) return;
                    setEnabledPanels((prev) => (checked ? prev.filter((x) => x !== id) : [...prev, id]));
                  }}
                />
                <span className="text-[10px] font-mono text-[#8E8E93] w-5 shrink-0">#{idx + 1}</span>
                <span className="text-[#F5F5F7] truncate">{language === 'am' ? meta.labelAm : meta.label}</span>
              </div>
              <div className="flex items-center gap-1 shrink-0">
                <button
                  type="button"
                  disabled={idx === 0}
                  onClick={() => {
                    const next = [...panelOrder];
                    [next[idx - 1], next[idx]] = [next[idx], next[idx - 1]];
                    setPanelOrder(next);
                  }}
                  className="p-1 rounded bg-white/5 border border-white/10 disabled:opacity-30 cursor-pointer"
                >
                  <ArrowUp className="w-3 h-3" />
                </button>
                <button
                  type="button"
                  disabled={idx === panelOrder.length - 1}
                  onClick={() => {
                    const next = [...panelOrder];
                    [next[idx + 1], next[idx]] = [next[idx], next[idx + 1]];
                    setPanelOrder(next);
                  }}
                  className="p-1 rounded bg-white/5 border border-white/10 disabled:opacity-30 cursor-pointer"
                >
                  <ArrowDown className="w-3 h-3" />
                </button>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );

  const pomoTargetSec =
    pomoPhase === 'focus' ? 25 * 60 : pomoPhase === 'shortBreak' ? 5 * 60 : 15 * 60;
  const hasPomoActivity = pomoRunning || (pomoSec > 0 && pomoSec < pomoTargetSec);
  const hasCountdownActivity = countdownRunning || (countdownSec > 0 && countdownSec < countdownMinutes * 60);
  const hasStopwatchActivity = stopwatchRunning || stopwatchSeconds > 0;

  const activeTimerParts: string[] = [];
  if (hasPomoActivity) activeTimerParts.push(formatTimerSeconds(pomoSec));
  if (hasCountdownActivity) activeTimerParts.push(formatTimerSeconds(countdownSec));
  if (hasStopwatchActivity) activeTimerParts.push(formatTimerSeconds(stopwatchSeconds));

  const hasActivePillTimer = activeTimerParts.length > 0;
  const multiTimerSummary = activeTimerParts.length > 0 ? activeTimerParts.join(' · ') : '00:00';
  const runningTimerCount = (pomoRunning ? 1 : 0) + (countdownRunning ? 1 : 0) + (stopwatchRunning ? 1 : 0);

  const hasProAccess = trialMode !== 'expired';
  const isFreemiumLocked = !hasProAccess && !FREE_PANEL_IDS.has(activePanel);

  const collapsedLabel = alertBanner
    ? alertBanner.text
    : isPrivacyShieldActive
    ? '🛡 Shield Active'
    : trialMode === 'expired'
    ? formattedTime
    : hasActivePillTimer
    ? multiTimerSummary
    : bannerPinned && bannerText.trim()
    ? bannerText.trim()
    : formattedTime;

  const eqHeights =
    eqFrame === 0 ? [5, 10, 6] : eqFrame === 1 ? [9, 6, 11] : eqFrame === 2 ? [7, 11, 5] : [10, 5, 8];

  const dpiScale = selectedProfile.scalePercent / 100;
  const monitorWidthDip = Math.round(selectedProfile.widthPx / dpiScale);
  const visualScale = Math.min(1.0, 960 / monitorWidthDip);
  const activeMeta = PANEL_META[activePanel];

  return (
    <div className="space-y-8">
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-stretch">
        {/* Left: Simulated Windows 11 Monitor Canvas */}
        <div className="lg:col-span-8 flex flex-col border border-white/10 rounded-xl bg-[#111317] overflow-hidden">
          <div className="flex flex-wrap items-center justify-between gap-3 px-4 py-3 border-b border-white/10 bg-[#15181D]">
            <div className="flex items-center gap-2 text-xs text-[#8E8E93]">
              <Monitor className="w-4 h-4 text-[#FFB020]" />
              <span className="text-[#F5F5F7] font-medium">Interactive Desktop Monitor</span>
              <span aria-hidden="true">·</span>
              <span className="tabular-nums font-mono">
                {targetMonitor === 'auto' ? 'Primary' : targetMonitor} · {selectedProfile.widthPx}×{selectedProfile.heightPx}
              </span>
            </div>

            <div className="flex flex-wrap items-center gap-2">
              <button
                type="button"
                onClick={toggleNotchByHotkey}
                className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium rounded-lg border border-white/10 bg-transparent text-[#FFB020] hover:border-[#FFB020] transition-colors whitespace-nowrap shrink-0 cursor-pointer"
              >
                <Keyboard className="w-3.5 h-3.5" />
                <span>{globalHotkey}</span>
              </button>
              <button
                type="button"
                onClick={() => setIsFullscreenApp((p) => !p)}
                className={`inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-medium rounded-lg border transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
                  isFullscreenApp
                    ? 'border-[#FFB020] bg-[#1C1C1E] text-[#FFB020]'
                    : 'border-white/10 bg-transparent text-[#8E8E93] hover:text-[#F5F5F7]'
                }`}
              >
                {isFullscreenApp ? <Minimize2 className="w-3.5 h-3.5" /> : <Maximize2 className="w-3.5 h-3.5" />}
                <span>{isFullscreenApp ? 'Exit Fullscreen' : 'Simulate Fullscreen'}</span>
              </button>
              <button
                type="button"
                onClick={() => setShowAltTab((p) => !p)}
                className={`px-3 py-1.5 text-xs font-medium rounded-lg border transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
                  showAltTab
                    ? 'border-[#FFB020] bg-[#1C1C1E] text-[#FFB020]'
                    : 'border-white/10 bg-transparent text-[#8E8E93] hover:text-[#F5F5F7]'
                }`}
              >
                {showAltTab ? 'Close Alt+Tab' : 'Alt+Tab'}
              </button>
            </div>
          </div>

          <div
            onClick={() => {
              setTrayMenuOpen(false);
              setIsInputFocused(false);
              terminalInputRef.current?.focus();
            }}
            className="relative flex-1 min-h-[520px] bg-gradient-to-b from-[#172030] via-[#121722] to-[#0D1017] select-none overflow-hidden"
          >
            {!isFullscreenApp && !isNotchPaused && (
              <div
                style={{ width: `${HOST_W * visualScale}px`, height: `${HOST_H * visualScale}px` }}
                className="absolute top-0 left-1/2 -translate-x-1/2 z-30 flex justify-center items-start pointer-events-none"
              >
                <div
                  role="region"
                  aria-label="Nigat Notch Pill"
                  onMouseEnter={() => expandToPanel(activePanel)}
                  onMouseLeave={scheduleCollapse}
                  onMouseDown={(e) => {
                    const el = e.target as HTMLElement;
                    if (el.closest('button, input, textarea, select')) return;
                    e.preventDefault();
                    terminalInputRef.current?.focus();
                    setTerminalFocused(true);
                    setLastProbeMessage('MA_NOACTIVATE preserved focus in Windows Terminal.');
                  }}
                  style={{
                    width: `${pillVisual.width * visualScale}px`,
                    height: `${pillVisual.height * visualScale}px`,
                    borderBottomLeftRadius: `${pillVisual.radius * visualScale}px`,
                    borderBottomRightRadius: `${pillVisual.radius * visualScale}px`,
                    backgroundColor: activeTheme.pillBg,
                    boxShadow:
                      pillVisual.reveal > 0.02
                        ? `0 18px 42px rgba(0, 0, 0, ${0.72 * pillVisual.reveal})`
                        : 'none',
                  }}
                  className="pointer-events-auto relative border-x border-b border-white/15 overflow-hidden cursor-default"
                >
                  {/* Collapsed Header */}
                  <div
                    style={{ opacity: Math.max(0, 1 - pillVisual.reveal * 2) }}
                    className="absolute inset-0 flex items-center justify-center gap-1.5 px-2.5 pointer-events-none"
                  >
                    {alertBanner ? (
                      <span style={{ backgroundColor: alertBanner.color }} className="w-1.5 h-1.5 rounded-full shrink-0" />
                    ) : trialMode === 'expired' || bannerPinned ? (
                      <span style={{ backgroundColor: activeTheme.accent }} className="w-1.5 h-1.5 rounded-full shrink-0" />
                    ) : isMusicPlaying ? (
                      <span className="inline-flex items-end gap-[1.5px] h-3 shrink-0" aria-hidden="true">
                        <span style={{ height: `${eqHeights[0]}px` }} className="w-[2px] rounded-sm bg-[#1FA45B]" />
                        <span style={{ height: `${eqHeights[1]}px`, backgroundColor: activeTheme.accent }} className="w-[2px] rounded-sm" />
                        <span style={{ height: `${eqHeights[2]}px` }} className="w-[2px] rounded-sm bg-[#1FA45B]" />
                      </span>
                    ) : anyTimerRunning ? (
                      <span className="w-1.5 h-1.5 rounded-full bg-[#1FA45B] shrink-0" />
                    ) : null}
                    <span style={{ color: activeTheme.textPrimary }} className="text-[11px] font-medium tabular-nums truncate">
                      {collapsedLabel}
                    </span>
                  </div>

                  {/* Expanded 3-Tier Obsidian Numa Shell */}
                  <div
                    style={{
                      opacity: pillVisual.reveal,
                      transform: `scale(${0.96 + 0.04 * pillVisual.reveal})`,
                      pointerEvents: pillVisual.reveal > 0.5 ? 'auto' : 'none',
                    }}
                    className="absolute inset-0 p-3 flex flex-col justify-between"
                  >
                    {/* Tier 1: Top Header Bar */}
                    <div className="flex items-center justify-between gap-2 pb-2 mb-1.5 border-b border-white/10 shrink-0">
                      <div className="flex items-center gap-2 min-w-0">
                        <button
                          type="button"
                          onClick={(e) => {
                            e.stopPropagation();
                            switchPanel('home');
                          }}
                          className="inline-flex items-center gap-1.5 px-2 py-0.5 rounded-md bg-[#16181D] border border-white/15 hover:border-[#FFB020]/60 transition-colors cursor-pointer"
                        >
                          <BrandMark size={13} />
                          <span style={{ color: activeTheme.textPrimary }} className="text-[11px] font-semibold">Nigat</span>
                        </button>
                        <div style={{ color: activeTheme.textPrimary }} className="flex items-center gap-1.5 text-xs font-semibold">
                          <activeMeta.Icon style={{ color: activeTheme.accent }} className="w-3 h-3" />
                          <span>{language === 'am' ? activeMeta.labelAm : activeMeta.label}</span>
                        </div>
                      </div>

                      <div className="flex items-center gap-2 shrink-0">
                        <div className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded bg-[#16181D] border border-white/10 text-[10px] font-medium text-[#F5F5F7]">
                          {isOnAc && <span className="text-[#1FA45B]">⚡</span>}
                          <span>{batteryPercent}%</span>
                        </div>
                        <span style={{ color: activeTheme.textMuted }} className="text-[10px] font-mono tabular-nums">{formattedTime}</span>
                        <button
                          type="button"
                          onClick={(e) => {
                            e.stopPropagation();
                            setIsPrivacyShieldActive((v) => {
                              const next = !v;
                              setLastProbeMessage(next ? 'Privacy Shield ACTIVE (Notes & Clipboard masked).' : 'Privacy Shield disabled.');
                              return next;
                            });
                          }}
                          className={`p-1 rounded hover:bg-white/10 cursor-pointer flex items-center justify-center ${
                            isPrivacyShieldActive ? 'text-[#E5484D]' : 'text-[#8E8E93] hover:text-[#F5F5F7]'
                          }`}
                          title="Toggle Screen-Share Privacy Shield"
                        >
                          <Shield className="w-3 h-3" />
                        </button>
                        <button
                          type="button"
                          onClick={(e) => {
                            e.stopPropagation();
                            setThemeBarOpen((v) => !v);
                          }}
                          className="p-1 rounded hover:bg-white/10 cursor-pointer flex items-center justify-center"
                          title="Choose Nigat Theme"
                        >
                          <span style={{ backgroundColor: activeTheme.accent }} className="w-2.5 h-2.5 rounded-full border border-white/50 block" />
                        </button>
                        <button
                          type="button"
                          onClick={(e) => {
                            e.stopPropagation();
                            setSettingsOpen(true);
                          }}
                          className="p-1 rounded hover:bg-white/10 text-[#8E8E93] hover:text-[#F5F5F7] cursor-pointer"
                          title="Settings"
                        >
                          <Settings className="w-3 h-3" />
                        </button>
                      </div>
                    </div>

                    {themeBarOpen && (
                      <div
                        style={{ backgroundColor: activeTheme.cardBg }}
                        className="mb-1.5 px-2 py-1 rounded-lg border border-white/10 flex items-center gap-1.5 shrink-0"
                      >
                        <span className="text-[9px] font-semibold text-[#8E8E93] mr-1">THEME</span>
                        {NIGAT_THEMES.map((t) => {
                          const selected = t.id === themeId;
                          return (
                            <button
                              key={t.id}
                              type="button"
                              onClick={(e) => {
                                e.stopPropagation();
                                setThemeId(t.id);
                                setThemeBarOpen(false);
                                setLastProbeMessage(`Applied theme: ${t.name}`);
                              }}
                              style={{
                                borderColor: selected ? t.accent : 'rgba(255,255,255,0.12)',
                                backgroundColor: selected ? activeTheme.panelBg : 'transparent',
                              }}
                              className="inline-flex items-center gap-1.5 px-2 py-0.5 rounded border text-[9.5px] text-[#F5F5F7] cursor-pointer"
                            >
                              <span style={{ backgroundColor: t.accent }} className="w-2 h-2 rounded-full" />
                              <span>{t.name}</span>
                            </button>
                          );
                        })}
                      </div>
                    )}

                    {/* Tier 2: Center Widget Canvas */}
                    <div className="flex-1 min-h-0 flex flex-col justify-between overflow-hidden">
                      {isFreemiumLocked ? (
                        <div className="h-full rounded-xl bg-[#14161B] border border-white/10 p-5 flex flex-col items-center justify-center text-center gap-3">
                          <div className="w-10 h-10 rounded-full bg-[#FFB020]/15 border border-[#FFB020]/40 flex items-center justify-center text-[#FFB020]">
                            <Lock className="w-5 h-5" />
                          </div>
                          <div>
                            <div className="text-sm font-semibold text-[#FFB020]">Pro Feature · 7-Day Trial Ended</div>
                            <p className="text-[11px] text-[#8E8E93] mt-1 max-w-md">
                              Home Clock &amp; Ethiopian Calendar remain free forever. Activate Pro or sync your cloud subscription to unlock {activeMeta.label}.
                            </p>
                          </div>
                          <div className="text-[10px] font-mono text-[#8E8E93]">Device ID: {simDeviceId}</div>
                          <div className="flex items-center gap-2">
                            <button
                              type="button"
                              onClick={(e) => { e.stopPropagation(); switchPanel('license'); }}
                              className="px-3.5 py-1.5 rounded-lg bg-[#FFB020] text-black text-xs font-semibold cursor-pointer"
                            >
                              Open License &amp; Sync
                            </button>
                            <button
                              type="button"
                              onClick={(e) => { e.stopPropagation(); exportNotesToTxt(); }}
                              className="px-3 py-1.5 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#F5F5F7] cursor-pointer"
                            >
                              Export Notes
                            </button>
                          </div>
                        </div>
                      ) : activePanel === 'home' ? (
                        <div className="h-full flex flex-col justify-between gap-2.5">
                          {/* Row 1: 3 Top Glass Cards */}
                          <div className="grid grid-cols-3 gap-2.5 h-[104px]">
                            {/* Card 1: Now Playing */}
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-col justify-between">
                              <div className="flex items-center justify-between text-[10px] text-[#8E8E93]">
                                <span>Now Playing</span>
                                <button type="button" onClick={(e) => { e.stopPropagation(); switchPanel('music'); }} className="hover:text-[#FFB020] cursor-pointer">↗</button>
                              </div>
                              <div className="flex items-center gap-2.5">
                                <div className="w-11 h-11 rounded-lg bg-[#1C1E24] border border-white/10 flex items-center justify-center shrink-0">
                                  <Music2 className="w-5 h-5 text-[#FFB020]" />
                                </div>
                                <div className="min-w-0 flex-1">
                                  <div className="text-[11px] font-semibold text-[#F5F5F7] truncate">{currentTrack.title}</div>
                                  <div className="text-[10px] text-[#8E8E93] truncate">{currentTrack.artist}</div>
                                  <div className="flex items-center gap-1 mt-1">
                                    <button type="button" onClick={(e) => { e.stopPropagation(); setTrackIdx((i) => (i - 1 + SIM_PLAYLIST.length) % SIM_PLAYLIST.length); }} className="px-1.5 py-0.5 rounded bg-[#1C1C1E] border border-white/10 text-[9px] text-[#F5F5F7] cursor-pointer">⏮</button>
                                    <button type="button" onClick={(e) => { e.stopPropagation(); setIsMusicPlaying((p) => !p); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/10 text-[9px] text-[#FFB020] cursor-pointer">{isMusicPlaying ? '❚❚' : '▶'}</button>
                                    <button type="button" onClick={(e) => { e.stopPropagation(); setTrackIdx((i) => (i + 1) % SIM_PLAYLIST.length); }} className="px-1.5 py-0.5 rounded bg-[#1C1C1E] border border-white/10 text-[9px] text-[#F5F5F7] cursor-pointer">⏭</button>
                                  </div>
                                </div>
                              </div>
                            </div>

                            {/* Card 2: Ethiopian Calendar */}
                            <div onClick={(e) => { e.stopPropagation(); switchPanel('calendar'); }} className="rounded-xl bg-[#14161B] border border-white/10 hover:border-[#FFB020]/50 p-2.5 flex flex-col justify-between cursor-pointer">
                              <div className="flex items-center justify-between text-[10px]">
                                <span className="font-semibold text-[#FFB020]">Calendar</span>
                                <span className="text-[#8E8E93]">{trialMode === 'licensed' ? 'Licensed' : `Trial · ${simDaysRemaining}d`}</span>
                              </div>
                              <div>
                                <div className="text-[12.5px] font-semibold text-[#F5F5F7] truncate">{formattedEthDate}</div>
                                <div className="text-[10px] text-[#8E8E93] truncate">
                                  {nowTick.toLocaleDateString('en-US', { weekday: 'short', month: 'short', day: 'numeric', year: 'numeric' })}
                                </div>
                              </div>
                              <div className="text-[10px] text-[#1FA45B] truncate">
                                {nextHoliday ? `★ ${language === 'am' ? nextHoliday.nameAm : nextHoliday.nameEn}` : 'Ethiopian Calendar'}
                              </div>
                            </div>

                            {/* Card 3: Clock & Timer Glance */}
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-col justify-between">
                              <div className="flex items-center justify-between">
                                <span className="text-[10px] text-[#8E8E93]">Today</span>
                                <div className="flex items-center gap-1">
                                  <button type="button" onClick={(e) => { e.stopPropagation(); setTimeMode((m) => m === 'EthiopianTime' ? 'Standard24h' : m === 'Standard24h' ? 'Standard12h' : 'EthiopianTime'); }} className="px-1.5 py-0.5 rounded bg-[#1C1C1E] border border-white/10 text-[9px] text-[#F5F5F7] cursor-pointer">
                                    {timeMode === 'EthiopianTime' ? 'ET' : timeMode === 'Standard24h' ? '24h' : '12h'}
                                  </button>
                                  <button type="button" onClick={(e) => { e.stopPropagation(); setLanguage((l) => l === 'en' ? 'am' : 'en'); }} className="px-1.5 py-0.5 rounded bg-[#1C1C1E] border border-white/10 text-[9px] text-[#FFB020] cursor-pointer">
                                    {language === 'am' ? 'EN' : 'አማ'}
                                  </button>
                                </div>
                              </div>
                              <div className="text-xl font-semibold text-[#F5F5F7] tabular-nums">{formattedTime}</div>
                              <button type="button" onClick={(e) => { e.stopPropagation(); switchPanel('timers'); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/10 text-[10px] text-[#8E8E93] hover:text-[#F5F5F7] text-left truncate cursor-pointer">
                                {hasActivePillTimer ? `⏱ ${multiTimerSummary}` : 'No timer running'}
                              </button>
                            </div>
                          </div>

                          {/* Row 2: Synced App Launcher Grid (matches enabled bottom dock panels & order) */}
                          <div className="grid grid-cols-7 gap-2 flex-1 min-h-0 overflow-y-auto pr-0.5 content-start">
                            {visibleOrderedPanels
                              .filter((id) => id !== 'home')
                              .map((id) => {
                                const m = PANEL_META[id];
                                const Icon = m.Icon;
                                const gated = !hasProAccess && !FREE_PANEL_IDS.has(id);
                                return (
                                  <button
                                    key={id}
                                    type="button"
                                    onClick={(e) => { e.stopPropagation(); switchPanel(id); }}
                                    className={`h-[58px] rounded-xl bg-[#14161B] border border-white/10 hover:border-[#FFB020]/60 flex flex-col items-center justify-center gap-1 p-1 transition-colors cursor-pointer ${
                                      gated ? 'opacity-50' : ''
                                    }`}
                                  >
                                    <span className={`w-7 h-7 rounded-lg flex items-center justify-center ${m.tileBg} ${m.tileFg}`}>
                                      <Icon className="w-3.5 h-3.5" />
                                    </span>
                                    <span className="text-[9.5px] font-medium text-[#F5F5F7] truncate max-w-full px-1">
                                      {language === 'am' ? m.labelAm : m.label}
                                    </span>
                                  </button>
                                );
                              })}
                          </div>
                        </div>
                      ) : activePanel === 'music' ? (
                        <div className="h-full rounded-xl bg-[#14161B] border border-white/10 p-4 flex items-center gap-5">
                          <div className="w-40 h-40 rounded-2xl bg-[#1C1E24] border border-white/15 flex items-center justify-center shrink-0">
                            <Music2 className={`w-14 h-14 ${isMusicPlaying ? 'text-[#FFB020]' : 'text-[#8E8E93]'}`} />
                          </div>
                          <div className="flex-1 min-w-0 h-full flex flex-col justify-between py-1">
                            <div className="flex items-center justify-between">
                              <span className="text-[11px] text-[#8E8E93] truncate">{currentTrack.album}</span>
                              <span className={`text-[11px] font-medium ${isMusicPlaying ? 'text-[#1FA45B]' : 'text-[#8E8E93]'}`}>{isMusicPlaying ? 'Playing' : 'Paused'}</span>
                            </div>
                            <div>
                              <div className="text-lg font-semibold text-[#F5F5F7] truncate">{currentTrack.title}</div>
                              <div className="text-xs text-[#8E8E93] truncate">{currentTrack.artist}</div>
                            </div>
                            <div className="space-y-1">
                              <input
                                type="range"
                                min={0}
                                max={currentTrack.durationSec}
                                value={trackPosSec}
                                onClick={(e) => e.stopPropagation()}
                                onChange={(e) => setTrackPosSec(Number(e.target.value))}
                                className="w-full accent-[#FFB020] cursor-pointer"
                              />
                              <div className="flex justify-between text-[10px] font-mono text-[#8E8E93]">
                                <span>{formatTimerSeconds(trackPosSec)}</span>
                                <span>{formatTimerSeconds(currentTrack.durationSec)}</span>
                              </div>
                            </div>
                            <div className="flex items-center justify-between">
                              <div className="flex items-center gap-2">
                                <button type="button" onClick={(e) => { e.stopPropagation(); setTrackIdx((i) => (i - 1 + SIM_PLAYLIST.length) % SIM_PLAYLIST.length); setTrackPosSec(0); }} className="px-3 py-1.5 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#F5F5F7] cursor-pointer">Prev</button>
                                <button type="button" onClick={(e) => { e.stopPropagation(); setIsMusicPlaying((p) => !p); }} className="px-4 py-1.5 rounded-lg bg-[#1C1C1E] border border-[#FFB020]/50 text-xs font-semibold text-[#FFB020] cursor-pointer">{isMusicPlaying ? 'Pause' : 'Play'}</button>
                                <button type="button" onClick={(e) => { e.stopPropagation(); setTrackIdx((i) => (i + 1) % SIM_PLAYLIST.length); setTrackPosSec(0); }} className="px-3 py-1.5 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#F5F5F7] cursor-pointer">Next</button>
                              </div>
                              <button type="button" onClick={(e) => { e.stopPropagation(); setIsMuted((m) => !m); }} className="px-2.5 py-1 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#F5F5F7] cursor-pointer">
                                {isMuted ? 'Muted' : `${volumePercent}%`}
                              </button>
                            </div>
                          </div>
                        </div>
                      ) : activePanel === 'volume' ? (
                        <div className="h-full flex flex-col gap-2.5">
                          <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex items-center gap-3">
                            <button type="button" onClick={(e) => { e.stopPropagation(); setIsMuted((m) => !m); }} className="px-2.5 py-1 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#FFB020] cursor-pointer">{isMuted ? '🔇 Unmute' : '🔊 Master'}</button>
                            <input type="range" min={0} max={100} value={volumePercent} onClick={(e) => e.stopPropagation()} onChange={(e) => { setIsMuted(false); setVolumePercent(Number(e.target.value)); }} className="flex-1 accent-[#FFB020] cursor-pointer" />
                            <span className="w-10 text-right text-xs font-mono text-[#F5F5F7]">{isMuted ? 'Mute' : `${volumePercent}%`}</span>
                            <button type="button" onClick={(e) => { e.stopPropagation(); setMicMuted((m) => !m); }} className={`px-2.5 py-1 rounded-lg border text-xs cursor-pointer ${micMuted ? 'border-[#E5484D] text-[#E5484D]' : 'border-white/15 text-[#F5F5F7]'}`}>{micMuted ? '🎙 Mic Muted' : '🎙 Mic Live'}</button>
                          </div>
                          <div className="flex-1 rounded-xl bg-[#14161B] border border-white/10 p-3 space-y-2.5 overflow-y-auto">
                            <div className="text-[10px] font-semibold text-[#8E8E93]">ACTIVE APP AUDIO SESSIONS</div>
                            {appVolumes.map((a) => (
                              <div key={a.id} className="flex items-center gap-3 text-xs">
                                <span className="w-32 truncate text-[#F5F5F7]">{a.name}</span>
                                <button type="button" onClick={(e) => { e.stopPropagation(); setAppVolumes((xs) => xs.map((x) => x.id === a.id ? { ...x, muted: !x.muted } : x)); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/10 cursor-pointer">{a.muted ? '🔇' : '🔊'}</button>
                                <input type="range" min={0} max={100} value={a.vol} onClick={(e) => e.stopPropagation()} onChange={(e) => { const v = Number(e.target.value); setAppVolumes((xs) => xs.map((x) => x.id === a.id ? { ...x, vol: v, muted: false } : x)); }} className="flex-1 accent-[#FFB020] cursor-pointer" />
                                <span className="w-9 text-right font-mono text-[#FFB020]">{a.muted ? 'Mute' : `${a.vol}%`}</span>
                              </div>
                            ))}
                          </div>
                        </div>
                      ) : activePanel === 'calendar' ? (
                        <div className="h-full grid grid-cols-2 gap-2.5">
                          <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col justify-between">
                            <div>
                              <div className="text-xs font-semibold text-[#FFB020]">{formattedEthDate}</div>
                              <div className="text-[10px] text-[#8E8E93]">{nowTick.toLocaleDateString('en-US', { month: 'long', year: 'numeric' })}</div>
                            </div>
                            <div className="grid grid-cols-7 gap-1 text-center text-[10px]">
                              {['S','M','T','W','T','F','S'].map((d, i) => <span key={i} className="text-[#8E8E93]">{d}</span>)}
                              {Array.from({ length: 28 }, (_, i) => i + 1).map((day) => {
                                const isToday = day === nowTick.getDate();
                                return (
                                  <span key={day} className={`py-0.5 rounded ${isToday ? 'bg-[#FFB020]/25 border border-[#FFB020] text-[#FFB020] font-bold' : 'text-[#F5F5F7]'}`}>
                                    {day}
                                  </span>
                                );
                              })}
                            </div>
                            <div className="text-[10px] text-[#1FA45B] truncate">★ {nextHoliday ? nextHoliday.nameEn : 'Ethiopian Calendar Synced'}</div>
                          </div>
                          <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col gap-2">
                            <div className="text-[10px] font-semibold text-[#FFB020]">QUICK REMINDERS</div>
                            <div className="flex gap-1.5">
                              <input type="text" value={reminderInput} onChange={(e) => setReminderInput(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} placeholder="Reminder title…" className="flex-1 px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/20 text-[11px] text-[#F5F5F7] placeholder:text-[#8E8E93] caret-[#FFB020] focus:outline-none focus:border-[#FFB020]" />
                              <select value={reminderDueMin} onChange={(e) => setReminderDueMin(Number(e.target.value))} onClick={(e) => e.stopPropagation()} className="px-1.5 py-1 rounded bg-[#1C1C1E] border border-white/20 text-[11px] text-[#F5F5F7] focus:outline-none">
                                <option value={5}>5m</option>
                                <option value={15}>15m</option>
                                <option value={30}>30m</option>
                                <option value={60}>1h</option>
                              </select>
                              <button type="button" onClick={(e) => { e.stopPropagation(); if (!reminderInput.trim()) return; const dueDate = new Date(Date.now() + reminderDueMin * 60000); const dueStr = dueDate.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' }); setReminders((r) => [{ id: String(Date.now()), title: reminderInput.trim(), due: dueStr, done: false }, ...r]); setReminderInput(''); }} className="px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[11px] text-[#FFB020] cursor-pointer">Add</button>
                            </div>
                            <div className="flex-1 space-y-1.5 overflow-y-auto">
                              {reminders.map((r) => (
                                <div key={r.id} className="flex items-center justify-between px-2 py-1 rounded bg-white/5 text-[11px]">
                                  <button type="button" onClick={(e) => { e.stopPropagation(); setReminders((rs) => rs.map((x) => x.id === r.id ? { ...x, done: !x.done } : x)); }} className={`text-left truncate cursor-pointer ${r.done ? 'line-through text-[#8E8E93]' : 'text-[#F5F5F7]'}`}>
                                    {r.done ? '✓ ' : '○ '}{r.title}
                                  </button>
                                  <span className="text-[9px] text-[#8E8E93]">{r.due}</span>
                                </div>
                              ))}
                            </div>
                          </div>
                        </div>
                      ) : activePanel === 'clipboard' ? (
                        <div className="h-full flex flex-col gap-2">
                          <div className="flex items-center justify-between gap-2">
                            <input type="text" value={clipSearch} onChange={(e) => setClipSearch(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} placeholder="Search clipboard history…" className="flex-1 px-2.5 py-1 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#F5F5F7]" />
                            {(['all', 'text', 'links'] as const).map((f) => (
                              <button key={f} type="button" onClick={(e) => { e.stopPropagation(); setClipFilter(f); }} className={`px-2 py-1 rounded bg-[#1C1C1E] border text-[10px] capitalize cursor-pointer ${clipFilter === f ? 'border-[#FFB020] text-[#FFB020]' : 'border-white/15 text-[#8E8E93]'}`}>{f}</button>
                            ))}
                          </div>
                          <div className="flex-1 rounded-xl bg-[#14161B] border border-white/10 p-2 space-y-1.5 overflow-y-auto">
                            {isPrivacyShieldActive ? (
                              <div className="h-full flex flex-col items-center justify-center text-center gap-2 text-xs text-[#8E8E93]">
                                <Shield className="w-5 h-5 text-[#E5484D]" />
                                <span>Clipboard history masked by Screen-Share Privacy Shield.</span>
                              </div>
                            ) : (
                              clipEntries.filter((c) => (clipFilter === 'all' || (clipFilter === 'links' ? c.isLink : !c.isLink)) && c.text.toLowerCase().includes(clipSearch.toLowerCase())).map((c) => (
                                <div key={c.id} className="flex items-center justify-between gap-2 px-2.5 py-1.5 rounded-lg bg-white/5 text-xs">
                                  <span className="truncate text-[#F5F5F7]">{c.text}</span>
                                  <div className="flex items-center gap-1.5 shrink-0">
                                    <button type="button" onClick={(e) => { e.stopPropagation(); setClipEntries((xs) => xs.map((x) => x.id === c.id ? { ...x, pinned: !x.pinned } : x)); }} className="text-[#FFB020] cursor-pointer">{c.pinned ? '★' : '☆'}</button>
                                    <button type="button" onClick={(e) => { e.stopPropagation(); void navigator.clipboard?.writeText(c.text); setLastProbeMessage('Copied entry to clipboard.'); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#FFB020] cursor-pointer">Copy</button>
                                  </div>
                                </div>
                              ))
                            )}
                          </div>
                        </div>
                      ) : activePanel === 'downloads' ? (
                        <div className="h-full rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col gap-2">
                          <div className="flex items-center justify-between gap-2 text-[10px]">
                            <span className="font-semibold" style={{ color: activeTheme.accent }}>%USERPROFILE%\Downloads</span>
                            <div className="flex items-center gap-1">
                              {(['list', 'compact', 'grid'] as DownloadsViewMode[]).map((mode) => (
                                <button
                                  key={mode}
                                  type="button"
                                  onClick={(e) => { e.stopPropagation(); setDownloadsView(mode); }}
                                  style={downloadsView === mode ? { borderColor: activeTheme.accent, color: activeTheme.accent } : undefined}
                                  className={`px-2 py-0.5 rounded border capitalize cursor-pointer ${downloadsView === mode ? 'bg-[#1C1C1E]' : 'border-white/15 text-[#8E8E93]'}`}
                                >
                                  {mode}
                                </button>
                              ))}
                              <button
                                type="button"
                                onClick={(e) => { e.stopPropagation(); setDownloadsSort((s) => (s === 'newest' ? 'name' : 'newest')); }}
                                className="px-2 py-0.5 rounded border border-white/15 bg-[#1C1C1E] text-[#F5F5F7] cursor-pointer"
                              >
                                {downloadsSort === 'newest' ? 'Sort: Newest' : 'Sort: Name'}
                              </button>
                            </div>
                          </div>
                          {(() => {
                            const sampleDownloads = [
                              { name: 'nigat-setup.ps1', meta: 'PS1 · 342 KB', badge: 'PS1', order: 1 },
                              { name: 'invoice-ethio-telecom.pdf', meta: 'PDF · 1.2 MB', badge: 'PDF', order: 2 },
                              { name: 'release-build-win-x64.zip', meta: 'ZIP · 48.6 MB', badge: 'ZIP', order: 3 },
                              { name: 'banner-preview.png', meta: 'PNG · 820 KB', badge: 'PNG', order: 4 },
                              { name: 'notes-export.txt', meta: 'TXT · 14 KB', badge: 'TXT', order: 5 },
                              { name: 'demo-capture.mp4', meta: 'MP4 · 23.8 MB', badge: 'MP4', order: 6 },
                            ];
                            const sorted = [...sampleDownloads].sort((a, b) =>
                              downloadsSort === 'name' ? a.name.localeCompare(b.name) : a.order - b.order
                            );
                            if (downloadsView === 'grid') {
                              return (
                                <div className="grid grid-cols-3 gap-2 overflow-y-auto">
                                  {sorted.map((f) => (
                                    <div key={f.name} className="rounded-lg bg-white/5 border border-white/10 p-2 flex flex-col justify-between gap-1.5">
                                      <span style={{ color: activeTheme.accent }} className="text-[9px] font-bold px-1.5 py-0.5 rounded bg-[#1C1C1E] self-start">{f.badge}</span>
                                      <div className="text-[11px] font-medium text-[#F5F5F7] truncate">{f.name}</div>
                                      <div className="text-[9.5px] text-[#8E8E93]">{f.meta}</div>
                                      <button type="button" onClick={(e) => { e.stopPropagation(); setLastProbeMessage(`Opened ${f.name}`); }} style={{ color: activeTheme.accent }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] self-start cursor-pointer">Open</button>
                                    </div>
                                  ))}
                                </div>
                              );
                            }
                            if (downloadsView === 'compact') {
                              return (
                                <div className="space-y-1 overflow-y-auto">
                                  {sorted.map((f) => (
                                    <div key={f.name} className="flex items-center justify-between px-2.5 py-1 rounded bg-white/5 text-[11px]">
                                      <span className="text-[#F5F5F7] truncate">{f.name}</span>
                                      <div className="flex items-center gap-2 shrink-0">
                                        <span className="text-[9.5px] text-[#8E8E93]">{f.meta}</span>
                                        <button type="button" onClick={(e) => { e.stopPropagation(); setLastProbeMessage(`Opened ${f.name}`); }} style={{ color: activeTheme.accent }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[9.5px] cursor-pointer">Open</button>
                                      </div>
                                    </div>
                                  ))}
                                </div>
                              );
                            }
                            return (
                              <div className="space-y-1.5 overflow-y-auto">
                                {sorted.map((f) => (
                                  <div key={f.name} className="flex items-center justify-between px-2.5 py-1.5 rounded-lg bg-white/5 text-xs">
                                    <div>
                                      <div className="text-[#F5F5F7] font-medium">{f.name}</div>
                                      <div className="text-[10px] text-[#8E8E93]">{f.meta}</div>
                                    </div>
                                    <button type="button" onClick={(e) => { e.stopPropagation(); setLastProbeMessage(`Opened ${f.name}`); }} style={{ color: activeTheme.accent }} className="px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] cursor-pointer">Open</button>
                                  </div>
                                ))}
                              </div>
                            );
                          })()}
                        </div>
                      ) : activePanel === 'controls' ? (
                        <div className="h-full flex flex-col gap-2.5">
                          <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex items-center justify-between">
                            <div>
                              <div className="text-[10px] font-semibold text-[#FFB020]">KEEP PC AWAKE</div>
                              <div className="text-xs text-[#F5F5F7]">Mode: {keepAwakeMode}</div>
                            </div>
                            <div className="flex gap-1.5">
                              {(['Off', '15m', '1h', 'Always'] as const).map((m) => (
                                <button key={m} type="button" onClick={(e) => { e.stopPropagation(); setKeepAwakeMode(m); }} className={`px-2.5 py-1 rounded bg-[#1C1C1E] border text-xs cursor-pointer ${keepAwakeMode === m ? 'border-[#FFB020] text-[#FFB020]' : 'border-white/15 text-[#F5F5F7]'}`}>{m}</button>
                              ))}
                            </div>
                          </div>
                          <div className="flex-1 grid grid-cols-3 gap-2.5">
                            <button type="button" onClick={(e) => { e.stopPropagation(); setWinDarkMode((v) => !v); }} className="rounded-xl bg-[#14161B] border border-white/10 hover:border-[#FFB020] p-3 flex flex-col items-center justify-center gap-1 cursor-pointer">
                              <span className="text-xl">🌓</span>
                              <span className="text-xs font-semibold text-[#F5F5F7]">Windows Theme</span>
                              <span className="text-[10px] text-[#FFB020]">{winDarkMode ? 'Dark Mode' : 'Light Mode'}</span>
                            </button>
                            <button type="button" onClick={(e) => { e.stopPropagation(); setShowHiddenFiles((v) => !v); }} className="rounded-xl bg-[#14161B] border border-white/10 hover:border-[#FFB020] p-3 flex flex-col items-center justify-center gap-1 cursor-pointer">
                              <span className="text-xl">👁</span>
                              <span className="text-xs font-semibold text-[#F5F5F7]">Hidden Files</span>
                              <span className="text-[10px] text-[#FFB020]">{showHiddenFiles ? 'Shown' : 'Hidden'}</span>
                            </button>
                            <button type="button" onClick={(e) => { e.stopPropagation(); triggerPillSwell('🔒 LockWorkStation()', '#FFB020', 220, 2500); }} className="rounded-xl bg-[#14161B] border border-white/10 hover:border-[#FFB020] p-3 flex flex-col items-center justify-center gap-1 cursor-pointer">
                              <span className="text-xl">🔒</span>
                              <span className="text-xs font-semibold text-[#F5F5F7]">Lock PC</span>
                              <span className="text-[10px] text-[#8E8E93]">Win+L</span>
                            </button>
                          </div>
                        </div>
                      ) : activePanel === 'shelf' ? (
                        <div className="h-full rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col gap-2">
                          <div className="flex items-center justify-between">
                            <span className="text-xs font-semibold text-[#FFB020]">Staged Shelf Files</span>
                            <button type="button" onClick={(e) => { e.stopPropagation(); setShelfFiles((xs) => [...xs, { name: `screenshot-${xs.length + 1}.png`, size: '410 KB' }]); }} className="px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#FFB020] cursor-pointer">+ Stage Sample File</button>
                          </div>
                          <div className="flex-1 space-y-1.5 overflow-y-auto">
                            {shelfFiles.map((f, idx) => (
                              <div key={idx} className="flex items-center justify-between px-2.5 py-1.5 rounded-lg bg-white/5 text-xs">
                                <span className="text-[#F5F5F7]">{f.name} · <span className="text-[#8E8E93]">{f.size}</span></span>
                                <button type="button" onClick={(e) => { e.stopPropagation(); setShelfFiles((xs) => xs.filter((_, i) => i !== idx)); }} className="text-[#8E8E93] hover:text-[#E5484D] cursor-pointer">✕</button>
                              </div>
                            ))}
                          </div>
                        </div>
                      ) : activePanel === 'converter' ? (
                        <div className="h-full grid grid-cols-2 gap-2.5">
                          <div className="rounded-xl bg-[#14161B] border border-white/10 p-4 flex flex-col items-center justify-center text-center gap-2">
                            <FileImage className="w-8 h-8 text-[#FFB020]" />
                            <div className="text-xs font-semibold text-[#F5F5F7]">Native WPF WIC Converter</div>
                            <div className="text-[10px] text-[#8E8E93]">Drop any image in Windows Nigat to convert to PNG / JPEG / BMP / GIF + resize.</div>
                          </div>
                          <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col justify-between text-xs">
                            <div>
                              <div className="text-[10px] text-[#8E8E93]">TARGET FORMAT</div>
                              <div className="mt-1 px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[#F5F5F7]">PNG / JPEG / BMP / GIF</div>
                            </div>
                            <div>
                              <div className="text-[10px] text-[#8E8E93]">RESIZE PRESET</div>
                              <div className="mt-1 px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[#F5F5F7]">1920px / 1280px / Original</div>
                            </div>
                            <button type="button" onClick={(e) => { e.stopPropagation(); setLastProbeMessage('ImageConverterService uses native WPF BitmapDecoder/Encoder.'); }} className="px-3 py-1.5 rounded-lg bg-[#FFB020] text-black font-semibold cursor-pointer">Convert Ready</button>
                          </div>
                        </div>
                      ) : activePanel === 'timers' ? (
                        <div className="h-full grid grid-cols-2 grid-rows-2 gap-2.5">
                          <div style={pomoRunning ? { borderColor: activeTheme.accent } : undefined} className="rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-col justify-between">
                            <div className="flex items-center justify-between">
                              <span style={{ color: activeTheme.accent }} className="text-[10px] font-semibold">POMODORO</span>
                              <div className="flex gap-1">
                                {(['focus', 'shortBreak', 'longBreak'] as PomodoroPhase[]).map((p) => (
                                  <button key={p} type="button" onClick={(e) => { e.stopPropagation(); setPomoRunning(false); setPomoPhase(p); setPomoSec(p === 'focus' ? 25 * 60 : p === 'shortBreak' ? 5 * 60 : 15 * 60); }} style={pomoPhase === p ? { borderColor: activeTheme.accent, color: activeTheme.accent } : undefined} className={`px-1.5 py-0.5 rounded text-[9px] border cursor-pointer ${pomoPhase === p ? '' : 'border-white/10 text-[#8E8E93]'}`}>{p === 'focus' ? '25m' : p === 'shortBreak' ? '5m' : '15m'}</button>
                                ))}
                              </div>
                            </div>
                            <input type="text" value={taskName} onChange={(e) => setTaskName(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} placeholder="Task name…" className="px-2 py-1 rounded bg-[#1C1C1E] border border-white/10 text-[11px] text-[#F5F5F7]" />
                            <div className="flex items-center justify-between">
                              <span className="text-lg font-semibold font-mono text-[#F5F5F7]">{formatTimerSeconds(pomoSec)}</span>
                              <div className="flex gap-1">
                                <button type="button" onClick={(e) => { e.stopPropagation(); setPomoRunning((r) => !r); }} style={{ color: activeTheme.accent }} className="px-2.5 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] cursor-pointer">{pomoRunning ? 'Pause' : 'Start'}</button>
                                <button type="button" onClick={(e) => { e.stopPropagation(); setPomoRunning(false); setPomoSec(pomoPhase === 'focus' ? 25 * 60 : pomoPhase === 'shortBreak' ? 5 * 60 : 15 * 60); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#8E8E93] cursor-pointer">↺</button>
                              </div>
                            </div>
                          </div>

                          <div style={countdownRunning ? { borderColor: activeTheme.accent } : undefined} className="rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-col justify-between">
                            <span className="text-[10px] font-semibold text-sky-400">COUNTDOWN</span>
                            <div className="flex gap-1">
                              {[5, 10, 25].map((m) => (
                                <button key={m} type="button" onClick={(e) => { e.stopPropagation(); setCountdownRunning(false); setCountdownMinutes(m); setCountdownSec(m * 60); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/10 text-[10px] text-[#F5F5F7] cursor-pointer">{m}m</button>
                              ))}
                              <button type="button" onClick={(e) => { e.stopPropagation(); setCountdownSec(3); setCountdownRunning(true); }} style={{ color: activeTheme.accent }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/10 text-[10px] cursor-pointer">3s</button>
                            </div>
                            <div className="flex items-center justify-between">
                              <span className="text-lg font-semibold font-mono text-[#F5F5F7]">{formatTimerSeconds(countdownSec)}</span>
                              <div className="flex gap-1">
                                <button type="button" onClick={(e) => { e.stopPropagation(); setCountdownRunning((r) => !r); }} className="px-2.5 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#F5F5F7] cursor-pointer">{countdownRunning ? 'Pause' : 'Start'}</button>
                                <button type="button" onClick={(e) => { e.stopPropagation(); setCountdownRunning(false); setCountdownSec(countdownMinutes * 60); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#8E8E93] cursor-pointer">↺</button>
                              </div>
                            </div>
                          </div>

                          <div style={stopwatchRunning ? { borderColor: activeTheme.accent } : undefined} className="rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-col justify-between">
                            <span className="text-[10px] font-semibold text-emerald-400">STOPWATCH</span>
                            <div className="text-2xl font-semibold font-mono text-[#F5F5F7]">{formatTimerSeconds(stopwatchSeconds)}</div>
                            <div className="flex gap-1.5">
                              <button type="button" onClick={(e) => { e.stopPropagation(); setStopwatchRunning((r) => !r); }} className="px-2.5 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#F5F5F7] cursor-pointer">{stopwatchRunning ? 'Pause' : 'Start'}</button>
                              <button type="button" onClick={(e) => { e.stopPropagation(); setStopwatchRunning(false); setStopwatchSeconds(0); }} className="px-2.5 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#8E8E93] cursor-pointer">Reset</button>
                            </div>
                          </div>

                          <div className="rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-col justify-between">
                            <div className="flex items-center justify-between">
                              <span className="text-[10px] font-semibold text-[#8E8E93]">ACTIVE PILL STATUS</span>
                              <span style={{ color: activeTheme.accent }} className="text-[10px] font-semibold">{runningTimerCount > 0 ? `${runningTimerCount} running` : 'Ready'}</span>
                            </div>
                            <div style={{ color: activeTheme.accent }} className="text-lg font-semibold font-mono truncate">{multiTimerSummary}</div>
                            <div className="text-[10px] text-[#8E8E93]">All 3 timers can run simultaneously</div>
                          </div>
                        </div>
                      ) : activePanel === 'stats' ? (
                        <div className="h-full flex flex-col gap-2.5">
                          <div className="grid grid-cols-3 gap-2.5 flex-1">
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col justify-center">
                              <div className="text-[10px] text-[#8E8E93]">CPU LOAD</div>
                              <div className="text-2xl font-semibold text-[#FFB020] tabular-nums">{cpuPercent}%</div>
                              <div className="h-1.5 rounded-full bg-white/10 mt-1 overflow-hidden"><div style={{ width: `${cpuPercent}%` }} className="h-full bg-[#FFB020]" /></div>
                            </div>
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col justify-center">
                              <div className="text-[10px] text-[#8E8E93]">MEMORY (RAM)</div>
                              <div className="text-2xl font-semibold text-[#F5F5F7] tabular-nums">{ramUsedGb} GB</div>
                              <div className="text-[10px] text-[#8E8E93]">{ramUsedGb} / 16 GB</div>
                            </div>
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col justify-center">
                              <div className="text-[10px] text-[#8E8E93]">SYSTEM DISK</div>
                              <div className="text-2xl font-semibold text-[#F5F5F7] tabular-nums">184 GB</div>
                              <div className="text-[10px] text-[#8E8E93]">Free of 512 GB</div>
                            </div>
                          </div>
                          <div className="grid grid-cols-2 gap-2.5 h-20">
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex items-center justify-around">
                              <div><div className="text-[10px] text-sky-400">NET ↓ DOWN</div><div className="text-base font-semibold text-[#F5F5F7] tabular-nums">{netDownKbps} KB/s</div></div>
                              <div><div className="text-[10px] text-[#FFB020]">NET ↑ UP</div><div className="text-base font-semibold text-[#F5F5F7] tabular-nums">{netUpKbps} KB/s</div></div>
                            </div>
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 flex items-center justify-between">
                              <div><div className="text-[10px] text-[#8E8E93]">BATTERY</div><div className="text-lg font-semibold text-[#1FA45B]">{batteryPercent}%</div></div>
                              <span className="text-xs text-[#8E8E93]">{isOnAc ? 'AC Charging' : 'On Battery'}</span>
                            </div>
                          </div>
                        </div>
                      ) : activePanel === 'screentime' ? (
                        <div className="h-full flex flex-col gap-2.5">
                          <div className="grid grid-cols-2 gap-2.5">
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-3"><div className="text-[10px] text-[#8E8E93]">TRACKED TODAY</div><div className="text-xl font-semibold text-[#FFB020]">3h 42m</div></div>
                            <div className="rounded-xl bg-[#14161B] border border-white/10 p-3"><div className="text-[10px] text-[#8E8E93]">FOCUS SWITCHES</div><div className="text-xl font-semibold text-[#F5F5F7]">18</div></div>
                          </div>
                          <div className="flex-1 rounded-xl bg-[#14161B] border border-white/10 p-3 space-y-2.5">
                            {[{ app: 'VS Code', dur: '2h 10m', pct: 58 }, { app: 'Windows Terminal', dur: '52m', pct: 24 }, { app: 'Google Chrome', dur: '40m', pct: 18 }].map((x) => (
                              <div key={x.app} className="space-y-1 text-xs">
                                <div className="flex justify-between"><span className="text-[#F5F5F7]">{x.app}</span><span className="text-[#8E8E93]">{x.dur} ({x.pct}%)</span></div>
                                <div className="h-1.5 rounded-full bg-white/10 overflow-hidden"><div style={{ width: `${x.pct}%` }} className="h-full bg-[#FFB020]" /></div>
                              </div>
                            ))}
                          </div>
                        </div>
                      ) : activePanel === 'weather' ? (
                        <div className="h-full flex flex-col gap-2.5">
                          <div className="flex items-center justify-between gap-2">
                            <input type="text" value={weatherCityInput} onChange={(e) => setWeatherCityInput(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} className="px-2.5 py-1 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#F5F5F7]" />
                            <button type="button" onClick={(e) => { e.stopPropagation(); void refreshLiveWeather(); }} className="px-3 py-1 rounded-lg bg-[#1C1C1E] border border-white/15 hover:border-[#FFB020] text-xs text-[#FFB020] cursor-pointer">Live Sync</button>
                          </div>
                          <div className="flex-1 rounded-xl bg-[#14161B] border border-white/10 p-4 flex items-center justify-between">
                            <div>
                              <div className="text-base font-semibold text-[#F5F5F7]">{weatherData.city}</div>
                              <div className="text-xs text-[#8E8E93]">{weatherData.cond}</div>
                              <div className="text-xs text-[#FFB020] mt-2">Humidity {weatherData.hum}% · Wind {weatherData.wind} km/h</div>
                            </div>
                            <div className="flex items-center gap-3">
                              <span className="text-4xl">{weatherData.icon}</span>
                              <span className="text-4xl font-semibold text-[#F5F5F7]">{weatherData.temp}°</span>
                            </div>
                          </div>
                        </div>
                      ) : activePanel === 'links' ? (
                        <div className="h-full rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-wrap content-start gap-2.5">
                          {linksList.map((l) => (
                            <a key={l.id} href={l.url} target="_blank" rel="noreferrer" onClick={(e) => e.stopPropagation()} className="w-[190px] p-2.5 rounded-lg bg-white/5 border border-white/10 hover:border-[#FFB020] transition-colors">
                              <div className="text-xs font-semibold text-[#F5F5F7]">{l.title}</div>
                              <div className="text-[10px] text-[#FFB020] truncate">{l.url}</div>
                            </a>
                          ))}
                          <button type="button" onClick={(e) => { e.stopPropagation(); setLinksList((ls) => [...ls, { id: String(Date.now()), title: 'Addis Tech', url: 'https://ethiopia.dev' }]); }} className="w-[190px] p-2.5 rounded-lg border border-dashed border-white/20 text-xs text-[#8E8E93] hover:text-[#FFB020] cursor-pointer">+ Add Shortcut</button>
                        </div>
                      ) : activePanel === 'emoji' ? (
                        <div className="h-full flex flex-col gap-2">
                          <input type="text" value={emojiSearch} onChange={(e) => setEmojiSearch(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} placeholder="Search emoji…" className="px-2.5 py-1 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#F5F5F7]" />
                          <div className="flex-1 rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-wrap content-start gap-1.5 overflow-y-auto">
                            {['🔥','✨','🚀','✅','⚡','🎯','💡','🎉','❤️','💛','💚','☕','🇪🇹','🦁','🎧','🎵','💻','🛠️','📌','📝','📅','⏱️','🔔','🎨'].map((g) => (
                              <button key={g} type="button" onClick={(e) => { e.stopPropagation(); void navigator.clipboard?.writeText(g); setLastProbeMessage(`Copied ${g}`); }} className="w-10 h-10 rounded-lg bg-white/5 hover:border hover:border-[#FFB020] text-xl cursor-pointer">{g}</button>
                            ))}
                          </div>
                        </div>
                      ) : activePanel === 'color' ? (
                        <div className="h-full grid grid-cols-3 gap-2.5">
                          <div className="rounded-xl bg-[#14161B] border border-white/10 p-4 flex flex-col items-center justify-center">
                            <div style={{ backgroundColor: pickedHex }} className="w-24 h-24 rounded-2xl border border-white/20" />
                            <span className="mt-2 font-mono text-xs text-[#F5F5F7]">{pickedHex}</span>
                          </div>
                          <div className="col-span-2 rounded-xl bg-[#14161B] border border-white/10 p-3 flex flex-col justify-between">
                            <div className="text-xs text-[#8E8E93]">GDI Eyedropper swatches (Windows Nigat samples pixel under cursor):</div>
                            <div className="flex gap-2">
                              {['#FFB020', '#4ADE80', '#38BDF8', '#FB7185', '#A855F7'].map((hex) => (
                                <button key={hex} type="button" style={{ backgroundColor: hex }} onClick={(e) => { e.stopPropagation(); setPickedHex(hex); void navigator.clipboard?.writeText(hex); }} className="w-9 h-9 rounded-lg border border-white/25 cursor-pointer" />
                              ))}
                            </div>
                            <button type="button" onClick={(e) => { e.stopPropagation(); void navigator.clipboard?.writeText(pickedHex); setLastProbeMessage(`Copied ${pickedHex}`); }} className="px-3 py-1.5 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#FFB020] cursor-pointer">Copy {pickedHex}</button>
                          </div>
                        </div>
                      ) : activePanel === 'message' ? (
                        <div className="h-full rounded-xl bg-[#14161B] border border-white/10 p-4 flex flex-col justify-between">
                          <div className="flex items-center justify-between">
                            <span className="text-xs font-semibold text-[#FFB020]">CUSTOM NOTCH BANNER</span>
                            <label className="inline-flex items-center gap-1.5 text-xs text-[#F5F5F7] cursor-pointer">
                              <input type="checkbox" checked={bannerPinned} onChange={(e) => setBannerPinned(e.target.checked)} />
                              <span>Show on collapsed pill</span>
                            </label>
                          </div>
                          <input type="text" value={bannerText} onChange={(e) => setBannerText(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} className="px-3 py-2 rounded-lg bg-[#1C1C1E] border border-white/15 text-sm text-[#F5F5F7]" />
                          <div className="mx-auto px-5 py-2 rounded-full bg-black border border-white/20 text-xs font-semibold text-[#FFB020]">
                            ● {isPrivacyShieldActive ? '••••••••••••' : bannerText || 'SHIP WITH PURPOSE'}
                          </div>
                        </div>
                      ) : activePanel === 'sounds' ? (
                        <div className="h-full flex flex-col justify-between gap-2">
                          <div className="flex items-center justify-between">
                            <div className="flex gap-1">
                              {[0, 15, 30, 60].map((m) => (
                                <button key={m} type="button" onClick={(e) => { e.stopPropagation(); setFadeMinutes(m); }} className={`px-2 py-0.5 rounded bg-[#1C1C1E] border text-[10px] cursor-pointer ${fadeMinutes === m ? 'border-[#FFB020] text-[#FFB020]' : 'border-white/15 text-[#8E8E93]'}`}>{m === 0 ? 'Timer: Off' : `${m}m`}</button>
                              ))}
                            </div>
                            <button type="button" onClick={(e) => { e.stopPropagation(); setActiveSound('none'); }} className="px-2.5 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#E5484D] cursor-pointer">Stop All</button>
                          </div>
                          <div className="grid grid-cols-4 grid-rows-2 gap-2 flex-1">
                            {(
                              [
                                { id: 'rain', t: '🌧 Rain' },
                                { id: 'forest', t: '🌲 Forest' },
                                { id: 'coffee', t: '☕ Coffee' },
                                { id: 'office', t: '🏢 Office' },
                                { id: 'lofi', t: '🎧 Lo-Fi' },
                                { id: 'fireworks', t: '🎆 Spark' },
                                { id: 'whispers', t: '🌬 Air' },
                                { id: 'waves', t: '🌊 Waves' },
                              ] as Array<{ id: AmbientSoundId; t: string }>
                            ).map((item) => (
                              <button key={item.id} type="button" onClick={(e) => { e.stopPropagation(); setActiveSound((cur) => cur === item.id ? 'none' : item.id); }} className={`rounded-xl bg-[#14161B] border text-xs font-semibold cursor-pointer ${activeSound === item.id ? 'border-[#FFB020] text-[#FFB020]' : 'border-white/10 text-[#F5F5F7]'}`}>{item.t}</button>
                            ))}
                          </div>
                          <div className="flex items-center gap-3 px-3 py-1.5 rounded-xl bg-[#14161B] border border-white/10">
                            <span className="text-[11px] text-[#8E8E93]">Volume</span>
                            <input type="range" min={0} max={100} value={soundVolume} onClick={(e) => e.stopPropagation()} onChange={(e) => setSoundVolume(Number(e.target.value))} className="flex-1 accent-[#FFB020] cursor-pointer" />
                            <span className="text-xs font-mono text-[#FFB020]">{soundVolume}%</span>
                          </div>
                        </div>
                      ) : activePanel === 'snippets' ? (
                        <div className="h-full rounded-xl bg-[#14161B] border border-white/10 p-3 space-y-2 overflow-y-auto">
                          {snippets.map((s) => (
                            <div key={s.id} className="flex items-center justify-between px-3 py-2 rounded-lg bg-white/5 text-xs">
                              <div className="min-w-0 pr-2">
                                <div className="font-semibold text-[#FFB020]">{s.trigger}</div>
                                <div className="text-[#F5F5F7] truncate">{s.content}</div>
                              </div>
                              <button type="button" onClick={(e) => { e.stopPropagation(); void navigator.clipboard?.writeText(s.content); setLastProbeMessage(`Copied snippet ${s.trigger}`); }} className="px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#FFB020] cursor-pointer">Copy</button>
                            </div>
                          ))}
                          <button type="button" onClick={(e) => { e.stopPropagation(); setSnippets((xs) => [...xs, { id: String(Date.now()), trigger: '/sig', content: 'Sent via Nigat (ንጋት)' }]); }} className="px-3 py-1 rounded bg-[#1C1C1E] border border-white/15 text-xs text-[#8E8E93] cursor-pointer">+ Add Sample Snippet</button>
                        </div>
                      ) : activePanel === 'scratchpad' ? (
                        <textarea value={scratchText} onChange={(e) => setScratchText(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} className="w-full h-full rounded-xl bg-[#14161B] border border-white/15 p-3 text-xs text-[#F5F5F7] resize-none focus:outline-none focus:border-[#FFB020]" />
                      ) : activePanel === 'notes' ? (
                        <div className="h-full grid grid-cols-3 gap-2.5">
                          {isPrivacyShieldActive ? (
                            <div className="col-span-3 rounded-xl bg-[#14161B] border border-[#E5484D]/35 p-5 flex flex-col items-center justify-center text-center gap-2.5">
                              <Shield className="w-6 h-6 text-[#E5484D]" />
                              <div className="text-xs font-semibold text-[#F5F5F7]">Notes Masked · Screen-Share Privacy Shield Active</div>
                              <p className="text-[11px] text-[#8E8E93]">Private notes are hidden during screen sharing. Click the shield icon in the header to reveal.</p>
                            </div>
                          ) : (
                            <>
                              <div className="rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-col gap-2">
                                <div className="flex items-center justify-between">
                                  <input type="text" value={noteSearch} onChange={(e) => setNoteSearch(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} placeholder="Search…" className="w-24 px-2 py-1 rounded bg-[#1C1C1E] border border-white/10 text-[10px] text-[#F5F5F7]" />
                                  <button
                                    type="button"
                                    onClick={(e) => {
                                      e.stopPropagation();
                                      const id = String(Date.now());
                                      setSimNotes((ns) => [{ id, title: 'New note', body: '' }, ...ns]);
                                      setSelectedNoteId(id);
                                      setTimeout(() => {
                                        noteTitleInputRef.current?.focus();
                                        noteTitleInputRef.current?.select();
                                      }, 10);
                                    }}
                                    style={{ color: activeTheme.accent }}
                                    className="px-2 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] cursor-pointer"
                                  >
                                    + New
                                  </button>
                                </div>
                                <div className="flex-1 space-y-1 overflow-y-auto">
                                  {simNotes.filter((n) => n.title.toLowerCase().includes(noteSearch.toLowerCase())).map((n) => (
                                    <button key={n.id} type="button" onClick={(e) => { e.stopPropagation(); setSelectedNoteId(n.id); }} style={n.id === activeNote?.id ? { borderColor: activeTheme.accent, color: activeTheme.accent } : undefined} className={`w-full text-left px-2 py-1.5 rounded text-[11px] truncate cursor-pointer ${n.id === activeNote?.id ? 'bg-white/5 border' : 'text-[#F5F5F7] hover:bg-white/5'}`}>{n.title || 'Untitled note'}</button>
                                  ))}
                                </div>
                              </div>
                              <div className="col-span-2 rounded-xl bg-[#14161B] border border-white/10 p-2.5 flex flex-col gap-2">
                                <div className="flex justify-between text-[10px]">
                                  <span className="text-[#1FA45B]">Saved locally</span>
                                  <div className="flex gap-1.5">
                                    <button type="button" onClick={(e) => { e.stopPropagation(); exportNotesToTxt(); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[#F5F5F7] cursor-pointer">Export</button>
                                    <button type="button" onClick={(e) => { e.stopPropagation(); void navigator.clipboard?.writeText(activeNote?.body ?? ''); setCopiedNote(true); setTimeout(() => setCopiedNote(false), 1000); }} className="px-2 py-0.5 rounded bg-[#1C1C1E] border border-white/15 text-[#F5F5F7] cursor-pointer">{copiedNote ? 'Copied' : 'Copy'}</button>
                                  </div>
                                </div>
                                <input
                                  ref={noteTitleInputRef}
                                  type="text"
                                  value={activeNote?.title ?? ''}
                                  onChange={(e) => {
                                    const nextTitle = e.target.value;
                                    setSimNotes((ns) => ns.map((n) => n.id === activeNote?.id ? { ...n, title: nextTitle } : n));
                                  }}
                                  onKeyDown={(e) => {
                                    if (e.key === 'Enter') {
                                      e.preventDefault();
                                      noteBodyRef.current?.focus();
                                    }
                                  }}
                                  onFocus={() => setIsInputFocused(true)}
                                  onBlur={() => setIsInputFocused(false)}
                                  onClick={(e) => e.stopPropagation()}
                                  placeholder="Enter note name…"
                                  style={{ color: activeTheme.accent }}
                                  className="px-2.5 py-1 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs font-semibold placeholder:text-[#8E8E93] focus:outline-none focus:border-[#FFB020]"
                                />
                                <textarea
                                  ref={noteBodyRef}
                                  value={activeNote?.body ?? ''}
                                  onChange={(e) => {
                                    const v = e.target.value;
                                    setSimNotes((ns) => ns.map((n) => n.id === activeNote?.id ? { ...n, body: v } : n));
                                  }}
                                  onFocus={() => setIsInputFocused(true)}
                                  onBlur={() => setIsInputFocused(false)}
                                  onClick={(e) => e.stopPropagation()}
                                  placeholder="Write your note..."
                                  className="flex-1 rounded-lg bg-[#1C1C1E] border border-white/15 p-2 text-xs text-[#F5F5F7] resize-none focus:outline-none focus:border-[#FFB020]"
                                />
                              </div>
                            </>
                          )}
                        </div>
                      ) : activePanel === 'remote' ? (
                        <div className="h-full flex flex-col gap-2">
                          <div className="flex items-center justify-between text-xs">
                            <div className="flex items-center gap-2">
                              <span className="font-semibold text-[#FFB020]">Phone Remote (LAN Wi-Fi)</span>
                              <span className={`text-[10px] ${remoteRunning ? 'text-[#1FA45B]' : 'text-[#8E8E93]'}`}>
                                {remoteRunning ? 'Live on Wi-Fi' : 'Stopped'}
                              </span>
                            </div>
                            <div className="flex items-center gap-1.5">
                              <button
                                type="button"
                                onClick={(e) => {
                                  e.stopPropagation();
                                  setShowPhoneMockup((v) => !v);
                                }}
                                className="px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#F5F5F7] cursor-pointer"
                              >
                                {showPhoneMockup ? 'Hide Phone' : 'Live Phone Mockup'}
                              </button>
                              <button
                                type="button"
                                onClick={(e) => {
                                  e.stopPropagation();
                                  setRemotePin(String(Math.floor(100000 + Math.random() * 899999)));
                                  setRemoteToken(Math.random().toString(16).slice(2, 14));
                                  setRemoteLastAction('Rotated pairing token & 6-digit PIN');
                                }}
                                className="px-2 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#F5F5F7] cursor-pointer"
                              >
                                Rotate PIN
                              </button>
                              <button
                                type="button"
                                onClick={(e) => { e.stopPropagation(); setRemoteRunning((r) => !r); }}
                                className="px-2.5 py-1 rounded bg-[#1C1C1E] border border-[#FFB020]/50 text-[10px] text-[#FFB020] cursor-pointer"
                              >
                                {remoteRunning ? 'Stop' : 'Start'}
                              </button>
                            </div>
                          </div>
                          <div className="flex-1 grid grid-cols-12 gap-3 items-center">
                            <div className="col-span-4 bg-white rounded-xl p-2 flex items-center justify-center aspect-square max-h-[168px] mx-auto">
                              {remoteQrSvg ? (
                                <div className="w-full h-full [&>svg]:w-full [&>svg]:h-full" dangerouslySetInnerHTML={{ __html: remoteQrSvg }} />
                              ) : (
                                <Smartphone className="w-10 h-10 text-black" />
                              )}
                            </div>
                            <div className="col-span-8 space-y-2">
                              <div className="p-2.5 rounded-xl bg-[#14161B] border border-white/10">
                                <div className="text-[9px] font-semibold text-[#8E8E93]">1. SCAN QR WITH PHONE CAMERA (SAME WI-FI)</div>
                                <div className="text-[11px] font-mono text-[#F5F5F7] mt-1 truncate">
                                  {remoteRunning ? 'http://192.168.1.42:48290' : 'Click Start to bind user-space LAN port'}
                                </div>
                              </div>
                              <div className="grid grid-cols-2 gap-2">
                                <div className="p-2 rounded-xl bg-[#14161B] border border-white/10">
                                  <div className="text-[9px] text-[#8E8E93]">PAIRING PIN</div>
                                  <div className="text-base font-bold font-mono text-[#FFB020]">{remotePin}</div>
                                </div>
                                <div className="p-2 rounded-xl bg-[#14161B] border border-white/10">
                                  <div className="text-[9px] text-[#8E8E93]">REQUESTS</div>
                                  <div className="text-base font-bold font-mono text-[#1FA45B]">{remoteRequestsCount}</div>
                                </div>
                              </div>
                              <div className="text-[10px] text-[#8E8E93] truncate">{remoteLastAction}</div>
                            </div>
                          </div>
                        </div>
                      ) : activePanel === 'ports' ? (
                        <div className="h-full flex flex-col gap-2">
                          <div className="flex items-center justify-between gap-2">
                            <input
                              type="text"
                              value={portsFilter}
                              onChange={(e) => setPortsFilter(e.target.value)}
                              onFocus={() => setIsInputFocused(true)}
                              onBlur={() => setIsInputFocused(false)}
                              onClick={(e) => e.stopPropagation()}
                              placeholder="Filter port or process (e.g. 3000, node)…"
                              className="flex-1 px-2.5 py-1 rounded-lg bg-[#1C1C1E] border border-white/15 text-xs text-[#F5F5F7]"
                            />
                            <button
                              type="button"
                              onClick={(e) => { e.stopPropagation(); setPortsDevOnly((v) => !v); }}
                              className={`px-2.5 py-1 rounded bg-[#1C1C1E] border text-[10px] cursor-pointer ${portsDevOnly ? 'border-[#FFB020] text-[#FFB020]' : 'border-white/15 text-[#8E8E93]'}`}
                            >
                              {portsDevOnly ? 'Dev Ports' : 'All Ports'}
                            </button>
                          </div>
                          <div className="flex-1 rounded-xl bg-[#14161B] border border-white/10 p-2 space-y-1.5 overflow-y-auto">
                            {simPorts
                              .filter((p) => (!portsDevOnly || p.dev || portsFilter.trim()) && (`${p.port} ${p.process} ${p.pid}`.toLowerCase().includes(portsFilter.toLowerCase())))
                              .map((p) => {
                                const armed = armedKillPid === p.pid;
                                return (
                                  <div key={p.pid} className={`flex items-center justify-between px-2.5 py-1.5 rounded-lg border text-xs ${armed ? 'border-[#E5484D] bg-[#E5484D]/10' : 'border-white/10 bg-white/5'}`}>
                                    <div className="flex items-center gap-2">
                                      <span className="font-mono font-bold text-[#FFB020] w-12">:{p.port}</span>
                                      <span className="text-[#F5F5F7]">{p.process}</span>
                                      <span className="text-[10px] text-[#8E8E93]">PID {p.pid}</span>
                                    </div>
                                    <button
                                      type="button"
                                      onClick={(e) => {
                                        e.stopPropagation();
                                        if (!armed) {
                                          setArmedKillPid(p.pid);
                                          return;
                                        }
                                        setSimPorts((xs) => xs.filter((x) => x.pid !== p.pid));
                                        setArmedKillPid(null);
                                        setLastProbeMessage(`Stopped ${p.process} on :${p.port}`);
                                      }}
                                      className={`px-2.5 py-0.5 rounded text-[10px] font-medium border cursor-pointer ${armed ? 'bg-[#E5484D] border-[#E5484D] text-white' : 'bg-[#1C1C1E] border-white/15 text-[#E5484D]'}`}
                                    >
                                      {armed ? 'Confirm Kill' : 'Kill'}
                                    </button>
                                  </div>
                                );
                              })}
                          </div>
                        </div>
                      ) : activePanel === 'devtools' ? (
                        <div className="h-full flex flex-col gap-2">
                          <div className="flex items-center justify-between gap-1">
                            <div className="flex items-center gap-1">
                              {(['jwt', 'json', 'base64', 'uuid', 'timestamp'] as const).map((t) => (
                                <button
                                  key={t}
                                  type="button"
                                  onClick={(e) => {
                                    e.stopPropagation();
                                    setDevToolTab(t);
                                    if (t === 'uuid' || t === 'timestamp') {
                                      runDevTool('primary', t);
                                    } else {
                                      setDevStatus(`Offline ${t.toUpperCase()} tool ready.`);
                                    }
                                  }}
                                  className={`px-2 py-1 rounded bg-[#1C1C1E] border text-[10px] uppercase cursor-pointer ${devToolTab === t ? 'border-[#FFB020] text-[#FFB020]' : 'border-white/15 text-[#8E8E93]'}`}
                                >
                                  {t}
                                </button>
                              ))}
                            </div>
                            <div className="flex items-center gap-1">
                              <button type="button" onClick={(e) => { e.stopPropagation(); runDevTool('primary'); }} className="px-2.5 py-1 rounded bg-[#FFB020] text-black text-[10px] font-semibold cursor-pointer">
                                {devToolTab === 'jwt' ? 'Decode' : devToolTab === 'json' ? 'Format' : devToolTab === 'base64' ? 'Encode' : devToolTab === 'uuid' ? 'Gen 5' : 'Convert'}
                              </button>
                              {devToolTab !== 'jwt' && (
                                <button type="button" onClick={(e) => { e.stopPropagation(); runDevTool('secondary'); }} className="px-2 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#F5F5F7] cursor-pointer">
                                  {devToolTab === 'json' ? 'Minify' : devToolTab === 'base64' ? 'Decode' : devToolTab === 'uuid' ? 'UPPER' : 'Now'}
                                </button>
                              )}
                            </div>
                          </div>
                          <div className="flex-1 grid grid-cols-2 gap-2 min-h-0">
                            <textarea
                              value={devInput}
                              onChange={(e) => setDevInput(e.target.value)}
                              onFocus={() => setIsInputFocused(true)}
                              onBlur={() => setIsInputFocused(false)}
                              onClick={(e) => e.stopPropagation()}
                              placeholder="Paste JWT, JSON, Base64, or Unix timestamp…"
                              className="rounded-xl bg-[#14161B] border border-white/15 p-2 text-[11px] font-mono text-[#F5F5F7] resize-none focus:outline-none focus:border-[#FFB020]"
                            />
                            <textarea
                              readOnly
                              value={devOutput}
                              onClick={(e) => e.stopPropagation()}
                              placeholder="Output appears offline here…"
                              className="rounded-xl bg-[#14161B] border border-white/10 p-2 text-[11px] font-mono text-[#1FA45B] resize-none focus:outline-none"
                            />
                          </div>
                          <div className="text-[10px] text-[#8E8E93] truncate">{devStatus}</div>
                        </div>
                      ) : activePanel === 'macros' ? (
                        <div className="h-full flex flex-col gap-2">
                          <div className="flex items-center justify-between">
                            <span className="text-xs font-semibold text-[#FFB020]">One-Click Dev Macros (Synced to Phone)</span>
                            <button
                              type="button"
                              onClick={(e) => { e.stopPropagation(); setAddMacroOpen((o) => !o); }}
                              className="px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#F5F5F7] cursor-pointer"
                            >
                              {addMacroOpen ? 'Close' : '+ New Macro'}
                            </button>
                          </div>
                          {addMacroOpen && (
                            <div className="grid grid-cols-5 gap-1.5">
                              <input type="text" value={newMacroLabel} onChange={(e) => setNewMacroLabel(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} placeholder="Label (e.g. Build)" className="col-span-2 px-2 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#F5F5F7]" />
                              <input type="text" value={newMacroCmd} onChange={(e) => setNewMacroCmd(e.target.value)} onFocus={() => setIsInputFocused(true)} onBlur={() => setIsInputFocused(false)} onClick={(e) => e.stopPropagation()} placeholder="Command" className="col-span-2 px-2 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] font-mono text-[#F5F5F7]" />
                              <button
                                type="button"
                                onClick={(e) => {
                                  e.stopPropagation();
                                  if (!newMacroCmd.trim()) return;
                                  setSimMacros((xs) => [...xs, { id: `mac-${Date.now()}`, label: newMacroLabel.trim() || 'Custom', category: 'Custom', command: newMacroCmd.trim() }]);
                                  setNewMacroLabel('');
                                  setNewMacroCmd('');
                                  setAddMacroOpen(false);
                                }}
                                className="rounded bg-[#FFB020] text-black text-[10px] font-semibold cursor-pointer"
                              >
                                Save
                              </button>
                            </div>
                          )}
                          <div className="flex-1 space-y-1.5 overflow-y-auto">
                            {simMacros.map((m) => (
                              <div key={m.id} className="flex items-center justify-between px-3 py-1.5 rounded-lg bg-[#14161B] border border-white/10 text-xs">
                                <div>
                                  <div className="font-medium text-[#F5F5F7]">{m.label}</div>
                                  <div className="text-[10px] font-mono text-[#8E8E93]">{m.command}</div>
                                </div>
                                <div className="flex items-center gap-1.5">
                                  <button
                                    type="button"
                                    onClick={(e) => {
                                      e.stopPropagation();
                                      triggerPillSwell(`⚡ ${m.label}`, '#FFB020', 220, 2200);
                                      setLastProbeMessage(`Executed macro: ${m.command}`);
                                    }}
                                    className="px-2.5 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[10px] text-[#FFB020] cursor-pointer"
                                  >
                                    Run
                                  </button>
                                  <button
                                    type="button"
                                    onClick={(e) => { e.stopPropagation(); setSimMacros((xs) => xs.filter((x) => x.id !== m.id)); }}
                                    className="p-1 text-[#8E8E93] hover:text-[#E5484D] cursor-pointer"
                                  >
                                    <Trash2 className="w-3 h-3" />
                                  </button>
                                </div>
                              </div>
                            ))}
                          </div>
                        </div>
                      ) : activePanel === 'license' ? (
                        <div className="h-full flex flex-col justify-between p-1">
                          <div className="flex items-center justify-between">
                            <div>
                              <div className="text-sm font-semibold text-[#FFB020]">
                                {trialMode === 'licensed' ? `Licensed · ${licensedBuyer}` : trialMode === 'expired' ? 'Free Tier (Clock & Calendar)' : `Trial Active (${simDaysRemaining}d left)`}
                              </div>
                              <div className="text-[10px] font-mono text-[#8E8E93] flex items-center gap-1.5">
                                <span>Device ID: {simDeviceId}</span>
                                <button
                                  type="button"
                                  onClick={(e) => {
                                    e.stopPropagation();
                                    void navigator.clipboard?.writeText(simDeviceId);
                                    setLicenseFeedback('Copied Device ID.');
                                  }}
                                  className="text-[#FFB020] hover:underline cursor-pointer inline-flex items-center gap-0.5"
                                >
                                  <Copy className="w-2.5 h-2.5" />
                                  <span>Copy</span>
                                </button>
                              </div>
                            </div>
                            <div className="flex items-center gap-1.5">
                              <button
                                type="button"
                                onClick={(e) => {
                                  e.stopPropagation();
                                  setLicenseFeedback('Cloud entitlement synced cleanly.');
                                }}
                                className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md bg-[#1C1C1E] border border-[#FFB020]/50 text-xs text-[#FFB020] cursor-pointer"
                              >
                                <RefreshCw className="w-3 h-3" />
                                <span>Sync Cloud</span>
                              </button>
                              <button
                                type="button"
                                onClick={(e) => { e.stopPropagation(); exportNotesToTxt(); }}
                                className="px-2.5 py-1 rounded-md bg-[#1C1C1E] border border-white/15 hover:border-[#FFB020] text-xs text-[#F5F5F7] cursor-pointer"
                              >
                                Export Data
                              </button>
                            </div>
                          </div>
                          <div className="p-2.5 rounded-xl bg-[#14161B] border border-white/10 text-[11px] text-[#8E8E93]">
                            Share your Device ID via Telegram (@BirukGII) to unlock Pro instantly from the Admin Dashboard, or paste an offline ECDSA P-256 key below.
                          </div>
                          <div className="flex items-center gap-2">
                            <input
                              type="text"
                              value={licenseKeyStub}
                              onChange={(e) => { setLicenseKeyStub(e.target.value); setLicenseFeedback(''); }}
                              onFocus={() => setIsInputFocused(true)}
                              onBlur={() => setIsInputFocused(false)}
                              onClick={(e) => e.stopPropagation()}
                              placeholder="Paste license key (NIGAT-XXXX-…)"
                              className="flex-1 px-3 py-1.5 rounded-lg bg-[#1C1C1E] border border-white/15 focus:border-[#FFB020] focus:outline-none text-xs font-mono text-[#F5F5F7]"
                            />
                            <button
                              type="button"
                              onClick={(e) => { e.stopPropagation(); activateSimulatedKey(licenseKeyStub); }}
                              className="px-3.5 py-1.5 rounded-lg bg-[#FFB020] text-black text-xs font-semibold cursor-pointer"
                            >
                              Activate
                            </button>
                          </div>
                          {licenseFeedback && <div className="text-[11px] text-[#1FA45B]">{licenseFeedback}</div>}
                        </div>
                      ) : (
                        <div className="h-full rounded-xl bg-[#14161B] border border-white/10 p-4 flex flex-col justify-between">
                          <div className="flex justify-between items-center">
                            <span className="text-xs font-semibold text-[#FFB020]">Power &amp; Battery</span>
                            <span className="text-xs text-[#1FA45B]">{isOnAc ? 'Charging / AC' : 'On Battery'}</span>
                          </div>
                          <div>
                            <div className="text-3xl font-semibold text-[#F5F5F7]">{batteryPercent}%</div>
                            <div className="h-2 rounded-full bg-white/10 mt-2 overflow-hidden"><div style={{ width: `${batteryPercent}%` }} className="h-full bg-[#1FA45B]" /></div>
                          </div>
                          <div className="flex items-center justify-between text-xs">
                            <button type="button" onClick={(e) => { e.stopPropagation(); setPowerCutAlertEnabled((v) => !v); }} className="px-3 py-1 rounded bg-[#1C1C1E] border border-white/15 text-[#F5F5F7] cursor-pointer">Power-cut alert: {powerCutAlertEnabled ? 'On' : 'Off'}</button>
                            <span className="text-[#8E8E93]">Warn {lowThreshold}% · Crit {criticalThreshold}%</span>
                          </div>
                        </div>
                      )}
                    </div>

                    {/* Tier 3: Bottom Scrollable Floating Dock (Always visible for Freemium Home/Calendar/License switching) */}
                    <div className="pt-2 flex items-center justify-center shrink-0">
                      <div style={{ backgroundColor: activeTheme.dockBg }} className="max-w-full overflow-x-auto inline-flex items-center gap-0.5 p-1 rounded-xl border border-white/15 shadow-lg">
                        {visibleOrderedPanels.map((id) => {
                          const meta = PANEL_META[id];
                          const Icon = meta.Icon;
                          const active = activePanel === id;
                          const gated = !hasProAccess && !FREE_PANEL_IDS.has(id);
                          return (
                            <button
                              key={id}
                              type="button"
                              title={meta.label}
                              onClick={(e) => {
                                e.stopPropagation();
                                switchPanel(id);
                              }}
                              style={active ? { backgroundColor: activeTheme.accent, color: '#000000' } : undefined}
                              className={`p-1.5 rounded-lg shrink-0 transition-all cursor-pointer ${
                                gated ? 'opacity-45' : ''
                              } ${
                                active
                                  ? ''
                                  : 'text-[#8E8E93] hover:text-[#F5F5F7] hover:bg-white/10'
                              }`}
                            >
                              <Icon className="w-3 h-3" />
                            </button>
                          );
                        })}
                      </div>
                    </div>
                  </div>
                </div>
              </div>
            )}

            {isFullscreenApp ? (
              <div className="absolute inset-0 z-20 bg-[#07090D] flex flex-col items-center justify-center p-8 text-center space-y-3">
                <div className="text-sm font-semibold text-[#F5F5F7]">Fullscreen Application Active</div>
                <p className="text-xs text-[#8E8E93] max-w-md">
                  NotchWindow stepped aside automatically and restores on exit.
                </p>
              </div>
            ) : (
              <div className="mx-auto mt-16 w-[88%] max-w-[660px] rounded-lg border border-white/15 bg-[#0C0C0C]/95 shadow-2xl overflow-hidden">
                <div className="flex items-center justify-between px-3 py-2 bg-[#1B1D22] border-b border-white/10">
                  <div className="flex items-center gap-2 text-xs text-[#F5F5F7]">
                    <Terminal className="w-3.5 h-3.5 text-[#8E8E93]" />
                    <span>Windows Terminal — PowerShell</span>
                  </div>
                  <span className="text-[11px] text-[#8E8E93]">
                    {terminalFocused ? 'Foreground Focused' : 'Unfocused'}
                  </span>
                </div>
                <div className="p-4 font-mono text-xs leading-relaxed space-y-2">
                  <p className="text-[#8E8E93]">PS C:\dev\nigat-wpf&gt; dotnet test</p>
                  <p className="text-[#1FA45B]">Passed! - All Nigat C#/.NET 8 tests passed</p>
                  <div className="flex items-center gap-2 pt-1">
                    <span className="text-[#FFB020]">PS C:\dev\nigat-wpf&gt;</span>
                    <input
                      ref={terminalInputRef}
                      type="text"
                      value={terminalCommand}
                      onChange={(e) => setTerminalCommand(e.target.value)}
                      onFocus={() => setTerminalFocused(true)}
                      onBlur={() => setTerminalFocused(false)}
                      aria-label="Simulated Windows Terminal command input"
                      className="flex-1 bg-transparent text-[#F5F5F7] focus:outline-none caret-[#FFB020]"
                    />
                  </div>
                </div>
              </div>
            )}

            {showAltTab && !isFullscreenApp && (
              <div className="absolute inset-0 z-20 bg-black/55 backdrop-blur-sm flex items-center justify-center p-6">
                <div className="w-full max-w-md rounded-xl border border-white/15 bg-[#1C1C1E]/95 p-5 space-y-4 shadow-2xl">
                  <div className="flex items-center justify-between">
                    <span className="text-sm font-semibold text-[#F5F5F7]">Windows Task Switcher (Alt+Tab)</span>
                    <span className="text-xs text-[#1FA45B]">Nigat excluded</span>
                  </div>
                  <div className="grid grid-cols-3 gap-3">
                    {['Windows Terminal', 'VS Code', 'File Explorer'].map((app, index) => (
                      <div key={app} className={`p-3 rounded-lg border text-center space-y-1.5 ${index === 0 ? 'border-[#FFB020] bg-[#FFB020]/10' : 'border-white/10 bg-black/30'}`}>
                        <Layers className="w-4 h-4 mx-auto text-[#F5F5F7]" />
                        <p className="text-[11px] text-[#F5F5F7] truncate">{app}</p>
                      </div>
                    ))}
                  </div>
                </div>
              </div>
            )}

            {!isFullscreenApp && (
              <>
                {trayMenuOpen && (
                  <div onClick={(e) => e.stopPropagation()} className="absolute bottom-11 right-3 z-40 w-56 rounded-lg border border-black/15 bg-[#F8F9FA] text-[#111827] shadow-2xl py-1 text-xs">
                    <div className="px-3 py-1.5 border-b border-black/10">
                      <div className="text-[11px] font-semibold text-[#6B7280]">Nigat (ንጋት)</div>
                      <div className="text-[10px] text-[#6B7280] mt-0.5">
                        {trialMode === 'licensed' ? `Licensed · ${licensedBuyer}` : trialMode === 'expired' ? 'Trial expired — Activate' : `Trial: ${simDaysRemaining} days left`}
                      </div>
                    </div>
                    <button type="button" onClick={() => { setTrayMenuOpen(false); toggleNotchByHotkey(); }} className="w-full px-3 py-1.5 text-left hover:bg-black/5 flex items-center justify-between cursor-pointer">
                      <span>Toggle Notch</span>
                      <span className="text-[10px] font-mono text-[#6B7280]">{globalHotkey}</span>
                    </button>
                    <button type="button" onClick={() => { setTrayMenuOpen(false); setIsNotchPaused((p) => !p); }} className="w-full px-3 py-1.5 text-left hover:bg-black/5 cursor-pointer">
                      {isNotchPaused ? 'Resume Notch' : 'Pause Notch'}
                    </button>
                    <button type="button" onClick={() => { setTrayMenuOpen(false); setSettingsOpen(true); }} className="w-full px-3 py-1.5 text-left hover:bg-black/5 font-medium cursor-pointer">
                      Settings…
                    </button>
                    <button type="button" onClick={() => setStartupWithWindows((s) => !s)} className="w-full px-3 py-1.5 text-left hover:bg-black/5 flex items-center justify-between cursor-pointer">
                      <span>Start with Windows</span>
                      {startupWithWindows && <Check className="w-3.5 h-3.5 text-[#1FA45B]" />}
                    </button>
                  </div>
                )}

                <div className="absolute bottom-0 inset-x-0 h-10 bg-[#101216]/90 border-t border-white/10 px-4 flex items-center justify-between">
                  <span className="text-[11px] text-[#8E8E93]">
                    Taskbar · {isNotchPaused ? 'Notch Paused' : 'Nigat hidden (ShowInTaskbar=False)'}
                  </span>
                  <div className="flex items-center gap-3">
                    <button type="button" onClick={(e) => { e.stopPropagation(); setTrayMenuOpen((o) => !o); }} className="inline-flex items-center gap-1.5 px-2 py-1 rounded border border-white/10 bg-[#16191E] text-[#F5F5F7] hover:border-[#FFB020] cursor-pointer">
                      <BrandMark size={13} />
                      <span className="text-[10px] text-[#8E8E93]">{isNotchPaused ? 'Paused' : 'Tray'}</span>
                    </button>
                    <span className="text-[11px] font-mono tabular-nums text-[#8E8E93]">{formattedTime}</span>
                  </div>
                </div>
              </>
            )}
          </div>
        </div>

        {/* Right: Quick Switcher & Inspector */}
        <div className="lg:col-span-4 flex flex-col justify-between border border-white/10 rounded-xl bg-[#111317] p-5 space-y-4">
          <div className="space-y-3.5">
            <div>
              <h2 className="text-sm font-semibold text-[#F5F5F7]">Nigat Interactive Controls</h2>
              <p className="text-xs text-[#8E8E93] mt-1">
                Hover the top notch pill or click any of the 27 tools below to preview the Windows desktop overlay.
              </p>
            </div>

            <div className="space-y-1.5 border border-white/10 rounded-lg p-2.5 bg-[#15181D]">
              <div className="flex items-center justify-between text-[11px]">
                <span className="text-[#8E8E93]">Trial / Freemium State</span>
                <button type="button" onClick={() => setLicenseKeyStub(DEMO_SAMPLE_KEY)} className="inline-flex items-center gap-1 text-[11px] text-[#FFB020] hover:underline cursor-pointer">
                  <KeyRound className="w-3 h-3" />
                  <span>Issue Sample Key</span>
                </button>
              </div>
              <div className="grid grid-cols-4 gap-1">
                {(['trial_day1', 'trial_day6', 'expired', 'licensed'] as TrialSimMode[]).map((m) => (
                  <button key={m} type="button" onClick={() => { setTrialMode(m); if (m === 'trial_day6') triggerPillSwell('Trial ends in 2d', '#FFB020', 250, 4000); }} className={`px-1.5 py-1.5 rounded border text-[10px] font-medium cursor-pointer ${trialMode === m ? 'border-[#FFB020] bg-[#1C1C1E] text-[#F5F5F7]' : 'border-white/10 bg-[#1C1C1E]/50 text-[#8E8E93]'}`}>
                    {m === 'trial_day1' ? 'Day 1' : m === 'trial_day6' ? 'Day 6' : m === 'expired' ? 'Free Tier' : 'Pro'}
                  </button>
                ))}
              </div>
            </div>

            <div className="grid grid-cols-2 gap-2">
              <button
                type="button"
                onClick={() => setShowPhoneMockup((v) => !v)}
                className={`inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border text-xs font-medium cursor-pointer ${
                  showPhoneMockup ? 'border-[#1FA45B] bg-[#1FA45B]/15 text-[#1FA45B]' : 'border-white/15 bg-[#1C1C1E] text-[#F5F5F7] hover:border-[#FFB020]'
                }`}
              >
                <Smartphone className="w-3.5 h-3.5" />
                <span>{showPhoneMockup ? 'Hide Phone' : 'Phone Remote'}</span>
              </button>
              <button
                type="button"
                onClick={() => setIsPrivacyShieldActive((v) => !v)}
                className={`inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border text-xs font-medium cursor-pointer ${
                  isPrivacyShieldActive ? 'border-[#E5484D] bg-[#E5484D]/15 text-[#E5484D]' : 'border-white/15 bg-[#1C1C1E] text-[#F5F5F7] hover:border-[#FFB020]'
                }`}
              >
                <Shield className="w-3.5 h-3.5" />
                <span>{isPrivacyShieldActive ? 'Shield ON' : 'Privacy Shield'}</span>
              </button>
            </div>

            <div className="grid grid-cols-2 gap-2">
              <button type="button" onClick={() => setSettingsOpen(true)} className="inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border border-white/15 bg-[#1C1C1E] text-xs font-medium text-[#FFB020] hover:border-[#FFB020] cursor-pointer">
                <Settings className="w-3.5 h-3.5" />
                <span>Settings Window</span>
              </button>
              <button type="button" onClick={() => setFirstLaunchOpen(true)} className="inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border border-white/15 bg-[#1C1C1E] text-xs font-medium text-[#F5F5F7] hover:border-[#FFB020] cursor-pointer">
                <Layers className="w-3.5 h-3.5 text-[#FFB020]" />
                <span>Setup Wizard</span>
              </button>
            </div>

            {/* All 27 Panel Buttons */}
            <div className="grid grid-cols-3 gap-1.5 max-h-48 overflow-y-auto pr-1">
              {visibleOrderedPanels.map((p) => (
                <button
                  key={p}
                  type="button"
                  onClick={() => {
                    if (isNotchPaused) setIsNotchPaused(false);
                    expandToPanel(p);
                  }}
                  className={`px-2 py-1.5 rounded-lg border bg-[#1C1C1E] text-[10.5px] font-medium truncate transition-colors cursor-pointer ${
                    activePanel === p ? 'border-[#FFB020] text-[#F5F5F7]' : 'border-white/15 text-[#8E8E93] hover:border-[#FFB020]'
                  }`}
                >
                  {PANEL_META[p].label}
                </button>
              ))}
            </div>

            <div className="grid grid-cols-2 gap-2">
              <button type="button" onClick={() => setLanguage((l) => l === 'en' ? 'am' : 'en')} className="inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border border-white/15 bg-[#1C1C1E] text-xs font-medium text-[#F5F5F7] hover:border-[#FFB020] cursor-pointer">
                <Globe className="w-3.5 h-3.5 text-[#FFB020]" />
                <span>{language === 'am' ? 'አማርኛ (am)' : 'English (en)'}</span>
              </button>
              <button type="button" onClick={() => setIsNotchPaused((p) => !p)} className="inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border border-white/15 bg-[#1C1C1E] text-xs font-medium text-[#F5F5F7] hover:border-[#FFB020] cursor-pointer">
                {isNotchPaused ? <Play className="w-3.5 h-3.5 text-[#1FA45B]" /> : <Pause className="w-3.5 h-3.5 text-[#FFB020]" />}
                <span>{isNotchPaused ? 'Resume' : 'Pause'}</span>
              </button>
            </div>

            <div className="space-y-1.5 border-y border-white/10 py-2.5">
              <div className="flex items-center justify-between text-xs">
                <span className="text-[#8E8E93]">Simulated Battery</span>
                <button type="button" onClick={() => applySimulatedPower(!isOnAc, isOnAc ? Math.max(5, batteryPercent - 1) : batteryPercent)} className="text-[11px] text-[#FFB020] hover:underline cursor-pointer">
                  {isOnAc ? 'Cut Power' : 'Restore AC'} · {batteryPercent}%
                </button>
              </div>
              <input type="range" min={5} max={100} value={batteryPercent} onChange={(e) => applySimulatedPower(false, Number(e.target.value))} className="w-full accent-[#FFB020] cursor-pointer" />
              <div className="flex items-center justify-between text-[11px]">
                <span className="text-[#8E8E93]">Render Loop</span>
                <span className={`font-mono ${isRenderLoopActive ? 'text-[#FFB020]' : 'text-[#1FA45B]'}`}>{isRenderLoopActive ? 'Active' : 'Detached (0% CPU)'}</span>
              </div>
            </div>

            <div className="flex items-center gap-2">
              <button type="button" onClick={() => { if (isNotchPaused) setIsNotchPaused(false); expandToPanel(activePanel); }} className="flex-1 px-3 py-1.5 rounded-lg border border-white/15 bg-[#1C1C1E] text-xs font-medium text-[#F5F5F7] hover:border-[#FFB020] cursor-pointer">
                Expand
              </button>
              <button type="button" onClick={collapseImmediately} className="flex-1 px-3 py-1.5 rounded-lg border border-white/15 bg-[#1C1C1E] text-xs font-medium text-[#F5F5F7] hover:border-[#FFB020] cursor-pointer">
                Collapse
              </button>
            </div>
          </div>

          <div className="pt-2 flex items-center gap-2 border-t border-white/10">
            <BrandMark size={16} />
            <span className="text-xs text-[#8E8E93] font-mono truncate">{lastProbeMessage}</span>
          </div>
        </div>
      </div>

      {showPhoneMockup && (
        <div className="border border-white/10 rounded-xl bg-[#111317] p-5 flex flex-col lg:flex-row items-center justify-between gap-6">
          <div className="space-y-2 max-w-md">
            <div className="inline-flex items-center gap-2 text-xs font-semibold text-[#FFB020]">
              <Smartphone className="w-4 h-4" />
              <span>Interactive Phone Remote Mirror (Same Wi-Fi · Zero Admin Rights)</span>
            </div>
            <p className="text-xs text-[#8E8E93] leading-relaxed">
              This mobile web app is served directly from inside Nigat on Windows (<span className="font-mono text-[#F5F5F7]">PhoneRemoteServer :48290</span>). Actions clicked on your phone immediately drive the PC notch above — including Media, Master Volume, Privacy Shield, Pomodoro Timer, Sending Notes/Clipboard, and One-Tap Dev Macros.
            </p>
            <div className="text-[11px] font-mono text-[#8E8E93]">
              LAN URL: <span className="text-[#F5F5F7]">http://192.168.1.42:48290</span> · PIN: <span className="text-[#FFB020]">{remotePin}</span>
            </div>
          </div>
          <PhoneRemotePreview
            isRunning={remoteRunning}
            isProAccess={hasProAccess}
            tierLabel={trialMode === 'licensed' ? 'Pro' : trialMode === 'expired' ? 'Free' : `Trial · ${simDaysRemaining}d`}
            pairingPin={remotePin}
            trackTitle={currentTrack.title}
            trackArtist={currentTrack.artist}
            isPlaying={isMusicPlaying}
            volumePercent={volumePercent}
            isMuted={isMuted}
            timerText={multiTimerSummary === '00:00' ? formatTimerSeconds(pomoSec) : multiTimerSummary}
            isTimerRunning={anyTimerRunning}
            isPrivacyShieldActive={isPrivacyShieldActive}
            macros={simMacros}
            onPlayPause={() => {
              setIsMusicPlaying((p) => !p);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: media_play_pause');
            }}
            onPrevTrack={() => {
              setTrackIdx((i) => (i - 1 + SIM_PLAYLIST.length) % SIM_PLAYLIST.length);
              setTrackPosSec(0);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: media_prev');
            }}
            onNextTrack={() => {
              setTrackIdx((i) => (i + 1) % SIM_PLAYLIST.length);
              setTrackPosSec(0);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: media_next');
            }}
            onVolumeChange={(v) => {
              setIsMuted(false);
              setVolumePercent(v);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction(`Phone: volume_set (${v}%)`);
            }}
            onToggleMute={() => {
              setIsMuted((m) => !m);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: volume_mute');
            }}
            onToggleShield={() => {
              setIsPrivacyShieldActive((v) => !v);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: privacy_toggle');
            }}
            onTimerStartPause={() => {
              setPomoRunning((r) => !r);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: timer_toggle');
            }}
            onTimerReset={() => {
              setPomoRunning(false);
              setPomoSec(pomoTargetSec);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: timer_reset');
            }}
            onSendNote={(txt) => {
              const id = String(Date.now());
              setSimNotes((ns) => [{ id, title: 'From Phone', body: txt }, ...ns]);
              setSelectedNoteId(id);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: note_append');
              triggerPillSwell('📱 Saved note from phone', '#1FA45B', 230, 2500);
            }}
            onSendClipboard={(txt) => {
              setClipEntries((xs) => [{ id: String(Date.now()), text: txt, isLink: txt.startsWith('http'), pinned: false, age: 'Just now' }, ...xs]);
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction('Phone: clipboard_send');
              triggerPillSwell('📋 Pushed to PC clipboard', '#38BDF8', 230, 2500);
            }}
            onRunMacro={(m) => {
              setRemoteRequestsCount((c) => c + 1);
              setRemoteLastAction(`Phone: macro (${m.label})`);
              triggerPillSwell(`⚡ ${m.label}`, '#FFB020', 220, 2500);
            }}
            onClose={() => setShowPhoneMockup(false)}
          />
        </div>
      )}

      {/* Settings Studio Modal */}
      {settingsOpen && (
        <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
          <div
            style={{ backgroundColor: activeTheme.pillBg, color: activeTheme.textPrimary }}
            className="w-full max-w-2xl rounded-2xl shadow-2xl border border-white/15 overflow-hidden flex flex-col max-h-[85vh]"
          >
            {/* Header */}
            <div
              style={{ backgroundColor: activeTheme.dockBg }}
              className="px-5 py-3.5 border-b border-white/10 flex items-center justify-between gap-3"
            >
              <div className="flex items-center gap-3">
                <div className="w-9 h-9 rounded-xl bg-[#16181D] border border-white/15 flex items-center justify-center">
                  <BrandMark size={22} />
                </div>
                <div>
                  <h3 className="text-sm font-semibold">Nigat Settings</h3>
                  <p style={{ color: activeTheme.textMuted }} className="text-[11px]">
                    Saved atomically to %APPDATA%\Nigat\settings.json without closing Nigat
                  </p>
                </div>
              </div>
              <div className="flex items-center gap-2">
                <span
                  style={{ color: activeTheme.accent }}
                  className="px-2.5 py-1 rounded-lg bg-white/5 border border-white/10 text-[10px] font-semibold"
                >
                  {trialMode === 'licensed' ? 'Pro Active' : trialMode === 'expired' ? 'Free Tier' : '7d Pro Trial'}
                </span>
                <button
                  type="button"
                  onClick={() => setSettingsOpen(false)}
                  className="p-1.5 rounded-lg hover:bg-white/10 text-[#8E8E93] hover:text-white cursor-pointer"
                >
                  <X className="w-4 h-4" />
                </button>
              </div>
            </div>

            {/* Body: Left Rail + Content */}
            <div className="flex flex-1 min-h-0">
              <div
                style={{ backgroundColor: activeTheme.dockBg }}
                className="w-44 shrink-0 border-r border-white/10 p-3 flex flex-col justify-between"
              >
                <div className="space-y-1 text-xs">
                  <div className="px-2.5 pb-1 text-[10px] font-semibold tracking-wider uppercase text-[#8E8E93]">
                    Workspace
                  </div>
                  {(
                    [
                      { id: 'general', label: 'General & Theme' },
                      { id: 'panels', label: 'Notch & Panels' },
                      { id: 'behavior', label: 'Behavior & Hotkey' },
                      { id: 'license', label: 'License & Power' },
                    ] as const
                  ).map((t) => {
                    const active = settingsTab === t.id;
                    return (
                      <button
                        key={t.id}
                        type="button"
                        onClick={() => {
                          setSettingsTab(t.id);
                          setSettingsSavedFlash(false);
                        }}
                        className={`w-full text-left px-3 py-2 rounded-lg flex items-center gap-2.5 transition-colors cursor-pointer ${
                          active
                            ? 'bg-white/10 text-white font-semibold border border-white/10'
                            : 'text-[#8E8E93] hover:bg-white/5 hover:text-white'
                        }`}
                      >
                        <span
                          style={{ backgroundColor: active ? activeTheme.accent : 'transparent' }}
                          className="w-1 h-3.5 rounded-full shrink-0"
                        />
                        <span className="truncate">{t.label}</span>
                      </button>
                    );
                  })}
                </div>
                <div className="rounded-xl bg-white/5 border border-white/10 p-2.5 text-[10px] text-[#8E8E93]">
                  <div className="font-semibold text-[#F5F5F7]">Nigat · ንጋት</div>
                  <div className="mt-0.5">Changes preview live on your notch pill.</div>
                </div>
              </div>

              <div className="flex-1 overflow-y-auto p-5 space-y-4 text-xs">
                {settingsTab === 'general' && (
                  <>
                    <div style={{ backgroundColor: activeTheme.cardBg }} className="rounded-xl border border-white/10 p-4 space-y-3">
                      <div className="font-semibold text-[#F5F5F7]">Language &amp; Ethiopian Calendar</div>
                      <div className="grid grid-cols-2 gap-2.5">
                        <button
                          type="button"
                          onClick={() => setLanguage('en')}
                          style={language === 'en' ? { borderColor: activeTheme.accent } : undefined}
                          className={`p-3 rounded-xl border text-left cursor-pointer ${
                            language === 'en' ? 'bg-white/10' : 'bg-white/5 border-white/10'
                          }`}
                        >
                          <div className="font-semibold text-[#F5F5F7]">English</div>
                          <div className="text-[10.5px] text-[#8E8E93] mt-0.5">Latin UI · EN labels</div>
                        </button>
                        <button
                          type="button"
                          onClick={() => setLanguage('am')}
                          style={language === 'am' ? { borderColor: activeTheme.accent } : undefined}
                          className={`p-3 rounded-xl border text-left cursor-pointer ${
                            language === 'am' ? 'bg-white/10' : 'bg-white/5 border-white/10'
                          }`}
                        >
                          <div className="font-semibold text-[#F5F5F7]">አማርኛ (Amharic)</div>
                          <div className="text-[10.5px] text-[#8E8E93] mt-0.5">የኢትዮጵያ በይነገጽ</div>
                        </button>
                      </div>
                      <div className="grid grid-cols-2 gap-3 pt-1">
                        <label className="space-y-1">
                          <span className="text-[11px] text-[#8E8E93] block">Primary Calendar</span>
                          <select
                            value={showEthiopianDatePrimary ? 'ethiopian' : 'gregorian'}
                            onChange={(e) => setShowEthiopianDatePrimary(e.target.value === 'ethiopian')}
                            className="w-full rounded-lg border border-white/15 bg-[#1C1C1E] text-[#F5F5F7] px-2.5 py-2"
                          >
                            <option value="ethiopian">Ethiopian Calendar</option>
                            <option value="gregorian">Gregorian Calendar</option>
                          </select>
                        </label>
                        <label className="space-y-1">
                          <span className="text-[11px] text-[#8E8E93] block">Clock Mode</span>
                          <select
                            value={timeMode}
                            onChange={(e) => setTimeMode(e.target.value as EthiopianTimeMode)}
                            className="w-full rounded-lg border border-white/15 bg-[#1C1C1E] text-[#F5F5F7] px-2.5 py-2"
                          >
                            <option value="EthiopianTime">Ethiopian Time</option>
                            <option value="Standard24h">24-hour</option>
                            <option value="Standard12h">12-hour AM/PM</option>
                          </select>
                        </label>
                      </div>
                    </div>

                    <div style={{ backgroundColor: activeTheme.cardBg }} className="rounded-xl border border-white/10 p-4 space-y-2.5">
                      <div className="flex items-center justify-between">
                        <span className="font-semibold text-[#F5F5F7]">Appearance &amp; Live Themes</span>
                        <span style={{ color: activeTheme.accent }} className="text-[11px] font-semibold">
                          {activeTheme.name}
                        </span>
                      </div>
                      <div className="flex flex-wrap gap-2">
                        {NIGAT_THEMES.map((t) => {
                          const selected = t.id === themeId;
                          return (
                            <button
                              key={t.id}
                              type="button"
                              onClick={() => setThemeId(t.id)}
                              style={selected ? { borderColor: t.accent, color: t.accent } : undefined}
                              className={`inline-flex items-center gap-2 px-3 py-2 rounded-xl border text-[11px] cursor-pointer ${
                                selected ? 'bg-white/10 font-semibold' : 'bg-[#16181D] border-white/10 text-[#F5F5F7]'
                              }`}
                            >
                              <span style={{ backgroundColor: t.accent }} className="w-2.5 h-2.5 rounded-full" />
                              {t.name}
                            </button>
                          );
                        })}
                      </div>
                    </div>
                  </>
                )}

                {settingsTab === 'panels' && renderDraggablePanelsEditor('max-h-64')}

                {settingsTab === 'behavior' && (
                  <div style={{ backgroundColor: activeTheme.cardBg }} className="rounded-xl border border-white/10 p-4 space-y-3.5">
                    <div className="grid grid-cols-2 gap-3">
                      <label className="space-y-1">
                        <span className="text-[11px] text-[#8E8E93] block">Target Display</span>
                        <select
                          value={targetMonitor}
                          onChange={(e) => setTargetMonitor(e.target.value as 'auto' | 'DISPLAY1' | 'DISPLAY2')}
                          className="w-full rounded-lg border border-white/15 bg-[#16181D] text-[#F5F5F7] px-2.5 py-2"
                        >
                          <option value="auto">Primary Monitor (Auto)</option>
                          <option value="DISPLAY1">Monitor 1 · Primary</option>
                          <option value="DISPLAY2">Monitor 2 · Extended</option>
                        </select>
                      </label>
                      <label className="space-y-1">
                        <span className="text-[11px] text-[#8E8E93] block">Global Toggle Hotkey</span>
                        <select
                          value={globalHotkey}
                          onChange={(e) => setGlobalHotkey(e.target.value)}
                          className="w-full rounded-lg border border-white/15 bg-[#16181D] text-[#F5F5F7] px-2.5 py-2 font-mono"
                        >
                          <option value="Ctrl+Alt+N">Ctrl+Alt+N</option>
                          <option value="Ctrl+Shift+N">Ctrl+Shift+N</option>
                          <option value="Ctrl+Alt+Space">Ctrl+Alt+Space</option>
                          <option value="Win+Alt+N">Win+Alt+N</option>
                        </select>
                      </label>
                    </div>
                    <div className="space-y-1.5">
                      <div className="flex items-center justify-between">
                        <span className="font-semibold text-[#F5F5F7]">Hover Collapse Delay</span>
                        <span style={{ color: activeTheme.accent }} className="font-mono px-2 py-0.5 rounded bg-[#16181D] border border-white/10">
                          {hoverDelayMs} ms
                        </span>
                      </div>
                      <input
                        type="range"
                        min={100}
                        max={1000}
                        step={25}
                        value={hoverDelayMs}
                        onChange={(e) => setHoverDelayMs(Number(e.target.value))}
                        className="w-full accent-[#FFB020] cursor-pointer"
                      />
                    </div>
                    <label className="flex items-center gap-2.5 rounded-xl bg-[#16181D] border border-white/10 px-3 py-2.5 cursor-pointer">
                      <input
                        type="checkbox"
                        checked={startupWithWindows}
                        className="accent-[#FFB020]"
                        onChange={(e) => setStartupWithWindows(e.target.checked)}
                      />
                      <span className="text-[#F5F5F7]">Start Nigat automatically with Windows</span>
                    </label>
                  </div>
                )}

                {settingsTab === 'license' && (
                  <div style={{ backgroundColor: activeTheme.cardBg }} className="rounded-xl border border-white/10 p-4 space-y-3">
                    <div className="flex items-center justify-between">
                      <div>
                        <div className="font-semibold text-[#F5F5F7]">Power-Cut Alert (AC → Battery)</div>
                        <div className="text-[11px] text-[#8E8E93]">Swells the notch pill immediately on outage</div>
                      </div>
                      <input
                        type="checkbox"
                        checked={powerCutAlertEnabled}
                        className="accent-[#FFB020] cursor-pointer"
                        onChange={(e) => setPowerCutAlertEnabled(e.target.checked)}
                      />
                    </div>
                    <div className="grid grid-cols-2 gap-3">
                      <label className="space-y-1">
                        <span className="text-[11px] text-[#8E8E93] block">Low Battery Warning</span>
                        <select
                          value={lowThreshold}
                          onChange={(e) => setLowThreshold(Number(e.target.value))}
                          className="w-full rounded-lg border border-white/15 bg-[#16181D] text-[#F5F5F7] px-2.5 py-2"
                        >
                          <option value={10}>10%</option>
                          <option value={15}>15%</option>
                          <option value={20}>20%</option>
                          <option value={25}>25%</option>
                          <option value={30}>30%</option>
                        </select>
                      </label>
                      <label className="space-y-1">
                        <span className="text-[11px] text-[#8E8E93] block">Critical Battery Alert</span>
                        <select
                          value={criticalThreshold}
                          onChange={(e) => setCriticalThreshold(Number(e.target.value))}
                          className="w-full rounded-lg border border-white/15 bg-[#16181D] text-[#F5F5F7] px-2.5 py-2"
                        >
                          <option value={5}>5%</option>
                          <option value={10}>10%</option>
                          <option value={15}>15%</option>
                        </select>
                      </label>
                    </div>
                    <div className="rounded-xl bg-[#16181D] border border-white/10 p-3 space-y-2">
                      <div className="flex items-center justify-between">
                        <span className="text-[11px] font-semibold text-[#FFB020]">License Key (Optional)</span>
                        <button
                          type="button"
                          onClick={() => setLicenseKeyStub(DEMO_SAMPLE_KEY)}
                          className="text-[10px] text-[#8E8E93] hover:text-white underline cursor-pointer"
                        >
                          Fill Sample Key
                        </button>
                      </div>
                      <div className="flex gap-2">
                        <input
                          type="text"
                          value={licenseKeyStub}
                          onChange={(e) => setLicenseKeyStub(e.target.value)}
                          placeholder="NIGAT-XXXX-XXXX-XXXX-XXXX"
                          className="flex-1 rounded-lg border border-white/15 bg-[#1C1C1E] px-2.5 py-1.5 font-mono text-[11px] text-[#F5F5F7]"
                        />
                        <button
                          type="button"
                          onClick={() => activateSimulatedKey(licenseKeyStub)}
                          style={{ backgroundColor: activeTheme.accent, color: activeTheme.pillBg }}
                          className="px-3 py-1.5 rounded-lg text-[11px] font-semibold cursor-pointer"
                        >
                          Activate
                        </button>
                      </div>
                      <div className="text-[10.5px] text-[#8E8E93]">
                        {licenseFeedback || '7-day full Pro trial included; Clock & Calendar stay free afterward.'}
                      </div>
                    </div>
                  </div>
                )}
              </div>
            </div>

            {/* Footer */}
            <div
              style={{ backgroundColor: activeTheme.dockBg }}
              className="px-5 py-3 border-t border-white/10 flex items-center justify-between"
            >
              <button
                type="button"
                onClick={() => {
                  setSettingsOpen(false);
                  setSetupStep(1);
                  setFirstLaunchOpen(true);
                }}
                className="px-3 py-1.5 rounded-lg bg-white/5 border border-white/10 text-[#F5F5F7] text-xs hover:border-white/25 cursor-pointer"
              >
                Run Setup Wizard
              </button>
              <div className="flex items-center gap-2">
                {settingsSavedFlash && (
                  <span className="text-[11px] font-semibold text-[#1FA45B] mr-1">✓ Settings saved</span>
                )}
                <button
                  type="button"
                  onClick={() => setSettingsOpen(false)}
                  className="px-3.5 py-1.5 rounded-lg bg-white/5 border border-white/10 text-[#F5F5F7] text-xs cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="button"
                  onClick={() => setSettingsSavedFlash(true)}
                  className="px-3.5 py-1.5 rounded-lg bg-white/10 border border-white/15 text-[#F5F5F7] text-xs font-medium cursor-pointer"
                >
                  Apply
                </button>
                <button
                  type="button"
                  onClick={() => setSettingsOpen(false)}
                  style={{ backgroundColor: activeTheme.accent, color: activeTheme.pillBg }}
                  className="px-4 py-1.5 rounded-lg text-xs font-semibold cursor-pointer"
                >
                  Save &amp; Close
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* 3-Step First-Launch Onboarding Modal */}
      {firstLaunchOpen && (
        <div className="fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
          <div
            style={{ backgroundColor: activeTheme.pillBg, color: activeTheme.textPrimary }}
            className="w-full max-w-2xl max-h-[88vh] rounded-2xl shadow-2xl border border-white/15 overflow-hidden flex flex-col"
          >
            <div
              style={{ backgroundColor: activeTheme.dockBg }}
              className="px-5 py-4 border-b border-white/10 space-y-3 shrink-0"
            >
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-3">
                  <div
                    style={{ borderColor: activeTheme.accent }}
                    className="w-10 h-10 rounded-xl bg-[#16181D] border flex items-center justify-center"
                  >
                    <BrandMark size={24} />
                  </div>
                  <div>
                    <h3 className="text-base font-semibold">Welcome to Nigat (ንጋት)</h3>
                    <p className="text-[11px] text-[#8E8E93]">Quick 3-step setup — matches Settings 1:1</p>
                  </div>
                </div>
                <button
                  type="button"
                  onClick={() => setFirstLaunchOpen(false)}
                  className="p-1.5 rounded-lg hover:bg-white/10 text-[#8E8E93] hover:text-white cursor-pointer"
                >
                  <X className="w-4 h-4" />
                </button>
              </div>

              <div className="grid grid-cols-3 gap-2 text-[11px]">
                {(
                  [
                    { step: 1, label: '1 · Language & Time' },
                    { step: 2, label: '2 · Theme & Panels' },
                    { step: 3, label: '3 · Behavior & Trial' },
                  ] as const
                ).map((s) => {
                  const active = setupStep === s.step;
                  return (
                    <button
                      key={s.step}
                      type="button"
                      onClick={() => setSetupStep(s.step)}
                      style={active ? { borderColor: activeTheme.accent, color: activeTheme.accent } : undefined}
                      className={`py-2 px-2.5 rounded-lg border text-center cursor-pointer ${
                        active ? 'bg-white/10 font-semibold' : 'bg-white/5 border-white/10 text-[#8E8E93]'
                      }`}
                    >
                      {s.label}
                    </button>
                  );
                })}
              </div>
            </div>

            <div className="p-5 space-y-4 text-xs overflow-y-auto flex-1">
              {setupStep === 1 && (
                <>
                  <div className="grid grid-cols-2 gap-3">
                    <button
                      type="button"
                      onClick={() => setLanguage('en')}
                      style={language === 'en' ? { borderColor: activeTheme.accent } : undefined}
                      className={`p-3.5 rounded-xl border text-left cursor-pointer ${
                        language === 'en' ? 'bg-white/10' : 'bg-[#14161B] border-white/10'
                      }`}
                    >
                      <div className="text-sm font-semibold">English</div>
                      <div className="text-[11px] text-[#8E8E93] mt-0.5">Latin UI + Ethiopian / Gregorian date</div>
                    </button>
                    <button
                      type="button"
                      onClick={() => setLanguage('am')}
                      style={language === 'am' ? { borderColor: activeTheme.accent } : undefined}
                      className={`p-3.5 rounded-xl border text-left cursor-pointer ${
                        language === 'am' ? 'bg-white/10' : 'bg-[#14161B] border-white/10'
                      }`}
                    >
                      <div className="text-sm font-semibold">አማርኛ</div>
                      <div className="text-[11px] text-[#8E8E93] mt-0.5">ሙሉ በአማርኛ በይነገጽ</div>
                    </button>
                  </div>

                  <div className="grid grid-cols-2 gap-3">
                    <label className="space-y-1">
                      <span className="text-[11px] text-[#8E8E93] block">Primary Calendar</span>
                      <select
                        value={showEthiopianDatePrimary ? 'ethiopian' : 'gregorian'}
                        onChange={(e) => setShowEthiopianDatePrimary(e.target.value === 'ethiopian')}
                        className="w-full rounded-lg border border-white/15 bg-[#1C1C1E] text-[#F5F5F7] px-2.5 py-2"
                      >
                        <option value="ethiopian">Ethiopian Calendar</option>
                        <option value="gregorian">Gregorian Calendar</option>
                      </select>
                    </label>
                    <label className="space-y-1">
                      <span className="text-[11px] text-[#8E8E93] block">Clock Mode</span>
                      <select
                        value={timeMode}
                        onChange={(e) => setTimeMode(e.target.value as EthiopianTimeMode)}
                        className="w-full rounded-lg border border-white/15 bg-[#1C1C1E] text-[#F5F5F7] px-2.5 py-2"
                      >
                        <option value="EthiopianTime">Ethiopian Time</option>
                        <option value="Standard24h">24-hour</option>
                        <option value="Standard12h">12-hour AM/PM</option>
                      </select>
                    </label>
                  </div>

                  <div className="rounded-xl bg-[#16181D] border border-white/10 px-4 py-3 flex items-center justify-between">
                    <div>
                      <div style={{ color: activeTheme.accent }} className="text-[10px] font-semibold uppercase tracking-wider">
                        Live Notch Preview
                      </div>
                      <div className="text-sm font-semibold mt-0.5">
                        {showEthiopianDatePrimary ? formattedEthDate : nowTick.toDateString()}
                      </div>
                    </div>
                    <div
                      style={{ backgroundColor: activeTheme.pillBg }}
                      className="px-3.5 py-1.5 rounded-full border border-white/15 inline-flex items-center gap-2 font-semibold"
                    >
                      <span style={{ backgroundColor: activeTheme.accent }} className="w-2 h-2 rounded-full" />
                      {formattedTime}
                    </div>
                  </div>
                </>
              )}

              {setupStep === 2 && (
                <div className="space-y-3">
                  <div style={{ backgroundColor: activeTheme.cardBg }} className="rounded-xl border border-white/10 p-4 space-y-2.5">
                    <div className="flex items-center justify-between">
                      <span className="font-semibold">Pick Your Look</span>
                      <span style={{ color: activeTheme.accent }} className="text-[11px] font-semibold">
                        {activeTheme.name}
                      </span>
                    </div>
                    <div className="flex flex-wrap gap-2">
                      {NIGAT_THEMES.map((t) => {
                        const selected = t.id === themeId;
                        return (
                          <button
                            key={t.id}
                            type="button"
                            onClick={() => setThemeId(t.id)}
                            style={selected ? { borderColor: t.accent, color: t.accent } : undefined}
                            className={`inline-flex items-center gap-2 px-3 py-2 rounded-xl border text-[11px] cursor-pointer ${
                              selected ? 'bg-white/10 font-semibold' : 'bg-[#16181D] border-white/10 text-[#F5F5F7]'
                            }`}
                          >
                            <span style={{ backgroundColor: t.accent }} className="w-2.5 h-2.5 rounded-full" />
                            {t.name}
                          </button>
                        );
                      })}
                    </div>
                  </div>
                  {renderDraggablePanelsEditor('max-h-48')}
                </div>
              )}

              {setupStep === 3 && (
                <div className="space-y-3">
                  <div
                    style={{ borderColor: activeTheme.accent }}
                    className="rounded-xl bg-[#16181D] border p-3.5 space-y-1"
                  >
                    <div style={{ color: activeTheme.accent }} className="text-sm font-semibold">
                      7-Day Full Pro Trial Activated Automatically
                    </div>
                    <p className="text-[11px] text-[#F5F5F7]/85">
                      Enjoy all 27 developer &amp; productivity tools free for 7 days. Afterward, Ethiopian Clock &amp; Calendar remain free forever.
                    </p>
                  </div>

                  <div className="grid grid-cols-2 gap-3">
                    <label className="space-y-1">
                      <span className="text-[11px] text-[#8E8E93] block">Target Display</span>
                      <select
                        value={targetMonitor}
                        onChange={(e) => setTargetMonitor(e.target.value as 'auto' | 'DISPLAY1' | 'DISPLAY2')}
                        className="w-full rounded-lg border border-white/15 bg-[#16181D] text-[#F5F5F7] px-2.5 py-2"
                      >
                        <option value="auto">Primary Monitor (Auto)</option>
                        <option value="DISPLAY1">Monitor 1 · Primary</option>
                        <option value="DISPLAY2">Monitor 2 · Extended</option>
                      </select>
                    </label>
                    <label className="space-y-1">
                      <span className="text-[11px] text-[#8E8E93] block">Global Toggle Hotkey</span>
                      <select
                        value={globalHotkey}
                        onChange={(e) => setGlobalHotkey(e.target.value)}
                        className="w-full rounded-lg border border-white/15 bg-[#16181D] text-[#F5F5F7] px-2.5 py-2 font-mono"
                      >
                        <option value="Ctrl+Alt+N">Ctrl+Alt+N</option>
                        <option value="Ctrl+Shift+N">Ctrl+Shift+N</option>
                        <option value="Ctrl+Alt+Space">Ctrl+Alt+Space</option>
                        <option value="Win+Alt+N">Win+Alt+N</option>
                      </select>
                    </label>
                  </div>

                  <div className="rounded-xl bg-[#14161B] border border-white/10 p-3 space-y-1.5">
                    <div className="flex items-center justify-between">
                      <span className="font-semibold text-[#F5F5F7]">Hover Collapse Delay</span>
                      <span style={{ color: activeTheme.accent }} className="font-mono text-[11px]">
                        {hoverDelayMs} ms
                      </span>
                    </div>
                    <input
                      type="range"
                      min={100}
                      max={1000}
                      step={25}
                      value={hoverDelayMs}
                      onChange={(e) => setHoverDelayMs(Number(e.target.value))}
                      className="w-full accent-[#FFB020] cursor-pointer"
                    />
                  </div>

                  <div className="grid grid-cols-2 gap-3">
                    <label className="flex items-center gap-2 rounded-xl bg-[#14161B] border border-white/10 px-3 py-2 cursor-pointer">
                      <input
                        type="checkbox"
                        checked={startupWithWindows}
                        className="accent-[#FFB020]"
                        onChange={(e) => setStartupWithWindows(e.target.checked)}
                      />
                      <span>Start with Windows</span>
                    </label>
                    <label className="flex items-center gap-2 rounded-xl bg-[#14161B] border border-white/10 px-3 py-2 cursor-pointer">
                      <input
                        type="checkbox"
                        checked={powerCutAlertEnabled}
                        className="accent-[#FFB020]"
                        onChange={(e) => setPowerCutAlertEnabled(e.target.checked)}
                      />
                      <span>Power-Cut Outage Alert</span>
                    </label>
                  </div>

                  <div className="grid grid-cols-2 gap-3">
                    <label className="space-y-1">
                      <span className="text-[11px] text-[#8E8E93] block">Low Battery Warning</span>
                      <select
                        value={lowThreshold}
                        onChange={(e) => setLowThreshold(Number(e.target.value))}
                        className="w-full rounded-lg border border-white/15 bg-[#16181D] text-[#F5F5F7] px-2.5 py-1.5"
                      >
                        <option value={10}>10%</option>
                        <option value={15}>15%</option>
                        <option value={20}>20%</option>
                        <option value={25}>25%</option>
                        <option value={30}>30%</option>
                      </select>
                    </label>
                    <label className="space-y-1">
                      <span className="text-[11px] text-[#8E8E93] block">Critical Battery Alert</span>
                      <select
                        value={criticalThreshold}
                        onChange={(e) => setCriticalThreshold(Number(e.target.value))}
                        className="w-full rounded-lg border border-white/15 bg-[#16181D] text-[#F5F5F7] px-2.5 py-1.5"
                      >
                        <option value={5}>5%</option>
                        <option value={10}>10%</option>
                        <option value={15}>15%</option>
                      </select>
                    </label>
                  </div>

                  <div className="rounded-xl bg-[#16181D] border border-white/10 p-3 space-y-1.5">
                    <div className="flex items-center justify-between">
                      <span className="text-[11px] font-semibold text-[#FFB020]">Optional Pro License Key</span>
                      <button
                        type="button"
                        onClick={() => setLicenseKeyStub(DEMO_SAMPLE_KEY)}
                        className="text-[10px] text-[#8E8E93] hover:text-white underline cursor-pointer"
                      >
                        Fill Sample Key
                      </button>
                    </div>
                    <div className="flex gap-2">
                      <input
                        type="text"
                        value={licenseKeyStub}
                        onChange={(e) => setLicenseKeyStub(e.target.value)}
                        placeholder="NIGAT-XXXX-XXXX-XXXX-XXXX"
                        className="flex-1 rounded-lg border border-white/15 bg-[#1C1C1E] px-2.5 py-1.5 font-mono text-[11px] text-[#F5F5F7]"
                      />
                      <button
                        type="button"
                        onClick={() => activateSimulatedKey(licenseKeyStub)}
                        style={{ backgroundColor: activeTheme.accent, color: activeTheme.pillBg }}
                        className="px-3 py-1.5 rounded-lg text-[11px] font-semibold cursor-pointer"
                      >
                        Activate
                      </button>
                    </div>
                  </div>
                </div>
              )}
            </div>

            <div
              style={{ backgroundColor: activeTheme.dockBg }}
              className="px-5 py-3 border-t border-white/10 flex items-center justify-between"
            >
              <div className="flex items-center gap-2">
                {setupStep > 1 && (
                  <button
                    type="button"
                    onClick={() => setSetupStep((s) => (s === 3 ? 2 : 1))}
                    className="px-3.5 py-1.5 rounded-lg bg-white/5 border border-white/10 text-xs cursor-pointer"
                  >
                    ← Back
                  </button>
                )}
                <button
                  type="button"
                  onClick={() => setFirstLaunchOpen(false)}
                  className="px-3.5 py-1.5 rounded-lg bg-white/5 border border-white/10 text-xs text-[#8E8E93] hover:text-white cursor-pointer"
                >
                  Skip Setup
                </button>
              </div>

              {setupStep < 3 ? (
                <button
                  type="button"
                  onClick={() => setSetupStep((s) => (s === 1 ? 2 : 3))}
                  style={{ backgroundColor: activeTheme.accent, color: activeTheme.pillBg }}
                  className="px-4 py-1.5 rounded-lg text-xs font-semibold cursor-pointer"
                >
                  Next →
                </button>
              ) : (
                <button
                  type="button"
                  onClick={() => setFirstLaunchOpen(false)}
                  style={{ backgroundColor: activeTheme.accent, color: activeTheme.pillBg }}
                  className="px-4 py-1.5 rounded-lg text-xs font-semibold cursor-pointer"
                >
                  Start Using Nigat →
                </button>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
