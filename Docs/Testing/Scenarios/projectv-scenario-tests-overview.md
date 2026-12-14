# ProjectV scenario tests

[Choose a test](#choose-a-test) · [Run the tests](#run-the-tests) ·
[Add a case](#add-a-case)

## Choose a test

A scenario follows a request through several application components.
A controller test focuses on what the HTTP endpoint accepts or rejects.
For example, HTTP 200 from the Telegram controller does not prove that the
bot sent a greeting. The webhook scenario also inspects the outgoing reply.

| Question                                     | Start here                |
| -------------------------------------------- | ------------------------- |
| Can a user log in and use the access token?  | [JWT login][jwt]          |
| Does the bot greet the right chat?           | [Webhook][webhook]        |
| Can one chat cancel a request in another?    | [Polling][polling]        |

The HTTP tests use [WebApplicationTestBase][base] to create a fresh client
and host for each test. The [factory][factory] runs the application
`Startup` in memory and skips the entry point that registers a live webhook.
Each service has separate base classes for controllers and scenarios.
The polling tests start the background service directly.

## Run the tests

Use the .NET 10 SDK from the repository root.
In Bash or Git Bash, build the solution and run the scenarios.

```bash
dotnet restore Sources/ProjectV.sln
dotnet build Sources/ProjectV.sln --configuration Release --no-restore
dotnet test Sources/ProjectV.sln --configuration Release --no-build \
  --filter "FullyQualifiedName~.Tests.Scenarios."
```

To isolate HTTP behavior, run the controller tests after the same build.

```bash
dotnet test Sources/ProjectV.sln --configuration Release --no-build \
  --filter "FullyQualifiedName~.Tests.Controllers."
```

The [build workflow][build] runs both groups in the Linux Integration
stage and the Windows Non-Docker stage. Neither group needs Docker,
a running web service or a Telegram account.

## Add a case

1. Choose the test that observes the result you need.
   For an HTTP scenario, use the `ScenarioBaseTest` of that service.
2. Keep the application code on the path you want to exercise.
   Use a concrete stub to supply or record external calls.
3. Assert the visible result. If the bot sends a reply, include the
   destination, the message and the number of calls.

[jwt]: projectv-jwt-scenarios.md
[webhook]: projectv-telegram-scenarios.md#webhook
[polling]: projectv-telegram-scenarios.md#polling
[base]: ../../../Sources/Tests/Shared/Web/WebApplicationTestBase.cs
[factory]: ../../../Sources/Tests/Shared/Web/TestWebApplicationFactory.cs
[build]: ../../../.github/workflows/build.yml
