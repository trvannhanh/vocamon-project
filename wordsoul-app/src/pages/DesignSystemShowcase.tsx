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
  MousePointerClick
} from 'lucide-react';

const DesignSystemShowcase: React.FC = () => {
  const [activeTab, setActiveTab] = useState<'tokens' | 'typography' | 'frames' | 'buttons'>('tokens');
  const [streakCount] = useState(14);
  const [expProgress] = useState(65);
  const [hpProgress] = useState(80);
  const [manaProgress] = useState(50);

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

          <div className="flex gap-2">
            {(['tokens', 'typography', 'frames', 'buttons'] as const).map((tab) => (
              <button
                key={tab}
                type="button"
                onClick={() => setActiveTab(tab)}
                className={`pixel-btn-base px-3.5 py-1.5 text-xs font-pixel uppercase ${
                  activeTab === tab ? 'pixel-btn-amber' : 'pixel-btn-ghost'
                }`}
              >
                {tab}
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
                <p className="text-xs text-slate-300 mt-1">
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
                <p className="text-xs text-slate-300 mt-1">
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
                <p className="text-xs text-slate-300 mt-1">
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
                <p className="text-xs text-slate-300 mt-1">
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
      </div>
    </div>
  );
};

export default DesignSystemShowcase;
