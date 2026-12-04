import { screen, waitFor, within } from '@testing-library/react'
import { ADMIN, renderApp, signIn } from './helpers'
import { today } from '../lib/dates'

/** This month's sales report on the admin dashboard: the same figures as Reports, view only. */

const openDashboard = async () => {
  await signIn(ADMIN)
  renderApp('/admin')
  await screen.findByRole('heading', { name: 'Dashboard' })
}

describe('dashboard monthly sales', () => {
  it("shows this month's sales report below the other cards, with a link to Reports", async () => {
    await openDashboard()

    const monthName = new Date(`${today()}T00:00:00`).toLocaleDateString('en-PH', { month: 'long', year: 'numeric' })
    const heading = await screen.findByRole('heading', { name: `Monthly sales · ${monthName}` })
    const section = heading.closest('section')

    await waitFor(() => expect(section).toHaveTextContent('Net received'))
    expect(section).toHaveTextContent('This month so far')
    expect(within(section).getByRole('img', { name: /Money received each day/ })).toBeInTheDocument()
    expect(within(section).getByRole('link', { name: 'Reports →' })).toHaveAttribute('href', '/admin/reports')
    // Excel stays on Reports: the dashboard copy is view only.
    expect(within(section).queryByRole('button', { name: 'Download Excel' })).toBeNull()

    const todays = screen.getByRole('heading', { name: 'Today’s schedule' }).closest('section')
    expect(todays.compareDocumentPosition(section) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy()
  })
})
