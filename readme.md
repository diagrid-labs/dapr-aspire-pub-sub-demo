# Dapr Aspire PubSub Demo

![Diagram](dapr-aspire-pub-sub-demo.png)

This is a self-contained demonstration of pubsub using dotnet and Dapr. It uses .NET Aspire to orchestrate Mosquitto (MQTT) and RabbitMQ (AMQP) brokers alongside the apps, and shows how Dapr's Pub/Sub building block can bridge between two different message brokers without changing application code. The demo is aimed at .NET developers exploring how Dapr and .NET Aspire compose together.

## What does it do?

There are two applications, an event receiver and a cli.

 - The event receiver listens to a dapr pubsub backed by a mosquitto MQTT broker and publishes a message to a dapr pubsub backed by a RabbitMQ AMQP broker  
 - The cli publishes events to the MQTT pubsub and listens for results from the event receiver on the AMQP pubsub

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [.NET Aspire workload](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/setup-tooling) (Aspire AppHost SDK 9.4)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) — Aspire provisions Mosquitto and RabbitMQ as containers.
- [Dapr CLI](https://docs.dapr.io/getting-started/install-dapr-cli/) (initialized via `dapr init`)

## Running the demo

You can try out the demo by running the following at the root of the repo:

```
dotnet run --project AppHost
```

In a separate console, run the following:

```
dotnet run --project Cli
```

## Project structure

- `AppHost/` — .NET Aspire AppHost. Wires up Mosquitto, RabbitMQ, the event receiver, and Dapr sidecars. Contains `FlowDaprSidecarAnnotations.cs` for the sidecar wiring and a `resources/` folder with Dapr component definitions.
- `EventReceiver/` — Service that subscribes to the MQTT pub/sub and re-publishes to the AMQP pub/sub via Dapr.
- `Cli/` — Console app that publishes MQTT events and listens for AMQP results.
- `ServiceDefaults/` — Shared Aspire service defaults.
- `Dapr Aspire PubSub Demo.sln` — Solution file.

---

Join the [Dapr Discord](https://diagrid.ws/dapr-discord) for Q&A and chat with other community members!
