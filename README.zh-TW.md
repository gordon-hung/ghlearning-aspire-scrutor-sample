# ghlearning-aspire-scrutor-sample

[![.NET](https://github.com/gordon-hung/ghlearning-aspire-scrutor-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-aspire-scrutor-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-aspire-scrutor-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-aspire-scrutor-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-aspire-scrutor-sample)

[English](README.md) | **繁體中文**

> Scrutor - I search or examine thoroughly; I probe, investigate or scrutinize. — [Wiktionary](https://en.wiktionary.org/wiki/scrutor)

這是一個 .NET Aspire 範例，使用 [Scrutor](https://www.nuget.org/packages/Scrutor) 以 Redis 快取**裝飾**（decorate）MongoDB repository。Scrutor 為 `Microsoft.Extensions.DependencyInjection` 加上組件掃描與裝飾器擴充；本範例用 `Decorate<IUserRepository>` 包兩層，呼叫端自動得到快取，而 repository 本身不需要知道 Redis。Aspire app host 會啟動 MongoDB、Redis（含 Redis Commander）與 Web API。

## 技術堆疊

- .NET 11 / ASP.NET Core Web API
- Aspire 17（`Aspire.Hosting.MongoDB`、`Aspire.Hosting.Redis`、`Aspire.MongoDB.Driver`、`Aspire.StackExchange.Redis`）
- Scrutor 7、MongoDB.Driver 3、StackExchange.Redis
- MediatR 12.5.0（最後一個 Apache-2.0 版本；MediatR 13 之後需商業授權）
- BCrypt.Net-Next 密碼雜湊
- xUnit 與 NSubstitute

## 裝飾器串接

```text
IUserRepository
 └─ UserRedisCacheGetIdRepository   快取 GetIdAsync（username → id）3 分鐘
     └─ UserRedisCacheGetRepository  快取 GetAsync（id → user）1 分鐘；UpdatePasswordAsync 會清除快取
         └─ UserRepository           MongoDB（資料庫 "sample"、集合 "user"）
```

Redis 發生錯誤時，快取裝飾器會記錄錯誤並改由內層 repository 處理。

## 專案結構

| 專案 | 職責 |
|---|---|
| `Aspire.ScrutorSample.AppHost` | Aspire app host。加入 `Mongo`/`Mongodb`、`Redis`（含 Redis Commander），並以 `AddDotnetProject` 加入 RESTful 專案。 |
| `Aspire.ScrutorSample.ServiceDefaults` | 共用的 Aspire 預設：OpenTelemetry、健康檢查、服務探索與韌性。 |
| `Aspire.ScrutorSample.RESTful` | Web API。`UsersController` 送出 MediatR 請求；啟動時會建立種子使用者 `Gordon_Hung`。 |
| `Aspire.ScrutorSample.Core` | 應用層：MediatR handler（新增、查詢、依名稱查詢、修改密碼、登入）與抽象。 |
| `Aspire.ScrutorSample.Repositories` | MongoDB repository、兩個 Redis 快取裝飾器、BCrypt 雜湊、id 產生器，以及 Scrutor 註冊（`AddScrutorSampleRepository`）。 |
| `*.UnitTest` | Core、Repositories（以 NSubstitute 模擬 MongoDB 與 Redis，並驗證裝飾順序）與 RESTful 的單元測試，不需要 MongoDB 或 Redis 伺服器。 |

## API

| 路由 | 說明 |
|---|---|
| `GET /api/users/new-id` | 產生新的使用者 id。 |
| `POST /api/users` | 新增使用者（`userName`、`password`）。 |
| `GET /api/users/{id}/id` | 依 id 取得使用者。 |
| `GET /api/users/{username}/username` | 依使用者名稱取得使用者。 |
| `PUT /api/users/{id}/password` | 修改密碼。 |
| `POST /api/users/login` | 驗證使用者名稱與密碼。 |
| `GET /info` | 主機資訊。 |

## 開始使用

前置需求：[.NET 11 SDK](https://dotnet.microsoft.com/download) 與容器執行環境（例如 Docker Desktop）。

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project Aspire.ScrutorSample.AppHost
```

可用 `Aspire.ScrutorSample.RESTful/Aspire.ScrutorSample.RESTful.http` 或 `/swagger` 試用 API，並從 Aspire 儀表板開啟 Redis Commander 觀察快取鍵。

## 給 AI 代理

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
