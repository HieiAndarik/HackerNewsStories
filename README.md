# Hacker News Stories API

RESTful API built with **ASP.NET Core 8** that returns the best `n` stories from the [Hacker News API](https://github.com/HackerNews/API), ordered by score in descending order.

## Requirements covered

- `GET /api/stories/best?n={n}` returns stories in the required JSON format
- All IDs from `beststories.json` are considered, then sorted by score
- High request volume is supported without overloading the external API (cache + concurrency controls)
- Cache warm-up on startup preloads best story IDs and details before the first API request
- Upstream failures return `502 Bad Gateway` or `503 Service Unavailable` when the Hacker News API is unavailable or the circuit breaker is open

## Architecture

Clean Architecture / DDD-inspired layering:

| Project | Responsibility |
|---------|----------------|
| `HackerNewsStories.Domain` | Entities and domain exceptions |
| `HackerNewsStories.Application` | Use cases, DTOs, ports, mapping |
| `HackerNewsStories.Infrastructure` | HN HTTP client, cache, concurrency, Polly |
| `HackerNewsStories.Api` | ASP.NET Core controllers and composition root |
| `HackerNewsStories.Tests` | Unit and integration tests (90%+ line coverage) |

## How to run

```bash
dotnet restore
dotnet run --project src/HackerNewsStories.Api
```

On startup, the API preloads the Hacker News cache when `WarmupOnStartup` is enabled (default). The first startup may take longer; subsequent requests are fast.

Swagger UI (Development): `https://localhost:<port>/swagger`

### Example request

```bash
curl "http://localhost:5089/api/stories/best?n=10"
```

## How to test

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura /p:Threshold=90 /p:ThresholdType=line
```

Current line coverage: **97%**.

## Assumptions

- **Universe of stories**: all IDs returned by `beststories.json`, ranked among themselves by score (not HN internal ranking).
- **`uri` fallback**: when a story has no external URL, the API returns `https://news.ycombinator.com/item?id={id}`.
- **`n` validation**: must be between `1` and `500`.
- **Cache TTLs** (configurable in `appsettings.json`):
  - Best story IDs: 3 minutes
  - Story details: 10 minutes
  - Null/deleted/unavailable stories: 3 minutes (negative cache)
- **Transient story fetch failures**: a transient failure to fetch an individual story is cached as a negative result with the same short TTL as a genuinely deleted story, to avoid repeated failing calls; this means a valid story can be temporarily excluded from results after a network blip.
- **Startup warm-up**: on application start, the API preloads `beststories.json` and all story details into memory cache so the first client request is fast. Set `WarmupOnStartup` to `false` to disable. If warm-up fails, the application still starts and the cache is populated on demand on the first API request.
- **Per-story lock dictionary**: the per-story lock dictionary is not actively cleaned up; for a production-grade version, entries would be evicted or replaced by a bounded structure with expiration.

## Concurrency & caching

- The service is registered as a **Singleton** so the concurrency limiter is shared across all incoming requests.
- A **global `SemaphoreSlim`** limits the total number of concurrent calls to the Hacker News API.
- A **per-story lock** prevents multiple concurrent requests from fetching the same story ID during a cold cache scenario.
- **Null or deleted items** are cached for a short period to avoid repeatedly calling the external API for unavailable resources.
- **Startup warm-up** runs before the API accepts traffic and reuses the same gateway/cache path as normal requests.

### Fetch flow

```
Cache hit -> return
Cache miss -> per-story lock -> double-check cache -> global semaphore -> HTTP (Polly) -> cache result -> return
```

### Startup flow

```
App starts -> warm-up fetches beststories.json + all story details -> cache populated -> API ready
(warm-up failure is logged; cache is filled on the first client request instead)
```

## Error responses

| Status | When |
|--------|------|
| `400 Bad Request` | Invalid `n` |
| `502 Bad Gateway` | Hacker News API unavailable (`HttpRequestException`) |
| 503 Service Unavailable | Circuit breaker open (BrokenCircuitException) |
| 504 Gateway Timeout | Hacker News API request timed out (TaskCanceledException from HttpClient.Timeout, not client cancellation) |

## Configuration

```json
"HackerNewsCache": {
  "BestStoryIdsTtlMinutes": 3,
  "StoryTtlMinutes": 10,
  "NegativeStoryTtlMinutes": 3,
  "MaxConcurrentRequests": 15,
  "WarmupOnStartup": true
}
```

## Future improvements

- Redis / distributed cache for multi-instance deployments
- Periodic background cache refresh (scheduled re-warm-up before TTL expiry)
- Rate limiting on this API
- Health checks and observability (OpenTelemetry)
- Docker + CI/CD pipeline
- Pagination support
- Stale-while-revalidate cache strategy
- Bounded or expiring per-story lock storage