# ProjectV Telegram scenarios

[Webhook](#webhook) · [Polling](#polling) · [Run the tests][run]

A webhook receives updates by HTTP. Polling asks Telegram for updates.
Both paths use the real message handler and bot client.
[StubTelegramApi][api] records outgoing HTTP requests in memory.
A [separate stub][client] rejects attempts to log in or start a job.

```mermaid
flowchart TD
    W["POST /api/v1/Update"] --> C[UpdateController]
    P[PoolingProcessor] --> B[BotPolling]
    B -->|ReceiveAsync| T["Telegram.Bot"]
    T -->|getUpdates| S[StubTelegramApi]
    T -->|Update| H[BotPollingUpdateHandler]
    H --> U[UpdateService]
    C --> U
    U -->|Message| M[BotMessageHandler]
    M -->|Reply| R[BotService]
    R -->|sendMessage| S
```

## Webhook

The [webhook tests][webhook] send JSON to `POST /api/v1/Update`.
The [scenario setup][setup] keeps the real update service.
A successful response alone does not prove that the bot sent a message.

- A `/start` command from chat `87412` returns HTTP 200.
  The only Telegram call must be `sendMessage` to that chat.
  The text must start with `Hello!`.
- Malformed JSON (`{`) returns HTTP 400. The bot makes no Telegram calls.
- The [controller tests][controller] use a [recording service][recorder]
  instead. They expect one update with the original chat ID and text.
  JSON `null` returns HTTP 400 without an update.

These tests do not cover live webhook registration or the values of
`update_id` and `message_id` after the controller reads the request.

## Polling

[TelegramPollingTests][polling] starts [PoolingProcessor][processor]
directly. The stub supplies one batch and leaves the next request open.

1. [BotPolling][bot] calls `deleteWebhook` with `drop_pending_updates`
   set to `true`. The first `getUpdates` asks for messages only.
   It uses offset `41` and limit `12`.
2. The bot receives `/start`, `/help` and `Hello there` in updates
   `41`, `49` and `57`. It sends three replies in the same order.
   The replies start with `Hello!`, `Usage:` and `Invalid message.`.
3. The next poll starts at offset `58`. The test stops the processor
   and observes cancellation before it disposes the HTTP client.
   Disposal alone can also cancel the request.

Another batch contains an edited message, a message without text and
`/start welcome`. `UpdateService` skips the edit. `BotMessageHandler`
skips the message without text. Only the last message gets a greeting.

The chat isolation test sends `/request` in one chat.
A `/cancel` in a second chat finds no request.
The first chat can still cancel its own request exactly once.

[run]: projectv-scenario-tests-overview.md#run-the-tests
[api]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Helpers/Stubs/Telegram/StubTelegramApi.cs
[client]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Helpers/Stubs/Telegram/StubCommunicationServiceClient.cs
[webhook]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Scenarios/Webhook/TelegramWebhookTests.cs
[setup]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Scenarios/Infrastructure/ScenarioBaseTest.cs
[controller]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Controllers/UpdateControllerTests.cs
[recorder]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Helpers/Stubs/Telegram/StubUpdateService.cs
[polling]: ../../../Sources/Tests/ProjectV.TelegramBotWebService.Tests/Scenarios/TelegramPollingTests.cs
[processor]: ../../../Sources/WebServices/ProjectV.TelegramBotWebService/v1/Domain/Services/Hosted/PoolingProcessor.cs
[bot]: ../../../Sources/WebServices/ProjectV.TelegramBotWebService/v1/Domain/Polling/BotPolling.cs
