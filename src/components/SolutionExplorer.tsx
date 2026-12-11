import { useState } from 'react';
import { Check, Copy, Download, FileCode2, Folder } from 'lucide-react';
import { buildPowerShellBootstrapScript, SOLUTION_FILES, RESERVED_DIRECTORIES, SolutionFile } from '../data/phase1Files';

export function SolutionExplorer() {
  const [selectedFile, setSelectedFile] = useState<SolutionFile>(SOLUTION_FILES[6]); // IPanel.cs default
  const [copied, setCopied] = useState(false);
  const [bundlingDevScript, setBundlingDevScript] = useState(false);

  const handleDownloadDevSetup = async () => {
    setBundlingDevScript(true);
    try {
      const script = '\uFEFF' + (await buildPowerShellBootstrapScript());
      const blob = new Blob([script], { type: 'text/plain;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = 'nigat-setup.ps1';
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
      URL.revokeObjectURL(url);
    } finally {
      setBundlingDevScript(false);
    }
  };

  const handleCopy = async () => {
    try {
      await navigator.clipboard.writeText(selectedFile.content);
      setCopied(true);
      setTimeout(() => setCopied(false), 1500);
    } catch {
      setCopied(false);
    }
  };

  const handleDownloadFile = () => {
    const blob = new Blob([selectedFile.content], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement('a');
    anchor.href = url;
    anchor.download = selectedFile.name;
    document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();
    URL.revokeObjectURL(url);
  };

  const lines = selectedFile.content.split('\n');

  return (
    <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-stretch">
      {/* Left Sidebar: Solution Tree */}
      <aside className="lg:col-span-4 xl:col-span-3 border border-white/10 rounded-xl bg-[#111317] p-4 space-y-5">
        <div className="space-y-3">
          <div>
            <h2 className="text-sm font-semibold text-[#F5F5F7]">nigat-wpf</h2>
            <p className="text-xs text-[#8E8E93] mt-0.5">.NET 8 WPF Solution · Source Bundle</p>
          </div>
          <button
            type="button"
            onClick={handleDownloadDevSetup}
            disabled={bundlingDevScript}
            className="w-full inline-flex items-center justify-center gap-2 px-3 py-2 rounded-lg bg-[#FFB020] text-[#0B0C0E] text-xs font-semibold hover:bg-[#FFB020]/90 disabled:opacity-60 transition-colors cursor-pointer"
          >
            <Download className="w-3.5 h-3.5" />
            <span>{bundlingDevScript ? 'Bundling .ps1…' : 'Download Developer Setup (.ps1)'}</span>
          </button>
        </div>

        {/* Application Icon Badge */}
        <div className="p-2.5 rounded-lg bg-black/40 border border-white/10 flex items-center gap-3">
          <img
            src="/app.png"
            alt="Nigat Dawn Icon"
            className="w-9 h-9 rounded-md shadow-md ring-1 ring-white/15 object-cover shrink-0"
          />
          <div className="min-w-0">
            <div className="text-xs font-semibold text-[#F5F5F7] truncate">Assets/app.ico</div>
            <div className="text-[11px] text-[#FFB020] truncate">Dawn Emblem (16-256px)</div>
          </div>
        </div>

        <nav className="space-y-1 max-h-[500px] overflow-y-auto pr-1" aria-label="Solution files">
          {SOLUTION_FILES.map((file) => {
            const active = file.path === selectedFile.path;
            return (
              <button
                key={file.path}
                type="button"
                onClick={() => setSelectedFile(file)}
                className={`w-full flex items-center gap-2.5 px-3 py-2 rounded-lg text-left text-xs transition-colors cursor-pointer ${
                  active
                    ? 'bg-[#FFB020]/12 text-[#FFB020] font-medium'
                    : 'text-[#8E8E93] hover:text-[#F5F5F7] hover:bg-white/5'
                }`}
              >
                <FileCode2 className="w-3.5 h-3.5 shrink-0" />
                <span className="font-mono truncate">{file.path}</span>
              </button>
            );
          })}
        </nav>

        {RESERVED_DIRECTORIES.length > 0 && (
          <div className="pt-4 border-t border-white/10 space-y-2">
            <div className="text-xs font-medium text-[#8E8E93]">Scaffolded Directories</div>
            <div className="grid grid-cols-2 gap-1.5">
              {RESERVED_DIRECTORIES.map((dir) => (
                <div
                  key={dir}
                  className="flex items-center gap-1.5 px-2 py-1.5 rounded bg-[#16191E] text-[11px] font-mono text-[#8E8E93]"
                >
                  <Folder className="w-3 h-3 text-[#8E8E93]" />
                  <span>{dir}</span>
                </div>
              ))}
            </div>
          </div>
        )}
      </aside>

      {/* Right Code Viewer */}
      <section className="lg:col-span-8 xl:col-span-9 border border-white/10 rounded-xl bg-[#111317] flex flex-col overflow-hidden">
        <div className="flex flex-wrap items-center justify-between gap-3 px-4 py-3 border-b border-white/10 bg-[#15181D]">
          <div className="min-w-0">
            <div className="text-xs font-mono font-medium text-[#F5F5F7] truncate">
              nigat-wpf/{selectedFile.path}
            </div>
            <div className="text-xs text-[#8E8E93] mt-0.5 truncate">{selectedFile.summary}</div>
          </div>

          <div className="flex items-center gap-2 shrink-0">
            <button
              type="button"
              onClick={handleCopy}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-white/10 text-xs font-medium text-[#F5F5F7] hover:bg-white/5 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
            >
              {copied ? <Check className="w-3.5 h-3.5 text-[#1FA45B]" /> : <Copy className="w-3.5 h-3.5" />}
              <span>{copied ? 'Copied' : 'Copy'}</span>
            </button>
            <button
              type="button"
              onClick={handleDownloadFile}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-white/10 text-xs font-medium text-[#F5F5F7] hover:bg-white/5 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
            >
              <Download className="w-3.5 h-3.5" />
              <span>Download</span>
            </button>
          </div>
        </div>

        <div className="flex-1 overflow-auto max-h-[600px] p-4 bg-[#0B0C0E] font-mono text-xs leading-relaxed">
          <table className="w-full border-collapse">
            <tbody>
              {lines.map((line, idx) => (
                <tr key={idx} className="hover:bg-white/[0.03]">
                  <td className="w-10 pr-4 text-right select-none text-[#8E8E93]/50 tabular-nums align-top">
                    {idx + 1}
                  </td>
                  <td className="whitespace-pre text-[#F5F5F7]">{line.length > 0 ? line : ' '}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
}
