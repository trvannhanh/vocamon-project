import React, { useState } from "react";
import { useNavigate, Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAuth } from "../../hooks/Auth/useAuth";
import { BASE_URL } from "../../services/api";
import { getLocalizedErrorMessage } from "../../utils/errorMapper";
import SealedBookAuthShell from "./SealedBookAuthShell";

const GoogleIcon: React.FC = () => (
  <svg width="18" height="18" viewBox="0 0 48 48" aria-hidden="true">
    <path fill="#EA4335" d="M24 9.5c3.54 0 6.71 1.22 9.21 3.6l6.85-6.85C35.9 2.38 30.47 0 24 0 14.62 0 6.51 5.38 2.56 13.22l7.98 6.19C12.43 13.72 17.74 9.5 24 9.5z" />
    <path fill="#4285F4" d="M46.98 24.55c0-1.57-.15-3.09-.38-4.55H24v9.02h12.94c-.58 2.96-2.26 5.48-4.78 7.18l7.73 6c4.51-4.18 7.09-10.36 7.09-17.65z" />
    <path fill="#FBBC05" d="M10.53 28.59c-.48-1.45-.76-2.99-.76-4.59s.27-3.14.76-4.59l-7.98-6.19C.92 16.46 0 20.12 0 24c0 3.88.92 7.54 2.56 10.78l7.97-6.19z" />
    <path fill="#34A853" d="M24 48c6.48 0 11.93-2.13 15.89-5.81l-7.73-6c-2.15 1.45-4.92 2.3-8.16 2.3-6.26 0-11.57-4.22-13.47-9.91l-7.98 6.19C6.51 42.62 14.62 48 24 48z" />
    <path fill="none" d="M0 0h48v48H0z" />
  </svg>
);

const Login: React.FC = () => {
  const { t } = useTranslation(["auth", "common"]);
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const { login } = useAuth();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();

  const googleError = searchParams.get("googleError");

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setIsLoading(true);
    try {
      await login(username, password);
      navigate("/home");
    } catch (err: unknown) {
      setError(getLocalizedErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  };

  const handleGoogleLogin = () => {
    const apiBase = BASE_URL.startsWith("http")
      ? BASE_URL
      : `${window.location.origin}${BASE_URL}`;
    const starterPetId = localStorage.getItem("onboarding_starter_pet_id");
    const stateParam = starterPetId ? `starterPetId=${starterPetId}` : "";
    const url = `${apiBase}/auth/google-login${stateParam ? `?state=${encodeURIComponent(stateParam)}` : ""}`;
    window.location.href = url;
  };

  return (
    <SealedBookAuthShell title={t("auth:login.title")}>
      {googleError && (
        <p
          className="text-xs mb-4 text-center border px-3 py-2 font-sans"
          style={{
            color: "var(--ws-crimson)",
            borderColor: "var(--ws-crimson)",
            backgroundColor: "var(--ws-paper-alt)",
          }}
        >
          {decodeURIComponent(googleError)}
        </p>
      )}

      {error && (
        <p
          className="text-xs mb-4 text-center border px-3 py-2 font-sans"
          style={{
            color: "var(--ws-crimson)",
            borderColor: "var(--ws-crimson)",
            backgroundColor: "var(--ws-paper-alt)",
          }}
        >
          {error}
        </p>
      )}

      <form onSubmit={handleSubmit} className="space-y-4">
        <div>
          <label className="block font-pixel text-xs font-bold mb-1.5" htmlFor="username">
            {t("auth:register.username")}
          </label>
          <input
            className="pixel-frame-sunken w-full py-2 px-3 text-sm focus:outline-none"
            id="username"
            type="text"
            placeholder={t("auth:register.username")}
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            disabled={isLoading}
            required
          />
        </div>

        <div>
          <label className="block font-pixel text-xs font-bold mb-1.5" htmlFor="password">
            {t("auth:login.password")}
          </label>
          <input
            className="pixel-frame-sunken w-full py-2 px-3 text-sm focus:outline-none"
            id="password"
            type="password"
            placeholder={t("auth:login.password")}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            disabled={isLoading}
            required
          />
        </div>

        <button
          className="pixel-btn-base pixel-btn-amber w-full"
          type="submit"
          id="login-submit-btn"
          disabled={isLoading}
        >
          {isLoading ? t("common:buttons.loading") : t("auth:login.submit")}
        </button>
      </form>

      <div className="flex items-center my-4 gap-3">
        <div className="flex-1 h-px" style={{ backgroundColor: "var(--ws-border-soft)" }} />
        <span className="text-xs font-mono whitespace-nowrap" style={{ color: "var(--ws-ink-muted)" }}>
          {t("auth:login.or")}
        </span>
        <div className="flex-1 h-px" style={{ backgroundColor: "var(--ws-border-soft)" }} />
      </div>

      <button
        id="google-login-btn"
        type="button"
        onClick={handleGoogleLogin}
        disabled={isLoading}
        className="desk-tool w-full flex items-center justify-center gap-2.5 py-2 px-4 text-xs font-pixel font-bold cursor-pointer disabled:opacity-50"
      >
        <GoogleIcon />
        <span>{t("auth:login.google_login")}</span>
      </button>

      <p className="text-center mt-5 text-xs" style={{ color: "var(--ws-ink-muted)" }}>
        {t("auth:login.no_account")}{" "}
        <Link to="/register" className="font-bold underline" style={{ color: "var(--ws-soul)" }}>
          {t("auth:login.register_now")}
        </Link>
      </p>
    </SealedBookAuthShell>
  );
};

export default Login;
