import { useEffect, useRef, type RefObject } from 'react';

interface HeroParticlesProps {
  containerRef: RefObject<HTMLElement | null>;
  theme: 'dark' | 'light';
}

interface Particle {
  x: number;
  y: number;
  bx: number;
  by: number;
  vx: number;
  vy: number;
}

export function HeroParticles({ containerRef, theme }: HeroParticlesProps) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const themeRef = useRef(theme);
  themeRef.current = theme;

  useEffect(() => {
    const container = containerRef.current;
    const canvas = canvasRef.current;
    if (!container || !canvas) return;

    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const reducedMotionQuery = window.matchMedia('(prefers-reduced-motion: reduce)');
    if (reducedMotionQuery.matches) {
      ctx.clearRect(0, 0, canvas.width, canvas.height);
      return;
    }

    let width = 0;
    let height = 0;
    let particles: Particle[] = [];
    let visible = true;
    let rafId = 0;
    const pointer = { x: -999, y: -999 };

    const seedParticles = (targetWidth: number, targetHeight: number) => {
      const count = Math.max(30, Math.min(90, Math.round((targetWidth * targetHeight) / 7000)));
      particles = Array.from({ length: count }, () => ({
        x: Math.random() * targetWidth,
        y: Math.random() * targetHeight,
        bx: (Math.random() - 0.5) * 0.35,
        by: (Math.random() - 0.5) * 0.35,
        vx: 0,
        vy: 0,
      }));
    };

    const resize = () => {
      const nextWidth = container.offsetWidth;
      const nextHeight = container.offsetHeight;
      if (!nextWidth || !nextHeight) return;

      const dpr = Math.min(window.devicePixelRatio || 1, 2);
      width = nextWidth;
      height = nextHeight;
      canvas.width = Math.round(nextWidth * dpr);
      canvas.height = Math.round(nextHeight * dpr);
      ctx.setTransform(dpr, 0, 0, dpr, 0, 0);

      if (particles.length === 0) {
        seedParticles(nextWidth, nextHeight);
      } else {
        for (const p of particles) {
          if (p.x > width) p.x = Math.random() * width;
          if (p.y > height) p.y = Math.random() * height;
        }
      }
    };

    resize();

    const resizeObserver = new ResizeObserver(resize);
    resizeObserver.observe(container);

    const intersectionObserver = new IntersectionObserver((entries) => {
      visible = entries[0]?.isIntersecting ?? true;
    });
    intersectionObserver.observe(container);

    const onPointerMove = (e: PointerEvent) => {
      const rect = container.getBoundingClientRect();
      pointer.x = e.clientX - rect.left;
      pointer.y = e.clientY - rect.top;
    };

    const onPointerLeave = () => {
      pointer.x = -999;
      pointer.y = -999;
    };

    container.addEventListener('pointermove', onPointerMove, { passive: true });
    container.addEventListener('pointerleave', onPointerLeave);

    const tick = () => {
      if (visible && width > 0 && height > 0) {
        const isDark = themeRef.current === 'dark';
        const lineRgb = isDark ? '255,255,255' : '0,0,0';
        const lineAlpha = isDark ? 0.12 : 0.2;
        const particleRgb = isDark ? '255,176,32' : '194,98,0';

        ctx.clearRect(0, 0, width, height);

        for (const p of particles) {
          const dx = p.x - pointer.x;
          const dy = p.y - pointer.y;
          const dist = Math.hypot(dx, dy) || 1;
          if (dist < 100) {
            const k = (100 - dist) / 100;
            p.vx += (dx / dist) * k * 0.6;
            p.vy += (dy / dist) * k * 0.6;
          }
          p.vx *= 0.93;
          p.vy *= 0.93;
          p.x += p.bx + p.vx;
          p.y += p.by + p.vy;
          if (p.x < 0) p.x = width;
          if (p.x > width) p.x = 0;
          if (p.y < 0) p.y = height;
          if (p.y > height) p.y = 0;
        }

        for (let i = 0; i < particles.length; i++) {
          const a = particles[i];
          for (let j = i + 1; j < particles.length; j++) {
            const b = particles[j];
            const d = Math.hypot(a.x - b.x, a.y - b.y);
            if (d < 70) {
              ctx.strokeStyle = `rgba(${lineRgb},${lineAlpha * (1 - d / 70)})`;
              ctx.beginPath();
              ctx.moveTo(a.x, a.y);
              ctx.lineTo(b.x, b.y);
              ctx.stroke();
            }
          }

          const dm = Math.hypot(a.x - pointer.x, a.y - pointer.y);
          if (dm < 130) {
            ctx.strokeStyle = `rgba(${particleRgb},${0.7 * (1 - dm / 130)})`;
            ctx.beginPath();
            ctx.moveTo(a.x, a.y);
            ctx.lineTo(pointer.x, pointer.y);
            ctx.stroke();
          }

          ctx.fillStyle = `rgba(${particleRgb},0.9)`;
          ctx.beginPath();
          ctx.arc(a.x, a.y, 1.7, 0, Math.PI * 2);
          ctx.fill();
        }
      }
      rafId = window.requestAnimationFrame(tick);
    };

    rafId = window.requestAnimationFrame(tick);

    return () => {
      window.cancelAnimationFrame(rafId);
      resizeObserver.disconnect();
      intersectionObserver.disconnect();
      container.removeEventListener('pointermove', onPointerMove);
      container.removeEventListener('pointerleave', onPointerLeave);
    };
  }, [containerRef]);

  return (
    <canvas
      ref={canvasRef}
      aria-hidden="true"
      className="absolute inset-0 w-full h-full pointer-events-none"
    />
  );
}
