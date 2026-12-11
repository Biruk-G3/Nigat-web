import { useEffect, useMemo, useState } from 'react';
import {
  onAuthStateChanged,
  signInWithPopup,
  signOut,
  type User,
} from 'firebase/auth';
import {
  collection,
  doc,
  getDoc,
  limit,
  onSnapshot,
  orderBy,
  query,
  serverTimestamp,
  setDoc,
  Timestamp,
  writeBatch,
} from 'firebase/firestore';
import {
  Check,
  Copy,
  Crown,
  Download,
  KeyRound,
  LogIn,
  LogOut,
  Plus,
  RefreshCw,
  Search,
  ShieldAlert,
  ShieldCheck,
  Terminal,
  Trash2,
  UserPlus,
} from 'lucide-react';
import {
  auth,
  db,
  googleProvider,
  handleFirestoreError,
  OperationType,
  PRIMARY_ADMIN_EMAIL,
} from '../firebase';

type PlanTier = 'free' | 'trial' | 'pro_monthly' | 'pro_annual' | 'pro_lifetime';
type SubStatus = 'active' | 'grace' | 'expired' | 'revoked';
type FilterStatus = 'all' | 'trial' | 'pro' | 'expiring' | 'expired' | 'revoked';

interface DeviceDoc {
  deviceId: string;
  machineHash: string;
  appVersion: string;
  osVersion: string;
  trialStartedAt: Timestamp | null;
  lastSeenAt: Timestamp | null;
  clockTamperFlag: boolean;
  label?: string;
}

interface SubscriptionDoc {
  deviceId: string;
  buyerName: string;
  planTier: PlanTier;
  status: SubStatus;
  expiresAt?: Timestamp | null;
  licenseId?: string;
  adminNote?: string;
  updatedByEmail: string;
  updatedAt: Timestamp | null;
}

interface AdminActionDoc {
  actionId: string;
  actionType: 'grant_pro' | 'extend_trial' | 'revoke' | 'restore_trial' | 'register_device';
  targetDeviceId: string;
  planTier: PlanTier;
  actorUid: string;
  actorEmail: string;
  note?: string;
  createdAt: Timestamp | null;
}

interface MergedDeviceRow {
  device: DeviceDoc;
  sub: SubscriptionDoc | null;
  effectiveLabel: 'Pro' | 'Trial' | 'Expiring' | 'Expired' | 'Revoked';
  daysLeft: number | null;
}

function formatDateShort(ts: Timestamp | null | undefined): string {
  if (!ts) return '—';
  const d = ts.toDate();
  return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
}

function computeRowStatus(device: DeviceDoc, sub: SubscriptionDoc | null, nowMs: number): MergedDeviceRow {
  if (sub) {
    if (sub.status === 'revoked' || sub.planTier === 'free') {
      return { device, sub, effectiveLabel: 'Revoked', daysLeft: 0 };
    }
    if (sub.planTier === 'pro_lifetime' && sub.status === 'active') {
      return { device, sub, effectiveLabel: 'Pro', daysLeft: null };
    }
    if (sub.planTier.startsWith('pro_')) {
      const expMs = sub.expiresAt ? sub.expiresAt.toDate().getTime() : null;
      if (expMs !== null) {
        const diffDays = Math.ceil((expMs - nowMs) / 86_400_000);
        if (diffDays <= 0 || sub.status === 'expired') {
          return { device, sub, effectiveLabel: 'Expired', daysLeft: 0 };
        }
        if (diffDays <= 5) {
          return { device, sub, effectiveLabel: 'Expiring', daysLeft: diffDays };
        }
        return { device, sub, effectiveLabel: 'Pro', daysLeft: diffDays };
      }
      return { device, sub, effectiveLabel: 'Pro', daysLeft: null };
    }
  }

  // Fallback to 7-day trial anchor
  const startMs = device.trialStartedAt ? device.trialStartedAt.toDate().getTime() : nowMs;
  const elapsedDays = (nowMs - startMs) / 86_400_000;
  const remaining = Math.max(0, Math.ceil(7 - elapsedDays));
  if (device.clockTamperFlag || remaining <= 0) {
    return { device, sub, effectiveLabel: 'Expired', daysLeft: 0 };
  }
  if (remaining <= 2) {
    return { device, sub, effectiveLabel: 'Expiring', daysLeft: remaining };
  }
  return { device, sub, effectiveLabel: 'Trial', daysLeft: remaining };
}

export function AdminDashboard() {
  const [authReady, setAuthReady] = useState(false);
  const [user, setUser] = useState<User | null>(null);
  const [isAdmin, setIsAdmin] = useState(false);
  const [checkingAdmin, setCheckingAdmin] = useState(false);
  const [authError, setAuthError] = useState<string | null>(null);

  const [devices, setDevices] = useState<DeviceDoc[]>([]);
  const [subsMap, setSubsMap] = useState<Record<string, SubscriptionDoc>>({});
  const [actions, setActions] = useState<AdminActionDoc[]>([]);
  const [loadingData, setLoadingData] = useState(false);

  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState<FilterStatus>('all');
  const [selectedDeviceId, setSelectedDeviceId] = useState<string | null>(null);

  const [buyerInput, setBuyerInput] = useState('');
  const [noteInput, setNoteInput] = useState('');
  const [licenseIdInput, setLicenseIdInput] = useState('');
  const [isMutating, setIsMutating] = useState(false);
  const [feedback, setFeedback] = useState<string | null>(null);
  const [copiedCmd, setCopiedCmd] = useState(false);

  const [newTestLabel, setNewTestLabel] = useState('');
  const [showRegisterForm, setShowRegisterForm] = useState(false);

  const [releaseVersion, setReleaseVersion] = useState('v0.2.0');
  const [releaseUrl, setReleaseUrl] = useState('');
  const [releaseFileName, setReleaseFileName] = useState('Nigat-Portable-win-x64.zip');
  const [releaseSizeLabel, setReleaseSizeLabel] = useState('~148 MB');
  const [savingRelease, setSavingRelease] = useState(false);
  const [showReleaseEditor, setShowReleaseEditor] = useState(false);

  // Monitor auth state + verify admin role
  useEffect(() => {
    const unsub = onAuthStateChanged(auth, async (nextUser) => {
      setUser(nextUser);
      setAuthError(null);
      if (!nextUser) {
        setIsAdmin(false);
        setAuthReady(true);
        return;
      }

      setCheckingAdmin(true);
      try {
        if (nextUser.emailVerified && nextUser.email === PRIMARY_ADMIN_EMAIL) {
          setIsAdmin(true);
        } else {
          const adminSnap = await getDoc(doc(db, 'admins', nextUser.uid));
          setIsAdmin(adminSnap.exists());
        }
      } catch (err) {
        console.error('Admin verification failed:', err);
        setIsAdmin(false);
      } finally {
        setCheckingAdmin(false);
        setAuthReady(true);
      }
    });
    return unsub;
  }, []);

  // Stream devices, subscriptions, and audit log only when verified admin
  useEffect(() => {
    if (!authReady || !user || !isAdmin) return;

    setLoadingData(true);
    const devQ = query(collection(db, 'devices'), orderBy('lastSeenAt', 'desc'), limit(100));
    const subQ = query(collection(db, 'subscriptions'), orderBy('updatedAt', 'desc'), limit(100));
    const logQ = query(collection(db, 'adminActions'), orderBy('createdAt', 'desc'), limit(25));

    const unsubDev = onSnapshot(
      devQ,
      (snap) => {
        const list: DeviceDoc[] = snap.docs.map((d) => d.data() as DeviceDoc);
        setDevices(list);
        setLoadingData(false);
      },
      (err) => handleFirestoreError(err, OperationType.LIST, 'devices')
    );

    const unsubSub = onSnapshot(
      subQ,
      (snap) => {
        const next: Record<string, SubscriptionDoc> = {};
        snap.docs.forEach((d) => {
          const data = d.data() as SubscriptionDoc;
          next[data.deviceId] = data;
        });
        setSubsMap(next);
      },
      (err) => handleFirestoreError(err, OperationType.LIST, 'subscriptions')
    );

    const unsubLog = onSnapshot(
      logQ,
      (snap) => {
        setActions(snap.docs.map((d) => d.data() as AdminActionDoc));
      },
      (err) => handleFirestoreError(err, OperationType.LIST, 'adminActions')
    );

    void getDoc(doc(db, 'releases', 'latest'))
      .then((snap) => {
        if (snap.exists()) {
          const data = snap.data() as {
            version?: string;
            downloadUrl?: string;
            fileName?: string;
            fileSizeLabel?: string;
          };
          if (data.version) setReleaseVersion(data.version);
          if (data.downloadUrl) setReleaseUrl(data.downloadUrl);
          if (data.fileName) setReleaseFileName(data.fileName);
          if (data.fileSizeLabel) setReleaseSizeLabel(data.fileSizeLabel);
        }
      })
      .catch(() => {
        // Ignore if not configured yet
      });

    return () => {
      unsubDev();
      unsubSub();
      unsubLog();
    };
  }, [authReady, user, isAdmin]);

  const nowMs = Date.now();
  const rows = useMemo(() => {
    return devices.map((d) => computeRowStatus(d, subsMap[d.deviceId] ?? null, nowMs));
  }, [devices, subsMap, nowMs]);

  const filteredRows = useMemo(() => {
    const q = searchQuery.trim().toLowerCase();
    return rows.filter((r) => {
      if (statusFilter === 'trial' && r.effectiveLabel !== 'Trial') return false;
      if (statusFilter === 'pro' && r.effectiveLabel !== 'Pro') return false;
      if (statusFilter === 'expiring' && r.effectiveLabel !== 'Expiring') return false;
      if (statusFilter === 'expired' && r.effectiveLabel !== 'Expired') return false;
      if (statusFilter === 'revoked' && r.effectiveLabel !== 'Revoked') return false;

      if (!q) return true;
      return (
        r.device.deviceId.toLowerCase().includes(q) ||
        (r.device.label ?? '').toLowerCase().includes(q) ||
        (r.sub?.buyerName ?? '').toLowerCase().includes(q) ||
        (r.sub?.adminNote ?? '').toLowerCase().includes(q)
      );
    });
  }, [rows, searchQuery, statusFilter]);

  const kpis = useMemo(() => {
    let activePro = 0;
    let activeTrial = 0;
    let expiring = 0;
    let expiredOrRevoked = 0;
    for (const r of rows) {
      if (r.effectiveLabel === 'Pro') activePro++;
      else if (r.effectiveLabel === 'Trial') activeTrial++;
      else if (r.effectiveLabel === 'Expiring') expiring++;
      else expiredOrRevoked++;
    }
    return { total: rows.length, activePro, activeTrial, expiring, expiredOrRevoked };
  }, [rows]);

  const selectedRow = useMemo(
    () => rows.find((r) => r.device.deviceId === selectedDeviceId) ?? rows[0] ?? null,
    [rows, selectedDeviceId]
  );

  useEffect(() => {
    if (selectedRow) {
      setBuyerInput(selectedRow.sub?.buyerName ?? selectedRow.device.label ?? 'Ethiopia Dev');
      setNoteInput(selectedRow.sub?.adminNote ?? '');
      setLicenseIdInput(selectedRow.sub?.licenseId ?? `NIGAT-${selectedRow.device.deviceId.slice(-6).toUpperCase()}`);
    }
  }, [selectedRow?.device.deviceId]);

  const handleSignIn = async () => {
    setAuthError(null);
    try {
      await signInWithPopup(auth, googleProvider);
    } catch (err) {
      setAuthError(err instanceof Error ? err.message : 'Google Sign-In cancelled or blocked.');
    }
  };

  const handleSignOut = async () => {
    await signOut(auth);
  };

  const runSubscriptionMutation = async (
    targetDeviceId: string,
    actionType: AdminActionDoc['actionType'],
    planTier: PlanTier,
    status: SubStatus,
    daysDuration: number | null,
    resetTrialStart = false
  ) => {
    if (!user?.email) return;
    setIsMutating(true);
    setFeedback(null);

    try {
      const batch = writeBatch(db);
      const subRef = doc(db, 'subscriptions', targetDeviceId);
      const expiresDate =
        daysDuration !== null ? Timestamp.fromDate(new Date(Date.now() + daysDuration * 86_400_000)) : null;

      batch.set(subRef, {
        deviceId: targetDeviceId,
        buyerName: (buyerInput.trim() || 'Subscriber').slice(0, 80),
        planTier,
        status,
        expiresAt: expiresDate,
        licenseId: licenseIdInput.trim().slice(0, 48),
        adminNote: noteInput.trim().slice(0, 200),
        updatedByEmail: user.email,
        updatedAt: serverTimestamp(),
      });

      if (resetTrialStart && selectedRow) {
        const devRef = doc(db, 'devices', targetDeviceId);
        batch.set(devRef, {
          deviceId: selectedRow.device.deviceId,
          machineHash: selectedRow.device.machineHash,
          appVersion: selectedRow.device.appVersion,
          osVersion: selectedRow.device.osVersion,
          trialStartedAt: serverTimestamp(),
          lastSeenAt: serverTimestamp(),
          clockTamperFlag: false,
          label: selectedRow.device.label ?? '',
        });
      }

      const actionId = `act-${Date.now()}-${Math.random().toString(36).slice(2, 6)}`;
      const actionRef = doc(db, 'adminActions', actionId);
      batch.set(actionRef, {
        actionId,
        actionType,
        targetDeviceId,
        planTier,
        actorUid: user.uid,
        actorEmail: user.email,
        note: `${status}${daysDuration ? ` (${daysDuration}d)` : ''}${noteInput ? ` · ${noteInput.slice(0, 80)}` : ''}`,
        createdAt: serverTimestamp(),
      });

      await batch.commit();
      setFeedback(`Updated ${targetDeviceId} -> ${planTier} (${status}).`);
    } catch (err) {
      handleFirestoreError(err, OperationType.WRITE, `subscriptions/${targetDeviceId}`);
    } finally {
      setIsMutating(false);
    }
  };

  const handleRegisterSampleDevice = async () => {
    if (!user?.email) return;
    setIsMutating(true);
    setFeedback(null);
    const suffix = Math.random().toString(16).slice(2, 10);
    const deviceId = `nigat-${suffix}a9b2c3d4`;

    try {
      await setDoc(doc(db, 'devices', deviceId), {
        deviceId,
        machineHash: `win11-${suffix}`,
        appVersion: '0.2.0',
        osVersion: 'Windows 11 24H2',
        trialStartedAt: serverTimestamp(),
        lastSeenAt: serverTimestamp(),
        clockTamperFlag: false,
        label: newTestLabel.trim().slice(0, 80) || 'Workstation PC',
      });
      setSelectedDeviceId(deviceId);
      setNewTestLabel('');
      setShowRegisterForm(false);
      setFeedback(`Registered device ${deviceId} with fresh 7-day trial.`);
    } catch (err) {
      handleFirestoreError(err, OperationType.CREATE, `devices/${deviceId}`);
    } finally {
      setIsMutating(false);
    }
  };

  const handleSaveRelease = async () => {
    const cleanUrl = releaseUrl.trim();
    if (!cleanUrl.startsWith('https://') || cleanUrl.length < 10 || cleanUrl.length > 500) {
      setFeedback('Enter a valid https:// direct link to your built Nigat ZIP (e.g. GitHub Releases).');
      return;
    }
    setSavingRelease(true);
    setFeedback(null);
    try {
      await setDoc(doc(db, 'releases', 'latest'), {
        releaseId: 'latest',
        version: (releaseVersion.trim() || 'v0.2.0').slice(0, 32),
        downloadUrl: cleanUrl,
        fileName: (releaseFileName.trim() || 'Nigat-Portable-win-x64.zip').slice(0, 100),
        fileSizeLabel: releaseSizeLabel.trim().slice(0, 32),
        updatedAt: serverTimestamp(),
      });
      setFeedback('Published Windows ZIP download link to the public website.');
      setShowReleaseEditor(false);
    } catch (err) {
      handleFirestoreError(err, OperationType.WRITE, 'releases/latest');
    } finally {
      setSavingRelease(false);
    }
  };

  const issuerCliCmd = selectedRow
    ? `cd Tools\\LicenseIssuer && dotnet run -- issue --buyer "${buyerInput.trim() || 'Subscriber'}" --days 30`
    : '';

  const copyCliCmd = async () => {
    if (!issuerCliCmd) return;
    await navigator.clipboard.writeText(issuerCliCmd);
    setCopiedCmd(true);
    setTimeout(() => setCopiedCmd(false), 1500);
  };

  if (!authReady || checkingAdmin) {
    return (
      <div className="border border-white/10 rounded-xl bg-[#111317] p-8 flex items-center justify-center">
        <span className="text-xs font-mono text-[#8E8E93]">Verifying Firebase Admin session…</span>
      </div>
    );
  }

  if (!user) {
    return (
      <div className="border border-white/10 rounded-xl bg-[#111317] p-8 max-w-lg mx-auto text-center space-y-4">
        <div className="w-11 h-11 rounded-xl bg-[#FFB020]/10 border border-[#FFB020]/30 flex items-center justify-center mx-auto">
          <ShieldCheck className="w-5 h-5 text-[#FFB020]" />
        </div>
        <div className="space-y-1.5">
          <h2 className="text-base font-semibold text-[#F5F5F7]">Nigat Subscription Admin Console</h2>
          <p className="text-xs text-[#8E8E93] leading-relaxed">
            Sign in with your administrator Google account ({PRIMARY_ADMIN_EMAIL}) to view active 7-day device trials, grant Pro plans, extend trials, and revoke keys in real time.
          </p>
        </div>
        {authError && (
          <p className="text-xs text-[#E5484D] bg-[#E5484D]/10 border border-[#E5484D]/30 rounded-lg px-3 py-2">
            {authError}
          </p>
        )}
        <button
          type="button"
          onClick={handleSignIn}
          className="inline-flex items-center gap-2 px-5 py-2.5 rounded-lg bg-[#FFB020] text-[#000000] text-xs font-semibold hover:bg-[#FFB020]/90 cursor-pointer"
        >
          <LogIn className="w-4 h-4" />
          <span>Sign in with Google</span>
        </button>
      </div>
    );
  }

  if (!isAdmin) {
    return (
      <div className="border border-[#E5484D]/40 rounded-xl bg-[#111317] p-8 max-w-lg mx-auto text-center space-y-4">
        <ShieldAlert className="w-8 h-8 text-[#E5484D] mx-auto" />
        <div className="space-y-1">
          <h2 className="text-base font-semibold text-[#F5F5F7]">Admin Permission Required</h2>
          <p className="text-xs text-[#8E8E93]">
            Signed in as <span className="text-[#F5F5F7] font-mono">{user.email}</span> (UID:{' '}
            <span className="font-mono">{user.uid}</span>). This account is not allowlisted for subscription administration.
          </p>
        </div>
        <button
          type="button"
          onClick={handleSignOut}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg border border-white/15 bg-[#16191E] text-xs font-medium text-[#F5F5F7] hover:border-white/30 cursor-pointer"
        >
          <LogOut className="w-3.5 h-3.5" />
          <span>Sign Out</span>
        </button>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Top Bar Summary + Admin Identity */}
      <div className="flex flex-wrap items-center justify-between gap-4 border border-white/10 rounded-xl bg-[#111317] px-5 py-4">
        <div className="flex items-center gap-3">
          <ShieldCheck className="w-5 h-5 text-[#1FA45B]" />
          <div>
            <h2 className="text-sm font-semibold text-[#F5F5F7]">Subscription &amp; Trial Governance</h2>
            <p className="text-xs text-[#8E8E93]">
              Admin: <span className="text-[#F5F5F7] font-mono">{user.email}</span> · Instant Trial + Freemium Clock/Calendar Gate
            </p>
          </div>
        </div>
        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={() => setShowReleaseEditor((v) => !v)}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-white/15 bg-[#16191E] text-xs font-medium text-[#F5F5F7] hover:border-[#FFB020]/60 cursor-pointer"
          >
            <Download className="w-3.5 h-3.5 text-[#FFB020]" />
            <span>{releaseUrl ? `ZIP: ${releaseVersion}` : 'Set Release ZIP'}</span>
          </button>
          <button
            type="button"
            onClick={() => setShowRegisterForm((v) => !v)}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-white/15 bg-[#16191E] text-xs font-medium text-[#F5F5F7] hover:border-[#FFB020]/60 cursor-pointer"
          >
            <Plus className="w-3.5 h-3.5 text-[#FFB020]" />
            <span>Register Test PC</span>
          </button>
          <button
            type="button"
            onClick={handleSignOut}
            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-white/10 bg-[#0B0C0E] text-xs text-[#8E8E93] hover:text-[#F5F5F7] cursor-pointer"
          >
            <LogOut className="w-3.5 h-3.5" />
            <span>Sign Out</span>
          </button>
        </div>
      </div>

      {showReleaseEditor && (
        <div className="border border-[#FFB020]/35 rounded-xl bg-[#111317] p-5 space-y-3">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div>
              <h3 className="text-sm font-semibold text-[#F5F5F7]">Public Windows Release ZIP</h3>
              <p className="text-xs text-[#8E8E93]">
                Upload <span className="font-mono text-[#F5F5F7]">nigat-wpf\dist\Nigat-Portable-win-x64.zip</span> to GitHub Releases (free) or cloud storage, then paste the direct download URL below.
              </p>
            </div>
          </div>
          <div className="grid grid-cols-1 md:grid-cols-12 gap-3">
            <input
              type="url"
              value={releaseUrl}
              onChange={(e) => setReleaseUrl(e.target.value)}
              placeholder="https://github.com/you/nigat/releases/latest/download/Nigat-Portable-win-x64.zip"
              className="md:col-span-6 px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs font-mono text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
            />
            <input
              type="text"
              value={releaseFileName}
              onChange={(e) => setReleaseFileName(e.target.value)}
              placeholder="Nigat-Portable-win-x64.zip"
              className="md:col-span-3 px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs font-mono text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
            />
            <input
              type="text"
              value={releaseVersion}
              onChange={(e) => setReleaseVersion(e.target.value)}
              placeholder="v0.2.0"
              className="md:col-span-1 px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs font-mono text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
            />
            <input
              type="text"
              value={releaseSizeLabel}
              onChange={(e) => setReleaseSizeLabel(e.target.value)}
              placeholder="148 MB"
              className="md:col-span-2 px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
            />
          </div>
          <div className="flex items-center justify-end gap-2">
            <button
              type="button"
              onClick={() => setShowReleaseEditor(false)}
              className="px-3 py-1.5 rounded-lg border border-white/10 text-xs text-[#8E8E93] hover:text-[#F5F5F7] cursor-pointer"
            >
              Cancel
            </button>
            <button
              type="button"
              disabled={savingRelease}
              onClick={handleSaveRelease}
              className="inline-flex items-center gap-1.5 px-4 py-1.5 rounded-lg bg-[#FFB020] text-[#000000] text-xs font-semibold hover:bg-[#FFB020]/90 disabled:opacity-50 cursor-pointer"
            >
              <Download className="w-3.5 h-3.5" />
              <span>{savingRelease ? 'Saving…' : 'Publish ZIP Link'}</span>
            </button>
          </div>
        </div>
      )}

      {showRegisterForm && (
        <div className="border border-[#FFB020]/30 rounded-xl bg-[#111317] p-4 flex flex-wrap items-center gap-3">
          <input
            type="text"
            value={newTestLabel}
            onChange={(e) => setNewTestLabel(e.target.value)}
            placeholder="Optional workstation label (e.g. Biruk ThinkPad X1)..."
            className="flex-1 min-w-[220px] px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
          />
          <button
            type="button"
            disabled={isMutating}
            onClick={handleRegisterSampleDevice}
            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-[#FFB020] text-[#000000] text-xs font-semibold hover:bg-[#FFB020]/90 disabled:opacity-50 cursor-pointer"
          >
            <UserPlus className="w-3.5 h-3.5" />
            <span>Create 7-Day Trial Device</span>
          </button>
        </div>
      )}

      {/* KPI Metric Strip (Single-Elevation Flat Cards) */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="border border-white/10 rounded-xl bg-[#111317] px-4 py-3.5">
          <div className="text-[11px] uppercase tracking-wider text-[#8E8E93]">Tracked Devices</div>
          <div className="text-2xl font-bold font-mono tabular-nums text-[#F5F5F7] mt-1">{kpis.total}</div>
        </div>
        <div className="border border-white/10 rounded-xl bg-[#111317] px-4 py-3.5">
          <div className="text-[11px] uppercase tracking-wider text-[#8E8E93]">Active Pro</div>
          <div className="text-2xl font-bold font-mono tabular-nums text-[#1FA45B] mt-1">{kpis.activePro}</div>
        </div>
        <div className="border border-white/10 rounded-xl bg-[#111317] px-4 py-3.5">
          <div className="text-[11px] uppercase tracking-wider text-[#8E8E93]">Active 7d Trials</div>
          <div className="text-2xl font-bold font-mono tabular-nums text-[#FFB020] mt-1">{kpis.activeTrial}</div>
        </div>
        <div className="border border-white/10 rounded-xl bg-[#111317] px-4 py-3.5">
          <div className="text-[11px] uppercase tracking-wider text-[#8E8E93]">Expiring / Freemium</div>
          <div className="text-2xl font-bold font-mono tabular-nums text-[#E5484D] mt-1">
            {kpis.expiring + kpis.expiredOrRevoked}
          </div>
        </div>
      </div>

      {feedback && (
        <div className="border border-[#1FA45B]/40 bg-[#1FA45B]/10 rounded-lg px-4 py-2.5 text-xs text-[#F5F5F7] flex items-center justify-between">
          <span>{feedback}</span>
          <button type="button" onClick={() => setFeedback(null)} className="text-[#8E8E93] hover:text-[#F5F5F7] cursor-pointer">
            Dismiss
          </button>
        </div>
      )}

      {/* Main Split Grid: Device Table + Subscription Inspector */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
        <div className="lg:col-span-7 border border-white/10 rounded-xl bg-[#111317] overflow-hidden">
          <div className="p-4 border-b border-white/10 flex flex-wrap items-center justify-between gap-3">
            <div className="relative flex-1 min-w-[200px]">
              <Search className="w-3.5 h-3.5 text-[#8E8E93] absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                placeholder="Search Device ID, Buyer, or Workstation…"
                className="w-full pl-8 pr-3 py-1.5 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
              />
            </div>
            <div className="flex items-center gap-1">
              {(['all', 'trial', 'pro', 'expiring', 'expired', 'revoked'] as FilterStatus[]).map((st) => (
                <button
                  key={st}
                  type="button"
                  onClick={() => setStatusFilter(st)}
                  className={`px-2.5 py-1 rounded-md text-[11px] font-medium capitalize transition-colors cursor-pointer ${
                    statusFilter === st
                      ? 'bg-[#FFB020] text-[#000000]'
                      : 'bg-[#16191E] text-[#8E8E93] hover:text-[#F5F5F7]'
                  }`}
                >
                  {st}
                </button>
              ))}
            </div>
          </div>

          {loadingData ? (
            <div className="p-6 space-y-3">
              {[0, 1, 2].map((idx) => (
                <div key={idx} className="h-10 rounded-lg bg-[#16191E] animate-pulse" />
              ))}
            </div>
          ) : filteredRows.length === 0 ? (
            <div className="p-8 text-center space-y-3">
              <p className="text-xs text-[#8E8E93]">
                No devices match this filter yet. Launch Nigat on Windows or click &quot;Register Test PC&quot; to create a live trial record.
              </p>
              <button
                type="button"
                onClick={handleRegisterSampleDevice}
                className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-[#FFB020] text-[#000000] text-xs font-semibold cursor-pointer"
              >
                <Plus className="w-3.5 h-3.5" />
                <span>Log First Test Device</span>
              </button>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse">
                <thead>
                  <tr className="border-b border-white/10 text-[11px] uppercase tracking-wider text-[#8E8E93]">
                    <th className="py-2.5 px-4 font-medium">Device / Buyer</th>
                    <th className="py-2.5 px-3 font-medium">Tier</th>
                    <th className="py-2.5 px-3 font-medium text-right">Remaining</th>
                    <th className="py-2.5 px-4 font-medium text-right">Last Seen</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-white/5 text-xs">
                  {filteredRows.map((row) => {
                    const isSelected = selectedRow?.device.deviceId === row.device.deviceId;
                    const badgeClass =
                      row.effectiveLabel === 'Pro'
                        ? 'text-[#1FA45B] bg-[#1FA45B]/15'
                        : row.effectiveLabel === 'Trial'
                        ? 'text-[#FFB020] bg-[#FFB020]/15'
                        : row.effectiveLabel === 'Expiring'
                        ? 'text-[#FFB020] bg-[#FFB020]/20'
                        : 'text-[#E5484D] bg-[#E5484D]/15';

                    return (
                      <tr
                        key={row.device.deviceId}
                        onClick={() => setSelectedDeviceId(row.device.deviceId)}
                        className={`h-11 cursor-pointer transition-colors ${
                          isSelected ? 'bg-[#FFB020]/10' : 'hover:bg-white/[0.03]'
                        }`}
                      >
                        <td className="px-4 py-2">
                          <div className="font-medium text-[#F5F5F7]">
                            {row.sub?.buyerName || row.device.label || 'Unnamed Workstation'}
                          </div>
                          <div className="text-[11px] font-mono text-[#8E8E93]">{row.device.deviceId}</div>
                        </td>
                        <td className="px-3 py-2">
                          <span className={`inline-block px-2 py-0.5 rounded text-[11px] font-medium ${badgeClass}`}>
                            {row.effectiveLabel}
                          </span>
                        </td>
                        <td className="px-3 py-2 text-right font-mono tabular-nums text-[#F5F5F7]">
                          {row.daysLeft === null ? '∞' : `${row.daysLeft}d`}
                        </td>
                        <td className="px-4 py-2 text-right font-mono tabular-nums text-[#8E8E93]">
                          {formatDateShort(row.device.lastSeenAt)}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>

        {/* Right Inspector & Audit Feed */}
        <div className="lg:col-span-5 space-y-5">
          {selectedRow ? (
            <div className="border border-white/10 rounded-xl bg-[#111317] p-5 space-y-4">
              <div className="flex items-start justify-between gap-2">
                <div>
                  <div className="text-[11px] font-mono text-[#FFB020]">{selectedRow.device.deviceId}</div>
                  <h3 className="text-sm font-semibold text-[#F5F5F7] mt-0.5">
                    {selectedRow.device.label || 'Windows Workstation'}
                  </h3>
                  <p className="text-[11px] text-[#8E8E93] font-mono mt-0.5">
                    {selectedRow.device.osVersion} · v{selectedRow.device.appVersion}
                    {selectedRow.device.clockTamperFlag ? ' · ⚠ Clock Tamper Flagged' : ''}
                  </p>
                </div>
                <span className="text-xs font-mono tabular-nums text-[#8E8E93]">
                  Trial Start: {formatDateShort(selectedRow.device.trialStartedAt)}
                </span>
              </div>

              <div className="space-y-3 pt-2 border-t border-white/10">
                <div>
                  <label className="block text-[11px] text-[#8E8E93] mb-1">Subscriber / Telegram Handle</label>
                  <input
                    type="text"
                    value={buyerInput}
                    onChange={(e) => setBuyerInput(e.target.value)}
                    className="w-full px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
                  />
                </div>
                <div className="grid grid-cols-2 gap-3">
                  <div>
                    <label className="block text-[11px] text-[#8E8E93] mb-1">License ID</label>
                    <input
                      type="text"
                      value={licenseIdInput}
                      onChange={(e) => setLicenseIdInput(e.target.value)}
                      className="w-full px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs font-mono text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
                    />
                  </div>
                  <div>
                    <label className="block text-[11px] text-[#8E8E93] mb-1">Billing / Telebirr Note</label>
                    <input
                      type="text"
                      value={noteInput}
                      onChange={(e) => setNoteInput(e.target.value)}
                      placeholder="e.g. Telebirr ref #9482"
                      className="w-full px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-xs text-[#F5F5F7] focus:outline-none focus:border-[#FFB020]"
                    />
                  </div>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-2 pt-1">
                <button
                  type="button"
                  disabled={isMutating}
                  onClick={() =>
                    runSubscriptionMutation(selectedRow.device.deviceId, 'grant_pro', 'pro_monthly', 'active', 30)
                  }
                  className="inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg bg-[#1FA45B] text-[#000000] text-xs font-semibold hover:bg-[#1FA45B]/90 disabled:opacity-50 cursor-pointer"
                >
                  <Crown className="w-3.5 h-3.5" />
                  <span>Grant 30d Pro</span>
                </button>
                <button
                  type="button"
                  disabled={isMutating}
                  onClick={() =>
                    runSubscriptionMutation(selectedRow.device.deviceId, 'grant_pro', 'pro_annual', 'active', 365)
                  }
                  className="inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg bg-[#FFB020] text-[#000000] text-xs font-semibold hover:bg-[#FFB020]/90 disabled:opacity-50 cursor-pointer"
                >
                  <KeyRound className="w-3.5 h-3.5" />
                  <span>Grant 1y Pro</span>
                </button>
                <button
                  type="button"
                  disabled={isMutating}
                  onClick={() =>
                    runSubscriptionMutation(selectedRow.device.deviceId, 'grant_pro', 'pro_lifetime', 'active', null)
                  }
                  className="inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border border-[#FFB020]/40 bg-[#16191E] text-xs font-medium text-[#FFB020] hover:border-[#FFB020] disabled:opacity-50 cursor-pointer"
                >
                  <span>Grant Lifetime</span>
                </button>
                <button
                  type="button"
                  disabled={isMutating}
                  onClick={() =>
                    runSubscriptionMutation(selectedRow.device.deviceId, 'extend_trial', 'trial', 'active', 7, true)
                  }
                  className="inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border border-white/15 bg-[#16191E] text-xs font-medium text-[#F5F5F7] hover:border-white/30 disabled:opacity-50 cursor-pointer"
                >
                  <RefreshCw className="w-3.5 h-3.5" />
                  <span>Reset +7d Trial</span>
                </button>
              </div>

              <button
                type="button"
                disabled={isMutating}
                onClick={() =>
                  runSubscriptionMutation(selectedRow.device.deviceId, 'revoke', 'free', 'revoked', null)
                }
                className="w-full inline-flex items-center justify-center gap-1.5 px-3 py-2 rounded-lg border border-[#E5484D]/40 bg-[#E5484D]/10 text-xs font-medium text-[#E5484D] hover:bg-[#E5484D]/20 disabled:opacity-50 cursor-pointer"
              >
                <Trash2 className="w-3.5 h-3.5" />
                <span>Revoke Pro (Drop to Free Clock/Calendar)</span>
              </button>

              <div className="pt-2 border-t border-white/10 space-y-1.5">
                <div className="text-[11px] text-[#8E8E93]">Optional Offline Backup Key Command</div>
                <button
                  type="button"
                  onClick={copyCliCmd}
                  className="w-full flex items-center justify-between gap-2 px-3 py-2 rounded-lg bg-[#0B0C0E] border border-white/10 text-[11px] font-mono text-[#F5F5F7] hover:border-white/25 cursor-pointer"
                >
                  <span className="inline-flex items-center gap-2 truncate">
                    <Terminal className="w-3.5 h-3.5 text-[#FFB020] shrink-0" />
                    <span className="truncate">{issuerCliCmd}</span>
                  </span>
                  {copiedCmd ? (
                    <Check className="w-3.5 h-3.5 text-[#1FA45B] shrink-0" />
                  ) : (
                    <Copy className="w-3.5 h-3.5 text-[#8E8E93] shrink-0" />
                  )}
                </button>
              </div>
            </div>
          ) : null}

          {/* Recent Audit Log */}
          <div className="border border-white/10 rounded-xl bg-[#111317] p-4 space-y-3">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-[#8E8E93]">Recent Admin Actions</h3>
            {actions.length === 0 ? (
              <p className="text-xs text-[#8E8E93]">No subscription edits recorded yet.</p>
            ) : (
              <div className="space-y-2 max-h-48 overflow-y-auto pr-1">
                {actions.map((act) => (
                  <div
                    key={act.actionId}
                    className="flex items-center justify-between gap-2 text-[11px] border-b border-white/5 pb-1.5"
                  >
                    <div className="truncate">
                      <span className="text-[#FFB020] font-mono">{act.actionType}</span>{' '}
                      <span className="text-[#F5F5F7] font-mono">{act.targetDeviceId}</span>
                      {act.note && <span className="text-[#8E8E93]"> · {act.note}</span>}
                    </div>
                    <span className="text-[#8E8E93] font-mono tabular-nums shrink-0">
                      {formatDateShort(act.createdAt)}
                    </span>
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>
    </div>
  );
}
