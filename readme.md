# Dapr Aspire PubSub Demo

![Diagram](dapr-aspire-pub-sub-demo.png)

This is a self-contained demonstration of pubsub using dotnet and Dapr. It uses .NET Aspire to orchestrate Mosquitto (MQTT) and RabbitMQ (AMQP) brokers alongside the apps, and shows how Dapr's Pub/Sub building block can bridge between two different message brokers without changing application code. The demo is aimed at .NET developers exploring how Dapr and .NET Aspire compose together.

## What does it do?

There are two applications, an event receiver and a cli.

 - The event receiver listens to a dapr pubsub backed by a mosquitto MQTT broker and publishes a message to a dapr pubsub backed by a RabbitMQ AMQP broker  
 - The cli publishes events to the MQTT pubsub and listens for results from the event receiver on the AMQP pubsub

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (the `global.json` pins 10.0.400 or a later 10.0 patch)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) — Aspire provisions Mosquitto and RabbitMQ as containers.
- [Dapr CLI](https://docs.dapr.io/getting-started/install-dapr-cli/) 1.19 with Dapr runtime 1.19.2 (see below)
- The Aspire CLI 13.6.5 (see below). The demo uses Aspire 13.x packages, so don't install the 17.x CLI.

### Dapr runtime 1.19.2

If you have an older Dapr runtime initialized (for example 1.16 from an earlier demo), remove it first:

```
dapr uninstall
dapr init --runtime-version 1.19.2
dapr --version
```

`dapr --version` must show `Runtime version: 1.19.2`.

### Aspire CLI 13.6.5

Install exactly this version (macOS and Linux):

```
curl -fsSL https://aka.ms/aspire/get/install.sh | bash -s -- --version 13.6.5
```

On Windows (PowerShell):

```
iex "& { $(irm https://aka.ms/aspire/get/install.ps1) } -Version 13.6.5"
```

Check it with `aspire --version`, which must show `13.6.5`. If you already have a newer Aspire CLI, run the command above again to replace it.

## Running the demo

You can try out the demo by running the following at the root of the repo:

```
dotnet run --project AppHost
```

Or, with the Aspire CLI:

```
aspire run
```

In a separate console, run the following:

```
dotnet run --project Cli
```

## Inspect the apps with the Dapr Dev Dashboard

The [Dapr Dev Dashboard](https://github.com/diagridio/dev-dashboard) is a local dev tool that shows the Dapr apps running on your machine. Look at the `event-receiver` app that the AppHost starts and its subscription to the `demo` topic on `mqtt-pubsub`.

Install it on macOS or Linux:

```sh
curl -sSL https://raw.githubusercontent.com/diagridio/dev-dashboard/main/scripts/install.sh | sh
```

Or on Windows (PowerShell):

```powershell
iwr -useb https://raw.githubusercontent.com/diagridio/dev-dashboard/main/scripts/install.ps1 | iex
```

Start it while the demo is running:

```sh
diagrid-dev-dashboard
```

It opens your browser at `http://localhost:9090`.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/diagridio/dev-dashboard/main/docs/images/subscriptions-dark.png">
  <img alt="Dapr Dev Dashboard: subscriptions" src="https://raw.githubusercontent.com/diagridio/dev-dashboard/main/docs/images/subscriptions-light.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/diagridio/dev-dashboard/main/docs/images/applications-dark.png">
  <img alt="Dapr Dev Dashboard: applications" src="https://raw.githubusercontent.com/diagridio/dev-dashboard/main/docs/images/applications-light.png">
</picture>


## Tests

```
dotnet test --project tests/EventReceiver.Tests
dotnet test --project tests/Cli.Tests
```

`tests/AppHost.SmokeTests` starts the whole AppHost (Docker and Dapr are needed), publishes the `demo` message
through the `message-sender` resource and checks that the event receiver got it:

```
dotnet test --project tests/AppHost.SmokeTests
```

## Project structure

- `AppHost/` — .NET Aspire AppHost. Wires up Mosquitto, RabbitMQ, the event receiver, and Dapr sidecars. Contains `FlowDaprSidecarAnnotations.cs` for the sidecar wiring and a `resources/` folder with Dapr component definitions.
- `EventReceiver/` — Service that subscribes to the MQTT pub/sub and re-publishes to the AMQP pub/sub via Dapr.
- `Cli/` — Console app that publishes MQTT events and listens for AMQP results.
- `ServiceDefaults/` — Shared Aspire service defaults.
- `tests/` — Unit tests for the event receiver and the CLI, and the AppHost smoke test.
- `Dapr Aspire PubSub Demo.sln` — Solution file.

---

Join the [Dapr Discord](https://diagrid.ws/dapr-discord) for Q&A and chat with other community members!
