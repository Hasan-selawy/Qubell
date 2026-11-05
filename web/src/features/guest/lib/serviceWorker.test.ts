import { readFileSync } from "node:fs";
import vm from "node:vm";
import { expect, it, vi } from "vitest";

it("shows a READY push with no window or open guest tab", async () => {
  const listeners: Record<string, (event: unknown) => void> = {};
  const showNotification = vi.fn().mockResolvedValue(undefined);
  const self = {
    addEventListener: (name: string, handler: (event: unknown) => void) => {
      listeners[name] = handler;
    },
    registration: { showNotification },
  };
  vm.runInNewContext(readFileSync("public/sw.js", "utf8"), { self, URL });
  let pending: Promise<void> | undefined;
  listeners.push!({
    data: {
      json: () => ({
        v: 1,
        kind: "ORDER_READY",
        orderId: "01234567-1234-1234-1234-0123456789ab",
        orderNumber: 42,
        title: "Restaurant",
        body: "Order 42 is ready",
        tag: "012345671234123412340123456789ab",
        locale: "en",
      }),
    },
    waitUntil: (promise: Promise<void>) => {
      pending = promise;
    },
  });
  await pending;
  expect(showNotification).toHaveBeenCalledWith(
    "Restaurant",
    expect.objectContaining({ body: "Order 42 is ready", tag: "012345671234123412340123456789ab" }),
  );
});
