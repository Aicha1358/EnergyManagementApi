import { Link } from "react-router-dom";
import { Home, PlayCircle } from "lucide-react";
import { EmptyState } from "./ui";

export function NoHouse() {
  return (
    <EmptyState
      icon={<Home className="h-6 w-6" />}
      title="Add your first house"
      text="Everything starts with a house: its rooms, outlets and appliances."
      action={<Link to="/houses" className="btn-primary">Add a house</Link>}
    />
  );
}

export function NoData({ houseName }: { houseName: string }) {
  return (
    <EmptyState
      icon={<PlayCircle className="h-6 w-6" />}
      title={`No consumption data for ${houseName} yet`}
      text="Run a simulation to generate hourly readings for a period; every chart is built from them."
      action={<Link to="/simulations" className="btn-primary">Run a simulation</Link>}
    />
  );
}
