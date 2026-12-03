export interface PetImageSlotAssetDto {
  slot: string;
  url: string;
  version: number;
  contentType?: string | null;
  frameCount?: number | null;
  frameWidth?: number | null;
  frameHeight?: number | null;
  fps?: number | null;
  rightsCleared?: boolean;
}

export interface PetDto {
  isOwned: boolean;
  id: number;
  name: string;
  description: string;
  imageUrl: string;
  avatarUrl?: string | null;
  visualAssets?: Record<string, PetImageSlotAssetDto>;
  rarity: string;
  type: string;
  secondaryType?: string | null;
  order: number
  userOwnedPetId?: number;
  isFavorite?: boolean;
  isActive?: boolean;
  collectionPosition?: number;
}

export interface PetCollectionItemDto {
  userOwnedPetId: number;
  petId: number;
  name: string;
  imageUrl: string;
  rarity: string;
  type: string;
  isFavorite: boolean;
  isActive: boolean;
  collectionPosition: number;
  acquiredAt: string;
}

export interface PetCollectionDto {
  revision: number;
  policyVersion: string;
  items: PetCollectionItemDto[];
}

export interface PetDetailDto {
  id: number;
  userOwnedPetId: number | null;
  name: string;
  description: string;
  imageUrl: string;
  avatarUrl?: string | null;
  visualAssets?: Record<string, PetImageSlotAssetDto>;
  rarity: string;
  type: string;
  secondaryType?: string | null;
  level: number | null;
  experience: number | null;
  isFavorite: boolean | null;
  isActive: boolean | null;
  acquiredAt: string | null;
  baseFormId: number | null;
  nextEvolutionId: number | null;
  requiredLevel: number | null;
}

export interface PetActiveSelectionResultDto {
  selectionOperationId: string;
  userOwnedPetId: number;
  petId: number;
  previousUserOwnedPetId: number | null;
  previousPetId: number | null;
  changed: boolean;
  policyVersion: string;
  completedAtUtc: string;
}

export interface UpgradePetResponseDto {
  petId: number;
  experience: number;
  level: number;
  isLevelUp: boolean;
  isEvolved: boolean;
  ap: number;
}

// Ánh xạ PetType với các class background
export const typeBackgrounds: Record<string, string> = {
  Nomadica: "bg-[url('https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759167166/8-bit-graphics-pixels-scene-with-ocean-waves_p0rkwl.jpg')]",
  Dynamora: "bg-[url('https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759167169/8-bit-graphics-pixels-scene-with-mountains_1_xo5aqr.jpg')]",
  Adornica: "bg-[url('https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759167174/8-bit-graphics-pixels-scene-with-mountains_r1e9j2.jpg')]",
  Velocira: "bg-[url('https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759167229/9259344_smrvda.jpg')]",
  Substitua: "bg-[url('https://res.cloudinary.com/dqpkxxzaf/image/upload/v1757662431/wp7159979-anime-pixel-art-wallpapers_kxhy41.png')]",
  Connectara: "bg-[url('https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759167169/jungle-landscape-pixel-art-style_nbiexd.jpg')]",
  Preposita: "bg-[url('https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759168054/R_3_v6gi8m.jpg')]",
  Exclamora: "bg-[url('https://res.cloudinary.com/dqpkxxzaf/image/upload/v1759168052/OIP_11_k6a52o.webp')]",
};

// Ánh xạ PetRarity với các class border
export const rarityBorders: Record<string, string> = {
  Common: "border-gray-500",
  Uncommon: "border-green-500",
  Rare: "border-blue-500",
  Epic: "border-purple-500",
  Legendary: "border-yellow-500",
};


export interface PetDuplicateResolutionResultDto {
  claimId: string;
  resolutionOperationId: string;
  action: string;
  unitCode: string;
  amount: number;
  beforeValue: number;
  afterValue: number;
  starLevelBefore?: number | null;
  starLevelAfter?: number | null;
  policyVersion: string;
  resolvedAtUtc: string;
}
