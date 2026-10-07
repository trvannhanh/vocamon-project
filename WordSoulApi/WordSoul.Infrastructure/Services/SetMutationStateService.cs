using Microsoft.EntityFrameworkCore;
using WordSoul.Application.DTOs.VocabularySet;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Infrastructure.Persistence;

namespace WordSoul.Infrastructure.Services;

public sealed class SetMutationStateService(WordSoulDbContext db) : ISetMutationStateService
{
    public async Task<SetMutationStateDto> GetAsync(int setId, int actorUserId, bool isAdministrator, CancellationToken ct = default)
    {
        if (actorUserId <= 0) throw new UnauthorizedAccessException("AUTHENTICATION_REQUIRED");
        var set = await db.VocabularySets.AsNoTracking().SingleOrDefaultAsync(s => s.Id == setId, ct);
        if (set is null || (!isAdministrator && set.CreatedById != actorUserId &&
            !(set.IsActive && set.IsPublic) && !await db.UserVocabularySets.AsNoTracking()
                .AnyAsync(s => s.UserId == actorUserId && s.VocabularySetId == setId, ct)))
            throw new KeyNotFoundException("VOCABULARY_SET_NOT_FOUND");
        var cursors = await db.SetMutationConsumerCursors.AsNoTracking().Where(s => s.VocabularySetId == setId).ToListAsync(ct);
        return new(set.Id, set.ContentVersion, set.IsActive,
            cursors.SingleOrDefault(s => s.Consumer == "M03")?.ContentVersion ?? 0,
            cursors.SingleOrDefault(s => s.Consumer == "M04")?.ContentVersion ?? 0);
    }
}
