interface LegalDocumentViewProps {
  doc: 'privacy' | 'terms';
}

export function LegalDocumentView({ doc }: LegalDocumentViewProps) {
  if (doc === 'privacy') {
    return (
      <article className="rounded-xl border border-[var(--bd)] bg-[var(--cd)] p-6 sm:p-8 space-y-6 text-sm leading-relaxed text-[var(--tx)]">
        <div className="space-y-1 border-b border-[var(--bd)] pb-4">
          <div className="text-xs font-mono text-[var(--at)]">Effective 2026 · Nigat Desktop &amp; Web</div>
          <h2 className="text-lg font-semibold text-[var(--tx)]">Privacy Policy</h2>
        </div>

        <section className="space-y-2">
          <h3 className="font-semibold text-[var(--tx)]">1. Local-First Desktop Architecture</h3>
          <p className="text-[var(--mu)]">
            Nigat runs offline on your Windows 10 or Windows 11 PC. Your quick notes, clipboard history, workspace
            macros, local port scans, JWT/JSON/Base64 inspections, and timers stay strictly on your own device and
            are never uploaded to external servers.
          </p>
        </section>

        <section className="space-y-2">
          <h3 className="font-semibold text-[var(--tx)]">2. Trial &amp; License Verification</h3>
          <p className="text-[var(--mu)]">
            When you start your 7-day trial or activate Nigat Pro, the desktop application generates an anonymized
            hardware-derived Device ID to check trial status and verify active entitlements. No email address, name,
            or credit card is required to install or start the trial.
          </p>
        </section>

        <section className="space-y-2">
          <h3 className="font-semibold text-[var(--tx)]">3. LAN Wi-Fi Phone Remote</h3>
          <p className="text-[var(--mu)]">
            The QR Phone Remote communicates directly between your smartphone browser and your Windows PC over your
            local Wi-Fi network using an ephemeral pairing token and PIN. Commands and media controls do not pass
            through any cloud relay.
          </p>
        </section>

        <section className="space-y-2">
          <h3 className="font-semibold text-[var(--tx)]">4. Payment &amp; Support Records</h3>
          <p className="text-[var(--mu)]">
            When you purchase Monthly, Yearly, or Lifetime Nigat Pro via Telebirr or CBE and send your receipt
            screenshot and Device ID to <span className="text-[var(--at)] font-medium">@BirukGII</span> on Telegram,
            that information is used solely to activate and maintain your license.
          </p>
        </section>

        <section className="space-y-2">
          <h3 className="font-semibold text-[var(--tx)]">5. Website Preferences</h3>
          <p className="text-[var(--mu)]">
            The Nigat website stores only minimal browser state (such as your dark/light theme preference and
            navigation peek state) in local browser storage.
          </p>
        </section>
      </article>
    );
  }

  return (
    <article className="rounded-xl border border-[var(--bd)] bg-[var(--cd)] p-6 sm:p-8 space-y-6 text-sm leading-relaxed text-[var(--tx)]">
      <div className="space-y-1 border-b border-[var(--bd)] pb-4">
        <div className="text-xs font-mono text-[var(--at)]">Effective 2026 · Commercial Software License</div>
        <h2 className="text-lg font-semibold text-[var(--tx)]">Terms of Use</h2>
      </div>

      <section className="space-y-2">
        <h3 className="font-semibold text-[var(--tx)]">1. License Grant</h3>
        <p className="text-[var(--mu)]">
          Nigat is proprietary commercial software. Subject to these Terms, you are granted a non-exclusive,
          non-transferable license to install and use the Nigat Windows application on your authorized Windows
          device. Redistribution, reverse engineering, or resale of Nigat builds or license keys is prohibited.
        </p>
      </section>

      <section className="space-y-2">
        <h3 className="font-semibold text-[var(--tx)]">2. 7-Day Trial &amp; Free Clock Tier</h3>
        <p className="text-[var(--mu)]">
          Every eligible installation receives a 7-day full Pro trial upon first launch. When the trial ends without
          an active Pro plan, Nigat cleanly transitions to the Free tier, keeping the Ethiopian Clock, Dual Calendar,
          and holiday countdowns available free forever while Pro developer panels and Phone Remote lock until
          upgraded.
        </p>
      </section>

      <section className="space-y-2">
        <h3 className="font-semibold text-[var(--tx)]">3. Subscriptions, Lifetime Plans &amp; Activation</h3>
        <p className="text-[var(--mu)]">
          Pro plans are offered on Monthly (299 ETB/mo), Yearly (2,999 ETB/yr), and Lifetime (4,999 ETB) terms.
          Payments made via Telebirr or CBE are verified against your submitted receipt and Device ID through{' '}
          <span className="text-[var(--at)] font-medium">@BirukGII</span> on Telegram. Lifetime covers all updates
          and Pro features within the Nigat desktop series for your activated device.
        </p>
      </section>

      <section className="space-y-2">
        <h3 className="font-semibold text-[var(--tx)]">4. Acceptable Use</h3>
        <p className="text-[var(--mu)]">
          You are responsible for commands, process terminations in Port Watcher, and workspace macros triggered on
          your own machine. Clock tampering or attempts to bypass license enforcement may result in license
          revocation.
        </p>
      </section>

      <section className="space-y-2">
        <h3 className="font-semibold text-[var(--tx)]">5. Disclaimer &amp; Contact</h3>
        <p className="text-[var(--mu)]">
          Nigat is provided &ldquo;as is&rdquo; without warranties of any kind to the maximum extent permitted by law.
          For licensing questions, device transfers, or support, contact{' '}
          <span className="text-[var(--at)] font-medium">@BirukGII</span> on Telegram. © 2026 Nigat.
        </p>
      </section>
    </article>
  );
}
