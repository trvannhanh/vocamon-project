import React, { useEffect, useRef } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { authApi, endpoints } from "../../services/api";
import { setToken, ACCESS_TOKEN_KEY, REFRESH_TOKEN_KEY } from "../../helpers/authHelpers";
import { useAuth } from "../../hooks/Auth/useAuth";

/**
 * GoogleCallback — Trang xử lý redirect từ backend sau khi đăng nhập Google thành công.
 * Backend redirect về: /auth/callback?accessToken=...&refreshToken=...
 * Trang này lưu token và fetch thông tin user, sau đó redirect /home.
 */
const GoogleCallback: React.FC = () => {
  const [searchParams] = useSearchParams();
  const { setUser } = useAuth();
  const navigate = useNavigate();
  const handledRef = useRef(false); // tránh double-run do StrictMode

  useEffect(() => {
    if (handledRef.current) return;
    handledRef.current = true;

    const handleCallback = async () => {
      const accessToken = searchParams.get("accessToken");
      const refreshToken = searchParams.get("refreshToken");
      const error = searchParams.get("error");

      if (error || !accessToken || !refreshToken) {
        const msg = error === "google_denied"
          ? "Bạn đã hủy đăng nhập bằng Google."
          : "Đăng nhập Google thất bại. Vui lòng thử lại.";
        navigate(`/login?googleError=${encodeURIComponent(msg)}`, { replace: true });
        return;
      }

      try {
        // Set token
        setToken(ACCESS_TOKEN_KEY, accessToken);
        setToken(REFRESH_TOKEN_KEY, refreshToken);

        // Get user info
        const res = await authApi.get(endpoints.currentUser, {
          headers: { Authorization: `Bearer ${accessToken}` },
        });
        setUser(res.data);

        // Remove pet temp ID in localStorage
        localStorage.removeItem('onboarding_starter_pet_id');

        navigate("/home", { replace: true });
      } catch {
        navigate("/login?googleError=Đã xảy ra lỗi khi lấy thông tin tài khoản.", { replace: true });
      }
    };

    handleCallback();
  }, [navigate, searchParams, setUser]);

  return (
    <div className="w-full h-[100dvh] desk-bg flex items-center justify-center p-4">
      <div className="double-ink px-8 py-7 flex flex-col items-center gap-4 text-center max-w-sm">
        <div
          className="w-12 h-12 rounded-full border-4 animate-spin"
          style={{
            borderColor: "var(--ws-border-soft)",
            borderTopColor: "var(--ws-amber)",
          }}
        />
        <p className="font-pixel text-base font-bold">Đang xác thực tài khoản Google...</p>
        <p className="text-xs" style={{ color: "var(--ws-ink-muted)" }}>
          Vui lòng chờ trong giây lát
        </p>
      </div>
    </div>
  );
};

export default GoogleCallback;
