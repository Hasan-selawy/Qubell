"use client";

import { useTranslations } from "next-intl";
import { inputClass } from "@/shared/ui/Field";
import { useBranches } from "../hooks/useOwner";

export function BranchSelect({ value, onChange }: { value: string; onChange: (value: string) => void }) {
  const t = useTranslations("owner");
  const branches = useBranches();
  return (
    <div className="grid gap-2">
      <label htmlFor="branch-filter" className="font-semibold text-strong">
        {t("branch")}
      </label>
      <select id="branch-filter" className={inputClass} value={value} onChange={(event) => onChange(event.target.value)}>
        <option value="">{t("allBranches")}</option>
        {branches.data?.map((branch) => (
          <option key={branch.id} value={branch.id}>
            {branch.name}
          </option>
        ))}
      </select>
    </div>
  );
}
