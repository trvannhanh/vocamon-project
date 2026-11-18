using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using WordSoul.Infrastructure.Persistence;
using Xunit;

namespace WordSoul.Tests.Persistence;

public class DbTransactionLockProviderTests
{
    private readonly DbTransactionLockProvider _sut = new();

    [Fact]
    public async Task AcquireLockAsync_WhenDbContextIsNull_ThrowsArgumentNullException()
    {
        var txMock = new Mock<IDbContextTransaction>();

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _sut.AcquireLockAsync(null!, txMock.Object, "resource-key"));
    }

    [Fact]
    public async Task AcquireLockAsync_WhenTransactionIsNull_ThrowsArgumentNullException()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        await using var db = new WordSoulDbContext(options);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _sut.AcquireLockAsync(db, null!, "resource-key"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AcquireLockAsync_WhenResourceKeyIsNullOrWhitespace_ThrowsArgumentException(string? invalidKey)
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        await using var db = new WordSoulDbContext(options);
        var txMock = new Mock<IDbContextTransaction>();

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            _sut.AcquireLockAsync(db, txMock.Object, invalidKey!));
    }

    [Fact]
    public async Task AcquireLockAsync_WhenNonRelationalOrTestingProvider_ReturnsTrue()
    {
        var options = new DbContextOptionsBuilder<WordSoulDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        await using var db = new WordSoulDbContext(options);
        var txMock = new Mock<IDbContextTransaction>();

        var result = await _sut.AcquireLockAsync(
            db, txMock.Object, "wordsoul:test-resource", DbLockMode.Exclusive, 10, CancellationToken.None);

        Assert.True(result);
    }
}
