import { Link } from 'react-router'
import { api } from '../../api'
import { useAsync } from '../../hooks/useAsync'
import { PageLoader } from '../../components/ui'
import { DayChart, ReportNotes, Totals } from './ReportsPage'

/**
 * This month's sales report on the dashboard, as on Reports: the totals against the month before, and money received
 * each day. View only; the Excel download stays on Reports. Asked again when the dashboard reloads (`refreshedAt`).
 */
export function DashboardMonthlySales({ today, refreshedAt }) {
  const [year, month] = today.split('-').map(Number)
  const [prevYear, prevMonth] = month === 1 ? [year - 1, 12] : [year, month - 1]
  const report = useAsync(() => api.admin.monthlyReport(year, month), [year, month, refreshedAt])
  const previous = useAsync(() => api.admin.monthlyReport(prevYear, prevMonth).catch(() => null), [prevYear, prevMonth, refreshedAt])
  const monthName = new Date(year, month - 1, 1).toLocaleDateString('en-PH', { month: 'long', year: 'numeric' })
  const previousLabel = new Date(prevYear, prevMonth - 1, 1).toLocaleDateString('en-PH',
    prevYear === year ? { month: 'long' } : { month: 'long', year: 'numeric' })

  return (
    <section className="dash-section dash-monthly-sales" aria-labelledby="dash-monthly-sales">
      <div className="dash-card-head">
        <svg className="dash-head-svg" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7"
          strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
          <path d="M4 19.5h16" /><path d="M7 16v-4M12 16V8M17 16v-6" />
        </svg>
        <h2 id="dash-monthly-sales">Monthly sales · {monthName}</h2>
        <Link to="/admin/reports" className="card-link dash-head-link">Reports →</Link>
      </div>

      {report.error && <p className="dash-quiet">This month’s sales report couldn’t load. See Reports.</p>}
      {!report.error && (report.loading || !report.data) && <PageLoader label="Loading sales report…" />}
      {report.data && (
        <>
          <Totals report={report.data} previous={previous.data} previousLabel={previousLabel} soFar="This month so far" />
          <DayChart days={report.data.days} />
          <ReportNotes />
        </>
      )}
    </section>
  )
}
