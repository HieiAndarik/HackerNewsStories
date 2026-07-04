using HackerNewsStories.Application.Interfaces;
using HackerNewsStories.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Polly.CircuitBreaker;

namespace HackerNewsStories.Api.Controllers;

[ApiController]
[Route("api/stories")]
public sealed class StoriesController : ControllerBase
{
    private readonly IGetBestStoriesUseCase _getBestStoriesUseCase;

    public StoriesController(IGetBestStoriesUseCase getBestStoriesUseCase)
    {
        _getBestStoriesUseCase = getBestStoriesUseCase ?? throw new ArgumentNullException(nameof(getBestStoriesUseCase));
    }

    [HttpGet("best")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GetBestStories([FromQuery(Name = "n")] int count, CancellationToken cancellationToken)
    {
        try
        {
            var stories = await _getBestStoriesUseCase.ExecuteAsync(count, cancellationToken);
            return Ok(stories);
        }
        catch (InvalidStoryCountException)
        {
            return BadRequest(new { error = $"Parameter 'n' must be between 1 and {InvalidStoryCountException.MaxAllowedCount}." });
        }
        catch (BrokenCircuitException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Hacker News API is temporarily unavailable." });
        }
        catch (HttpRequestException)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "Hacker News API is unavailable." });
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout, new { error = "Hacker News API request timed out." });
        }
    }
}