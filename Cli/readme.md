# Dapr Aspire PubSub Demo - CLI

This project contains a simple CLI app which makes use of the [Dapr Sidekick](https://github.com/man-group/dapr-sidekick-dotnet)
package to demonstrate another way of configuring your applications to use Dapr.

It fulfils the same purpose as the "Publish message" button found in the Aspire dashboard, but as a 
standalone application that will queue messages at an interval.

## Running

Thanks to how Dapr Sidekick works, you only need to run the CLI app and it will leverage the 
same component definitions that we use from the AppHost project.

```bash
dotnet run
```
