namespace WordSoul.Domain.Enums
{
    /// <summary>
    /// Visual asset slots for a Soulkin (Pet).
    /// Base is always kept in sync with Pet.ImageUrl for backward compatibility.
    /// </summary>
    public enum PetImageSlot
    {
        /// <summary>Primary full-body static sprite (synced with Pet.ImageUrl).</summary>
        Base = 0,

        /// <summary>Close-up static portrait for HUD badges, compact cards, and dialogue corners.</summary>
        Avatar = 1,

        /// <summary>Animated idle sprite (horizontal PNG sprite sheet with FrameCount/Fps, or GIF/WebP/APNG).</summary>
        IdleSprite = 2
    }
}
