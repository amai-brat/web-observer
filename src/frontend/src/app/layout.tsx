
import { Outlet } from 'react-router-dom'
import Header from '../widgets/header'

export default function Layout() {
  return (
    <div className="min-h-screen bg-white text-gray-900 dark:bg-gray-950 dark:text-white">
      <Header />
      <Outlet />
    </div>
  )
}
