import { DemoBoard } from "@/features/demo/components/DemoBoard";
export default async function DemoPage({ searchParams }: { searchParams: Promise<{ start?: string }> }) {
  return <DemoBoard autoStart={(await searchParams).start === "1"} />;
}
