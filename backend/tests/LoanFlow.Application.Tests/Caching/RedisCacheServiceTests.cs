using FluentAssertions;
using LoanFlow.Application.Features.Loans.DTOs;
using LoanFlow.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LoanFlow.Application.Tests.Caching;

public class RedisCacheServiceTests
{
    private readonly RedisCacheService _cacheService;

    public RedisCacheServiceTests()
    {
        var config = new ConfigurationBuilder().Build();
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var logger = new Mock<ILogger<RedisCacheService>>();

        _cacheService = new RedisCacheService(config, memoryCache, logger.Object, null);
    }

    [Fact]
    public async Task Cache_SetAndGet_ShouldReturnStoredObject()
    {
        // Arrange
        var loanId = Guid.NewGuid();
        var dto = new LoanDetailDto
        {
            Id = loanId,
            Amount = 100_000_000,
            Purpose = "Business Expansion",
            Status = "UnderReview"
        };

        // Act
        await _cacheService.SetAsync($"loans:detail:{loanId}", dto, TimeSpan.FromMinutes(5));
        var retrieved = await _cacheService.GetAsync<LoanDetailDto>($"loans:detail:{loanId}");

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Id.Should().Be(loanId);
        retrieved.Amount.Should().Be(100_000_000);
        retrieved.Status.Should().Be("UnderReview");
    }

    [Fact]
    public async Task Cache_Remove_ShouldEvictEntry()
    {
        // Arrange
        var key = "test:entry:" + Guid.NewGuid();
        await _cacheService.SetAsync(key, "SomeValue", TimeSpan.FromMinutes(5));

        // Act
        await _cacheService.RemoveAsync(key);
        var result = await _cacheService.GetAsync<string>(key);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task Cache_RemoveByPrefix_ShouldEvictMatchingEntries()
    {
        // Arrange
        var prefix = "loans:groupA:";
        await _cacheService.SetAsync(prefix + "1", "Data1");
        await _cacheService.SetAsync(prefix + "2", "Data2");
        await _cacheService.SetAsync("other:prefix:3", "Data3");

        // Act
        await _cacheService.RemoveByPrefixAsync(prefix);

        // Assert
        (await _cacheService.GetAsync<string>(prefix + "1")).Should().BeNull();
        (await _cacheService.GetAsync<string>(prefix + "2")).Should().BeNull();
        (await _cacheService.GetAsync<string>("other:prefix:3")).Should().Be("Data3");
    }
}
