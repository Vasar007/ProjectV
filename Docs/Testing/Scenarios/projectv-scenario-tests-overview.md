# ProjectV scenario tests

[Choose a test](#choose-a-test) · [Run the tests](#run-the-tests) ·
[Test coverage](../Coverage/test-coverage.md)

## Choose a test

Start with a controller test to see which requests a service accepts.
Use a scenario to follow the result across components. For example,
accepting a Telegram update and sending a reply are separate outcomes.

| Area           | Controller tests                 | Scenarios                |
| -------------- | -------------------------------- | ------------------------ |
| Authentication | [Access and sign-up]             | [Login and token use]    |
| Jobs           | [Configuration] and [processing] | [Gateway requests]       |
| Telegram       | [Incoming updates]               | [Webhooks] and [polling] |

The authentication scenarios cover concurrent sign-up, access to
protected resources, token renewal and logout.

The configuration tests check invalid requests and the list of providers
in a valid reply. The processing tests check the saved job and the use
of local provider keys. The gateway scenarios cover timeouts, caller
cancellation and the number of job submissions.

The webhook scenarios follow incoming requests through to the outgoing
reply. The polling scenarios cover startup, message handling, chat
isolation and shutdown.

## Run the tests

These tests run locally without Docker, a running web service or a
Telegram account. They use an in-memory host for HTTP requests and a
local substitute for Telegram. They do not register a live webhook.

From the repository root, [build the solution] in Release.
The scenario filter also runs the [shell and Drive tests].
Run it in Bash or Git Bash.

```bash
dotnet test Sources/ProjectV.sln -c Release --no-build \
  --filter "FullyQualifiedName~.Tests.Scenarios."
```

To focus on the HTTP endpoints, run the controller tests separately.

```bash
dotnet test Sources/ProjectV.sln -c Release --no-build \
  --filter "FullyQualifiedName~.Tests.Controllers."
```

[Access and sign-up]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Controllers
[Login and token use]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Scenarios/Authentication
[Configuration]: ../../../Sources/Tests/ProjectV.ConfigurationWebService.Tests/Controllers
[processing]: ../../../Sources/Tests/ProjectV.ProcessingWebService.Tests/Controllers
[Gateway requests]: ../../../Sources/Tests/ProjectV.CommunicationWebService.Tests/Scenarios/Jobs
[shell and Drive tests]: ../../../Sources/Tests/ProjectV.Core.Tests/Scenarios
[Incoming updates]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Controllers
[Webhooks]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Scenarios/Webhook
[polling]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Scenarios/Polling
[build the solution]: ../../../CONTRIBUTING.md#build-and-test-commands
