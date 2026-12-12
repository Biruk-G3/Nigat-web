import { useEffect, useRef, useState, type FocusEvent } from 'react';
import { ChevronDown, Download, Moon, Sun } from 'lucide-react';
import { motion, useReducedMotion } from 'motion/react';
import { BrandMark } from './BrandMark';
import type { AppRoute } from './NigatLandingPage';

interface NotchNavProps {
  currentRoute: AppRoute;
  onNavigate: (route: AppRoute, hash?: string) => void;
  onDownloadWindowsZip: () => void;
  theme: 'dark' | 'light';
  onToggleTheme: () => void;
}

type LandingSection = 'Overview' | 'Features' | 'Pricing' | 'Download';

const ROUTE_LABELS: Record<Exclude<AppRoute, '/'>, string> = {
  '/simulator': 'Simulator',
  '/solution': 'Source',
  '/checklist': 'Checklist',
  '/admin': 'Admin',
  '/privacy': 'Privacy',
  '/terms': 'Terms',
};

const PEEK_STORAGE_KEY = 'nigat_notch_nav_peeked';

export function NotchNav({
  currentRoute,
  onNavigate,
  onDownloadWindowsZip,
  theme,
  onToggleTheme,
}: NotchNavProps) {
  const [isExpanded, setIsExpanded] = useState(false);
  const [activeSection, setActiveSection] = useState<LandingSection>('Overview');
  const [isCoarsePointer, setIsCoarsePointer] = useState(false);
  const [isMobileWidth, setIsMobileWidth] = useState(false);

  const shouldReduceMotion = useReducedMotion();
  const containerRef = useRef<HTMLDivElement>(null);
  const openTimerRef = useRef<number | null>(null);
  const closeTimerRef = useRef<number | null>(null);
  const peekTimerRef = useRef<number | null>(null);

  const clearHoverTimers = () => {
    if (openTimerRef.current !== null) {
      window.clearTimeout(openTimerRef.current);
      openTimerRef.current = null;
    }
    if (closeTimerRef.current !== null) {
      window.clearTimeout(closeTimerRef.current);
      closeTimerRef.current = null;
    }
  };

  useEffect(() => {
    const coarseMq = window.matchMedia('(pointer: coarse)');
    const mobileMq = window.matchMedia('(max-width: 767px)');

    const sync = () => {
      setIsCoarsePointer(coarseMq.matches);
      setIsMobileWidth(mobileMq.matches);
    };
    sync();

    coarseMq.addEventListener('change', sync);
    mobileMq.addEventListener('change', sync);
    return () => {
      coarseMq.removeEventListener('change', sync);
      mobileMq.removeEventListener('change', sync);
    };
  }, []);

  // First-visit per-session peek (~1.2s)
  useEffect(() => {
    try {
      if (window.sessionStorage.getItem(PEEK_STORAGE_KEY)) return;
      window.sessionStorage.setItem(PEEK_STORAGE_KEY, '1');
      setIsExpanded(true);
      peekTimerRef.current = window.setTimeout(() => {
        setIsExpanded(false);
      }, 1200);
    } catch {
      // sessionStorage unavailable
    }

    return () => {
      if (peekTimerRef.current !== null) {
        window.clearTimeout(peekTimerRef.current);
      }
    };
  }, []);

  // Collapse on route change
  useEffect(() => {
    clearHoverTimers();
    setIsExpanded(false);
    if (currentRoute === '/') {
      setActiveSection('Overview');
    }
  }, [currentRoute]);

  // Escape closes notch
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && isExpanded) {
        clearHoverTimers();
        setIsExpanded(false);
        const active = document.activeElement as HTMLElement | null;
        if (active && containerRef.current?.contains(active)) {
          active.blur();
        }
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [isExpanded]);

  // IntersectionObserver for landing page sections (#features, #pricing, #download)
  useEffect(() => {
    if (currentRoute !== '/') return;

    const sectionMap: Array<{ id: string; label: LandingSection }> = [
      { id: 'features', label: 'Features' },
      { id: 'pricing', label: 'Pricing' },
      { id: 'download', label: 'Download' },
    ];

    const visible = new Set<LandingSection>();

    const resolveActive = () => {
      if (window.scrollY < 180) {
        setActiveSection('Overview');
        return;
      }
      if (visible.has('Download')) {
        setActiveSection('Download');
      } else if (visible.has('Pricing')) {
        setActiveSection('Pricing');
      } else if (visible.has('Features')) {
        setActiveSection('Features');
      } else {
        setActiveSection('Overview');
      }
    };

    const observer = new IntersectionObserver(
      (entries) => {
        for (const entry of entries) {
          const matched = sectionMap.find((s) => s.id === entry.target.id);
          if (!matched) continue;
          if (entry.isIntersecting) {
            visible.add(matched.label);
          } else {
            visible.delete(matched.label);
          }
        }
        resolveActive();
      },
      {
        rootMargin: '-18% 0px -50% 0px',
        threshold: 0.05,
      }
    );

    for (const s of sectionMap) {
      const el = document.getElementById(s.id);
      if (el) observer.observe(el);
    }

    const onScroll = () => {
      if (window.scrollY < 180) {
        setActiveSection('Overview');
      }
    };
    window.addEventListener('scroll', onScroll, { passive: true });

    return () => {
      observer.disconnect();
      window.removeEventListener('scroll', onScroll);
    };
  }, [currentRoute]);

  const currentLabel = currentRoute === '/' ? activeSection : ROUTE_LABELS[currentRoute];

  const handleMouseEnter = () => {
    if (isCoarsePointer) return;
    if (peekTimerRef.current !== null) {
      window.clearTimeout(peekTimerRef.current);
      peekTimerRef.current = null;
    }
    if (closeTimerRef.current !== null) {
      window.clearTimeout(closeTimerRef.current);
      closeTimerRef.current = null;
    }
    if (!isExpanded && openTimerRef.current === null) {
      openTimerRef.current = window.setTimeout(() => {
        openTimerRef.current = null;
        setIsExpanded(true);
      }, 120);
    }
  };

  const handleMouseLeave = () => {
    if (isCoarsePointer) return;
    if (openTimerRef.current !== null) {
      window.clearTimeout(openTimerRef.current);
      openTimerRef.current = null;
    }
    if (closeTimerRef.current !== null) {
      window.clearTimeout(closeTimerRef.current);
    }
    closeTimerRef.current = window.setTimeout(() => {
      closeTimerRef.current = null;
      setIsExpanded(false);
    }, 250);
  };

  const handleFocusCapture = () => {
    if (peekTimerRef.current !== null) {
      window.clearTimeout(peekTimerRef.current);
      peekTimerRef.current = null;
    }
    clearHoverTimers();
    setIsExpanded(true);
  };

  const handleBlurCapture = (event: FocusEvent<HTMLDivElement>) => {
    const nextFocus = event.relatedTarget as Node | null;
    if (!nextFocus || !containerRef.current?.contains(nextFocus)) {
      clearHoverTimers();
      setIsExpanded(false);
    }
  };

  const handleToggle = () => {
    if (peekTimerRef.current !== null) {
      window.clearTimeout(peekTimerRef.current);
      peekTimerRef.current = null;
    }
    clearHoverTimers();
    setIsExpanded((prev) => !prev);
  };

  const handleLinkClick = (route: AppRoute, hash?: string) => {
    clearHoverTimers();
    setIsExpanded(false);
    onNavigate(route, hash);
  };

  const springTransition = shouldReduceMotion
    ? { duration: 0 }
    : { type: 'spring' as const, stiffness: 420, damping: 34, mass: 0.85 };

  const isOverviewActive = currentRoute === '/' && activeSection !== 'Features' && activeSection !== 'Pricing';
  const isFeaturesActive = currentRoute === '/' && activeSection === 'Features';
  const isSimulatorActive = currentRoute === '/simulator';
  const isPricingActive = currentRoute === '/' && activeSection === 'Pricing';

  const navLinkClass = (active: boolean) =>
    `py-1 border-b-2 text-xs sm:text-sm font-medium transition-colors whitespace-nowrap shrink-0 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020] rounded-xs ${
      active
        ? 'border-[#FFB020] text-[#F5F5F7]'
        : 'border-transparent text-[#8E8E93] hover:text-[#F5F5F7]'
    }`;

  return (
    <div className="sticky top-0 z-40 w-full flex justify-center pointer-events-none px-4">
      <motion.div
        ref={containerRef}
        onMouseEnter={handleMouseEnter}
        onMouseLeave={handleMouseLeave}
        onFocusCapture={handleFocusCapture}
        onBlurCapture={handleBlurCapture}
        initial={false}
        animate={{
          width: isMobileWidth && isExpanded ? '100%' : 'auto',
          borderBottomLeftRadius: isExpanded ? 22 : 18,
          borderBottomRightRadius: isExpanded ? 22 : 18,
        }}
        transition={springTransition}
        style={{ borderColor: 'var(--nb)' }}
        className={`pointer-events-auto bg-[#000000] border border-t-0 overflow-hidden ${
          isMobileWidth && isExpanded ? 'max-w-sm' : 'max-w-full'
        }`}
      >
        <div className="px-4 py-2 flex flex-col md:flex-row md:items-center">
          {/* Top / Resting Bar (dissolves via md:contents on desktop so #primary-notch-nav sits between brand and chevron) */}
          <div className="flex items-center justify-between gap-2.5 shrink-0 min-h-[26px] md:contents">
            <a
              href="/"
              onClick={(e) => {
                e.preventDefault();
                handleLinkClick('/');
              }}
              className="md:order-1 inline-flex items-center gap-2 whitespace-nowrap shrink-0 text-sm font-semibold tracking-tight text-[#F5F5F7] hover:text-[#FFB020] transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020] rounded-sm"
            >
              <BrandMark size={18} />
              <span>Nigat</span>
            </a>

            {/* Resting State Status + Chevron Toggle */}
            <div className="md:order-3 flex items-center gap-2 shrink-0 md:pl-2.5">
              {(!isExpanded || isMobileWidth) && (
                <span className="inline-flex items-center gap-2 whitespace-nowrap">
                  <span className="w-1 h-1 rounded-full bg-[#8E8E93]" aria-hidden="true" />
                  <span className="text-xs font-medium text-[#FFB020]">{currentLabel}</span>
                </span>
              )}

              <button
                type="button"
                onClick={handleToggle}
                aria-expanded={isExpanded}
                aria-controls="primary-notch-nav"
                aria-label={isExpanded ? 'Collapse navigation' : 'Expand navigation'}
                className="inline-flex items-center justify-center w-7 h-7 rounded-full text-[#8E8E93] hover:text-[#F5F5F7] transition-colors cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020]"
              >
                <ChevronDown
                  className={`w-3.5 h-3.5 transition-transform duration-200 ${isExpanded ? 'rotate-180' : ''}`}
                />
              </button>
            </div>
          </div>

          {/* Expandable Navigation + Download ZIP CTA (Always kept in the DOM) */}
          <motion.div
            id="primary-notch-nav"
            initial={false}
            animate={
              isMobileWidth
                ? {
                    height: isExpanded ? 'auto' : 0,
                    opacity: isExpanded ? 1 : 0,
                  }
                : {
                    width: isExpanded ? 'auto' : 0,
                    height: 'auto',
                    opacity: isExpanded ? 1 : 0,
                  }
            }
            transition={springTransition}
            aria-hidden={!isExpanded}
            className={`md:order-2 overflow-hidden ${isExpanded ? 'pointer-events-auto' : 'pointer-events-none'}`}
          >
            <div className="pt-3 mt-2 border-t border-white/10 md:pt-0 md:mt-0 md:border-t-0 md:pl-5 md:pr-1 md:w-max flex flex-col md:flex-row md:items-center gap-3 md:gap-5">
              <nav
                aria-label="Primary navigation"
                className="flex flex-col md:flex-row md:items-center gap-2.5 md:gap-4"
              >
                <a
                  href="/"
                  tabIndex={isExpanded ? 0 : -1}
                  onClick={(e) => {
                    e.preventDefault();
                    handleLinkClick('/');
                  }}
                  className={navLinkClass(isOverviewActive)}
                >
                  Overview
                </a>
                <a
                  href="/#features"
                  tabIndex={isExpanded ? 0 : -1}
                  onClick={(e) => {
                    e.preventDefault();
                    handleLinkClick('/', 'features');
                  }}
                  className={navLinkClass(isFeaturesActive)}
                >
                  Features
                </a>
                <a
                  href="/simulator"
                  tabIndex={isExpanded ? 0 : -1}
                  onClick={(e) => {
                    e.preventDefault();
                    handleLinkClick('/simulator');
                  }}
                  className={navLinkClass(isSimulatorActive)}
                >
                  Simulator
                </a>
                <a
                  href="/#pricing"
                  tabIndex={isExpanded ? 0 : -1}
                  onClick={(e) => {
                    e.preventDefault();
                    handleLinkClick('/', 'pricing');
                  }}
                  className={navLinkClass(isPricingActive)}
                >
                  Pricing
                </a>
              </nav>

              <div className="flex items-center gap-2.5 shrink-0">
                <button
                  type="button"
                  tabIndex={isExpanded ? 0 : -1}
                  onClick={() => {
                    clearHoverTimers();
                    setIsExpanded(false);
                    onDownloadWindowsZip();
                  }}
                  className="flex-1 md:flex-initial inline-flex items-center justify-center gap-1.5 px-3.5 py-1.5 rounded-full bg-[#FFB020] text-[#1A1100] text-xs font-semibold hover:bg-[#FFB020]/90 transition-colors whitespace-nowrap shrink-0 cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020] focus-visible:ring-offset-2 focus-visible:ring-offset-[#000000]"
                >
                  <Download className="w-3.5 h-3.5" />
                  <span>Download ZIP</span>
                </button>

                <button
                  type="button"
                  tabIndex={isExpanded ? 0 : -1}
                  onClick={onToggleTheme}
                  aria-label={theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'}
                  className="inline-flex items-center justify-center w-[26px] h-[26px] rounded-full bg-[#1C1C1E] text-[#F5F5F7] border border-[#2A2A2E] hover:border-[#FFB020]/60 transition-colors shrink-0 cursor-pointer focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-[#FFB020]"
                >
                  {theme === 'dark' ? (
                    <Sun className="w-3.5 h-3.5" aria-hidden="true" />
                  ) : (
                    <Moon className="w-3.5 h-3.5" aria-hidden="true" />
                  )}
                </button>
              </div>
            </div>
          </motion.div>
        </div>
      </motion.div>
    </div>
  );
}
