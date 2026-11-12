import React, { useState } from "react";
import { useNavigate, Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAuth } from "../../hooks/Auth/useAuth";
import { extractApiError, type ValidationErrors } from "../../shared/errors";
import { getLocalizedErrorMessage } from "../../utils/errorMapper";
import SealedBookAuthShell from "./SealedBookAuthShell";

const STARTERS: Record<string, { name: string; img: string }> = {
  "1": {
    name: "Bulbasaur",
    img: "https://img.pokemondb.net/sprites/black-white/anim/normal/bulbasaur.gif",
  },
  "4": {
    name: "Charmander",
    img: "https://img.pokemondb.net/sprites/black-white/anim/normal/charmander.gif",
  },
  "7": {
    name: "Squirtle",
    img: "https://img.pokemondb.net/sprites/black-white/anim/normal/squirtle.gif",
  },
};

const Register: React.FC = () => {
  const { t } = useTranslation(["auth", "common"]);
  const [username, setUsername] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<ValidationErrors>({});
  const [isLoading, setIsLoading] = useState(false);
  const { register } = useAuth();
  const navigate = useNavigate();

  const starterPetRaw = localStorage.getItem("onboarding_starter_pet_id");
  const starterPet = starterPetRaw ? STARTERS[starterPetRaw] : null;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setFieldErrors({});
    setIsLoading(true);
    try {
      const petIdRaw = localStorage.getItem("onboarding_starter_pet_id");
      const starterPetId = petIdRaw ? parseInt(petIdRaw, 10) : undefined;
      await register(username, email, password, starterPetId);
      localStorage.removeItem("onboarding_starter_pet_id");
      navigate("/home");
    } catch (err: unknown) {
      const appError = extractApiError(err);
      setError(getLocalizedErrorMessage(err));
      setFieldErrors(appError.fieldErrors ?? {});
    } finally {
      setIsLoading(false);
    }
  };

  const fieldError = (field: string) =>
    Object.entries(fieldErrors).find(
      ([key]) => key.toLowerCase() === field.toLowerCase(),
    )?.[1]?.[0];

  return (
    <SealedBookAuthShell title={t("auth:register.title")}>
      {starterPet && (
        <div className="ledger-box mb-4 px-3 py-2 flex items-center gap-3">
          <img
            src={starterPet.img}
            alt={starterPet.name}
            className="w-9 h-9 object-contain pixel-art shrink-0"
          />
          <p className="text-xs leading-snug">
            {t("auth:cover.starter_stamp", { name: starterPet.name })}
          </p>
        </div>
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
          {fieldError("username") && (
            <p className="mt-1 text-xs" style={{ color: "var(--ws-crimson)" }}>
              {fieldError("username")}
            </p>
          )}
        </div>

        <div>
          <label className="block font-pixel text-xs font-bold mb-1.5" htmlFor="email">
            {t("auth:register.email")}
          </label>
          <input
            className="pixel-frame-sunken w-full py-2 px-3 text-sm focus:outline-none"
            id="email"
            type="email"
            placeholder={t("auth:register.email")}
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            disabled={isLoading}
            required
          />
          {fieldError("email") && (
            <p className="mt-1 text-xs" style={{ color: "var(--ws-crimson)" }}>
              {fieldError("email")}
            </p>
          )}
        </div>

        <div>
          <label className="block font-pixel text-xs font-bold mb-1.5" htmlFor="password">
            {t("auth:register.password")}
          </label>
          <input
            className="pixel-frame-sunken w-full py-2 px-3 text-sm focus:outline-none"
            id="password"
            type="password"
            placeholder={t("auth:register.password")}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            disabled={isLoading}
            required
          />
          {fieldError("password") && (
            <p className="mt-1 text-xs" style={{ color: "var(--ws-crimson)" }}>
              {fieldError("password")}
            </p>
          )}
        </div>

        <button
          className="pixel-btn-base pixel-btn-amber w-full"
          type="submit"
          disabled={isLoading}
        >
          {isLoading ? t("common:buttons.loading") : t("auth:register.submit")}
        </button>
      </form>

      <p className="text-center mt-5 text-xs" style={{ color: "var(--ws-ink-muted)" }}>
        {t("auth:register.already_have_account")}{" "}
        <Link to="/login" className="font-bold underline" style={{ color: "var(--ws-soul)" }}>
          {t("auth:register.login_now")}
        </Link>
      </p>
    </SealedBookAuthShell>
  );
};

export default Register;
