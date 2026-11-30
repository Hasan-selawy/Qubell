"use client";

import { useQuery } from "@tanstack/react-query";
import { Download } from "lucide-react";
import { useFormatter, useTranslations } from "next-intl";
import { useState } from "react";
import { useApiErrorText } from "@/shared/hooks/useApiErrorText";
import { buttonClass } from "@/shared/ui/Button";
import { inputClass } from "@/shared/ui/Field";
import { Notice } from "@/shared/ui/Notice";
import { useWorkspacePrefix } from "@/shared/ui/Providers";
import { fetchReport, reportCsvUrl, type BranchReport, type ReportPeriod } from "../api/ownerApi";
import { BranchSelect } from "./BranchSelect";

const periods: ReportPeriod[] = ["Today", "Last7Days", "Last30Days"];

function useDuration() {
  const t = useTranslations("owner");
  const format = useFormatter();
  return (seconds: number | null) => {
    if (seconds === null) return "-";
    const minutes = seconds >= 60;
    const value = format.number(minutes ? seconds / 60 : seconds, { maximumFractionDigits: 1 });
    return t(minutes ? "minutes" : "seconds", { value });
  };
}

function Metric({ label, value }: { label: string; value: string }) {
  return (
    <div className="grid gap-1">
      <dt className="text-sm text-muted">{label}</dt>
      <dd className="text-xl font-bold text-strong">{value}</dd>
    </div>
  );
}

function BranchCard({ row }: { row: BranchReport }) {
  const t = useTranslations("owner");
  const duration = useDuration();
  return (
    <li className="grid gap-4 rounded-card border border-line bg-surface p-5" data-testid="report-branch">
      <h2 className="text-xl font-bold [overflow-wrap:anywhere]">{row.branchName}</h2>
      <dl className="grid grid-cols-2 gap-4 md:grid-cols-4">
        <Metric label={t("created")} value={String(row.created)} />
        <Metric label={t("collectedCount")} value={String(row.collected)} />
        <Metric label={t("cancelledCount")} value={String(row.cancelled)} />
        <Metric label={t("activeCount")} value={String(row.active)} />
        <Metric label={t("prepareMedian")} value={duration(row.prepareMedianSeconds)} />
        <Metric label={t("prepareAverage")} value={duration(row.prepareAverageSeconds)} />
        <Metric label={t("pickupMedian")} value={duration(row.pickupMedianSeconds)} />
        <Metric label={t("pickupAverage")} value={duration(row.pickupAverageSeconds)} />
      </dl>
    </li>
  );
}

export function OwnerReports() {
  const scope = useWorkspacePrefix();
  const t = useTranslations("owner");
  const common = useTranslations("common");
  const errorText = useApiErrorText();
  const [period, setPeriod] = useState<ReportPeriod>("Today");
  const [branchId, setBranchId] = useState("");
  const report = useQuery({
    queryKey: ["owner", "report", period, branchId],
    queryFn: () => fetchReport(period, branchId),
  });

  return (
    <section className="grid gap-4" aria-label={t("tabs.reports")}>
      <div className="grid items-end gap-4 sm:grid-cols-[1fr_1fr_auto] md:max-w-2xl">
        <div className="grid gap-2">
          <label htmlFor="report-period" className="font-semibold text-strong">
            {t("period")}
          </label>
          <select
            id="report-period"
            className={inputClass}
            value={period}
            onChange={(event) => setPeriod(event.target.value as ReportPeriod)}
          >
            {periods.map((value) => (
              <option key={value} value={value}>
                {t(`periods.${value}`)}
              </option>
            ))}
          </select>
        </div>
        <BranchSelect value={branchId} onChange={setBranchId} />
        <a
          className={buttonClass("secondary")}
          href={scope + reportCsvUrl(period, branchId)}
          download
          data-testid="report-csv"
        >
          <Download size={18} aria-hidden="true" />
          {t("exportCsv")}
        </a>
      </div>
      {report.data ? (
        <p className="text-sm text-muted">
          <bdi dir="ltr">
            {report.data.fromDate} - {report.data.toDate}
          </bdi>{" "}
          ({report.data.timeZone})
        </p>
      ) : null}
      {report.isError ? <Notice>{errorText(report.error)}</Notice> : null}
      {report.data && report.data.branches.length > 0 ? (
        <ul className="grid gap-4">
          {report.data.branches.map((row) => (
            <BranchCard key={row.branchId} row={row} />
          ))}
        </ul>
      ) : (
        <p className="rounded-card border border-dashed border-line-strong p-4 text-sm text-muted">
          {report.isPending ? common("loading") : t("noReport")}
        </p>
      )}
      <p className="text-sm text-muted">{t("pickupNote")}</p>
    </section>
  );
}
