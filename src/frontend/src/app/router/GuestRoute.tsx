
import { Navigate, Outlet } from 'react-router-dom'
import { useAuthStore } from '../../features/auth/model/store'

export default function GuestRoute() {
  const accessToken = useAuthStore((state) => state.accessToken)

  if (accessToken) {
    return <Navigate to="/home" replace />
  }

  return <Outlet />
}
