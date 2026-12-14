# ProjectV JWT scenarios

[Login](#login) · [Rejected requests](#rejected-requests) ·
[Run the tests][run]

## Login

[JwtAuthenticationTests][jwt] uses the JSON Web Token (JWT) that the
communication service issues at login. The [scenario setup][setup] enables
sign-up. The [service][startup] stores users and refresh tokens in memory.
Each [test host][factory] gets its own signing key.

```mermaid
sequenceDiagram
    participant C as Test client
    participant A as Original host
    participant B as Second host
    C->>A: POST /api/v1/Users/signup
    A-->>C: 200
    C->>A: POST /api/v1/Users/login
    A-->>C: 200 with access and refresh tokens
    C->>A: GET /api/v1/Requests with access token
    A-->>C: 200
    C->>B: GET /api/v1/Requests with the same token
    B-->>C: 401
```

1. The client registers a user through [the sign-up endpoint][api].
   It expects HTTP 200.
2. The client logs in with the same credentials.
   The response must contain nonempty access and refresh tokens.
3. The client sends the access token as a bearer token.
   A GET on `/api/v1/Requests` returns HTTP 200 and contains
   `Process your data`.
4. The same token fails on a second host with a different signing key.
   The issuer and audience stay the same.

The tests cover token issuance and access to the protected endpoint.
They do not exercise token renewal or expiration.

## Rejected requests

The same malformed JSON body (`{`) produces two different results on
`POST /api/v1/Requests`. The [controller test][requests] sends it without
a token. The [login scenario][jwt] sends it with a valid token.

| Request                      | Expected response                          |
| ---------------------------- | ------------------------------------------ |
| POST without a token         | 401 with a bearer challenge                |
| POST with a valid token      | 400 because the body is invalid            |
| GET without a token          | 401                                        |
| Login with a wrong password  | 401 with code `L03` and both tokens null   |
| [Disabled sign-up][user]     | 422 with code `S02` and `Success` false    |

The [controller setup][controller] disables sign-up.
If a test needs a registered user, use the scenario setup.

[run]: projectv-scenario-tests-overview.md#run-the-tests
[jwt]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Scenarios/Authentication/JwtAuthenticationTests.cs
[setup]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Scenarios/Infrastructure/ScenarioBaseTest.cs
[startup]: ../../../Sources/WebServices/ProjectV.CommunicationWebService/Startup.cs
[factory]: ../../../Sources/Tests/Shared/Web/TestWebApplicationFactory.cs
[api]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/ForTests/CommunicationApi.cs
[requests]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Controllers/RequestsControllerTests.cs
[user]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Controllers/UsersControllerTests.cs
[controller]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/ForTests/WebApiBaseTest.cs
