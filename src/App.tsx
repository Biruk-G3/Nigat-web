import { useEffect, useState } from 'react';
import { doc, getDoc } from 'firebase/firestore';
import { AdminDashboard } from './components/AdminDashboard';
import { BrandMark } from './components/BrandMark';
import { ChecklistView } from './components/ChecklistView';
import { DesktopSimulator } from './components/DesktopSimulator';
import { ErrorBoundary } from './components/ErrorBoundary';
import { LegalDocumentView } from './components/LegalDocumentView';
import { NigatLandingPage, type AppRoute, type ReleaseInfo } from './components/NigatLandingPage';
import { NotchNav } from './components/NotchNav';
import { SolutionExplorer } from './components/SolutionExplorer';
import { db } from './firebase';

function resolveRoute(pathname: string): AppRoute {
  const normalized = pathname.replace(/\/+$/, '') || '/';
  if (normalized === '/admin') return '/admin';
  if (normalized === '/simulator') return '/simulator';
  if (normalized === '/solution') return '/solution';
  if (normalized === '/checklist') return '/checklist';
  if (normalized === '/privacy') return '/privacy';
  if (normalized === '/terms') return '/terms';
  return '/';
}

const ENV_DOWNLOAD_URL = (import.meta.env.VITE_NIGAT_DOWNLOAD_URL as string | undefined)?.trim() || '';
const THEME_STORAGE_KEY = 'nigat_theme';

export default function App() {
  const [route, setRoute] = useState<AppRoute>(() => resolveRoute(window.location.pathname));
  const [theme, setTheme] = useState<'dark' | 'light'>(() => {
    try {
      const saved = window.localStorage.getItem(THEME_STORAGE_KEY);
      if (saved === 'light' || saved === 'dark') return saved;
    } catch {
      // localStorage unavailable
    }
    return 'dark';
  });
  const [releaseInfo, setReleaseInfo] = useState<ReleaseInfo | null>(() =>
    ENV_DOWNLOAD_URL
      ? {
          version: 'v0.2.0',
          downloadUrl: ENV_DOWNLOAD_URL,
          fileName: 'Nigat-Portable-win-x64.zip',
          fileSizeLabel: '~148 MB',
        }
      : null
  );
  const [downloadNotice, setDownloadNotice] = useState<string | null>(null);

  useEffect(() => {
    document.documentElement.classList.toggle('dark', theme === 'dark');
    try {
      window.localStorage.setItem(THEME_STORAGE_KEY, theme);
    } catch {
      // localStorage unavailable
    }
  }, [theme]);

  const toggleTheme = () => {
    setTheme((prev) => (prev === 'dark' ? 'light' : 'dark'));
  };

  useEffect(() => {
    const onPopState = () => {
      setRoute(resolveRoute(window.location.pathname));
    };
    window.addEventListener('popstate', onPopState);
    return () => window.removeEventListener('popstate', onPopState);
  }, []);

  useEffect(() => {
    let active = true;

    const loadReleasePointer = async () => {
      try {
        const snap = await getDoc(doc(db, 'releases', 'latest'));
        if (active && snap.exists()) {
          const data = snap.data() as Partial<ReleaseInfo>;
          if (data.downloadUrl && data.downloadUrl.startsWith('https://')) {
            setReleaseInfo({
              version: data.version || 'v0.2.0',
              downloadUrl: data.downloadUrl,
              fileName: data.fileName || 'Nigat-Portable-win-x64.zip',
              fileSizeLabel: data.fileSizeLabel || '',
            });
            return;
          }
        }
      } catch {
        // Fallback to local static ZIP probe or env var
      }

      if (ENV_DOWNLOAD_URL) return;

      try {
        const localZipPath = '/downloads/Nigat-Portable-win-x64.zip';
        const res = await fetch(localZipPath, { method: 'HEAD' });
        const contentType = res.headers.get('content-type') || '';
        if (active && res.ok && !contentType.includes('text/html')) {
          setReleaseInfo({
            version: 'v0.2.0',
            downloadUrl: localZipPath,
            fileName: 'Nigat-Portable-win-x64.zip',
            fileSizeLabel: '',
          });
        }
      } catch {
        // No local static ZIP bundled yet
      }
    };

    void loadReleasePointer();
    return () => {
      active = false;
    };
  }, [route]);

  const navigate = (nextRoute: AppRoute, hash?: string) => {
    const targetUrl = hash ? `${nextRoute}#${hash}` : nextRoute;
    if (window.location.pathname !== nextRoute || window.location.hash !== (hash ? `#${hash}` : '')) {
      window.history.pushState(null, '', targetUrl);
    }
    setRoute(nextRoute);

    if (hash) {
      window.setTimeout(() => {
        const el = document.getElementById(hash);
        if (el) el.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }, 40);
    } else {
      window.scrollTo({ top: 0, behavior: 'smooth' });
    }
  };

  const handleDownloadWindowsZip = () => {
    setDownloadNotice(null);
    if (releaseInfo?.downloadUrl) {
      const anchor = document.createElement('a');
      anchor.href = releaseInfo.downloadUrl;
      anchor.download = releaseInfo.fileName || 'Nigat-Portable-win-x64.zip';
      anchor.rel = 'noopener noreferrer';
      anchor.target = '_blank';
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
      return;
    }

    setDownloadNotice(
      'No built Windows ZIP is linked yet. Upload Nigat-Portable-win-x64.zip (for example via GitHub Releases) and paste its link in /admin under Set Release ZIP.'
    );
    navigate('/', 'download');
  };

  const subpageMeta: Record<Exclude<AppRoute, '/'>, { title: string; subtitle: string }> = {
    '/simulator': {
      title: 'Nigat Interactive Windows Notch Simulator',
      subtitle:
        'Test all 27 panels, Ethiopian & Gregorian calendars, QR Phone Remote, Port Watcher, DevTools, and drag-and-drop dock ordering.',
    },
    '/solution': {
      title: 'Nigat .NET 8 WPF Solution & Developer Setup',
      subtitle:
        'Browse every C#, XAML, and Inno Setup source file or download the developer setup script (nigat-setup.ps1).',
    },
    '/checklist': {
      title: 'Nigat Desktop Readiness & Test Coverage',
      subtitle:
        'Verification matrix across Win32 notch positioning, Ethiopian calendar math, trial sync, and standalone EXE packaging.',
    },
    '/admin': {
      title: 'Nigat Pro Subscription & Trial Admin Console',
      subtitle:
        'Manage device trials, publish your built Windows ZIP download link, and issue Pro grants or revocations.',
    },
    '/privacy': {
      title: 'Nigat Privacy Policy',
      subtitle:
        'How Nigat handles local-first desktop data, trial Device IDs, LAN Phone Remote pairing, and Pro activation records.',
    },
    '/terms': {
      title: 'Nigat Terms of Use',
      subtitle:
        'Commercial software license terms for Nigat Windows 10 & 11, 7-day Pro trials, and Pro subscriptions.',
    },
  };

  return (
    <ErrorBoundary>
      <div className="min-h-screen bg-[var(--bg)] text-[var(--tx)] flex flex-col">
        <NotchNav
          currentRoute={route}
          onNavigate={navigate}
          onDownloadWindowsZip={handleDownloadWindowsZip}
          theme={theme}
          onToggleTheme={toggleTheme}
        />

        {/* Main Content Canvas */}
        <main className="flex-1 max-w-[1360px] w-full mx-auto px-6 pt-10 sm:pt-12 pb-8 space-y-6">
          {route !== '/' && (
            <div className="flex flex-wrap items-baseline justify-between gap-4 border-b border-[var(--bd)] pb-5">
              <div className="space-y-1">
                <h1 className="text-xl font-semibold tracking-tight text-[var(--tx)] text-balance">
                  {subpageMeta[route].title}
                </h1>
                <p className="text-sm text-[var(--mu)]">{subpageMeta[route].subtitle}</p>
              </div>
              <a
                href="/"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/');
                }}
                className="text-xs font-medium text-[var(--at)] hover:underline whitespace-nowrap shrink-0"
              >
                ← Back to Website
              </a>
            </div>
          )}

          {route === '/' && (
            <NigatLandingPage
              onNavigate={navigate}
              onDownloadWindowsZip={handleDownloadWindowsZip}
              releaseInfo={releaseInfo}
              downloadNotice={downloadNotice}
              onDismissDownloadNotice={() => setDownloadNotice(null)}
              theme={theme}
            />
          )}
          {route === '/simulator' && <DesktopSimulator />}
          {route === '/solution' && <SolutionExplorer />}
          {route === '/checklist' && <ChecklistView />}
          {route === '/admin' && <AdminDashboard />}
          {route === '/privacy' && <LegalDocumentView doc="privacy" />}
          {route === '/terms' && <LegalDocumentView doc="terms" />}
        </main>

        {/* Quiet Footer */}
        <footer className="border-t border-[var(--bd)] bg-[var(--bg)]">
          <div className="max-w-[1360px] mx-auto px-6 py-6 flex flex-wrap items-center justify-between gap-4 text-xs text-[var(--mu)]">
            <div className="flex flex-wrap items-center gap-2.5">
              <BrandMark size={18} />
              <span className="font-medium text-[var(--tx)]">Nigat · ንጋት</span>
              <span aria-hidden="true">·</span>
              <span>Windows 10 &amp; 11 Desktop Notch</span>
              <span aria-hidden="true">·</span>
              <span>© 2026 Nigat</span>
            </div>
            <nav aria-label="Footer navigation" className="flex flex-wrap items-center gap-5">
              <a
                href="/simulator"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/simulator');
                }}
                className="hover:text-[var(--tx)] transition-colors whitespace-nowrap"
              >
                Simulator
              </a>
              <a
                href="/privacy"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/privacy');
                }}
                className={`transition-colors whitespace-nowrap ${
                  route === '/privacy' ? 'text-[var(--tx)] font-medium' : 'hover:text-[var(--tx)]'
                }`}
              >
                Privacy Policy
              </a>
              <a
                href="/terms"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/terms');
                }}
                className={`transition-colors whitespace-nowrap ${
                  route === '/terms' ? 'text-[var(--tx)] font-medium' : 'hover:text-[var(--tx)]'
                }`}
              >
                Terms of Use
              </a>
              <span aria-hidden="true">·</span>
              <span>Telegram: @BirukGII</span>
            </nav>
          </div>
        </footer>
      </div>
    </ErrorBoundary>
  );
}
