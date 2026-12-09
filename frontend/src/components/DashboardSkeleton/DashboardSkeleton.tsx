import "./DashboardSkeleton.css";

const DashboardSkeleton = ({ count = 2 }: { count?: number }) => {
  return (
    <div className="dashboard-skeleton" aria-busy="true">
      <div className="skeleton-grid">
        {Array.from({ length: count }).map((_, i) => (
          <div className="skeleton-card" key={i}>
            <div className="skeleton-line" />
            <div className="skeleton-block" />
          </div>
        ))}
      </div>
    </div>
  );
};

export default DashboardSkeleton;
