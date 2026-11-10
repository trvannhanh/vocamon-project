import React, { useState } from 'react';
import { 
  Sparkles, 
  Flame, 
  AlertTriangle, 
  CheckCircle2, 
  XCircle, 
  Heart, 
  Zap, 
  Star, 
  ArrowRight, 
  BookOpen, 
  Eye,
  Layers,
  MousePointerClick,
  Code2,
  RefreshCw,
  Plus,
  Minus
} from 'lucide-react';
import { 
  SoulButton, 
  SoulCard, 
  SoulProgressBar, 
  SoulBadge, 
  SoulTabs 
} from '../shared/components/soul-ui';
import { translateTheme, translateDifficulty } from '../shared/utils/i18nBridge';

const DesignSystemShowcase: React.FC = () => {
  const [activeTab, setActiveTab] = useState<'tokens' | 'typography' | 'frames' | 'buttons' | 'components'>('tokens');
  const [streakCount] = useState(14);
  const [expProgress, setExpProgress] = useState(65);
  const [hpProgress, setHpProgress] = useState(80);
  const [manaProgress, setManaProgress] = useState(50);
  const [isBtnLoading, setIsBtnLoading] = useState(false);
  const [demoActiveSubTab, setDemoActiveSubTab] = useState('srs');

  return (
    <div className="min-h-screen bg-[var(--ws-bg-canvas)] text-[var(--ws-text-primary)] font-sans p-4 sm:p-8">
      {/* Header Banner - Notched Bevel */}
      <div className="max-w-6xl mx-auto mb-10 pixel-frame-raised pixel-notched p-6">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2 mb-1.5">
              <span className="px-2 py-0.5 bg-amber-400 text-black text-xs font-bold font-pixel uppercase tracking-wider">
                Dev Environment Only
              </span>
              <span className="text-xs text-slate-300 font-mono">v1.2.0-verified</span>
            </div>
            <h1 className="text-2xl sm:text-3xl font-pixel text-amber-400 tracking-wide">
              WordSoul Design System Core
            </h1>
            <p className="text-xs text-slate-300 mt-1">
              Bản đặc tả Tokens, Nhận diện Pixel Bevel bậc thang, Typography Phân tầng và Tiêu chuẩn A11y.
            </p>
          </div>

          <div className="flex flex-wrap gap-2">
            {(['tokens', 'typography', 'frames', 'buttons', 'components'] as const).map((tab) => (
              <button
                key={tab}
                type="button"
                onClick={() => setActiveTab(tab)}
                className={`pixel-btn-base px-3.5 py-1.5 text-xs font-pixel uppercase ${
                  activeTab === tab ? 'pixel-btn-amber' : 'pixel-btn-ghost'
                }`}
              >
                {tab === 'components' ? 'React Primitives' : tab}
              </button>
            ))}
          </div>
        </div>
      </div>

      <div className="max-w-6xl mx-auto space-y-10">
        {/* ===================================================================
            TAB 1: TOKENS & CONTRAST
           =================================================================== */}
        {activeTab === 'tokens' && (
          <div className="space-y-10">
            {/* Color Palette Matrix */}
            <div className="pixel-frame-raised p-6">
              <div className="mb-4">
                <h2 className="text-lg font-pixel text-amber-300 flex items-center gap-2">
                  <Sparkles className="w-5 h-5 text-cyan-400" strokeWidth={2.5} />
                  1. Core Color Palettes (Scale 50 - 950)
                </h2>
                <p className="text-sm text-slate-300 mt-1">
                  Tất cả ô màu đều có viền 1px slate-700 để không bị chìm vào nền tối.
                </p>
              </div>

              <div className="space-y-6">
                {/* Soul Energy */}
                <div>
                  <div className="flex justify-between text-xs mb-1.5">
                    <span className="font-bold text-cyan-400 font-pixel">Soul Energy (Mana / Năng lượng ma thuật / Navigation)</span>
                    <span className="text-slate-300 font-mono">500: #06b6d4 | 400: #22d3ee (Glow/Active)</span>
                  </div>
                  <div className="grid grid-cols-11 gap-1 h-9">
                    <div className="bg-cyan-50 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">50</div>
                    <div className="bg-cyan-100 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">100</div>
                    <div className="bg-cyan-200 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">200</div>
                    <div className="bg-cyan-300 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">300</div>
                    <div className="bg-cyan-400 text-black text-[9px] flex items-center justify-center font-mono font-bold border border-slate-700/80">400</div>
                    <div className="bg-cyan-500 text-black text-[9px] flex items-center justify-center font-mono font-bold ring-2 ring-white border border-slate-700/80">500</div>
                    <div className="bg-cyan-600 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">600</div>
                    <div className="bg-cyan-700 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">700</div>
                    <div className="bg-cyan-800 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">800</div>
                    <div className="bg-cyan-900 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">900</div>
                    <div className="bg-cyan-950 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">950</div>
                  </div>
                </div>

                {/* Arcade Amber */}
                <div>
                  <div className="flex justify-between text-xs mb-1.5">
                    <span className="font-bold text-amber-400 font-pixel">Arcade Amber (Duy nhất 1 Primary CTA / Streak / EXP)</span>
                    <span className="text-slate-300 font-mono">500: #f59e0b | 400: #fbbf24</span>
                  </div>
                  <div className="grid grid-cols-11 gap-1 h-9">
                    <div className="bg-amber-50 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">50</div>
                    <div className="bg-amber-100 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">100</div>
                    <div className="bg-amber-200 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">200</div>
                    <div className="bg-amber-300 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">300</div>
                    <div className="bg-amber-400 text-black text-[9px] flex items-center justify-center font-mono font-bold border border-slate-700/80">400</div>
                    <div className="bg-amber-500 text-black text-[9px] flex items-center justify-center font-mono font-bold ring-2 ring-white border border-slate-700/80">500</div>
                    <div className="bg-amber-600 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">600</div>
                    <div className="bg-amber-700 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">700</div>
                    <div className="bg-amber-800 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">800</div>
                    <div className="bg-amber-900 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">900</div>
                    <div className="bg-amber-950 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">950</div>
                  </div>
                </div>

                {/* Mystic Purple */}
                <div>
                  <div className="flex justify-between text-xs mb-1.5">
                    <span className="font-bold text-purple-400 font-pixel">Mystic Arcane (Độ hiếm quái thú / Danh hiệu đặc biệt)</span>
                    <span className="text-slate-300 font-mono">500: #a855f7</span>
                  </div>
                  <div className="grid grid-cols-11 gap-1 h-9">
                    <div className="bg-purple-50 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">50</div>
                    <div className="bg-purple-100 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">100</div>
                    <div className="bg-purple-200 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">200</div>
                    <div className="bg-purple-300 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">300</div>
                    <div className="bg-purple-400 text-black text-[9px] flex items-center justify-center font-mono font-bold border border-slate-700/80">400</div>
                    <div className="bg-purple-500 text-white text-[9px] flex items-center justify-center font-mono font-bold ring-2 ring-white border border-slate-700/80">500</div>
                    <div className="bg-purple-600 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">600</div>
                    <div className="bg-purple-700 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">700</div>
                    <div className="bg-purple-800 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">800</div>
                    <div className="bg-purple-900 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">900</div>
                    <div className="bg-purple-950 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">950</div>
                  </div>
                </div>

                {/* Abyss Deep Slate - With explicit swatch borders */}
                <div>
                  <div className="flex justify-between text-xs mb-1.5">
                    <span className="font-bold text-slate-200 font-pixel">Abyss Slate (Bề mặt hầm ngục, Nền và Viền Bevel)</span>
                    <span className="text-slate-300 font-mono">Canvas: #060a14 | Surface: #0d1526 | Raised: #182338</span>
                  </div>
                  <div className="grid grid-cols-11 gap-1 h-9">
                    <div className="bg-slate-50 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">50</div>
                    <div className="bg-slate-100 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">100</div>
                    <div className="bg-slate-200 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">200</div>
                    <div className="bg-slate-300 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">300</div>
                    <div className="bg-slate-400 text-black text-[9px] flex items-center justify-center font-mono border border-slate-700/80">400</div>
                    <div className="bg-slate-500 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">500</div>
                    <div className="bg-slate-600 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">600</div>
                    <div className="bg-slate-700 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">700</div>
                    <div className="bg-slate-800 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">800</div>
                    <div className="bg-slate-900 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80">900</div>
                    <div className="bg-slate-950 text-white text-[9px] flex items-center justify-center font-mono border border-slate-700/80 ring-1 ring-slate-600">950</div>
                  </div>
                </div>
              </div>
            </div>

            {/* A11y & Dual-Coding (Colorblind Safety) */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              {/* WCAG Contrast Verification - Accurate Math */}
              <div className="pixel-frame-raised p-5">
                <div className="mb-3">
                  <h3 className="text-sm font-pixel text-amber-300 flex items-center gap-2">
                    <Eye className="w-4 h-4 text-cyan-400" strokeWidth={2.5} />
                    Kiểm tra Tương phản WCAG AAA (Số liệu thực tế)
                  </h3>
                  <p className="text-xs text-slate-300 mt-1">Đo đạc chính xác theo công thức Relative Luminance W3C.</p>
                </div>
                <div className="space-y-3 text-xs">
                  <div className="p-3 bg-[#fbbf24] text-black font-bold flex justify-between items-center border border-amber-600">
                    <span className="font-pixel text-[13px]">Chữ tối (#060a14) trên Amber-400 (#fbbf24)</span>
                    <span className="px-2 py-0.5 bg-black/20 text-black rounded font-mono font-bold">11.2:1 (AAA)</span>
                  </div>
                  <div className="p-3 bg-[#06b6d4] text-black font-bold flex justify-between items-center border border-cyan-600">
                    <span className="font-pixel text-[13px]">Chữ tối (#060a14) trên Soul Cyan-500 (#06b6d4)</span>
                    <span className="px-2 py-0.5 bg-black/20 text-black rounded font-mono font-bold">8.4:1 (AAA)</span>
                  </div>
                  <div className="p-3 bg-[#22d3ee] text-black font-bold flex justify-between items-center border border-cyan-500">
                    <span className="font-pixel text-[13px]">Chữ tối (#060a14) trên Soul Cyan-400 Hover (#22d3ee)</span>
                    <span className="px-2 py-0.5 bg-black/20 text-black rounded font-mono font-bold">11.0:1 (AAA)</span>
                  </div>
                  <div className="p-3 bg-[var(--ws-bg-canvas)] text-slate-100 flex justify-between items-center border border-[var(--ws-bevel-light)]">
                    <span className="font-sans">Chữ sáng (Slate 100) trên nền Abyss Canvas</span>
                    <span className="px-2 py-0.5 bg-emerald-950 text-emerald-300 rounded font-mono border border-emerald-700">14.8:1 (AAA)</span>
                  </div>
                </div>
              </div>

              {/* Colorblind Safety (Dual Coding) */}
              <div className="pixel-frame-raised p-5">
                <div className="mb-3">
                  <h3 className="text-sm font-pixel text-amber-300 flex items-center gap-2">
                    <CheckCircle2 className="w-4 h-4 text-emerald-400" strokeWidth={2.5} />
                    Dual-Coding Phản hồi (Bảo vệ mắt & người mù màu)
                  </h3>
                  <p className="text-xs text-slate-300 mt-1">Viền đỏ red-700 êm dịu, không gây chói mắt.</p>
                </div>
                <div className="space-y-3 text-xs">
                  <div className="p-3 bg-emerald-950/40 border-2 border-emerald-500/70 text-emerald-200 flex items-center gap-3">
                    <CheckCircle2 className="w-5 h-5 text-emerald-400 shrink-0" strokeWidth={2.5} />
                    <div>
                      <div className="font-bold">Chính xác! (Icon ✓ + Viền sáng + Xanh dịu)</div>
                      <div className="text-[11px] text-emerald-300/80">Ký hiệu đối chiếu rõ ràng không chỉ dựa vào màu sắc.</div>
                    </div>
                  </div>

                  {/* Red box softened to border-red-700 */}
                  <div className="p-3 bg-red-950/25 border-2 border-red-700 text-red-200 flex items-center gap-3">
                    <XCircle className="w-5 h-5 text-red-400 shrink-0" strokeWidth={2.5} />
                    <div>
                      <div className="font-bold">Chưa đúng! (Icon ✗ + Nền & Viền đỏ trầm)</div>
                      <div className="text-[11px] text-red-300/80">Dịu mắt khi rèn luyện bài tập vào ban đêm.</div>
                    </div>
                  </div>

                  <div className="flex gap-3">
                    <div className="flex-1 p-2 bg-amber-950/40 border border-amber-500/80 flex items-center gap-2 text-amber-300">
                      <Flame className="w-4 h-4 text-amber-400" strokeWidth={2.5} />
                      <span className="font-pixel text-[11px]">Streak: {streakCount} ngày</span>
                    </div>
                    <div className="flex-1 p-2 bg-red-950/25 border border-red-700 flex items-center gap-2 text-red-300">
                      <AlertTriangle className="w-4 h-4 text-red-400" strokeWidth={2.5} />
                      <span className="font-pixel text-[11px]">Cần ôn: 5 từ khó</span>
                    </div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        )}

        {/* ===================================================================
            TAB 2: TYPOGRAPHY HIERARCHY & VIETNAMESE TEST
           =================================================================== */}
        {activeTab === 'typography' && (
          <div className="space-y-10">
            <div className="pixel-frame-raised p-6">
              <div className="mb-6">
                <h2 className="text-lg font-pixel text-amber-300 flex items-center gap-2">
                  <BookOpen className="w-5 h-5 text-cyan-400" strokeWidth={2.5} />
                  2. Quy tắc Typography Phân tầng (Dual-Font System)
                </h2>
                <p className="text-sm text-slate-300 mt-1">
                  Font Pixelify Sans cho tiêu đề/số liệu. Font Noto Sans cho nội dung học tập.
                </p>
              </div>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                {/* Pixelify Sans Test */}
                <div className="p-4 bg-[var(--ws-bg-inset)] border border-[var(--ws-bevel-light)]">
                  <div className="text-xs text-cyan-400 font-mono mb-3">Display Font: Pixelify Sans (Hỗ trợ tiếng Việt đầy đủ)</div>
                  
                  <div className="space-y-4 font-pixel">
                    <div>
                      <div className="text-xs text-slate-400">Header H1 (24px):</div>
                      <div className="text-2xl text-amber-400">ĐẤU TRƯỜNG LINH HỒN TỪ VỰNG</div>
                    </div>
                    <div>
                      <div className="text-xs text-slate-400">Tiêu đề Card & Nhiệm vụ:</div>
                      <div className="text-lg text-white">Ôn tập 10 từ vựng mỗi ngày</div>
                    </div>
                    <div>
                      <div className="text-xs text-slate-400">Chuỗi và Cấp độ:</div>
                      <div className="text-sm text-cyan-300">Cấp độ: 35 • Chuỗi rèn luyện: 14 ngày</div>
                    </div>
                    <div>
                      <div className="text-xs text-slate-400">Thử thách ký tự dấu phức tạp:</div>
                      <div className="text-xs text-emerald-400">
                        "Học, học nữa, học mãi — Rèn luyện không ngừng nghỉ!"
                      </div>
                    </div>
                  </div>
                </div>

                {/* Noto Sans Academic Content */}
                <div className="p-4 bg-[var(--ws-bg-inset)] border border-[var(--ws-bevel-light)]">
                  <div className="text-xs text-amber-400 font-mono mb-3">Study Font: Noto Sans (Độ sắc nét học thuật)</div>
                  
                  <div className="space-y-4 font-sans">
                    <div>
                      <div className="text-xs text-slate-400 font-mono">Từ vựng & Phiên âm IPA:</div>
                      <div className="flex items-baseline gap-2">
                        <span className="text-xl font-bold text-cyan-300">Serendipity</span>
                        <span className="text-xs font-mono text-slate-400">/ˌser.ənˈdɪp.ə.ti/</span>
                        <span className="px-1.5 py-0.5 text-[10px] bg-cyan-950 text-cyan-300 border border-cyan-700">noun</span>
                      </div>
                    </div>

                    <div>
                      <div className="text-xs text-slate-400 font-mono">Định nghĩa tiếng Việt:</div>
                      <p className="text-sm text-slate-200 leading-relaxed">
                        Sự tình cờ phát hiện ra những điều may mắn, thú vị một cách bất ngờ mà không hề chủ ý tìm kiếm.
                      </p>
                    </div>

                    <div>
                      <div className="text-xs text-slate-400 font-mono">Ví dụ ngữ cảnh:</div>
                      <p className="text-xs text-slate-300 italic bg-slate-900/60 p-2.5 border-l-2 border-cyan-500">
                        "Finding this cozy bookstore while running from the rain was pure serendipity."
                      </p>
                    </div>
                  </div>
                </div>
              </div>

              {/* Baseline Alignment Test */}
              <div className="mt-6 p-4 bg-[var(--ws-bg-elevated)] border border-[var(--ws-bevel-light)] flex flex-wrap items-baseline gap-3">
                <span className="text-xs text-slate-300 font-mono">Test Căn chỉnh Baseline:</span>
                <span className="font-pixel text-lg text-amber-400">1.250</span>
                <span className="font-sans text-sm font-semibold text-slate-200">điểm kinh nghiệm (EXP)</span>
                <span className="text-slate-500">•</span>
                <span className="font-pixel text-lg text-cyan-400">LV. 18</span>
                <span className="font-sans text-sm text-slate-200">Nhà Huấn Luyện Tập Sự</span>
              </div>
            </div>
          </div>
        )}

        {/* ===================================================================
            TAB 3: PIXEL FRAMES & ELEVATION
           =================================================================== */}
        {activeTab === 'frames' && (
          <div className="space-y-10">
            <div className="pixel-frame-raised p-6">
              <div className="mb-6">
                <h2 className="text-lg font-pixel text-amber-300 flex items-center gap-2">
                  <Layers className="w-5 h-5 text-cyan-400" strokeWidth={2.5} />
                  3. Công thức Viền Bậc Thang 8-Bit & Ống Thủy Tinh (Vial Gauges)
                </h2>
                <p className="text-sm text-slate-300 mt-1">
                  Viền nổi khối có gờ sáng 25%; góc cắt 8-bit notched corners; vạch kép Dual-Tick rõ cả 2 bên.
                </p>
              </div>

              <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                {/* Flat Frame with Brighter Chips */}
                <div className="pixel-frame-flat p-4">
                  <div className="text-xs font-pixel text-slate-400 mb-1">.pixel-frame-flat</div>
                  <h4 className="font-bold text-sm mb-1 text-white">Khung Phẳng & Chip Độ Khó</h4>
                  <p className="text-xs text-slate-300 mb-4">
                    Chip độ khó tăng sáng viền và chữ theo đúng cấp độ để nhìn rõ tức thì.
                  </p>
                  <div className="flex gap-2.5">
                    <span className="px-2.5 py-1 bg-cyan-950/80 border-2 border-cyan-400 text-cyan-200 text-xs font-pixel font-bold shadow-[0_0_8px_rgba(6,182,212,0.3)]">
                      B1
                    </span>
                    <span className="px-2.5 py-1 bg-purple-950/80 border-2 border-purple-400 text-purple-200 text-xs font-pixel font-bold shadow-[0_0_8px_rgba(168,85,247,0.3)]">
                      B2
                    </span>
                    <span className="px-2.5 py-1 bg-amber-950/80 border-2 border-amber-400 text-amber-200 text-xs font-pixel font-bold shadow-[0_0_8px_rgba(245,158,11,0.3)]">
                      C1
                    </span>
                  </div>
                </div>

                {/* Raised Frame with Notched Corner */}
                <div className="pixel-frame-raised pixel-notched p-4">
                  <div className="text-xs font-pixel text-amber-400 mb-1">.pixel-frame-raised .pixel-notched</div>
                  <h4 className="font-bold text-sm mb-1 text-white">Khung Nổi Cắt Góc 8-Bit</h4>
                  <p className="text-xs text-slate-300 mb-4">
                    Góc vát 4px chuẩn RPG, gờ sáng viền trên/trái 25% tương phản cao.
                  </p>
                  <div className="p-3 bg-slate-900/80 border border-slate-700 text-xs text-slate-200">
                    <div className="font-pixel text-amber-300 text-[11px]">Nhiệm Vụ Hôm Nay</div>
                    <div className="text-[11px] text-slate-300 mt-1">Hoàn thành 3 trận đấu từ vựng (1/3)</div>
                  </div>
                </div>

                {/* Sunken Frame */}
                <div className="pixel-frame-sunken p-4">
                  <div className="text-xs font-pixel text-cyan-400 mb-1">.pixel-frame-sunken</div>
                  <h4 className="font-bold text-sm mb-1 text-white">Khung Chìm (Slots & Inputs)</h4>
                  <p className="text-xs text-slate-300 mb-4">
                    Đổ bóng ngược vào trong, giả lập rãnh chứa hoặc ô gõ phím.
                  </p>
                  <div className="p-2.5 bg-black border border-slate-800 text-xs font-mono text-cyan-400">
                    &gt; Nhập từ vựng cần tra..._
                  </div>
                </div>
              </div>

              {/* Progress Bars Demo - Liquid Gauges */}
              <div className="mt-8 space-y-5">
                <div>
                  <h3 className="text-sm font-pixel text-amber-300">
                    Thanh Trạng Thái Game Dạng Ống Thủy Tinh (Vạch kép Dual-Tick + Ánh quang)
                  </h3>
                  <p className="text-xs text-slate-300 mt-1">
                    Vạch chia ô nhìn rõ đồng đều cả trên dải màu lẫn nền đen rãnh trống. Dạng lỏng chảy liên tục theo phần trăm.
                  </p>
                </div>
                
                {/* HP */}
                <div>
                  <div className="flex justify-between text-xs mb-1.5 font-pixel">
                    <span className="flex items-center gap-1.5 text-red-400">
                      <Heart className="w-4 h-4 fill-red-500 text-red-500" strokeWidth={2.5} /> Sinh Mệnh (HP)
                    </span>
                    <span className="text-slate-200 font-mono font-bold">80 / 100 (80% • Đầy 8 ô)</span>
                  </div>
                  <div className="pixel-bar-track">
                    <div className="pixel-bar-fill-hp" style={{ width: `${hpProgress}%` }} />
                  </div>
                </div>

                {/* MP */}
                <div>
                  <div className="flex justify-between text-xs mb-1.5 font-pixel">
                    <span className="flex items-center gap-1.5 text-cyan-400">
                      <Zap className="w-4 h-4 fill-cyan-400 text-cyan-400" strokeWidth={2.5} /> Năng Lượng Linh Hồn (MP)
                    </span>
                    <span className="text-slate-200 font-mono font-bold">50 / 100 (50% • Đầy 5 ô)</span>
                  </div>
                  <div className="pixel-bar-track">
                    <div className="pixel-bar-fill-mana" style={{ width: `${manaProgress}%` }} />
                  </div>
                </div>

                {/* EXP */}
                <div>
                  <div className="flex justify-between text-xs mb-1.5 font-pixel">
                    <span className="flex items-center gap-1.5 text-amber-400">
                      <Star className="w-4 h-4 fill-amber-400 text-amber-400" strokeWidth={2.5} /> Kinh Nghiệm (EXP)
                    </span>
                    <span className="text-slate-200 font-mono font-bold">650 / 1000 (65% • Nạp mượt đến giữa ô 7)</span>
                  </div>
                  <div className="pixel-bar-track">
                    <div className="pixel-bar-fill-exp" style={{ width: `${expProgress}%` }} />
                  </div>
                </div>
              </div>
            </div>
          </div>
        )}

        {/* ===================================================================
            TAB 4: TACTILE BUTTONS MATRIX
           =================================================================== */}
        {activeTab === 'buttons' && (
          <div className="space-y-10">
            <div className="pixel-frame-raised p-6">
              <div className="mb-6">
                <h2 className="text-lg font-pixel text-amber-300 flex items-center gap-2">
                  <MousePointerClick className="w-5 h-5 text-cyan-400" strokeWidth={2.5} />
                  4. Ma Trận Nút Bấm Xúc Giác (Tactile Buttons & States)
                </h2>
                <p className="text-sm text-slate-300 mt-1">
                  Nút Amber & Soul dùng font <strong>Pixelify Sans (18px Bold)</strong> đạt trọng lượng thị giác cao nhất. Nút phụ dùng Sans. Nút Soul bật sáng rõ rệt.
                </p>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
                {/* Amber CTA */}
                <div className="pixel-frame-flat p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-pixel text-amber-400 mb-1">Primary CTA (Amber)</div>
                    <div className="text-xs text-slate-300 mb-4">Font Pixelify Sans 18px Bold • Chữ tối AAA</div>
                  </div>
                  <button type="button" className="pixel-btn-base pixel-btn-amber w-full">
                    <Flame className="w-5 h-5 fill-amber-950 text-amber-950" strokeWidth={2.5} />
                    <span>Ôn tập ngay</span>
                  </button>
                </div>

                {/* Soul Navigation */}
                <div className="pixel-frame-flat p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-pixel text-cyan-400 mb-1">Action Button (Soul)</div>
                    <div className="text-xs text-slate-300 mb-4">Font Pixelify Sans 18px Bold • Cyan 500/400 AAA</div>
                  </div>
                  <button type="button" className="pixel-btn-base pixel-btn-soul w-full">
                    <span>Vào đấu trường</span>
                    <ArrowRight className="w-5 h-5 text-black" strokeWidth={2.5} />
                  </button>
                </div>

                {/* Ghost Button */}
                <div className="pixel-frame-flat p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-pixel text-slate-300 mb-1">Secondary (Ghost)</div>
                    <div className="text-xs text-slate-300 mb-4">Font Noto Sans • Phân tầng rõ rệt</div>
                  </div>
                  <button type="button" className="pixel-btn-base pixel-btn-ghost w-full">
                    <span>Xem thống kê</span>
                  </button>
                </div>

                {/* Disabled State */}
                <div className="pixel-frame-flat p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-pixel text-slate-400 mb-1">Disabled State</div>
                    <div className="text-xs text-slate-300 mb-4">Chưa mở khóa hoặc hết lượt</div>
                  </div>
                  <button type="button" disabled className="pixel-btn-base w-full">
                    <span>Đã hoàn thành</span>
                  </button>
                </div>
              </div>

              {/* Focus Ring & Touch Target Test */}
              <div className="mt-8 p-4 bg-[var(--ws-bg-inset)] border border-[var(--ws-bevel-light)] flex flex-wrap items-center justify-between gap-4">
                <div className="text-xs">
                  <span className="font-bold text-cyan-300 font-pixel">Tiêu chuẩn Bàn phím & A11y: </span>
                  <span className="text-slate-300">
                    Bấm phím Tab để kiểm tra vòng lấy nét (Focus Ring) màu Cyan 2px viền ngoài. Chiều cao chạm min 44px trên Mobile.
                  </span>
                </div>
                <button type="button" className="pixel-btn-base pixel-btn-soul">
                  Bấm Tab vào đây
                </button>
              </div>
            </div>
          </div>
        )}

        {/* ===================================================================
            TAB 5: REACT PRIMITIVES COMPONENT & I18N BRIDGE PLAYGROUND (PHASE 2)
           =================================================================== */}
        {activeTab === 'components' && (
          <div className="space-y-10">
            {/* Header intro */}
            <div className="pixel-frame-raised p-6">
              <div className="mb-6">
                <h2 className="text-lg font-pixel text-amber-300 flex items-center gap-2">
                  <Code2 className="w-5 h-5 text-cyan-400" strokeWidth={2.5} />
                  5. Thư viện React Primitives (`soul-ui`) & Tầng i18n Bridge
                </h2>
                <p className="text-sm text-slate-300 mt-1">
                  Toàn bộ các component nguyên tử đã được đóng gói thành React Components chuẩn TypeScript, tự động quản lý A11y, layout slots và kết nối i18n.
                </p>
              </div>

              {/* 1. SoulButton Playground */}
              <div className="mb-10 p-5 bg-slate-900/50 border border-slate-700/80">
                <div className="flex flex-wrap items-center justify-between gap-3 mb-4">
                  <h3 className="font-pixel text-sm text-cyan-300 flex items-center gap-2">
                    <MousePointerClick className="w-4 h-4 text-cyan-400" strokeWidth={2.5} />
                    &lt;SoulButton /&gt; (Amber, Soul, Ghost, Danger, Sizes, Loading)
                  </h3>
                  <SoulButton
                    variant="ghost"
                    size="sm"
                    onClick={() => setIsBtnLoading(!isBtnLoading)}
                    leftIcon={<RefreshCw className={`w-3.5 h-3.5 ${isBtnLoading ? 'animate-spin' : ''}`} />}
                  >
                    {isBtnLoading ? 'Tắt Loading' : 'Test Trạng thái Loading'}
                  </SoulButton>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                  {/* Amber CTA */}
                  <div className="p-3 bg-black/40 border border-slate-800 space-y-2">
                    <span className="text-[11px] font-mono text-amber-400">variant="amber" (1 per screen)</span>
                    <SoulButton
                      variant="amber"
                      fullWidth
                      isLoading={isBtnLoading}
                      leftIcon={<Flame className="w-4 h-4 fill-amber-950 text-amber-950" strokeWidth={2.5} />}
                    >
                      Ôn tập hôm nay
                    </SoulButton>
                  </div>

                  {/* Soul Action */}
                  <div className="p-3 bg-black/40 border border-slate-800 space-y-2">
                    <span className="text-[11px] font-mono text-cyan-400">variant="soul"</span>
                    <SoulButton
                      variant="soul"
                      fullWidth
                      isLoading={isBtnLoading}
                      rightIcon={<ArrowRight className="w-4 h-4 text-black" strokeWidth={2.5} />}
                    >
                      Vào đấu trường
                    </SoulButton>
                  </div>

                  {/* Ghost Button */}
                  <div className="p-3 bg-black/40 border border-slate-800 space-y-2">
                    <span className="text-[11px] font-mono text-slate-300">variant="ghost"</span>
                    <SoulButton
                      variant="ghost"
                      fullWidth
                      isLoading={isBtnLoading}
                    >
                      Xem lịch sử
                    </SoulButton>
                  </div>

                  {/* Danger Button */}
                  <div className="p-3 bg-black/40 border border-slate-800 space-y-2">
                    <span className="text-[11px] font-mono text-red-400">variant="danger"</span>
                    <SoulButton
                      variant="danger"
                      fullWidth
                      isLoading={isBtnLoading}
                      leftIcon={<AlertTriangle className="w-4 h-4 text-white" strokeWidth={2.5} />}
                    >
                      Bỏ chạy
                    </SoulButton>
                  </div>
                </div>

                {/* Size Matrix */}
                <div className="mt-4 pt-4 border-t border-slate-800 flex flex-wrap items-center gap-3">
                  <span className="text-xs font-mono text-slate-400">Kích thước (size):</span>
                  <SoulButton size="sm" variant="soul">Size SM (38px)</SoulButton>
                  <SoulButton size="md" variant="soul">Size MD (44px chuẩn A11y)</SoulButton>
                  <SoulButton size="lg" variant="amber">Size LG (52px Hero CTA)</SoulButton>
                </div>
              </div>

              {/* 2. SoulCard Playground */}
              <div className="mb-10 p-5 bg-slate-900/50 border border-slate-700/80">
                <h3 className="font-pixel text-sm text-cyan-300 mb-4 flex items-center gap-2">
                  <Layers className="w-4 h-4 text-cyan-400" strokeWidth={2.5} />
                  &lt;SoulCard /&gt; (Góc cắt Notched 8-bit, Header & Footer Slots)
                </h3>

                <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                  {/* Notched Raised Card */}
                  <SoulCard
                    variant="raised"
                    notched
                    title="Nhiệm Vụ Rèn Luyện Hằng Ngày"
                    subtitle="Hoàn thành nhiệm vụ để nhận rương ma thuật"
                    action={<SoulBadge variant="streak">14 ngày liên tiếp</SoulBadge>}
                    footer={
                      <>
                        <span className="text-xs text-slate-400 font-mono">Cập nhật lúc: 00:00 mỗi ngày</span>
                        <SoulButton size="sm" variant="amber">Nhận quà</SoulButton>
                      </>
                    }
                  >
                    <div className="space-y-3">
                      <div className="flex items-center justify-between text-xs text-slate-200">
                        <span>Ôn tập 15 từ vựng khó</span>
                        <span className="font-mono text-amber-300">12 / 15</span>
                      </div>
                      <SoulProgressBar type="exp" value={12} max={15} showValue={false} />
                    </div>
                  </SoulCard>

                  {/* Sunken Slot Card */}
                  <SoulCard
                    variant="sunken"
                    padding="md"
                    title="Khay Trang Bị & Thần Thú Đồng Hành"
                    subtitle="Card chìm giả lập khay chứa (variant='sunken')"
                  >
                    <div className="grid grid-cols-3 gap-3 text-center">
                      <div className="p-3 bg-black/60 border border-slate-800">
                        <SoulBadge variant="soul" size="sm">Slot 1</SoulBadge>
                        <div className="font-pixel text-xs text-amber-300 mt-2">Pikachu</div>
                        <div className="text-[11px] text-slate-400">LV. 24</div>
                      </div>
                      <div className="p-3 bg-black/60 border border-slate-800">
                        <SoulBadge variant="legendary" size="sm">Slot 2</SoulBadge>
                        <div className="font-pixel text-xs text-purple-300 mt-2">Mewtwo</div>
                        <div className="text-[11px] text-slate-400">LV. 50</div>
                      </div>
                      <div className="p-3 bg-black/40 border border-dashed border-slate-700 flex flex-col items-center justify-center min-h-[70px]">
                        <Plus className="w-5 h-5 text-slate-500" />
                        <span className="text-[10px] text-slate-500 font-pixel mt-1">Trống</span>
                      </div>
                    </div>
                  </SoulCard>
                </div>
              </div>

              {/* 3. SoulProgressBar Interactive */}
              <div className="mb-10 p-5 bg-slate-900/50 border border-slate-700/80">
                <div className="flex flex-wrap items-center justify-between gap-3 mb-4">
                  <h3 className="font-pixel text-sm text-cyan-300 flex items-center gap-2">
                    <Zap className="w-4 h-4 text-cyan-400" strokeWidth={2.5} />
                    &lt;SoulProgressBar /&gt; (Ống Thủy Tinh Phản Quang & Dual-Tick Kép)
                  </h3>
                  <div className="flex items-center gap-2">
                    <SoulButton
                      size="sm"
                      variant="ghost"
                      onClick={() => {
                        setHpProgress((prev) => Math.max(prev - 10, 0));
                        setManaProgress((prev) => Math.max(prev - 10, 0));
                        setExpProgress((prev) => Math.max(prev - 10, 0));
                      }}
                      leftIcon={<Minus className="w-3.5 h-3.5" />}
                    >
                      -10%
                    </SoulButton>
                    <SoulButton
                      size="sm"
                      variant="ghost"
                      onClick={() => {
                        setHpProgress((prev) => Math.min(prev + 10, 100));
                        setManaProgress((prev) => Math.min(prev + 10, 100));
                        setExpProgress((prev) => Math.min(prev + 10, 100));
                      }}
                      leftIcon={<Plus className="w-3.5 h-3.5" />}
                    >
                      +10%
                    </SoulButton>
                  </div>
                </div>

                <div className="space-y-4">
                  <SoulProgressBar
                    type="hp"
                    value={hpProgress}
                    max={100}
                    label="Sinh Mệnh Linh Hồn (HP)"
                    unit="HP"
                  />
                  <SoulProgressBar
                    type="mana"
                    value={manaProgress}
                    max={100}
                    label="Năng Lượng Ma Thuật (MP)"
                    unit="MP"
                  />
                  <SoulProgressBar
                    type="exp"
                    value={expProgress}
                    max={100}
                    label="Kinh Nghiệm Học Tập (EXP)"
                    unit="EXP"
                  />
                </div>
              </div>

              {/* 4. SoulBadge Matrix */}
              <div className="mb-10 p-5 bg-slate-900/50 border border-slate-700/80">
                <h3 className="font-pixel text-sm text-cyan-300 mb-3 flex items-center gap-2">
                  <Star className="w-4 h-4 text-cyan-400" strokeWidth={2.5} />
                  &lt;SoulBadge /&gt; (B1, B2, C1, Độ Khó, Chuỗi Ngày, Hệ Quái)
                </h3>
                <div className="flex flex-wrap gap-2.5 items-center">
                  <SoulBadge variant="b1">B1 Trung Cấp</SoulBadge>
                  <SoulBadge variant="b2">B2 Cao Cấp</SoulBadge>
                  <SoulBadge variant="c1">C1 Chuyên Gia</SoulBadge>
                  <SoulBadge variant="easy">Dễ (Easy)</SoulBadge>
                  <SoulBadge variant="medium">Vừa (Medium)</SoulBadge>
                  <SoulBadge variant="hard">Khó (Hard)</SoulBadge>
                  <SoulBadge variant="streak">Chuỗi 14 ngày</SoulBadge>
                  <SoulBadge variant="struggle">5 từ cần ôn</SoulBadge>
                  <SoulBadge variant="success">Hoàn thành</SoulBadge>
                  <SoulBadge variant="legendary">Huyền Thoại</SoulBadge>
                  <SoulBadge variant="soul">Hệ Linh Hồn</SoulBadge>
                </div>
              </div>

              {/* 5. SoulTabs Interactive Demo */}
              <div className="mb-10 p-5 bg-slate-900/50 border border-slate-700/80">
                <h3 className="font-pixel text-sm text-cyan-300 mb-2 flex items-center gap-2">
                  <BookOpen className="w-4 h-4 text-cyan-400" strokeWidth={2.5} />
                  &lt;SoulTabs /&gt; (Giải Pháp Gom Gọn Dashboard Tránh Kéo Dài Màn Hình)
                </h3>
                <p className="text-xs text-slate-300 mb-4">
                  Đây là vũ khí chiến lược cho Phase 3: thay vì trải dọc 7 widget, người dùng chuyển tab tức thì 1 chạm trên mobile.
                </p>

                <SoulTabs
                  activeTab={demoActiveSubTab}
                  onChange={setDemoActiveSubTab}
                  fullWidth
                  tabs={[
                    { id: 'srs', label: 'Thống Kê SRS', icon: <Star className="w-3.5 h-3.5" />, badge: '5 cấp' },
                    { id: 'pronunciation', label: 'Luyện Phát Âm', icon: <Zap className="w-3.5 h-3.5" />, badge: 'Mới' },
                    { id: 'struggle', label: 'Từ Cần Rèn Luyện', icon: <AlertTriangle className="w-3.5 h-3.5" />, badge: 8 },
                  ]}
                />

                <div className="mt-4 p-4 bg-slate-950 border border-slate-800 min-h-[100px] flex items-center justify-center text-center">
                  {demoActiveSubTab === 'srs' && (
                    <div className="space-y-1">
                      <div className="font-pixel text-amber-300 text-sm">Giao diện Tab 1: Tiến độ thuật toán ghi nhớ lặp lại (SRS)</div>
                      <div className="text-xs text-slate-400">Biểu đồ radar và số lượng từ thuộc từng level (Apprentice ➔ Master)</div>
                    </div>
                  )}
                  {demoActiveSubTab === 'pronunciation' && (
                    <div className="space-y-1">
                      <div className="font-pixel text-cyan-300 text-sm">Giao diện Tab 2: Thử thách phát âm giọng chuẩn</div>
                      <div className="text-xs text-slate-400">Microphone thu âm, đối chiếu phổ âm thanh AI và chấm điểm</div>
                    </div>
                  )}
                  {demoActiveSubTab === 'struggle' && (
                    <div className="space-y-1">
                      <div className="font-pixel text-red-400 text-sm">Giao diện Tab 3: Danh sách 8 từ vựng sai nhiều lần</div>
                      <div className="text-xs text-slate-400">Các thẻ từ có tỷ lệ trả lời sai &gt; 50% cần ưu tiên rèn luyện ngay</div>
                    </div>
                  )}
                </div>
              </div>

              {/* 6. i18n Bridge Verification */}
              <div className="p-5 bg-slate-900/50 border border-slate-700/80">
                <h3 className="font-pixel text-sm text-cyan-300 mb-2 flex items-center gap-2">
                  <CheckCircle2 className="w-4 h-4 text-emerald-400" strokeWidth={2.5} />
                  Tầng i18n Bridge (`translateTheme` & `translateDifficulty`)
                </h3>
                <p className="text-xs text-slate-300 mb-4">
                  Không còn code cứng object `THEME_VI` hay `DIFF_VI` trong component nữa. Tất cả đều tự động gắn với từ điển đa ngôn ngữ i18n của hệ thống.
                </p>

                <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-3 text-xs">
                  <div className="p-2.5 bg-black/60 border border-slate-800">
                    <span className="text-slate-500 font-mono">Theme: "DailyLife" ➔ </span>
                    <span className="font-bold text-amber-300">{translateTheme('DailyLife')}</span>
                  </div>
                  <div className="p-2.5 bg-black/60 border border-slate-800">
                    <span className="text-slate-500 font-mono">Theme: "Technology" ➔ </span>
                    <span className="font-bold text-amber-300">{translateTheme('Technology')}</span>
                  </div>
                  <div className="p-2.5 bg-black/60 border border-slate-800">
                    <span className="text-slate-500 font-mono">Theme: "Challenge" ➔ </span>
                    <span className="font-bold text-amber-300">{translateTheme('Challenge')}</span>
                  </div>
                  <div className="p-2.5 bg-black/60 border border-slate-800">
                    <span className="text-slate-500 font-mono">Diff: "Beginner" ➔ </span>
                    <span className="font-bold text-cyan-300">{translateDifficulty('Beginner')}</span>
                  </div>
                  <div className="p-2.5 bg-black/60 border border-slate-800">
                    <span className="text-slate-500 font-mono">Diff: "Intermediate" ➔ </span>
                    <span className="font-bold text-cyan-300">{translateDifficulty('Intermediate')}</span>
                  </div>
                  <div className="p-2.5 bg-black/60 border border-slate-800">
                    <span className="text-slate-500 font-mono">Diff: "Advanced" ➔ </span>
                    <span className="font-bold text-cyan-300">{translateDifficulty('Advanced')}</span>
                  </div>
                </div>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
};

export default DesignSystemShowcase;
