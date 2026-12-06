import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { ADMIN, CLIENT, renderApp, signIn } from './helpers'

async function openAdmin(route = '/admin') {
  await signIn(ADMIN)
  renderApp(route)
  await screen.findByRole('link', { name: 'Bookings' })
  return userEvent.setup()
}

describe('Admin navigation', () => {
  it('lists every admin page in order, and keeps its address', async () => {
    await openAdmin()
    const nav = screen.getByRole('navigation', { name: 'Main' })

    expect([...nav.querySelectorAll('a')].map((a) => a.getAttribute('href'))).toEqual([
      '/admin',
      '/admin/bookings', '/admin/schedule', '/admin/clients',
      '/admin/services', '/admin/gallery',
      '/admin/reports', '/admin/feedback', '/admin/activity',
      '/profile',
    ])
  })

  it('shows the sections as headings, always open', async () => {
    await openAdmin()

    expect(screen.getByText('Salon')).toBeInTheDocument()
    expect(screen.getByText('Insights')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Insights' })).toBeNull()
    expect(screen.queryByRole('button', { name: 'Salon' })).toBeNull()
    expect(screen.getByRole('link', { name: 'Gallery' })).toBeVisible()
    expect(screen.getByRole('link', { name: 'Activity log' })).toBeVisible()
  })

  it('goes to the chosen page', async () => {
    const user = await openAdmin()

    await user.click(screen.getByRole('link', { name: 'Reports' }))
    expect(await screen.findByRole('heading', { name: 'Sales reports' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Reports' })).toHaveClass('active')
  })

  it('marks the current page', async () => {
    await openAdmin('/admin/schedule')

    expect(screen.getByRole('link', { name: 'Schedule' })).toHaveClass('active')
    expect(screen.getByRole('link', { name: 'Schedule' })).toHaveAttribute('aria-current', 'page')
    expect(screen.getByRole('link', { name: 'Bookings' })).not.toHaveClass('active')
    expect(screen.getByRole('link', { name: 'Dashboard' })).not.toHaveClass('active')
  })

  it('shows the account name and role, and opens to My profile and log out', async () => {
    const user = await openAdmin()

    expect(screen.getByText('Administrator')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: /^Account:/ }))
    expect(screen.getByRole('link', { name: 'My profile' })).toHaveAttribute('href', '/profile')

    await user.click(screen.getByRole('button', { name: 'Log out' }))
    expect(await screen.findByRole('heading', { name: 'Log in' })).toBeInTheDocument()
  })

  it('is only for administrators', async () => {
    await signIn(CLIENT)
    renderApp('/bookings')

    expect(await screen.findByRole('heading', { name: 'My bookings' })).toBeInTheDocument()
    expect(screen.queryByText('Management')).toBeNull()
    expect(screen.getByRole('button', { name: 'Log out' })).toBeInTheDocument()
  })
})
