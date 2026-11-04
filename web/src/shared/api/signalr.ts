import type { HubConnection } from "@microsoft/signalr";

/** Loaded on demand so the guest shell stays small. */
export async function createOrdersConnection(): Promise<HubConnection> {
  const { HubConnectionBuilder, LogLevel } = await import("@microsoft/signalr");
  return new HubConnectionBuilder()
    .withUrl("/hubs/orders")
    .withAutomaticReconnect([0, 2000, 10000, 30000])
    .configureLogging(LogLevel.None)
    .build();
}
