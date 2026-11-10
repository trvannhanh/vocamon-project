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
  Eye
} from 'lucide-react';

const DesignSystemShowcase: React.FC = () => {
  const [activeTab, setActiveTab] = useState<'tokens' | 'typography' | 'frames' | 'buttons'>('tokens');
  const [streakCount] = useState(14);
  const [expProgress] = useState(65);
  const [hpProgress] = useState(80);
  const [manaProgress] = useState(50);

  return (
    <div className="min-h-screen bg-[var(--ws-bg-canvas)] text-[var(--ws-text-primary)] font-sans p-4 sm:p-8">
      {/* Header Banner */}
      <div className="max-w-6xl mx-auto mb-8 pixel-frame-raised p-6 border-b-4 border-r-4">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2 mb-1">
              <span className="px-2 py-0.5 bg-amber-500 text-black text-xs font-bold font-mono uppercase tracking-wider">
                Dev Environment Only
              </span>
              <span className="text-xs text-[var(--ws-text-muted)] font-mono">v1.0.0-phase1</span>
            </div>
            <h1 className="text-2xl sm:text-3xl font-pixel text-amber-400 tracking-wide">
              WordSoul Design System Core
            </h1>
            <p className="text-sm text-[var(--ws-text-secondary)] mt-1">
              Bản đặc tả Tokens, Nhận diện Pixel Bevel, Typography Phân tầng và Tiêu chuẩn A11y.
            </p>
          </div>

          <div className="flex gap-2">
            {(['tokens', 'typography', 'frames', 'buttons'] as const).map((tab) => (
              <button
                key={tab}
                type="button"
                onClick={() => setActiveTab(tab)}
                className={`pixel-btn-base px-3 py-1.5 text-xs font-pixel uppercase ${
                  activeTab === tab ? 'pixel-btn-amber' : 'pixel-btn-ghost'
                }`}
              >
                {tab}
              </button>
            ))}
          </div>
        </div>
      </div>

      <div className="max-w-6xl mx-auto space-y-8">
        {/* ===================================================================
            TAB 1: TOKENS & CONTRAST
           =================================================================== */}
        {activeTab === 'tokens' && (
          <div className="space-y-8">
            {/* Color Palette Matrix */}
            <div className="pixel-frame-raised p-6">
              <h2 className="text-lg font-pixel text-amber-300 mb-4 flex items-center gap-2">
                <Sparkles className="w-5 h-5 text-cyan-400" />
                1. Core Color Palettes (Scale 50 - 950)
              </h2>

              <div className="space-y-4">
                {/* Soul Energy */}
                <div>
                  <div className="flex justify-between text-xs mb-1">
                    <span className="font-bold text-cyan-400 font-pixel">Soul Energy (Mana / Năng lượng ma thuật / Navigation)</span>
                    <span className="text-[var(--ws-text-muted)]">500: #06b6d4 | 400: #22d3ee (Glow/Active)</span>
                  </div>
                  <div className="grid grid-cols-11 gap-1 h-9">
                    <div className="bg-cyan-50 text-black text-[9px] flex items-center justify-center font-mono">50</div>
                    <div className="bg-cyan-100 text-black text-[9px] flex items-center justify-center font-mono">100</div>
                    <div className="bg-cyan-200 text-black text-[9px] flex items-center justify-center font-mono">200</div>
                    <div className="bg-cyan-300 text-black text-[9px] flex items-center justify-center font-mono">300</div>
                    <div className="bg-cyan-400 text-black text-[9px] flex items-center justify-center font-mono font-bold">400</div>
                    <div className="bg-cyan-500 text-black text-[9px] flex items-center justify-center font-mono font-bold ring-2 ring-white">500</div>
                    <div className="bg-cyan-600 text-white text-[9px] flex items-center justify-center font-mono">600</div>
                    <div className="bg-cyan-700 text-white text-[9px] flex items-center justify-center font-mono">700</div>
                    <div className="bg-cyan-800 text-white text-[9px] flex items-center justify-center font-mono">800</div>
                    <div className="bg-cyan-900 text-white text-[9px] flex items-center justify-center font-mono">900</div>
                    <div className="bg-cyan-950 text-white text-[9px] flex items-center justify-center font-mono">950</div>
                  </div>
                </div>

                {/* Arcade Amber */}
                <div>
                  <div className="flex justify-between text-xs mb-1">
                    <span className="font-bold text-amber-400 font-pixel">Arcade Amber (Duy nhất 1 Primary CTA / Streak / EXP)</span>
                    <span className="text-[var(--ws-text-muted)]">500: #f59e0b | 400: #fbbf24</span>
                  </div>
                  <div className="grid grid-cols-11 gap-1 h-9">
                    <div className="bg-amber-50 text-black text-[9px] flex items-center justify-center font-mono">50</div>
                    <div className="bg-amber-100 text-black text-[9px] flex items-center justify-center font-mono">100</div>
                    <div className="bg-amber-200 text-black text-[9px] flex items-center justify-center font-mono">200</div>
                    <div className="bg-amber-300 text-black text-[9px] flex items-center justify-center font-mono">300</div>
                    <div className="bg-amber-400 text-black text-[9px] flex items-center justify-center font-mono font-bold">400</div>
                    <div className="bg-amber-500 text-black text-[9px] flex items-center justify-center font-mono font-bold ring-2 ring-white">500</div>
                    <div className="bg-amber-600 text-white text-[9px] flex items-center justify-center font-mono">600</div>
                    <div className="bg-amber-700 text-white text-[9px] flex items-center justify-center font-mono">700</div>
                    <div className="bg-amber-800 text-white text-[9px] flex items-center justify-center font-mono">800</div>
                    <div className="bg-amber-900 text-white text-[9px] flex items-center justify-center font-mono">900</div>
                    <div className="bg-amber-950 text-white text-[9px] flex items-center justify-center font-mono">950</div>
                  </div>
                </div>

                {/* Mystic Purple */}
                <div>
                  <div className="flex justify-between text-xs mb-1">
                    <span className="font-bold text-purple-400 font-pixel">Mystic Arcane (Độ hiếm quái thú / Danh hiệu đặc biệt)</span>
                    <span className="text-[var(--ws-text-muted)]">500: #a855f7</span>
                  </div>
                  <div className="grid grid-cols-11 gap-1 h-9">
                    <div className="bg-purple-50 text-black text-[9px] flex items-center justify-center font-mono">50</div>
                    <div className="bg-purple-100 text-black text-[9px] flex items-center justify-center font-mono">100</div>
                    <div className="bg-purple-200 text-black text-[9px] flex items-center justify-center font-mono">200</div>
                    <div className="bg-purple-300 text-black text-[9px] flex items-center justify-center font-mono">300</div>
                    <div className="bg-purple-400 text-black text-[9px] flex items-center justify-center font-mono font-bold">400</div>
                    <div className="bg-purple-500 text-white text-[9px] flex items-center justify-center font-mono font-bold ring-2 ring-white">500</div>
                    <div className="bg-purple-600 text-white text-[9px] flex items-center justify-center font-mono">600</div>
                    <div className="bg-purple-700 text-white text-[9px] flex items-center justify-center font-mono">700</div>
                    <div className="bg-purple-800 text-white text-[9px] flex items-center justify-center font-mono">800</div>
                    <div className="bg-purple-900 text-white text-[9px] flex items-center justify-center font-mono">900</div>
                    <div className="bg-purple-950 text-white text-[9px] flex items-center justify-center font-mono">950</div>
                  </div>
                </div>

                {/* Abyss Deep Slate */}
                <div>
                  <div className="flex justify-between text-xs mb-1">
                    <span className="font-bold text-slate-300 font-pixel">Abyss Slate (Màu nền, Bề mặt hầm ngục, Viền Bevel)</span>
                    <span className="text-[var(--ws-text-muted)]">Canvas: #060a14 | Surface: #0d1526 | Raised: #182338</span>
                  </div>
                  <div className="grid grid-cols-11 gap-1 h-9">
                    <div className="bg-slate-50 text-black text-[9px] flex items-center justify-center font-mono">50</div>
                    <div className="bg-slate-100 text-black text-[9px] flex items-center justify-center font-mono">100</div>
                    <div className="bg-slate-200 text-black text-[9px] flex items-center justify-center font-mono">200</div>
                    <div className="bg-slate-300 text-black text-[9px] flex items-center justify-center font-mono">300</div>
                    <div className="bg-slate-400 text-black text-[9px] flex items-center justify-center font-mono">400</div>
                    <div className="bg-slate-500 text-white text-[9px] flex items-center justify-center font-mono">500</div>
                    <div className="bg-slate-600 text-white text-[9px] flex items-center justify-center font-mono">600</div>
                    <div className="bg-slate-700 text-white text-[9px] flex items-center justify-center font-mono">700</div>
                    <div className="bg-slate-800 text-white text-[9px] flex items-center justify-center font-mono">800</div>
                    <div className="bg-slate-900 text-white text-[9px] flex items-center justify-center font-mono">900</div>
                    <div className="bg-slate-950 text-white text-[9px] flex items-center justify-center font-mono">950</div>
                  </div>
                </div>
              </div>
            </div>

            {/* A11y & Dual-Coding (Colorblind Safety) */}
            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              {/* WCAG Contrast Verification */}
              <div className="pixel-frame-raised p-5">
                <h3 className="text-sm font-pixel text-amber-300 mb-3 flex items-center gap-2">
                  <Eye className="w-4 h-4 text-cyan-400" />
                  Kiểm tra Tương phản WCAG AA
                </h3>
                <div className="space-y-3 text-xs">
                  <div className="p-3 bg-amber-400 text-black font-bold flex justify-between items-center">
                    <span>Chữ tối (#060a14) trên nút Amber (#fbbf24)</span>
                    <span className="px-2 py-0.5 bg-black/20 text-black rounded font-mono">Ratio 11.2:1 (AAA)</span>
                  </div>
                  <div className="p-3 bg-cyan-400 text-black font-bold flex justify-between items-center">
                    <span>Chữ tối (#060a14) trên nút Soul Hover (#22d3ee)</span>
                    <span className="px-2 py-0.5 bg-black/20 text-black rounded font-mono">Ratio 10.5:1 (AAA)</span>
                  </div>
                  <div className="p-3 bg-[var(--ws-bg-canvas)] text-slate-100 flex justify-between items-center border border-[var(--ws-bevel-light)]">
                    <span>Chữ sáng (Slate 100) trên nền Abyss Canvas</span>
                    <span className="px-2 py-0.5 bg-emerald-900/50 text-emerald-300 rounded font-mono">Ratio 14.8:1 (AAA)</span>
                  </div>
                </div>
              </div>

              {/* Colorblind Safety (Dual Coding) */}
              <div className="pixel-frame-raised p-5">
                <h3 className="text-sm font-pixel text-amber-300 mb-3 flex items-center gap-2">
                  <CheckCircle2 className="w-4 h-4 text-emerald-400" />
                  Dual-Coding Phản hồi (Bảo vệ người mù màu)
                </h3>
                <div className="space-y-3 text-xs">
                  <div className="p-3 bg-emerald-950/60 border-2 border-emerald-500 text-emerald-200 flex items-center gap-3">
                    <CheckCircle2 className="w-5 h-5 text-emerald-400 shrink-0" />
                    <div>
                      <div className="font-bold">Chính xác! (Icon ✓ + Viền kép + Màu xanh)</div>
                      <div className="text-[11px] text-emerald-300/80">Không chỉ dựa vào màu sắc mà có ký hiệu rõ ràng.</div>
                    </div>
                  </div>

                  <div className="p-3 bg-red-950/60 border-2 border-red-500 text-red-200 flex items-center gap-3">
                    <XCircle className="w-5 h-5 text-red-400 shrink-0" />
                    <div>
                      <div className="font-bold">Chưa đúng! (Icon ✗ + Rung nhẹ + Màu đỏ)</div>
                      <div className="text-[11px] text-red-300/80">Phản hồi xúc giác kèm ký tự đối chiếu.</div>
                    </div>
                  </div>

                  <div className="flex gap-3">
                    <div className="flex-1 p-2 bg-amber-950/40 border border-amber-600 flex items-center gap-2 text-amber-300">
                      <Flame className="w-4 h-4 text-amber-400" />
                      <span className="font-pixel text-[11px]">Streak: {streakCount} ngày</span>
                    </div>
                    <div className="flex-1 p-2 bg-red-950/40 border border-red-700 flex items-center gap-2 text-red-300">
                      <AlertTriangle className="w-4 h-4 text-red-400" />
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
          <div className="space-y-6">
            <div className="pixel-frame-raised p-6">
              <h2 className="text-lg font-pixel text-amber-300 mb-2 flex items-center gap-2">
                <BookOpen className="w-5 h-5 text-cyan-400" />
                2. Quy tắc Typography Phân tầng (Dual-Font System)
              </h2>
              <p className="text-xs text-[var(--ws-text-secondary)] mb-6">
                Font Pixelify Sans hiển thị đầy đủ dấu tiếng Việt cho tiêu đề và số liệu. Font Noto Sans cho nội dung học thuật.
              </p>

              <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                {/* Pixelify Sans Test */}
                <div className="p-4 bg-[var(--ws-bg-inset)] border border-[var(--ws-bevel-light)]">
                  <div className="text-xs text-cyan-400 font-mono mb-2">Display Font: Pixelify Sans (Hỗ trợ tiếng Việt đầy đủ)</div>
                  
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
                  <div className="text-xs text-amber-400 font-mono mb-2">Study Font: Noto Sans (Độ sắc nét học thuật)</div>
                  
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
                <span className="text-xs text-slate-400 font-mono">Test Căn chỉnh Baseline:</span>
                <span className="font-pixel text-lg text-amber-400">1.250</span>
                <span className="font-sans text-sm font-semibold text-slate-200">điểm kinh nghiệm (EXP)</span>
                <span className="text-slate-500">•</span>
                <span className="font-pixel text-lg text-cyan-400">LV. 18</span>
                <span className="font-sans text-sm text-slate-300">Nhà Huấn Luyện Tập Sự</span>
              </div>
            </div>
          </div>
        )}

        {/* ===================================================================
            TAB 3: PIXEL FRAMES & ELEVATION
           =================================================================== */}
        {activeTab === 'frames' && (
          <div className="space-y-6">
            <div className="pixel-frame-raised p-6">
              <h2 className="text-lg font-pixel text-amber-300 mb-4 flex items-center gap-2">
                <Sparkles className="w-5 h-5 text-cyan-400" />
                3. Công thức Viền Khối 8-Bit (Elevation Hierarchy)
              </h2>

              <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
                {/* Flat Frame */}
                <div className="pixel-frame-flat p-4">
                  <div className="text-xs font-pixel text-slate-400 mb-1">.pixel-frame-flat</div>
                  <h4 className="font-bold text-sm mb-2 text-white">Khung Phẳng (Chip / Tag)</h4>
                  <p className="text-xs text-slate-300 mb-4">
                    Viền 2px đơn giản, đổ bóng đen 2px. Dùng cho thẻ phụ, nhãn trạng thái hoặc lọc danh mục.
                  </p>
                  <div className="flex gap-2">
                    <span className="px-2 py-1 bg-cyan-950 border border-cyan-500 text-cyan-300 text-[11px] font-pixel">B1</span>
                    <span className="px-2 py-1 bg-purple-950 border border-purple-500 text-purple-300 text-[11px] font-pixel">B2</span>
                    <span className="px-2 py-1 bg-amber-950 border border-amber-500 text-amber-300 text-[11px] font-pixel">C1</span>
                  </div>
                </div>

                {/* Raised Frame */}
                <div className="pixel-frame-raised p-4">
                  <div className="text-xs font-pixel text-amber-400 mb-1">.pixel-frame-raised</div>
                  <h4 className="font-bold text-sm mb-2 text-white">Khung Nổi Bevel (Cards)</h4>
                  <p className="text-xs text-slate-300 mb-4">
                    Gờ sáng bên trên/trái, bóng tối bên dưới/phải tạo cảm giác nổi khối vật lý như hộp hội thoại RPG.
                  </p>
                  <div className="p-3 bg-slate-900/70 border border-slate-700 text-xs text-slate-200">
                    <div className="font-pixel text-amber-300 text-[11px]">Nhiệm Vụ Hôm Nay</div>
                    <div className="text-[11px] text-slate-400 mt-1">Hoàn thành 3 trận đấu từ vựng (1/3)</div>
                  </div>
                </div>

                {/* Sunken Frame */}
                <div className="pixel-frame-sunken p-4">
                  <div className="text-xs font-pixel text-cyan-400 mb-1">.pixel-frame-sunken</div>
                  <h4 className="font-bold text-sm mb-2 text-white">Khung Chìm (Slots & Inputs)</h4>
                  <p className="text-xs text-slate-300 mb-4">
                    Đổ bóng ngược vào trong, giả lập rãnh chứa, khay trang bị hoặc ô nhập liệu.
                  </p>
                  <div className="p-2 bg-black border border-slate-800 text-xs font-mono text-cyan-400">
                    &gt; Nhập từ vựng cần tra..._
                  </div>
                </div>
              </div>

              {/* Progress Bars Demo */}
              <div className="mt-8 space-y-4">
                <h3 className="text-sm font-pixel text-amber-300">Thanh Trạng Thái Game (Pixel Progress Bars)</h3>
                
                {/* HP */}
                <div>
                  <div className="flex justify-between text-xs mb-1 font-pixel">
                    <span className="flex items-center gap-1.5 text-red-400">
                      <Heart className="w-3.5 h-3.5 fill-red-500 text-red-500" /> Sinh Mệnh (HP)
                    </span>
                    <span className="text-slate-300 font-mono">80 / 100</span>
                  </div>
                  <div className="pixel-bar-track">
                    <div className="pixel-bar-fill-hp" style={{ width: `${hpProgress}%` }} />
                  </div>
                </div>

                {/* MP */}
                <div>
                  <div className="flex justify-between text-xs mb-1 font-pixel">
                    <span className="flex items-center gap-1.5 text-cyan-400">
                      <Zap className="w-3.5 h-3.5 fill-cyan-400 text-cyan-400" /> Năng Lượng Linh Hồn (MP)
                    </span>
                    <span className="text-slate-300 font-mono">50 / 100</span>
                  </div>
                  <div className="pixel-bar-track">
                    <div className="pixel-bar-fill-mana" style={{ width: `${manaProgress}%` }} />
                  </div>
                </div>

                {/* EXP */}
                <div>
                  <div className="flex justify-between text-xs mb-1 font-pixel">
                    <span className="flex items-center gap-1.5 text-amber-400">
                      <Star className="w-3.5 h-3.5 fill-amber-400 text-amber-400" /> Kinh Nghiệm (EXP)
                    </span>
                    <span className="text-slate-300 font-mono">650 / 1000 (65%)</span>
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
          <div className="space-y-6">
            <div className="pixel-frame-raised p-6">
              <h2 className="text-lg font-pixel text-amber-300 mb-2 flex items-center gap-2">
                <Sparkles className="w-5 h-5 text-cyan-400" />
                4. Ma Trận Nút Bấm Xúc Giác (Tactile Buttons & States)
              </h2>
              <p className="text-xs text-[var(--ws-text-secondary)] mb-6">
                Mỗi màn hình chỉ có duy nhất 1 nút Amber CTA (Hành động số 1). Nút Soul cho tương tác chính. Sụt 2px khi bấm.
              </p>

              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
                {/* Amber CTA */}
                <div className="pixel-frame-flat p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-pixel text-amber-400 mb-1">Primary CTA (Amber)</div>
                    <div className="text-xs text-slate-400 mb-4">Hành động trọng tâm: Ôn tập hôm nay</div>
                  </div>
                  <button type="button" className="pixel-btn-base pixel-btn-amber w-full">
                    <Flame className="w-4 h-4 fill-amber-950" />
                    <span>Ôn tập ngay</span>
                  </button>
                </div>

                {/* Soul Navigation */}
                <div className="pixel-frame-flat p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-pixel text-cyan-400 mb-1">Action Button (Soul)</div>
                    <div className="text-xs text-slate-400 mb-4">Điều hướng, Tạo bộ từ, Khám phá</div>
                  </div>
                  <button type="button" className="pixel-btn-base pixel-btn-soul w-full">
                    <span>Vào đấu trường</span>
                    <ArrowRight className="w-4 h-4" />
                  </button>
                </div>

                {/* Ghost Button */}
                <div className="pixel-frame-flat p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-pixel text-slate-300 mb-1">Secondary (Ghost)</div>
                    <div className="text-xs text-slate-400 mb-4">Hủy, Đóng, Xem thêm chi tiết</div>
                  </div>
                  <button type="button" className="pixel-btn-base pixel-btn-ghost w-full">
                    <span>Xem thống kê</span>
                  </button>
                </div>

                {/* Disabled State */}
                <div className="pixel-frame-flat p-4 flex flex-col justify-between">
                  <div>
                    <div className="text-[11px] font-pixel text-slate-500 mb-1">Disabled State</div>
                    <div className="text-xs text-slate-400 mb-4">Chưa mở khóa hoặc hết lượt</div>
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
                <button type="button" className="pixel-btn-base pixel-btn-soul text-xs">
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
