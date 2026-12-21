# ghlearning-aspire-scrutor-sample

[![.NET](https://github.com/gordon-hung/ghlearning-aspire-scrutor-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-aspire-scrutor-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-aspire-scrutor-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-aspire-scrutor-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-aspire-scrutor-sample)

**English** | [繁體中文](README.zh-TW.md)

> Scrutor - I search or examine thoroughly; I probe, investigate or scrutinize. — [Wiktionary](https://en.wiktionary.org/wiki/scrutor)

A .NET Aspire sample that uses [Scrutor](https://www.nuget.org/packages/Scrutor) to **decorate** a MongoDB repository with Redis caches. Scrutor adds assembly scanning and decoration extensions to `Microsoft.Extensions.DependencyInjection`; here `Decorate<IUserRepository>` wraps the repository twice, so callers get caching without the repository knowing about Redis. The Aspire app host starts MongoDB, Redis (with Redis Commander) and the Web API.

## Tech stack

- .NET 11 / ASP.NET Core Web API
- Aspire 17 (`Aspire.Hosting.MongoDB`, `Aspire.Hosting.Redis`, `Aspire.MongoDB.Driver`, `Aspire.StackExchange.Redis`)
- Scrutor 7, MongoDB.Driver 3, StackExchange.Redis
- MediatR 12.5.0 (the last Apache-2.0 release; MediatR 13+ requires a commercial licence)
- BCrypt.Net-Next for password hashing
- xUnit and NSubstitute

## Decorator chain

```text
IUserRepository
 └─ UserRedisCacheGetIdRepository   caches GetIdAsync (username → id) for 3 minutes
     └─ UserRedisCacheGetRepository  caches GetAsync (id → user) for 1 minute; UpdatePasswordAsync evicts it
         └─ UserRepository           MongoDB (database "sample", collection "user")
```

If Redis fails, the cache decorators log the error and fall back to the inner repository.

## Project structure

| Project | Responsibility |
|---|---|
| `Aspire.ScrutorSample.AppHost` | Aspire app host. Adds `Mongo`/`Mongodb`, `Redis` (with Redis Commander) and the RESTful project with `AddDotnetProject`. |
| `Aspire.ScrutorSample.ServiceDefaults` | Shared Aspire defaults: OpenTelemetry, health checks, service discovery and resilience. |
| `Aspire.ScrutorSample.RESTful` | Web API. `UsersController` sends MediatR requests; a seed user `Gordon_Hung` is added at startup. |
| `Aspire.ScrutorSample.Core` | Application layer: MediatR handlers (add, get, get by username, update password, login) and abstractions. |
| `Aspire.ScrutorSample.Repositories` | MongoDB repository, the two Redis cache decorators, BCrypt hasher, id generator and the Scrutor registration (`AddScrutorSampleRepository`). |
| `*.UnitTest` | Unit tests for Core, Repositories (MongoDB and Redis faked with NSubstitute, decoration order) and RESTful. No MongoDB or Redis server is needed. |

## API

| Route | Description |
|---|---|
| `GET /api/users/new-id` | Generate a new user id. |
| `POST /api/users` | Add a user (`userName`, `password`). |
| `GET /api/users/{id}/id` | Get a user by id. |
| `GET /api/users/{username}/username` | Get a user by username. |
| `PUT /api/users/{id}/password` | Update the password. |
| `POST /api/users/login` | Verify a username and password. |
| `GET /info` | Host information. |

## Getting started

Prerequisites: [.NET 11 SDK](https://dotnet.microsoft.com/download) and a container runtime such as Docker Desktop.

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project Aspire.ScrutorSample.AppHost
```

Use `Aspire.ScrutorSample.RESTful/Aspire.ScrutorSample.RESTful.http` or `/swagger` to try the API, and Redis Commander (from the Aspire dashboard) to watch the cache keys.

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
