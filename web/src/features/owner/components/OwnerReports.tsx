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
import {
  fetchReport,
  reportCsvUrl,
  type Report,
  type ReportFilters,
  type ReportMetrics,
  type ReportPeriod,
} from "../api/ownerApi";
import { BranchSelect } from "./BranchSelect";

const periods: ReportPeriod[] = ["Today", "Last7Days", "Last30Days", "Custom"];
const panel = "min-w-0 rounded-card border border-line bg-surface p-4";
const dayMetrics = { created: "created", collected: "collectedCount", cancelled: "cancelledCount" } as const;

function Metrics({ current, previous }: { current: ReportMetrics; previous: ReportMetrics }) {
  const t = useTranslations("owner");
  const format = useFormatter();
  const fields = [
    ["created", "created", "count"],
    ["collected", "collectedCount", "count"],
    ["cancelled", "cancelledCount", "count"],
    ["active", "activeCount", "count"],
    ["completionRate", "completionRate", "rate"],
    ["cancellationRate", "cancellationRate", "rate"],
    ["prepareMedianSeconds", "prepareMedian", "duration"],
    ["prepareAverageSeconds", "prepareAverage", "duration"],
    ["pickupMedianSeconds", "pickupMedian", "duration"],
    ["pickupAverageSeconds", "pickupAverage", "duration"],
  ] as const;

  return (
    <dl className="grid grid-cols-2 gap-x-3 gap-y-4 sm:grid-cols-3 lg:grid-cols-5">
      {fields.map(([field, label, unit]) => {
        const value = current[field];
        const before = previous[field];
        const difference = value == null || before == null ? null : value - before;
        const signed = { signDisplay: "exceptZero", maximumFractionDigits: 1 } as const;
        const number =
          value == null
            ? "—"
            : unit === "duration"
              ? t("minutes", { value: format.number(value / 60, { maximumFractionDigits: 1 }) })
              : format.number(value, { style: unit === "rate" ? "percent" : "decimal", maximumFractionDigits: 1 });
        const change =
          difference == null
            ? null
            : unit === "rate"
              ? t("percentagePoints", { value: format.number(difference * 100, signed) })
              : unit === "duration"
                ? t("minutes", { value: format.number(difference / 60, signed) })
                : format.number(difference, signed);
        return (
          <div key={field} className="min-w-0 border-s-2 border-line ps-3">
            <dt className="text-xs text-muted">{t(label)}</dt>
            <dd className="mt-1 text-lg font-bold tabular-nums text-strong">
              <bdi>{number}</bdi>
            </dd>
            {change !== null && (
              <dd className="text-xs text-muted">
                <bdi>{change}</bdi>
              </dd>
            )}
          </div>
        );
      })}
    </dl>
  );
}

function BarChart({ points, metric }: { points: { label: string; count: number }[]; metric: string }) {
  const [selected, setSelected] = useState<number | null>(null);
  const format = useFormatter();
  const t = useTranslations("owner");
  const scale = Math.max(1, ...points.map((point) => point.count));
  const peak = Math.max(
    0,
    points.findIndex((point) => point.count === scale),
  );
  const active = points[selected ?? peak];
  return (
    <>
      <div className="overflow-x-auto">
        <div className="flex min-w-full items-end gap-1 py-1" role="group" aria-label={metric}>
          {points.map(({ label, count }, index) => (
            <button
              key={label}
              type="button"
              aria-label={t("chartValue", { label, count: format.number(count) })}
              aria-pressed={index === (selected ?? peak)}
              className="flex h-26 min-w-6 max-w-20 flex-1 items-end justify-center rounded-sm bg-surface px-0.5 pb-1 aria-pressed:bg-line focus-visible:outline-2 focus-visible:-outline-offset-2"
              title={label + " · " + format.number(count)}
              onClick={() => setSelected(index)}
            >
              <span
                className="block w-full rounded-t-sm bg-brand-text"
                style={{ height: Math.max(2, (count / scale) * 96) }}
                aria-hidden="true"
              />
            </button>
          ))}
        </div>
      </div>
      <div className="flex justify-between gap-2 border-t border-line pt-1 text-xs text-muted" aria-hidden="true">
        <bdi>{points[0]?.label}</bdi>
        {points.length > 1 && <bdi>{points.at(-1)?.label}</bdi>}
      </div>
      {active && (
        <p aria-live="polite" className="mt-2 text-sm text-muted">
          <bdi className="font-semibold text-strong">{active.label}</bdi> ·{" "}
          {t("chartValue", { label: metric, count: format.number(active.count) })}
        </p>
      )}
    </>
  );
}

function ReportData({ report }: { report: Report }) {
  const t = useTranslations("owner");
  const format = useFormatter();
  const [metric, setMetric] = useState<keyof typeof dayMetrics>("created");
  const date = (value: string) => format.dateTime(new Date(value), { dateStyle: "medium", timeZone: "UTC" });
  const hour = (value: number) =>
    format.dateTime(new Date(Date.UTC(2000, 0, 1, value)), { hour: "2-digit", minute: "2-digit", timeZone: "UTC" });
  const peak = report.hourly.reduce((max, point) => (point.created > max.created ? point : max));
  const range = (from: string, to: string) =>
    from === to ? date(from) : t("reportDateRange", { from: date(from), to: date(to) });
  return (
    <>
      <div className="text-sm text-muted">
        <p>
          <bdi>{range(report.fromDate, report.toDate)}</bdi> · <bdi>{report.timeZone}</bdi>
        </p>
        <p>{t("comparedWith", { range: range(report.previousFromDate, report.previousToDate) })}</p>
      </div>
      {!report.summary.created && <p className={panel + " text-sm text-muted"}>{t("noReport")}</p>}
      {(report.summary.created > 0 || report.previous.created > 0) && (
        <section className={panel + " grid gap-3"}>
          <h2 className="text-lg font-bold">{t("reportOverview")}</h2>
          <Metrics current={report.summary} previous={report.previous} />
          <p className="text-xs text-muted">
            {t("reportRatesNote")} {t("pickupNote")}
          </p>
        </section>
      )}
      {report.summary.created > 0 && (
        <div className="grid gap-3 lg:grid-cols-2">
          <section className={panel}>
            <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
              <h2 className="text-lg font-bold">{t("dailyTrend")}</h2>
              <select
                aria-label={t("trendMetric")}
                className={inputClass + " w-auto"}
                value={metric}
                onChange={(event) => setMetric(event.target.value as keyof typeof dayMetrics)}
              >
                {Object.entries(dayMetrics).map(([key, label]) => (
                  <option key={key} value={key}>
                    {t(label)}
                  </option>
                ))}
              </select>
            </div>
            <BarChart
              key={metric}
              metric={t(dayMetrics[metric])}
              points={report.daily.map((day) => ({ label: date(day.date), count: day[metric] }))}
            />
          </section>
          <section className={panel}>
            <h2 className="text-lg font-bold">{t("peakHours")}</h2>
            <p className="mb-3 text-xs text-muted">{t("busiestHour", { hour: hour(peak.hour) })}</p>
            <BarChart
              metric={t("created")}
              points={report.hourly.map((point) => ({ label: hour(point.hour), count: point.created }))}
            />
          </section>
        </div>
      )}
      {report.branches.some((branch) => branch.created || branch.previous.created) && (
        <section className="grid gap-3">
          <h2 className="text-lg font-bold">{t("branchBreakdown")}</h2>
          <ul className="grid gap-3">
            {report.branches
              .toSorted((a, b) => b.created - a.created)
              .map((branch) => (
                <li className={panel + " grid gap-3"} key={branch.branchId} data-testid="report-branch">
                  <h3 className="font-bold [overflow-wrap:anywhere]">
                    <bdi>{branch.branchName}</bdi>
                  </h3>
                  <Metrics current={branch} previous={branch.previous} />
                </li>
              ))}
          </ul>
        </section>
      )}
    </>
  );
}

export function OwnerReports() {
  const scope = useWorkspacePrefix();
  const t = useTranslations("owner");
  const common = useTranslations("common");
  const errorText = useApiErrorText();
  const [period, setPeriod] = useState<ReportPeriod>("Today");
  const [branchId, setBranchId] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const custom = period === "Custom";
  const span = (Date.parse(to) - Date.parse(from)) / 86_400_000;
  const valid = !custom || (span >= 0 && span < 90 && from >= "0002-01-01" && to <= "9998-12-31");
  const filters: ReportFilters = {
    Period: period,
    ...(branchId ? { BranchId: branchId } : {}),
    ...(custom ? { FromDate: from, ToDate: to } : {}),
  };
  const report = useQuery({
    queryKey: ["owner", "report", filters],
    queryFn: ({ signal }) => fetchReport(filters, signal),
    enabled: valid,
  });

  return (
    <section className="grid min-w-0 gap-3" aria-label={t("tabs.reports")}>
      <div className={panel + " grid items-end gap-3 sm:grid-cols-2 lg:grid-cols-[1fr_1fr_auto]"}>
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
        {custom && (
          <div className="grid gap-3 sm:col-span-2 sm:grid-cols-2 lg:row-start-2">
            <label className="grid gap-2 font-semibold text-strong">
              {t("reportFrom")}
              <input
                type="date"
                className={inputClass + " min-w-0"}
                dir="ltr"
                min="0002-01-01"
                max={to || "9998-12-31"}
                value={from}
                onChange={(event) => setFrom(event.target.value)}
              />
            </label>
            <label className="grid gap-2 font-semibold text-strong">
              {t("reportTo")}
              <input
                type="date"
                className={inputClass + " min-w-0"}
                dir="ltr"
                min={from || "0002-01-01"}
                max="9998-12-31"
                value={to}
                onChange={(event) => setTo(event.target.value)}
              />
            </label>
          </div>
        )}
        {valid && (
          <a
            className={buttonClass("secondary") + " justify-self-start lg:col-start-3 lg:row-start-1"}
            href={scope + reportCsvUrl(filters)}
            download
            data-testid="report-csv"
          >
            <Download size={18} aria-hidden="true" /> {t("exportCsv")}
          </a>
        )}
      </div>
      {!valid ? (
        <p className="text-sm text-muted">{t("reportDateHint")}</p>
      ) : report.isError ? (
        <Notice>{errorText(report.error)}</Notice>
      ) : report.data ? (
        <ReportData key={JSON.stringify(filters)} report={report.data} />
      ) : (
        <p role="status" className="text-sm text-muted">
          {common("loading")}
        </p>
      )}
    </section>
  );
}
