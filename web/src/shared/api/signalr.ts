import type { HubConnection } from "@microsoft/signalr";
import { currentWorkspacePrefix } from "./client";

/** Loaded on demand so the guest shell stays small. */
export async function createOrdersConnection(): Promise<HubConnection> {
  const { HubConnectionBuilder, LogLevel } = await import("@microsoft/signalr");
  return new HubConnectionBuilder()
    .withUrl(currentWorkspacePrefix() + "/hubs/orders")
    .withAutomaticReconnect([0, 2000, 10000, 30000])
    .configureLogging(LogLevel.None)
    .build();
}
