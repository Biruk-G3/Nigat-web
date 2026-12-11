import { useState } from 'react';
import {
  Clock,
  Pause,
  Play,
  RotateCcw,
  Send,
  Shield,
  SkipBack,
  SkipForward,
  Smartphone,
  Terminal,
  Volume2,
  VolumeX,
  X,
} from 'lucide-react';

type MobileTab = 'controls' | 'timers' | 'send' | 'macros';

export interface SimMacro {
  id: string;
  label: string;
  category: string;
  command: string;
}

interface PhoneRemotePreviewProps {
  isRunning: boolean;
  isProAccess: boolean;
  tierLabel: string;
  pairingPin: string;
  trackTitle: string;
  trackArtist: string;
  isPlaying: boolean;
  volumePercent: number;
  isMuted: boolean;
  timerText: string;
  isTimerRunning: boolean;
  isPrivacyShieldActive: boolean;
  macros: SimMacro[];
  onPlayPause: () => void;
  onPrevTrack: () => void;
  onNextTrack: () => void;
  onVolumeChange: (val: number) => void;
  onToggleMute: () => void;
  onToggleShield: () => void;
  onTimerStartPause: () => void;
  onTimerReset: () => void;
  onSendNote: (text: string) => void;
  onSendClipboard: (text: string) => void;
  onRunMacro: (macro: SimMacro) => void;
  onClose?: () => void;
}

export function PhoneRemotePreview({
  isRunning,
  isProAccess,
  tierLabel,
  pairingPin,
  trackTitle,
  trackArtist,
  isPlaying,
  volumePercent,
  isMuted,
  timerText,
  isTimerRunning,
  isPrivacyShieldActive,
  macros,
  onPlayPause,
  onPrevTrack,
  onNextTrack,
  onVolumeChange,
  onToggleMute,
  onToggleShield,
  onTimerStartPause,
  onTimerReset,
  onSendNote,
  onSendClipboard,
  onRunMacro,
  onClose,
}: PhoneRemotePreviewProps) {
  const [tab, setTab] = useState<MobileTab>('controls');
  const [pinEntry, setPinEntry] = useState(pairingPin);
  const [paired, setPaired] = useState(true);
  const [pinError, setPinError] = useState('');
  const [sendText, setSendText] = useState('');
  const [toast, setToast] = useState('');

  const showToast = (msg: string) => {
    setToast(msg);
    window.setTimeout(() => setToast(''), 1800);
  };

  const handlePair = () => {
    if (pinEntry.trim() === pairingPin) {
      setPaired(true);
      setPinError('');
    } else {
      setPinError('Invalid 6-digit PIN');
    }
  };

  return (
    <div className="border border-white/15 rounded-2xl bg-[#0B0C0E] overflow-hidden shadow-2xl w-full max-w-[340px] mx-auto flex flex-col">
      {/* Top App Bar */}
      <div className="h-12 px-4 bg-[#111317] border-b border-white/10 flex items-center justify-between">
        <div className="flex items-center gap-2">
          <span
            className={`w-2 h-2 rounded-full ${
              isRunning && isProAccess ? 'bg-[#1FA45B]' : 'bg-[#E5484D]'
            }`}
          />
          <Smartphone className="w-3.5 h-3.5 text-[#FFB020]" />
          <span className="text-xs font-semibold text-[#F5F5F7]">Nigat Phone Remote</span>
        </div>
        <div className="flex items-center gap-2">
          <span className="text-[10px] font-mono text-[#8E8E93]">{tierLabel}</span>
          {onClose && (
            <button
              type="button"
              onClick={onClose}
              className="p-1 text-[#8E8E93] hover:text-[#F5F5F7] cursor-pointer"
              aria-label="Close Phone Remote Preview"
            >
              <X className="w-3.5 h-3.5" />
            </button>
          )}
        </div>
      </div>

      {/* Body */}
      <div className="p-3.5 min-h-[300px] flex flex-col justify-between bg-[#0B0C0E]">
        {!isRunning ? (
          <div className="my-auto text-center space-y-2 p-4 rounded-xl bg-[#14161B] border border-white/10">
            <div className="text-xs font-semibold text-[#F5F5F7]">Phone Server Offline</div>
            <p className="text-[11px] text-[#8E8E93]">
              Start the LAN Remote server in the desktop Remote panel to connect over Wi-Fi.
            </p>
          </div>
        ) : !isProAccess ? (
          <div className="my-auto text-center space-y-2 p-4 rounded-xl bg-[#14161B] border border-[#FFB020]/30">
            <div className="text-xs font-semibold text-[#FFB020]">Pro Feature Locked</div>
            <p className="text-[11px] text-[#8E8E93]">
              Phone Remote pauses when trial expires without an active Pro subscription.
            </p>
          </div>
        ) : !paired ? (
          <div className="my-auto space-y-3 p-4 rounded-xl bg-[#14161B] border border-white/10">
            <div className="text-[10px] font-semibold text-[#8E8E93]">PAIR WITH PC</div>
            <div className="text-xs font-semibold text-[#F5F5F7]">Enter 6-Digit PIN shown in Nigat</div>
            <input
              type="text"
              value={pinEntry}
              onChange={(e) => setPinEntry(e.target.value)}
              maxLength={6}
              className="w-full px-3 py-2.5 rounded-xl bg-[#0B0C0E] border border-white/15 text-center font-mono text-lg tracking-widest text-[#FFB020]"
            />
            <button
              type="button"
              onClick={handlePair}
              className="w-full min-h-[44px] rounded-xl bg-[#FFB020] text-black text-xs font-semibold cursor-pointer"
            >
              Connect to PC
            </button>
            {pinError && <p className="text-[11px] text-[#E5484D]">{pinError}</p>}
          </div>
        ) : (
          <>
            {tab === 'controls' && (
              <div className="space-y-3">
                <div className="p-3 rounded-xl bg-[#14161B] border border-white/10 space-y-2.5">
                  <div className="text-[10px] font-semibold text-[#8E8E93]">NOW PLAYING</div>
                  <div className="text-xs font-semibold text-[#F5F5F7] truncate">
                    {trackTitle} · <span className="text-[#8E8E93] font-normal">{trackArtist}</span>
                  </div>
                  <div className="grid grid-cols-3 gap-2">
                    <button
                      type="button"
                      onClick={onPrevTrack}
                      className="min-h-[44px] rounded-xl bg-[#1C1F26] border border-white/10 flex items-center justify-center text-[#F5F5F7] cursor-pointer"
                      aria-label="Previous track"
                    >
                      <SkipBack className="w-4 h-4" />
                    </button>
                    <button
                      type="button"
                      onClick={onPlayPause}
                      className="min-h-[44px] rounded-xl bg-[#FFB020] text-black font-semibold flex items-center justify-center gap-1 text-xs cursor-pointer"
                    >
                      {isPlaying ? <Pause className="w-4 h-4" /> : <Play className="w-4 h-4" />}
                      <span>{isPlaying ? 'Pause' : 'Play'}</span>
                    </button>
                    <button
                      type="button"
                      onClick={onNextTrack}
                      className="min-h-[44px] rounded-xl bg-[#1C1F26] border border-white/10 flex items-center justify-center text-[#F5F5F7] cursor-pointer"
                      aria-label="Next track"
                    >
                      <SkipForward className="w-4 h-4" />
                    </button>
                  </div>
                </div>

                <div className="p-3 rounded-xl bg-[#14161B] border border-white/10 space-y-2.5">
                  <div className="flex items-center justify-between text-[10px]">
                    <span className="text-[#8E8E93] font-semibold">SYSTEM VOLUME</span>
                    <span className="font-mono text-[#FFB020]">{isMuted ? 'Muted' : `${volumePercent}%`}</span>
                  </div>
                  <input
                    type="range"
                    min={0}
                    max={100}
                    value={volumePercent}
                    onChange={(e) => onVolumeChange(Number(e.target.value))}
                    className="w-full accent-[#FFB020] cursor-pointer"
                  />
                  <div className="grid grid-cols-2 gap-2">
                    <button
                      type="button"
                      onClick={onToggleMute}
                      className="min-h-[44px] rounded-xl bg-[#1C1F26] border border-white/10 flex items-center justify-center gap-1.5 text-xs text-[#F5F5F7] cursor-pointer"
                    >
                      {isMuted ? <VolumeX className="w-3.5 h-3.5 text-[#E5484D]" /> : <Volume2 className="w-3.5 h-3.5" />}
                      <span>{isMuted ? 'Unmute' : 'Mute'}</span>
                    </button>
                    <button
                      type="button"
                      onClick={onToggleShield}
                      className={`min-h-[44px] rounded-xl border flex items-center justify-center gap-1.5 text-xs font-medium cursor-pointer ${
                        isPrivacyShieldActive
                          ? 'bg-[#E5484D] border-[#E5484D] text-white'
                          : 'bg-[#1C1F26] border-white/10 text-[#F5F5F7]'
                      }`}
                    >
                      <Shield className="w-3.5 h-3.5" />
                      <span>{isPrivacyShieldActive ? 'Shield ON' : 'Shield'}</span>
                    </button>
                  </div>
                </div>
              </div>
            )}

            {tab === 'timers' && (
              <div className="p-4 rounded-xl bg-[#14161B] border border-white/10 space-y-4 my-auto">
                <div className="text-[10px] font-semibold text-[#8E8E93]">POMODORO &amp; FOCUS</div>
                <div className="text-3xl font-bold font-mono text-center text-[#FFB020] tabular-nums">
                  {timerText}
                </div>
                <div className="grid grid-cols-2 gap-2">
                  <button
                    type="button"
                    onClick={onTimerStartPause}
                    className="min-h-[44px] rounded-xl bg-[#FFB020] text-black text-xs font-semibold flex items-center justify-center gap-1.5 cursor-pointer"
                  >
                    {isTimerRunning ? <Pause className="w-4 h-4" /> : <Play className="w-4 h-4" />}
                    <span>{isTimerRunning ? 'Pause' : 'Start'}</span>
                  </button>
                  <button
                    type="button"
                    onClick={onTimerReset}
                    className="min-h-[44px] rounded-xl bg-[#1C1F26] border border-white/10 text-[#F5F5F7] text-xs font-medium flex items-center justify-center gap-1.5 cursor-pointer"
                  >
                    <RotateCcw className="w-3.5 h-3.5" />
                    <span>Reset</span>
                  </button>
                </div>
              </div>
            )}

            {tab === 'send' && (
              <div className="p-3 rounded-xl bg-[#14161B] border border-white/10 space-y-2.5 my-auto">
                <div className="text-[10px] font-semibold text-[#8E8E93]">SEND TO PC</div>
                <textarea
                  rows={4}
                  value={sendText}
                  onChange={(e) => setSendText(e.target.value)}
                  placeholder="Type snippet, URL, or Amharic/English note..."
                  className="w-full rounded-xl bg-[#0B0C0E] border border-white/15 p-2.5 text-xs text-[#F5F5F7] resize-none focus:outline-none focus:border-[#FFB020]"
                />
                <div className="grid grid-cols-2 gap-2">
                  <button
                    type="button"
                    onClick={() => {
                      if (!sendText.trim()) return;
                      onSendNote(sendText.trim());
                      setSendText('');
                      showToast('Saved to PC Notes');
                    }}
                    className="min-h-[44px] rounded-xl bg-[#FFB020] text-black text-[11px] font-semibold cursor-pointer"
                  >
                    Save to Notes
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      if (!sendText.trim()) return;
                      onSendClipboard(sendText.trim());
                      setSendText('');
                      showToast('Copied to PC Clipboard');
                    }}
                    className="min-h-[44px] rounded-xl bg-[#1C1F26] border border-white/10 text-[#F5F5F7] text-[11px] font-medium cursor-pointer"
                  >
                    To Clipboard
                  </button>
                </div>
              </div>
            )}

            {tab === 'macros' && (
              <div className="space-y-2 max-h-[250px] overflow-y-auto">
                <div className="text-[10px] font-semibold text-[#8E8E93]">ONE-TAP DEV MACROS</div>
                {macros.map((m) => (
                  <button
                    key={m.id}
                    type="button"
                    onClick={() => {
                      onRunMacro(m);
                      showToast(`Triggered ${m.label}`);
                    }}
                    className="w-full min-h-[44px] px-3 rounded-xl bg-[#14161B] border border-white/10 hover:border-[#FFB020] flex items-center justify-between text-xs text-[#F5F5F7] cursor-pointer"
                  >
                    <span className="font-medium">{m.label}</span>
                    <span className="text-[10px] text-[#FFB020] font-mono">{m.category}</span>
                  </button>
                ))}
              </div>
            )}

            <div className="flex items-center justify-between pt-2 text-[10px] text-[#8E8E93]">
              <button
                type="button"
                onClick={() => setPaired(false)}
                className="hover:text-[#F5F5F7] underline cursor-pointer"
              >
                Test PIN Lock
              </button>
              {toast && <span className="text-[#1FA45B]">{toast}</span>}
            </div>
          </>
        )}
      </div>

      {/* Bottom Tab Bar (Thumb-friendly 44px+ hitboxes) */}
      <nav className="grid grid-cols-4 border-t border-white/10 bg-[#111317] px-1 py-1">
        {(
          [
            { id: 'controls', label: 'Controls', Icon: Volume2 },
            { id: 'timers', label: 'Timers', Icon: Clock },
            { id: 'send', label: 'Send', Icon: Send },
            { id: 'macros', label: 'Macros', Icon: Terminal },
          ] as Array<{ id: MobileTab; label: string; Icon: typeof Volume2 }>
        ).map((item) => {
          const active = tab === item.id;
          return (
            <button
              key={item.id}
              type="button"
              onClick={() => setTab(item.id)}
              className={`min-h-[44px] flex flex-col items-center justify-center gap-0.5 text-[10px] rounded-lg cursor-pointer ${
                active ? 'text-[#FFB020] font-semibold' : 'text-[#8E8E93] hover:text-[#F5F5F7]'
              }`}
            >
              <item.Icon className="w-3.5 h-3.5" />
              <span>{item.label}</span>
            </button>
          );
        })}
      </nav>
    </div>
  );
}
