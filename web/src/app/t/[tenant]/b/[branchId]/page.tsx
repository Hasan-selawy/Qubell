import { BranchLookupPage } from "@/features/guest/components/BranchLookupPage";

export default async function Page({ params }: { params: Promise<{ branchId: string }> }) {
  const { branchId } = await params;
  return <BranchLookupPage branchId={branchId} />;
}
