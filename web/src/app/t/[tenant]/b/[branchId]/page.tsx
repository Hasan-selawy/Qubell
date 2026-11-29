import { BranchLookupPage } from "@/features/guest/components/BranchLookupPage";

export default async function Page({
  params,
  searchParams,
}: {
  params: Promise<{ branchId: string }>;
  searchParams: Promise<{ manual?: string | string[] }>;
}) {
  const [{ branchId }, query] = await Promise.all([params, searchParams]);
  const manual = query.manual === "1";
  return <BranchLookupPage key={`${branchId}:${manual}`} branchId={branchId} manual={manual} />;
}
