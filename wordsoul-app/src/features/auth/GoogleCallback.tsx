import React, { useEffect, useRef } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { authApi, endpoints } from "../../services/api";
import { setToken, ACCESS_TOKEN_KEY, REFRESH_TOKEN_KEY } from "../../helpers/authHelpers";
import { useAuth } from "../../hooks/Auth/useAuth";

/**
 * GoogleCallback — Handles redirect from backend after Google sign-in.
 */
const GoogleCallback: React.FC = () => {
  const { t } = useTranslation("auth");
  const [searchParams] = useSearchParams();
  const { setUser } = useAuth();
  const navigate = useNavigate();
  const handledRef = useRef(false);

  useEffect(() => {
    if (handledRef.current) return;
    handledRef.current = true;

    const handleCallback = async () => {
      const accessToken = searchParams.get("accessToken");
      const refreshToken = searchParams.get("refreshToken");
      const error = searchParams.get("error");

      if (error || !accessToken || !refreshToken) {
        const msg = error === "google_denied"
          ? t("google_callback.denied")
          : t("google_callback.failed");
        navigate(`/login?googleError=${encodeURIComponent(msg)}`, { replace: true });
        return;
      }

      try {
        setToken(ACCESS_TOKEN_KEY, accessToken);
        setToken(REFRESH_TOKEN_KEY, refreshToken);

        const res = await authApi.get(endpoints.currentUser, {
          headers: { Authorization: `Bearer ${accessToken}` },
        });
        setUser(res.data);

        localStorage.removeItem('onboarding_starter_pet_id');

        navigate("/home", { replace: true });
      } catch {
        navigate(`/login?googleError=${encodeURIComponent(t("google_callback.fetch_user_failed"))}`, { replace: true });
      }
    };

    handleCallback();
  }, [navigate, searchParams, setUser, t]);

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
        <p className="font-pixel text-base font-bold">{t("google_callback.verifying")}</p>
        <p className="text-xs" style={{ color: "var(--ws-ink-muted)" }}>
          {t("google_callback.please_wait")}
        </p>
      </div>
    </div>
  );
};

export default GoogleCallback;
