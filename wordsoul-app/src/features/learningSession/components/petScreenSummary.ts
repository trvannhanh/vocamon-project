import type {
  CompleteLearningSessionResponseDto,
  CompleteReviewSessionResponseDto,
} from "../../../types/LearningSessionDto";

export type PetScreenOutcome =
  | {
      key: "pet_screen.captured" | "pet_screen.fled";
      params: { name: string };
      tone: "ink" | "crimson";
    }
  | {
      key:
        | "pet_screen.already_owned"
        | "pet_screen.not_captured_fallback"
        | "session.review_done_generic"
        | "pet_screen.default_complete";
      tone: "ink" | "crimson";
    }
  | {
      key: null;
      rawText: string;
      tone: "ink";
    };

/**
 * Resolves the single completion headline descriptor shown on the end-of-session reward modal.
 * Ensures non-capture outcomes are never duplicated across a subtitle and headline.
 */
export function resolvePetScreenOutcome(
  mode: "learning" | "review",
  sessionData: CompleteLearningSessionResponseDto | CompleteReviewSessionResponseDto
): PetScreenOutcome {
  if (mode === "learning" && "isPetAlreadyOwned" in sessionData) {
    if (sessionData.isPetRewardGranted) {
      return sessionData.petName
        ? {
            key: "pet_screen.captured",
            params: { name: sessionData.petName },
            tone: "ink",
          }
        : {
            key: "pet_screen.default_complete",
            tone: "ink",
          };
    }

    if (sessionData.isPetAlreadyOwned) {
      return {
        key: "pet_screen.already_owned",
        tone: "ink",
      };
    }

    return sessionData.petName
      ? {
          key: "pet_screen.fled",
          params: { name: sessionData.petName },
          tone: "crimson",
        }
      : {
          key: "pet_screen.not_captured_fallback",
          tone: "crimson",
        };
  }

  if (mode === "review") {
    return {
      key: "session.review_done_generic",
      tone: "ink",
    };
  }

  if (sessionData.message) {
    return {
      key: null,
      rawText: sessionData.message,
      tone: "ink",
    };
  }

  return {
    key: "pet_screen.default_complete",
    tone: "ink",
  };
}
