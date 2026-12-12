import { Hammer } from "lucide-react";
import { EmptyState, PageHeader } from "../components/ui";

export function ComingSoonPage({ title }: { title: string }) {
  return (
    <>
      <PageHeader title={title} />
      <EmptyState icon={<Hammer className="h-6 w-6" />} title="This screen is coming next" text="The API for it is ready; the page is built in one of the next steps." />
    </>
  );
}
