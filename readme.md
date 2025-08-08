# Dapr Aspire PubSub Demo

![Diagram](dapr-aspire-pub-sub-demo.png)

This is a self-contained demonstration of pubsub using dotnet and Dapr.

## What does it do?

There are two applications, an event receiver and a cli.

 - The event receiver listens to a dapr pubsub backed by a mosquitto MQTT broker and publishes a message to a dapr pubsub backed by a RabbitMQ AMQP broker  
 - The cli publishes events to the MQTT pubsub and listens for results from the event receiver on the AMQP pubsub

## Running the demo

You can try out the demo by running the following at the root of the repo:

```
dotnet run --project AppHost
```

In a separate console, run the following:

```
dotnet run --project Cli
```



