import { useTranslations } from "next-intl";
import { Bell, CircleCheck, Clock } from "lucide-react";
import { isOrderStatus } from "@/shared/lib/orders";

const icons = { PREPARING: Clock, READY: Bell, COLLECTED: CircleCheck, CANCELLED: null };

export function StatusBadge({ status }: { status: string }) {
  const t = useTranslations("status");
  if (!isOrderStatus(status)) return null;
  const Icon = icons[status];
  return (
    <span className="status-badge" data-status={status}>
      {Icon ? <Icon size={16} aria-hidden="true" /> : null}
      {t(status)}
    </span>
  );
}
