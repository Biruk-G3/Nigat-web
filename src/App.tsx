import { useEffect, useState } from 'react';
import { doc, getDoc } from 'firebase/firestore';
import { Download } from 'lucide-react';
import { AdminDashboard } from './components/AdminDashboard';
import { BrandMark } from './components/BrandMark';
import { ChecklistView } from './components/ChecklistView';
import { DesktopSimulator } from './components/DesktopSimulator';
import { ErrorBoundary } from './components/ErrorBoundary';
import { NigatLandingPage, type AppRoute, type ReleaseInfo } from './components/NigatLandingPage';
import { SolutionExplorer } from './components/SolutionExplorer';
import { db } from './firebase';

function resolveRoute(pathname: string): AppRoute {
  const normalized = pathname.replace(/\/+$/, '') || '/';
  if (normalized === '/admin') return '/admin';
  if (normalized === '/simulator') return '/simulator';
  if (normalized === '/solution') return '/solution';
  if (normalized === '/checklist') return '/checklist';
  return '/';
}

const ENV_DOWNLOAD_URL = (import.meta.env.VITE_NIGAT_DOWNLOAD_URL as string | undefined)?.trim() || '';

export default function App() {
  const [route, setRoute] = useState<AppRoute>(() => resolveRoute(window.location.pathname));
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
  };

  return (
    <ErrorBoundary>
      <div className="min-h-screen bg-[#0B0C0E] text-[#F5F5F7] flex flex-col">
        {/* Strict 3-Zone Top Bar Contract */}
        <header className="border-b border-white/10 bg-[#0B0C0E]">
          <div className="max-w-[1360px] mx-auto px-6 py-4 flex items-center justify-between gap-8">
            {/* Zone 1: Single-line Brand Title */}
            <a
              href="/"
              onClick={(e) => {
                e.preventDefault();
                navigate('/');
              }}
              className="inline-flex items-center gap-2.5 whitespace-nowrap shrink-0 text-base font-semibold tracking-tight text-[#F5F5F7] hover:text-[#FFB020] transition-colors"
            >
              <BrandMark size={22} />
              <span>Nigat</span>
            </a>

            {/* Zone 2: Clean Single-Line Nav Links */}
            <nav className="hidden md:flex items-center gap-6 text-sm font-medium" aria-label="Primary navigation">
              <a
                href="/"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/');
                }}
                className={`py-1 border-b-2 transition-colors whitespace-nowrap shrink-0 ${
                  route === '/'
                    ? 'border-[#FFB020] text-[#F5F5F7]'
                    : 'border-transparent text-[#8E8E93] hover:text-[#F5F5F7]'
                }`}
              >
                Overview
              </a>
              <a
                href="/#features"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/', 'features');
                }}
                className="py-1 border-b-2 border-transparent text-[#8E8E93] hover:text-[#F5F5F7] transition-colors whitespace-nowrap shrink-0"
              >
                Features
              </a>
              <a
                href="/simulator"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/simulator');
                }}
                className={`py-1 border-b-2 transition-colors whitespace-nowrap shrink-0 ${
                  route === '/simulator'
                    ? 'border-[#FFB020] text-[#F5F5F7]'
                    : 'border-transparent text-[#8E8E93] hover:text-[#F5F5F7]'
                }`}
              >
                Simulator
              </a>
              <a
                href="/#pricing"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/', 'pricing');
                }}
                className="py-1 border-b-2 border-transparent text-[#8E8E93] hover:text-[#F5F5F7] transition-colors whitespace-nowrap shrink-0"
              >
                Pricing
              </a>
              <a
                href="/solution"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/solution');
                }}
                className={`py-1 border-b-2 transition-colors whitespace-nowrap shrink-0 ${
                  route === '/solution'
                    ? 'border-[#FFB020] text-[#F5F5F7]'
                    : 'border-transparent text-[#8E8E93] hover:text-[#F5F5F7]'
                }`}
              >
                Source
              </a>
            </nav>

            {/* Zone 3: Single Primary Action */}
            <button
              type="button"
              onClick={handleDownloadWindowsZip}
              className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-[#FFB020] text-[#000000] text-xs font-semibold hover:bg-[#FFB020]/90 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
            >
              <Download className="w-3.5 h-3.5" />
              <span>Download ZIP</span>
            </button>
          </div>
        </header>

        {/* Main Content Canvas */}
        <main className="flex-1 max-w-[1360px] w-full mx-auto px-6 py-8 space-y-6">
          {route !== '/' && (
            <div className="flex flex-wrap items-baseline justify-between gap-4 border-b border-white/10 pb-5">
              <div className="space-y-1">
                <h1 className="text-xl font-semibold tracking-tight text-[#F5F5F7] text-balance">
                  {subpageMeta[route].title}
                </h1>
                <p className="text-sm text-[#8E8E93]">{subpageMeta[route].subtitle}</p>
              </div>
              <a
                href="/"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/');
                }}
                className="text-xs font-medium text-[#FFB020] hover:underline whitespace-nowrap shrink-0"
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
            />
          )}
          {route === '/simulator' && <DesktopSimulator />}
          {route === '/solution' && <SolutionExplorer />}
          {route === '/checklist' && <ChecklistView />}
          {route === '/admin' && <AdminDashboard />}
        </main>

        {/* Quiet Footer */}
        <footer className="border-t border-white/10 bg-[#0B0C0E]">
          <div className="max-w-[1360px] mx-auto px-6 py-6 flex flex-wrap items-center justify-between gap-4 text-xs text-[#8E8E93]">
            <div className="flex items-center gap-2.5">
              <BrandMark size={18} />
              <span className="font-medium text-[#F5F5F7]">Nigat · ንጋት</span>
              <span aria-hidden="true">·</span>
              <span>Windows 10 &amp; 11 Desktop Notch</span>
            </div>
            <div className="flex flex-wrap items-center gap-5">
              <a
                href="/simulator"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/simulator');
                }}
                className="hover:text-[#F5F5F7] transition-colors whitespace-nowrap"
              >
                Simulator
              </a>
              <a
                href="/solution"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/solution');
                }}
                className="hover:text-[#F5F5F7] transition-colors whitespace-nowrap"
              >
                Developer Source
              </a>
              <a
                href="/checklist"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/checklist');
                }}
                className="hover:text-[#F5F5F7] transition-colors whitespace-nowrap"
              >
                Checklist
              </a>
              <a
                href="/admin"
                onClick={(e) => {
                  e.preventDefault();
                  navigate('/admin');
                }}
                className="hover:text-[#FFB020] transition-colors whitespace-nowrap"
              >
                Admin
              </a>
              <span aria-hidden="true">·</span>
              <span>Telegram: @BirukGII</span>
            </div>
          </div>
        </footer>
      </div>
    </ErrorBoundary>
  );
}
