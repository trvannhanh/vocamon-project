import { describe, expect, it } from "vitest";
import { resolvePetScreenOutcome } from "./petScreenSummary";
import type {
  CompleteLearningSessionResponseDto,
  CompleteReviewSessionResponseDto,
} from "../../../types/LearningSessionDto";

const baseLearningDto: CompleteLearningSessionResponseDto = {
  xpEarned: 21,
  petEffectBoundaryPolicyVersion: "1",
  appliedPetEffects: [],
  isPetRewardGranted: false,
  isPetAlreadyOwned: false,
  message: "Learning session completed! You earned XP!",
};

describe("resolvePetScreenOutcome", () => {
  it("returns crimson fled outcome once when learning pet is not captured", () => {
    expect(
      resolvePetScreenOutcome("learning", { ...baseLearningDto, petName: "Skiploom" })
    ).toEqual({
      key: "pet_screen.fled",
      params: { name: "Skiploom" },
      tone: "crimson",
    });
  });

  it("returns fallback outcome without interpolation glitches when petName is missing", () => {
    expect(
      resolvePetScreenOutcome("learning", { ...baseLearningDto, petName: undefined })
    ).toEqual({
      key: "pet_screen.not_captured_fallback",
      tone: "crimson",
    });
  });

  it("returns already-owned outcome without showing fled text", () => {
    expect(
      resolvePetScreenOutcome("learning", {
        ...baseLearningDto,
        petName: "Skiploom",
        isPetAlreadyOwned: true,
        isPetRewardGranted: false,
      })
    ).toEqual({
      key: "pet_screen.already_owned",
      tone: "ink",
    });
  });

  it("returns captured outcome when pet reward is granted", () => {
    expect(
      resolvePetScreenOutcome("learning", {
        ...baseLearningDto,
        petName: "Skiploom",
        isPetRewardGranted: true,
      })
    ).toEqual({
      key: "pet_screen.captured",
      params: { name: "Skiploom" },
      tone: "ink",
    });
  });

  it("returns localized review completion outcome in review mode", () => {
    const reviewDto: CompleteReviewSessionResponseDto = {
      xpEarned: 50,
      apEarned: 0,
      petEffectBoundaryPolicyVersion: "1",
      appliedPetEffects: [],
      message: "Backend raw message",
    };

    expect(resolvePetScreenOutcome("review", reviewDto)).toEqual({
      key: "session.review_done_generic",
      tone: "ink",
    });
  });
});
